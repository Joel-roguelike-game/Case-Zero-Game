using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Classes/Actives/CaelaActive")]
public class CaelaActive : SOClassActive
{
    public float duration = 3f;

    // Slow al 50%
    public float moveSpeedSlowPercent = -0.5f;

    public float cacBonusPerCharge = 0.5f;
    public float distBonusPerCharge = 0.4f;
    [Tooltip("Segundos para gastar el bonus antes de perderlo.")]
    public float bonusDuration = 5f;

    // Bonus pendientes de gastar en el siguiente golpe
    private readonly Dictionary<PlayerStats, List<Action<PlayerStats, DamageContext>>> pendingHits = new();

    public override string GetDetails(SOPlayerClass c)
    {
        int maxCharges = ((CaelaPassive)c.passive).maxCharges;

        return $"Bloqueas todos los ataques durante {duration:0.#} s, con tu velocidad fija al {(1f + moveSpeedSlowPercent) * 100f:0.#} %.\n" +
               "Cada ataque bloqueado cuenta como un parry y te da una carga.\n" +
               $"Al acabar, tu siguiente golpe hace, por cada carga, un {cacBonusPerCharge * 100f:0.#} % más de daño cuerpo a cuerpo o un {distBonusPerCharge * 100f:0.#} % más a distancia.\n" +
               $"Con {maxCharges} cargas, es un {cacBonusPerCharge * maxCharges * 100f:0.#} % más o un {distBonusPerCharge * maxCharges * 100f:0.#} % más.\n" +
               $"Si no golpeas en {bonusDuration:0.#} s, pierdes ese daño.";
    }

    public override void Deactivate(PlayerStats stats)
    {
        if (!pendingHits.TryGetValue(stats, out var listeners))
            return;

        foreach (var listener in listeners)
            CombatEvents.OnPlayerHit -= listener;

        pendingHits.Remove(stats);
    }

    private void AddPendingHit(PlayerStats stats, Action<PlayerStats, DamageContext> listener)
    {
        if (!pendingHits.TryGetValue(stats, out var listeners))
            pendingHits[stats] = listeners = new();

        listeners.Add(listener);
        CombatEvents.OnPlayerHit += listener;
    }

    private void RemovePendingHit(PlayerStats stats, Action<PlayerStats, DamageContext> listener)
    {
        CombatEvents.OnPlayerHit -= listener;

        if (!pendingHits.TryGetValue(stats, out var listeners))
            return;

        listeners.Remove(listener);

        if (listeners.Count == 0)
            pendingHits.Remove(stats);
    }

    public override void Activar(PlayerStats stats)
    {
        Debug.Log("[CaelaActive] Intentando activar La Vigilante de Ephidra");

        if (!stats.IsActiveReady(this))
        {
            Debug.Log("[CaelaActive] ❌ En cooldown");
            return;
        }

        if (!stats.ConsumeFocus(focusCost))
        {
            Debug.Log("[CaelaActive] ❌ No hay focus suficiente");
            return;
        }

        Debug.Log("[CaelaActive] ✅ Activada. Focus restante: " + stats.currentFocus);
        stats.SetActiveCooldown(this, cooldown);
        stats.StartCoroutine(Run(stats));
    }

    private IEnumerator Run(PlayerStats stats)
    {
        PlayerHealth health = stats.GetComponent<PlayerHealth>();
        CaelaPassive passive = stats.classPassive as CaelaPassive;

        if (passive == null)
        {
            Debug.LogError("[CaelaActive] ❌ Pasiva de Caela no encontrada");
            yield break;
        }

        Debug.Log("[CaelaActive] ▶ Entrando en estado de bloqueo (" + duration + "s)");

        // === SLOW ===
        // Velocidad fija: otros efectos, como el parry, no la cambian durante el bloqueo
        object blockSource = new object();
        stats.moveSpeed.SetFixed(blockSource, stats.moveSpeed.Base * (1f + moveSpeedSlowPercent));
        stats.Effects.Add(blockSource, StatType.MoveSpeed, duration, false);
        Debug.Log("[CaelaActive] Slow aplicado. MoveSpeed actual: " + stats.moveSpeed.Current);

        // === PARRY REAL ===
        health.StartParryInvulnerability(duration);
        Debug.Log("[CaelaActive] Invulnerabilidad/parry real activo");

        yield return new WaitForSeconds(duration);

        // === QUITAMOS SLOW ===
        stats.moveSpeed.RemoveModifiers(blockSource);
        Debug.Log("[CaelaActive] Slow eliminado. MoveSpeed restaurado: " + stats.moveSpeed.Current);

        int charges = passive.GetCharges(stats);
        Debug.Log("[CaelaActive] Cargas al finalizar bloqueo: " + charges);

        if (charges <= 0)
        {
            Debug.Log("[CaelaActive] No hay cargas → no se aplica bonus ofensivo");
            yield break;
        }

        float cacPercent = cacBonusPerCharge * charges;
        float distPercent = distBonusPerCharge * charges;

        Debug.Log(
            $"[CaelaActive] Preparando bonus NEXT HIT → CaC +{cacPercent * 100}% | Dist +{distPercent * 100}%"
        );

        stats.StartCoroutine(ApplyNextHitBonus(stats, cacPercent, distPercent));
    }

    private IEnumerator ApplyNextHitBonus(
        PlayerStats stats,
        float cacPercent,
        float distPercent
    )
    {
        // Aplicamos bonus. Cada activación tiene su propio origen
        object bonusSource = new object();
        stats.caCDmg.SetPercent(bonusSource, cacPercent);
        stats.distDmg.SetPercent(bonusSource, distPercent);
        stats.Effects.Add(bonusSource, StatType.AllDamage, bonusDuration);

        Debug.Log(
            $"[CaelaActive] BONUS APLICADO → CaC: {stats.caCDmg.Current} | Dist: {stats.distDmg.Current}"
        );

        bool consumed = false;

        void OnHit(PlayerStats source, DamageContext ctx)
        {
            if (source != stats || consumed)
                return;

            consumed = true;

            Debug.Log(
                $"[CaelaActive] 💥 BONUS CONSUMIDO por golpe. Daño final: {ctx.damage}"
            );

            stats.caCDmg.RemoveModifiers(bonusSource);
            stats.distDmg.RemoveModifiers(bonusSource);
            stats.Effects.Remove(bonusSource);

            Debug.Log(
                $"[CaelaActive] Bonus retirado → CaC: {stats.caCDmg.Current} | Dist: {stats.distDmg.Current}"
            );

            RemovePendingHit(stats, OnHit);
        }

        AddPendingHit(stats, OnHit);

        yield return new WaitForSeconds(bonusDuration);

        if (!consumed)
        {
            Debug.Log("[CaelaActive] ⏱ BONUS EXPIRADO sin golpear");

            stats.caCDmg.RemoveModifiers(bonusSource);
            stats.distDmg.RemoveModifiers(bonusSource);

            RemovePendingHit(stats, OnHit);
        }
    }
}
