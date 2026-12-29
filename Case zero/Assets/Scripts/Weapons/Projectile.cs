using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * Projectile
 *
 * Proyectil del jugador y de sus ecos.
 * Va tan rápido que entre dos frames puede saltarse a un enemigo pequeño. Por eso no
 * espera a un contacto de la física: revisa todo el tramo que recorre en cada frame.
 */
public class Projectile : MonoBehaviour
{
    public float speed = 100f;
    public Vector2 direction;
    public float lifeTime = 3f;

    public PlayerStats owner;
    public bool isEchoProjectile = false;

    // Solo en las balas de los ecos
    [NonSerialized] public float echoDamageMultiplier = 1f;

    // Lo comparten los perdigones de un mismo disparo. Los ecos no lo tienen: copian el
    // disparo normal del arma, sin la pasiva de su evolución
    public Shot shot;
    private readonly HashSet<EnemyCombat> alreadyHit = new();

    // Grosor de la bala: la mitad de su lado
    private const float HitRadius = 0.15f;

    private float timer;

    private void Start()
    {
        // Solo el jugador dispara evento
        if (!isEchoProjectile && owner != null)
        {
            AttackContext ctx = new AttackContext(direction, AttackType.Ranged, owner, AttackSource.Player);
            CombatEvents.OnPlayerAttack?.Invoke(owner, ctx);
        }

        if (shot != null && shot.color.HasValue)
            GetComponent<SpriteRenderer>().color = shot.color.Value;
    }

    private void Update()
    {
        float distance = speed * Time.deltaTime;

        if (HitPath(distance))
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)direction * distance;
        timer += Time.deltaTime;
        if (timer >= lifeTime)
            Destroy(gameObject);
    }

    /*
     * Golpea al primer enemigo vivo o bloque del tramo que va a recorrer la bala.
     * CircleCastAll arrastra un círculo por ese tramo y devuelve todo lo que toca, de
     * más cerca a más lejos. Una bala que atraviesa sigue hasta el final del tramo.
     * Un muro y la barrera de un Guardian la paran: lo que haya detrás no cuenta.
     * Devuelve true si la bala debe desaparecer.
     */
    private bool HitPath(float distance)
    {
        float free = RoomMap.Current.GetFreeDistance(transform.position, direction, distance, HitRadius);
        bool shielded = EnemyGuardianAI.TryBlockShot(transform.position, direction, free, out EnemyGuardianAI guardian, out free);

        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(transform.position, HitRadius, direction, distance))
        {
            if (hit.distance > free)
                break;

            if (hit.collider.TryGetComponent(out BreakableBlock block) && !block.IsBroken)
            {
                block.Break(owner, AttackType.Ranged);
                return true;
            }

            EnemyCombat enemy = hit.collider.GetComponentInParent<EnemyCombat>();

            if (enemy == null || enemy.health.isDead || !alreadyHit.Add(enemy))
                continue;

            HitEnemy(enemy);

            if (shot == null || !shot.pierces)
                return true;
        }

        if (shielded)
            guardian.OnShotBlocked();

        return shielded || free < distance;
    }

    protected virtual void HitEnemy(EnemyCombat enemy)
    {
        if (shot == null)
        {
            PlayerAttack.HitWithWeapon(owner, enemy, AttackType.Ranged, echoDamageMultiplier);

            if (isEchoProjectile)
                BladePassive.OnEchoHit(owner, enemy);

            return;
        }

        if (shot.firstImpact != null)
        {
            Action<EnemyCombat> impact = shot.firstImpact;
            shot.firstImpact = null;
            impact(enemy);
            shot.CountHit(enemy);
            return;
        }

        float percent = alreadyHit.Count > 1 ? shot.pierceDamagePercent : shot.damagePercent;
        PlayerAttack.HitWithWeapon(owner, enemy, AttackType.Ranged, 1f, shot.damage, percent, shot.forceCrit, shot.extraCritDamage);
        shot.CountHit(enemy);
    }
}