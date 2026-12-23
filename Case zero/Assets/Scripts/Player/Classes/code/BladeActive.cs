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
    public float internalCooldown = 1f;
    public float invulnerableDuration = 0.5f;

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
        float totalCooldown =  moveSpeedDuration + internalCooldown;
        stats.SetActiveCooldown(this, totalCooldown);
        Debug.Log("[BladeActive] TELEPORT");

        stats.transform.position = echo.transform.position;
        stats.GetComponent<PlayerHealth>().StartSkillInvulnerability(invulnerableDuration);

        passive.RemoveEcho(stats, echo);
        echo.Explode();

        float bonus = stats.moveSpeed.Base * moveSpeedBonus;
        object source = new object();
        stats.moveSpeed.SetFlat(source, bonus);

        yield return new WaitForSeconds(moveSpeedDuration);

        stats.moveSpeed.RemoveModifiers(source);

        Debug.Log("[BladeActive] READY");
    }
}