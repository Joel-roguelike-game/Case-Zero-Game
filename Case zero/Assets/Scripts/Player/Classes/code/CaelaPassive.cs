using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * CaelaPassive (Espíritu luchador)
 *
 * - El parry cuesta menos energía, y uno con éxito acorta su espera.
 * - Cada parry con éxito da una carga de Ímpetu, una sola aunque bloquee varios ataques.
 * - Cada carga suma daño y multiplicador de parry. Sin ganar ninguna, se pierden de una en
 *   una.
 *
 * CaelaActive gasta las cargas con StartRetaliation, que conserva su efecto hasta
 * EndRetaliation.
 */
[CreateAssetMenu(menuName = "Classes/Passives/CaelaPassive")]
public class CaelaPassive : SOClassPassive
{
    private static readonly Color MeterColor = new Color(1f, 0.08f, 0.08f);

    [Header("Parry")]
    [Tooltip("Energía que cuesta, sobre la normal.")]
    public float parryCostPercent = 25f;
    [Tooltip("Segundos sin parry ni dash después de un parry con éxito. Uno fallado espera lo normal.")]
    public float successCooldown = 1f;

    [Header("Ímpetu")]
    public int maxCharges = 4;
    [Tooltip("Segundos sin ganar ninguna carga hasta perder una.")]
    public float chargeDuration = 8f;
    [Tooltip("Se suma al multiplicador de parry.")]
    public float parryMultiplierPerCharge = 0.5f;
    [Tooltip("Daño cuerpo a cuerpo y a distancia.")]
    public float damagePercentPerCharge = 20f;

    private class State
    {
        public int charges;
        public float nextLoss;

        // Se apaga con la primera carga y vuelve al pulsar otro parry
        public bool canGain;

        // Cargas gastadas en Represalia, que siguen haciendo efecto. 0 fuera de ella
        public int held;
        public float baseParryCost;
    }

    private readonly Dictionary<PlayerStats, State> states = new();

    public override string GetDetails(SOPlayerClass c)
    {
        return $"Tu parry cuesta solo un {parryCostPercent:0.#} % de su energía. Si bloqueas algún ataque, vuelves a tener parry y dash en {successCooldown:0.#} s.\n" +
               $"Cada parry con éxito te da una carga de Ímpetu, hasta {maxCharges}. Es una por parry, aunque bloquees varios ataques.\n" +
               $"Por cada carga obtienes +{parryMultiplierPerCharge:0.#} al multiplicador de parry y un {damagePercentPerCharge:0.#} % más de daño cuerpo a cuerpo y a distancia.\n" +
               $"Con {maxCharges} cargas son +{parryMultiplierPerCharge * maxCharges:0.#} y un {damagePercentPerCharge * maxCharges:0.#} %.\n" +
               $"Pierdes una carga cada {chargeDuration:0.#} s si no consigues ninguna nueva.";
    }

    public override ClassMeter? GetMeter(PlayerStats stats)
    {
        return new ClassMeter("Ímpetu", GetCharges(stats), maxCharges, MeterColor);
    }

    public override void Activate(PlayerStats stats)
    {
        PlayerMovement movement = stats.GetComponent<PlayerMovement>();
        State state = states[stats] = new State { baseParryCost = movement.parryStaminaCost };
        movement.parryStaminaCost = state.baseParryCost * parryCostPercent / 100f;
        CombatEvents.OnParry += OnParry;
        CombatEvents.OnParrySuccess += OnParrySuccess;
        stats.StartCoroutine(Tick(stats, state));
    }

    public override void Deactivate(PlayerStats stats)
    {
        CombatEvents.OnParry -= OnParry;
        CombatEvents.OnParrySuccess -= OnParrySuccess;

        if (!states.TryGetValue(stats, out State state))
            return;

        stats.GetComponent<PlayerMovement>().parryStaminaCost = state.baseParryCost;
        stats.caCDmg.RemoveModifiers(this);
        stats.distDmg.RemoveModifiers(this);
        stats.parryMultiplier.RemoveModifiers(this);
        states.Remove(stats);
    }

    public int GetCharges(PlayerStats stats) => states.TryGetValue(stats, out State state) ? state.charges : 0;

    // =========================
    // PARRY
    // =========================

    private void OnParry(PlayerStats stats)
    {
        if (states.TryGetValue(stats, out State state))
            state.canGain = true;
    }

    // Durante Represalia, el ataque bloqueado es cosa de CaelaActive
    private void OnParrySuccess(PlayerStats stats, EnemyCombat enemy)
    {
        if (!states.TryGetValue(stats, out State state) || state.held > 0 || !state.canGain)
            return;

        state.canGain = false;
        stats.GetComponent<PlayerMovement>().ShortenParryCooldown(successCooldown);
        SetCharges(stats, state, state.charges + 1);
    }

    // =========================
    // CARGAS
    // =========================

    // Gasta todas las cargas, sin perder todavía su efecto
    public void StartRetaliation(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        state.held = state.charges;
        SetCharges(stats, state, 0);
    }

    // Quita el efecto de las cargas gastadas y devuelve algunas
    public void EndRetaliation(PlayerStats stats, int returned)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        state.held = 0;
        SetCharges(stats, state, returned);
    }

    private void SetCharges(PlayerStats stats, State state, int charges)
    {
        state.charges = Mathf.Clamp(charges, 0, maxCharges);
        state.nextLoss = Time.time + chargeDuration;

        int active = Mathf.Max(state.charges, state.held);
        stats.caCDmg.SetPercent(this, active * damagePercentPerCharge / 100f);
        stats.distDmg.SetPercent(this, active * damagePercentPerCharge / 100f);
        stats.parryMultiplier.SetFlat(this, active * parryMultiplierPerCharge);
    }

    private IEnumerator Tick(PlayerStats stats, State state)
    {
        while (true)
        {
            if (state.charges > 0 && Time.time >= state.nextLoss)
                SetCharges(stats, state, state.charges - 1);

            yield return null;
        }
    }
}
