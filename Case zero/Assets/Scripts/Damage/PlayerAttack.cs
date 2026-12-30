using System.Collections.Generic;
using UnityEngine;

/*
 * PlayerAttack
 *
 * Único punto por el que los ataques del jugador golpean a un enemigo.
 * Lo usan el melee, los proyectiles, los ecos de Blade y su explosión.
 * - Gasta la marca de parry del enemigo: ese golpe hace más daño y quita más estabilidad.
 * - Calcula el daño con DamageCalculator.
 * - Aplica el golpe mediante EnemyCombat.ReceiveHit.
 * - Intenta el robo de vida.
 *
 * El daño que no es un golpe va por HitDirect y Explode, y el que ya es definitivo, como
 * la herida de Zhex, por HitExact.
 */
public static class PlayerAttack
{
    // Estabilidad que quita el golpe posterior a un parry. Ninguna mejora lo cambia
    public const float ParryStabilityMultiplier = 2f;

    /*
     * Golpe con el arma melee o a distancia equipada.
     * damageMultiplier: por ejemplo, 1.25 en los ecos de Blade.
     * shared: si el ataque puede dar varios impactos, el daño que comparten.
     * damagePercent: si no se indica, el del arma. Lo cambian las evoluciones.
     * forceCrit y extraCritDamage: para el disparo dorado de la Magnum.
     */
    public static void HitWithWeapon(
        PlayerStats owner,
        EnemyCombat enemy,
        AttackType type,
        float damageMultiplier = 1f,
        SharedDamage shared = null,
        float? damagePercent = null,
        bool forceCrit = false,
        float extraCritDamage = 0f
    )
    {
        bool isMelee = type == AttackType.Melee;
        SOWeapon weapon = isMelee ? owner.weaponMelee : owner.weaponRanged;
        float playerDamage = isMelee ? owner.caCDmg.Current : owner.distDmg.Current;

        if (shared != null)
            playerDamage = shared.Get(playerDamage);

        Hit(
            owner,
            enemy,
            weapon.flatDamage,
            damagePercent ?? weapon.damagePercent,
            playerDamage,
            weapon.stabilityBreak,
            damageMultiplier,
            forceCrit,
            extraCritDamage,
            type
        );
    }

    /*
     * Golpe con valores propios, para ataques que no usan una sola arma.
     */
    public static void Hit(
        PlayerStats owner,
        EnemyCombat enemy,
        float flat,
        float percent,
        float playerDamage,
        float stabilityBreak,
        float damageMultiplier = 1f,
        bool forceCrit = false,
        float extraCritDamage = 0f,
        AttackType? type = null
    )
    {
        bool isParry = enemy.ConsumeParryAffected();

        DamageContext ctx = DamageCalculator.CalculatePlayerDamage(
            owner,
            flat,
            percent,
            playerDamage,
            forceCrit ? 100f : owner.critChance.Current,
            owner.critDamage.Current + extraCritDamage,
            isParry,
            owner.parryMultiplier.Current,
            enemy.GetComponent<EnemyStats>().stabilityBroken,
            owner.stabilityMultiplier.Current,
            null
        );

        ctx.damage *= damageMultiplier;
        ctx.attackType = type;

        if (isParry)
            stabilityBreak *= ParryStabilityMultiplier;

        enemy.ReceiveHit(ctx, stabilityBreak, owner.stabilityMultiplier.Current);

        owner.GetComponent<PlayerHealth>()?.TryApplyLifesteal();
    }

    /*
     * Daño que no es un golpe: ni crítico, ni parry, ni quita estabilidad, ni lanza
     * OnPlayerHit. Así un objeto no puede activarse a sí mismo sin fin.
     */
    public static void HitDirect(PlayerStats owner, EnemyCombat enemy, float damage, bool isFinal = false)
    {
        DamageContext ctx = DamageCalculator.CreatePureDamage(owner, damage, false);
        ctx.triggersOnHit = false;
        ctx.isFinal = isFinal;
        enemy.ReceiveHit(ctx, 0f, 1f);
    }

    /*
     * Como HitDirect, pero nada cambia la cantidad: ni los objetos ni los aumentos de daño
     * que tenga puestos el enemigo. Su número sale aparte, con ese color.
     */
    public static void HitExact(PlayerStats owner, EnemyCombat enemy, float damage, Color textColor)
    {
        DamageContext ctx = DamageCalculator.CreatePureDamage(owner, damage, false);
        ctx.triggersOnHit = false;
        ctx.isExact = true;
        ctx.textColor = textColor;
        enemy.ReceiveHit(ctx, 0f, 1f);
    }

    /*
     * Daña a los enemigos cuyo cuerpo toca el círculo, menos a ignored y a los dormidos. Recorre
     * una copia: al morir salen de Alive.
     */
    public static void Explode(PlayerStats owner, Vector2 center, float radius, float damage, Color color, EnemyCombat ignored = null)
    {
        FadingVisual.CreateCircle(center, radius, color);

        foreach (EnemyCombat enemy in new List<EnemyCombat>(EnemyCombat.Alive))
        {
            if (enemy != ignored && !enemy.IsAsleep && IsInRadius(enemy, center, radius))
                HitDirect(owner, enemy, damage);
        }
    }

    // Hasta su borde: basta con que entre una parte del enemigo
    public static bool IsInRadius(EnemyCombat enemy, Vector2 center, float radius)
    {
        Bounds body = enemy.GetComponent<Collider2D>().bounds;
        Vector2 nearest = body.ClosestPoint(new Vector3(center.x, center.y, body.center.z));
        return Vector2.Distance(center, nearest) <= radius;
    }
}
