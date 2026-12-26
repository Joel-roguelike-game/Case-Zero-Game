using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Classes/Passives/CaelaPassive")]
public class CaelaPassive : SOClassPassive
{
    [Header("Parry Base Modifiers")]
    [Range(0f, 1f)] public float baseParryCooldownReduction = 0.20f;
    [Range(0f, 1f)] public float baseParryCostReduction = 0.50f;

    [Header("Willpower Charges")]
    public int maxCharges = 3;
    public float chargeDuration = 6f;

    [Header("Per Charge Bonuses")]
    public float cacBonusPerCharge = 0.30f;
    public float distBonusPerCharge = 0.25f;
    public float lifestealPerCharge = 0.025f;
    public float parryCooldownPerCharge = 0.10f;

    private class Charge
    {
        public float expiry;
    }

    private class State
    {
        public List<Charge> charges = new();
        public int appliedStacks;
        public Coroutine tickRoutine;
        public float baseParryCooldown;
        public float baseParryStaminaCost;
    }

    private readonly Dictionary<PlayerStats, State> states = new();

    // =========================
    // ACTIVATE / DEACTIVATE
    // =========================

    public override string GetDetails(SOPlayerClass c)
    {
        return $"Tu parry cuesta un {baseParryCostReduction * 100f:0.#} % menos de energía y su espera es un {baseParryCooldownReduction * 100f:0.#} % más corta.\n" +
               $"Cada ataque bloqueado con un parry te da una carga de {chargeDuration:0.#} s, hasta {maxCharges}. Con el máximo, renueva la más antigua.\n" +
               $"Por cada carga obtienes {cacBonusPerCharge * 100f:0.#} % de daño cuerpo a cuerpo, {distBonusPerCharge * 100f:0.#} % de daño a distancia y un {parryCooldownPerCharge * 100f:0.#} % menos de espera del parry.\n" +
               $"Además, por cada carga, golpear te cura un {lifestealPerCharge * 100f:0.#} % de la vida máxima, como mucho una vez por segundo.\n" +
               $"Con {maxCharges} cargas son {cacBonusPerCharge * maxCharges * 100f:0.#} %, {distBonusPerCharge * maxCharges * 100f:0.#} % y {lifestealPerCharge * maxCharges * 100f:0.#} % de cura.";
    }

    public override void Activate(PlayerStats stats)
    {
        Debug.Log("[CaelaPassive] ✅ Espíritu Luchador ACTIVADO");

        PlayerMovement movement = stats.GetComponent<PlayerMovement>();
        if (movement == null)
        {
            Debug.LogError("[CaelaPassive] ❌ PlayerMovement no encontrado");
            return;
        }

        CombatEvents.OnParrySuccess += OnParrySuccess;

        State state = new State();
        states[stats] = state;

        // Guardamos valores base
        state.baseParryCooldown = movement.parryCooldown;
        state.baseParryStaminaCost = movement.parryStaminaCost;

        // Aplicamos reducción base
        movement.parryCooldown =
            state.baseParryCooldown * (1f - baseParryCooldownReduction);

        movement.parryStaminaCost =
            state.baseParryStaminaCost * (1f - baseParryCostReduction);

        Debug.Log(
            $"[CaelaPassive] Base Parry CD: {movement.parryCooldown} | " +
            $"Base Stamina Cost: {movement.parryStaminaCost}"
        );
    }

    public override void Deactivate(PlayerStats stats)
    {
        Debug.Log("[CaelaPassive] ❌ Espíritu Luchador DESACTIVADO");

        CombatEvents.OnParrySuccess -= OnParrySuccess;

        if (!states.TryGetValue(stats, out State state))
            return;

        RemoveBonuses(stats);

        PlayerMovement movement = stats.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.parryCooldown = state.baseParryCooldown;
            movement.parryStaminaCost = state.baseParryStaminaCost;
        }

        if (state.tickRoutine != null)
            stats.StopCoroutine(state.tickRoutine);

