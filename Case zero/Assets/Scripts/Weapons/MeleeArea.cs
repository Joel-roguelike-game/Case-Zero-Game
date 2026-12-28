using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * MeleeArea
 *
 * Zona de un golpe melee: un cono o una estocada en línea recta, desde el centro de quien
 * ataca hacia donde apunta. Las medidas vienen en MeleeHit.
 * La usan MeleeSlash (jugador) y MeleeSlashEco (ecos de Blade), que la llaman en cada
 * frame mientras dura el golpe. También dibuja la zona golpeada. No alcanza lo que tape un muro.
 */
public class MeleeArea
{
    private static readonly Color OuterColor = new Color(1f, 0.8f, 0.2f);

    private readonly PlayerStats owner;
    private readonly MeleeHit hit;
    private readonly Vector2 origin;
    private readonly Vector2 direction;
    private readonly float rotation;
    private readonly float damageMultiplier;
    private readonly Action<EnemyCombat> onHit;

    private readonly List<SpriteRenderer> visuals = new();
    private readonly float startAlpha;

    // Ya golpeados por este ataque: cada uno recibe daño una sola vez
    private readonly HashSet<EnemyCombat> alreadyHit = new();

    // Los golpeados en este frame
    private readonly List<EnemyCombat> hitNow = new();
    private readonly SharedDamage damage = new();

    // El dibujo es hijo de parent, y desaparece con él. onHit avisa de cada enemigo golpeado
    public MeleeArea(PlayerStats owner, MeleeHit hit, Vector2 origin, Vector2 direction, Transform parent, Color color, float damageMultiplier = 1f, Action<EnemyCombat> onHit = null)
    {
        this.owner = owner;
        this.hit = hit;
        this.origin = origin;
        this.direction = direction.normalized;
        this.damageMultiplier = damageMultiplier;
        this.onHit = onHit;
        rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        startAlpha = color.a;
        Draw(parent, color);
    }

    private void Draw(Transform parent, Color color)
    {
        if (hit.shape == MeleeShape.Thrust)
        {
            AddVisual(AttackVisuals.CreateBox(parent), ThrustCenter, ThrustSize, color);
            return;
        }

        Vector2 size = Vector2.one * (hit.reach * 2f);
        AddVisual(AttackVisuals.CreateSector(parent, hit.angle), origin, size, color);

        if (hit.outerStart < 1f)
            AddVisual(AttackVisuals.CreateSector(parent, hit.angle, hit.outerStart), origin, size, OuterColor);
    }

    private void AddVisual(SpriteRenderer visual, Vector2 position, Vector2 size, Color color)
    {
        AttackVisuals.Place(visual, position, size, rotation);
        visual.color = color;
        AttackVisuals.SetAlpha(visual, startAlpha);
        visuals.Add(visual);
    }

    private Vector2 ThrustCenter => origin + (direction * (hit.reach / 2f));
    private Vector2 ThrustSize => new Vector2(hit.reach, hit.width);

    public void Hit()
    {
        EnemyCombat nearest = null;
        Bounds nearestBody = default;
        hitNow.Clear();

        foreach (Collider2D col in FindColliders())
        {
            if (hit.shape == MeleeShape.Cone && !IsInAngle(col.bounds))
                continue;

            if (!RoomMap.Current.CanReach(origin, col.bounds))
                continue;

            if (col.TryGetComponent(out BreakableBlock block))
            {
                block.Break(owner, AttackType.Melee);
                continue;
            }

            if (!col.TryGetComponent(out EnemyCombat enemy) || enemy.health.isDead || alreadyHit.Contains(enemy))
                continue;

            if (!hit.singleTarget)
                Damage(enemy, col.bounds);
            else if (nearest == null || GetDistance(col.bounds) < GetDistance(nearestBody))
            {
                nearest = enemy;
                nearestBody = col.bounds;
            }
        }

        if (nearest != null && alreadyHit.Count == 0)
            Damage(nearest, nearestBody);

        if (hitNow.Count > 0)
            CombatEvents.OnMeleeHit?.Invoke(owner, hitNow);
    }

    // progress va de 0 a 1 mientras dura el golpe
    public void Fade(float progress)
    {
        foreach (SpriteRenderer visual in visuals)
            AttackVisuals.SetAlpha(visual, startAlpha * Mathf.Clamp01(1f - progress));
    }

    /*
     * Unity no busca en conos: para uno pide el círculo entero, y Hit descarta después lo
     * que queda fuera del ángulo.
     */
    private Collider2D[] FindColliders()
    {
        return hit.shape == MeleeShape.Thrust
            ? Physics2D.OverlapBoxAll(ThrustCenter, ThrustSize, rotation)
            : Physics2D.OverlapCircleAll(origin, hit.reach);
    }

    private void Damage(EnemyCombat enemy, Bounds body)
    {
        alreadyHit.Add(enemy);
        hitNow.Add(enemy);
        float percent = ReachesOuter(body) ? hit.outerDamagePercent : hit.damagePercent;
        PlayerAttack.HitWithWeapon(owner, enemy, AttackType.Melee, damageMultiplier, damage, percent);
        onHit?.Invoke(enemy);
    }

    private float GetDistance(Bounds body)
    {
        return Vector2.Distance(origin, body.ClosestPoint(new Vector3(origin.x, origin.y, body.center.z)));
    }

    /*
     * El borde exterior tiene prioridad: basta con que lo alcance la parte más lejana del
     * enemigo, aunque el resto esté en la zona interior.
     */
    private bool ReachesOuter(Bounds body)
    {
        if (hit.outerStart >= 1f)
            return false;

        Vector2 offset = (Vector2)body.center - origin;
        Vector2 farthest = new Vector2(Mathf.Abs(offset.x) + body.extents.x, Mathf.Abs(offset.y) + body.extents.y);
        return farthest.magnitude >= hit.reach * hit.outerStart;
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
               Vector2.Angle(direction, offset) <= hit.angle / 2f ||
               CrossesSide(body, start, hit.angle / 2f) ||
               CrossesSide(body, start, -hit.angle / 2f);
    }

    private bool CrossesSide(Bounds body, Vector3 start, float sideAngle)
    {
        Ray side = new Ray(start, Quaternion.Euler(0f, 0f, sideAngle) * direction);
        return body.IntersectRay(side, out float distance) && distance <= hit.reach;
    }
}
