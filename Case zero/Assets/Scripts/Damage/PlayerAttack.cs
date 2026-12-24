using UnityEngine;

/*
 * PlayerAttack
 *
 * Único punto por el que los ataques del jugador golpean a un enemigo.
 * Lo usan el melee, los proyectiles, los ecos de Blade y su explosión.
 * - Gasta la marca de parry del enemigo.
 * - Calcula el daño con DamageCalculator.
 * - Aplica el golpe mediante EnemyCombat.ReceiveHit.
 * - Intenta el robo de vida.
 */
public static class PlayerAttack
{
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
            extraCritDamage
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
        float extraCritDamage = 0f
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

        enemy.ReceiveHit(ctx, stabilityBreak, owner.stabilityMultiplier.Current);

        CombatDebug.BeforeLifesteal(owner);
        owner.GetComponent<PlayerHealth>()?.TryApplyLifesteal();
        CombatDebug.AfterLifesteal(owner);
    }
}