        states.Remove(stats);
    }

    // =========================
    // PARRY SUCCESS
    // =========================

    private void OnParrySuccess(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        CleanupExpired(state);

        if (state.charges.Count >= maxCharges)
        {
            state.charges.Sort((a, b) => a.expiry.CompareTo(b.expiry));
            state.charges[0].expiry = Time.time + chargeDuration;
            stats.Effects.Add(state.charges[0], StatType.AllDamage, chargeDuration);
            Debug.Log("[CaelaPassive] 🔁 Carga renovada (límite)");
        }
        else
        {
            Charge charge = new Charge { expiry = Time.time + chargeDuration };
            state.charges.Add(charge);
            stats.Effects.Add(charge, StatType.AllDamage, chargeDuration);
            Debug.Log("[CaelaPassive] ➕ Nueva carga");
        }

        if (state.tickRoutine == null)
            state.tickRoutine = stats.StartCoroutine(ChargeTick(stats, state));

        UpdateBonuses(stats, state);
    }

    // =========================
    // CHARGES
    // =========================

    private IEnumerator ChargeTick(PlayerStats stats, State state)
    {
        Debug.Log("[CaelaPassive] ⏱ Control de expiración iniciado");

        while (state.charges.Count > 0)
        {
            CleanupExpired(state);
            UpdateBonuses(stats, state);
            yield return new WaitForSeconds(0.2f);
        }

        state.tickRoutine = null;
        Debug.Log("[CaelaPassive] ⌛ Todas las cargas expiradas");
    }

    private void CleanupExpired(State state)
    {
        for (int i = state.charges.Count - 1; i >= 0; i--)
        {
            if (Time.time >= state.charges[i].expiry)
            {
                state.charges.RemoveAt(i);
                Debug.Log("[CaelaPassive] ⌛ Carga expirada");
            }
        }
    }

    // =========================
    // BONUSES
    // =========================

    private void UpdateBonuses(PlayerStats stats, State state)
    {
        int newStacks = state.charges.Count;

        if (newStacks == state.appliedStacks)
            return;

        ApplyBonuses(stats, newStacks);
        state.appliedStacks = newStacks;

        PlayerMovement movement = stats.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            float finalCooldown =
                state.baseParryCooldown
                * (1f - baseParryCooldownReduction)
                * (1f - newStacks * parryCooldownPerCharge);

            movement.parryCooldown = Mathf.Max(0.2f, finalCooldown);

            Debug.Log(
                $"[CaelaPassive] 🛡 Parry CD recalculado: {movement.parryCooldown}"
            );
        }

        Debug.Log($"[CaelaPassive] 🔼 Cargas: {newStacks}/{maxCharges}");
    }

    private void ApplyBonuses(PlayerStats stats, int stacks)
    {
        stats.caCDmg.SetPercent(this, cacBonusPerCharge * stacks);
        stats.distDmg.SetPercent(this, distBonusPerCharge * stacks);

        // lifestealPercent va en porcentaje (2.5 = 2,5 %) y lifestealPerCharge, en fracción (0.025)
        stats.lifestealPercent.SetFlat(this, lifestealPerCharge * 100f * stacks);

        Debug.Log(
            $"[CaelaPassive] Bonus ({stacks}) → " +
            $"CaC +{cacBonusPerCharge * stacks * 100}% | " +
            $"Dist +{distBonusPerCharge * stacks * 100}% | " +
            $"LS +{lifestealPerCharge * stacks * 100}%"
        );
    }

    private void RemoveBonuses(PlayerStats stats)
    {
        stats.caCDmg.RemoveModifiers(this);
        stats.distDmg.RemoveModifiers(this);
        stats.lifestealPercent.RemoveModifiers(this);
    }

    public int GetCharges(PlayerStats stats)
    {
        return states.TryGetValue(stats, out State s) ? s.charges.Count : 0;
    }
}
