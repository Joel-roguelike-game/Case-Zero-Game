using System.Collections.Generic;
using UnityEngine;

/*
 * ChakramBounce
 *
 * Proyectil que va de un enemigo al más cercano que no haya tocado. Se destruye al
 * gastar los rebotes, si no queda ninguno a su alcance o si choca con un muro. No elige a quien
 * tape uno.
 */
public class ChakramBounce : MonoBehaviour
{
    private const float Speed = 25f;
    private const float Size = 0.6f;
    private static readonly Color ChakramColor = new Color(0.8f, 0.95f, 1f);

    private readonly HashSet<EnemyCombat> alreadyHit = new();
    private PlayerStats owner;
    private EnemyCombat target;
    private int bouncesLeft;
    private float range;
    private float damageMultiplier;

    public static void Launch(PlayerStats owner, EnemyCombat first, int bounces, float range, float damageMultiplier)
    {
        ChakramBounce chakram = new GameObject("Chakram").AddComponent<ChakramBounce>();
        chakram.transform.position = first.transform.position;
        chakram.owner = owner;
        chakram.bouncesLeft = bounces;
        chakram.range = range;
        chakram.damageMultiplier = damageMultiplier;
        chakram.alreadyHit.Add(first);

        // Un sector de 360 grados es un círculo
        SpriteRenderer visual = AttackVisuals.CreateSector(chakram.transform, 360f);
        AttackVisuals.Place(visual, chakram.transform.position, Vector2.one * Size, 0f);
        visual.color = ChakramColor;
    }

    private void Update()
    {
        // El objetivo puede morir con el chakram en camino: entonces busca otro
        if (target == null || target.health.isDead)
            target = bouncesLeft > 0 ? FindTarget() : null;

        // El objetivo puede haberse metido detrás de un muro
        if (target == null || owner == null || RoomMap.Current.Blocks(transform.position, target.transform.position))
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector2.MoveTowards(transform.position, target.transform.position, Speed * Time.deltaTime);

        if (transform.position == (Vector3)(Vector2)target.transform.position)
            HitTarget();
    }

    // El más cercano que no haya tocado y que no tape un muro
    private EnemyCombat FindTarget()
    {
        HashSet<EnemyCombat> ignored = new(alreadyHit);

        foreach (EnemyCombat enemy in EnemyCombat.Alive)
            if (RoomMap.Current.Blocks(transform.position, enemy.transform.position))
                ignored.Add(enemy);

        return EnemyCombat.FindNearest(transform.position, range, ignored);
    }

    private void HitTarget()
    {
        bouncesLeft--;
        alreadyHit.Add(target);
        PlayerAttack.HitWithWeapon(owner, target, AttackType.Melee, damageMultiplier);
        target = null;
    }
}
