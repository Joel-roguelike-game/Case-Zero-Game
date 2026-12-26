using UnityEngine;
using System.Collections;

/*
 * BladeActive
 *
 * Activa: Cambio de alma
 * - Teleport al eco más cercano a caducar, con 0,5 s de invulnerabilidad
 * - Explosión
 * - +30% MS durante 1s
 */
[CreateAssetMenu(menuName = "Classes/Actives/BladeActive")]
public class BladeActive : SOClassActive
{
    public float moveSpeedBonus = 0.30f;
    public float moveSpeedDuration = 1f;
    public float invulnerableDuration = 0.5f;

    public override string GetDetails(SOPlayerClass c)
    {
        BladeEcho echo = ((BladePassive)c.passive).echoPrefab;
        SOWeapon melee = c.weaponMelee;
        SOWeapon ranged = c.weaponRanged;
        float percent = melee.damagePercent + ranged.damagePercent;
        float damage = melee.flatDamage + ranged.flatDamage + ((c.caCDmg + c.distDmg) * echo.explosionDamage * percent / 100f);
        float stability = (melee.stabilityBreak + ranged.stabilityBreak) * echo.explosionStability;

        return "Te teletransportas a tu eco. Sin eco no se puede usar.\n" +
               $"El eco explota y daña a los enemigos a {echo.explosionRadius:0.#} m o menos.\n" +
               $"La explosión hace un {echo.explosionDamage * 100f:0.#} % del daño cuerpo a cuerpo y otro tanto del daño a distancia, por el % de las dos armas juntas ({percent:0.#} %), más un {(echo.echoDamageMultiplier - 1f) * 100f:0.#} %. A nivel 1: {damage * echo.echoDamageMultiplier:0}.\n" +
               $"También quita {stability:0.#} de estabilidad: {echo.explosionStability:0.#} veces la de las dos armas.\n" +
               $"Al llegar eres invulnerable durante {invulnerableDuration:0.#} s y vas un {moveSpeedBonus * 100f:0.#} % más rápido durante {moveSpeedDuration:0.#} s.";
    }

    public override void Activar(PlayerStats stats)
    {
        Debug.Log($"[BladeActive] Try activate | Focus:{stats.currentFocus}");

        if (!stats.IsActiveReady(this))
        {
            Debug.Log("[BladeActive] ❌ En cooldown interno");
            return;
        }

        BladePassive passive =
            stats.classPassive as BladePassive;

        if (!passive)
            return;

        BladeEcho echo =
            passive.GetEchoClosestToExpire(stats);

        if (!echo)
        {
            Debug.Log("[BladeActive] ❌ Sin ecos");
            return;
        }

        if (!stats.ConsumeFocus(focusCost))
        {
            Debug.Log("[BladeActive] ❌ Focus insuficiente");
            return;
        }

        stats.StartCoroutine(Run(stats, passive, echo));
    }

    private IEnumerator Run(
        PlayerStats stats,
        BladePassive passive,
        BladeEcho echo
    )
    {
        //  bloqueamos inmediatamente
        stats.SetActiveCooldown(this, cooldown);
        Debug.Log("[BladeActive] TELEPORT");

        stats.transform.position = echo.transform.position;
        stats.GetComponent<PlayerHealth>().StartSkillInvulnerability(invulnerableDuration);

        passive.RemoveEcho(stats, echo);
        echo.Explode();

        float bonus = stats.moveSpeed.Base * moveSpeedBonus;
        object source = new object();
        stats.moveSpeed.SetFlat(source, bonus);
        stats.Effects.Add(source, StatType.MoveSpeed, moveSpeedDuration);

        yield return new WaitForSeconds(moveSpeedDuration);

        stats.moveSpeed.RemoveModifiers(source);

        Debug.Log("[BladeActive] READY");
    }
}