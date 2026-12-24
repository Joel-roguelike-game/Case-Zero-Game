using System.Collections.Generic;
using UnityEngine;

/*
 * MeleeArea
 *
 * Golpe melee en forma de cono: sale del centro de quien ataca hacia donde apunta.
 * El ángulo y el alcance son del arma, y el alcance se multiplica por caCRange.
 * La usan MeleeSlash (jugador) y MeleeSlashEco (ecos de Blade), que la llaman en cada
 * frame mientras dura el golpe. También dibuja la zona golpeada.
 */
public class MeleeArea
{
    private readonly PlayerStats owner;
    private readonly Vector2 origin;
    private readonly Vector2 direction;
    private readonly float angle;
    private readonly float reach;
    private readonly float damageMultiplier;

    private readonly SpriteRenderer visual;
    private readonly float startAlpha;

    // Ya golpeados por este ataque: cada uno recibe daño una sola vez
    private readonly HashSet<EnemyCombat> alreadyHit = new();
    private readonly SharedDamage damage = new();

    // El dibujo es hijo de parent, y desaparece con él
    public MeleeArea(PlayerStats owner, Vector2 origin, Vector2 direction, Transform parent, Color color, float damageMultiplier = 1f)
    {
        this.owner = owner;
        this.origin = origin;
        this.direction = direction.normalized;
        this.damageMultiplier = damageMultiplier;
        angle = owner.weaponMelee.meleeAngle;
        reach = owner.weaponMelee.meleeReach * owner.caCRange.Current;

        float rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        visual = AttackVisuals.CreateSector(parent, angle);
        AttackVisuals.Place(visual, origin, Vector2.one * (reach * 2f), rotation);
        visual.color = color;
        startAlpha = color.a;
    }

    /*
     * Primero pide a la física lo que hay en el círculo entero y después descarta lo que
     * queda fuera del ángulo.
     */
    public void Hit()
    {
        foreach (Collider2D col in Physics2D.OverlapCircleAll(origin, reach))
        {
            if (!IsInAngle(col.bounds))
                continue;

            if (col.TryGetComponent(out BreakableBlock block))
                block.Break(owner, AttackType.Melee);
            else if (col.TryGetComponent(out EnemyCombat enemy) && !enemy.health.isDead && alreadyHit.Add(enemy))
                PlayerAttack.HitWithWeapon(owner, enemy, AttackType.Melee, damageMultiplier, damage);
        }
    }

    // progress va de 0 a 1 mientras dura el golpe
    public void Fade(float progress)
    {
        AttackVisuals.SetAlpha(visual, startAlpha * Mathf.Clamp01(1f - progress));
    }

    /*
     * Basta con que el cono toque una parte del cuerpo: su punto más cercano está dentro
     * del ángulo, o lo cruza uno de los dos lados del cono.
     */
    private bool IsInAngle(Bounds body)
    {
        // Los colliders 2D no tienen grosor, y sin él IntersectRay no es fiable
        body.size = new Vector3(body.size.x, body.size.y, 1f);
        Vector3 start = new Vector3(origin.x, origin.y, body.center.z);
        Vector2 offset = body.ClosestPoint(start) - start;

        return offset == Vector2.zero ||
               Vector2.Angle(direction, offset) <= angle / 2f ||
               CrossesSide(body, start, angle / 2f) ||
               CrossesSide(body, start, -angle / 2f);
    }

    private bool CrossesSide(Bounds body, Vector3 start, float sideAngle)
    {
        Ray side = new Ray(start, Quaternion.Euler(0f, 0f, sideAngle) * direction);
        return body.IntersectRay(side, out float distance) && distance <= reach;
    }
}
