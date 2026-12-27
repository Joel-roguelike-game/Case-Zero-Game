using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * XenoPassive (El Inmortal)
 *
 * - Parte del daño que recibe se convierte en coraza, hasta una parte de su vida máxima.
 * - La coraza no protege: suma daño cuerpo a cuerpo y a distancia.
 * - No se pierde con el tiempo: dura hasta usar la activa.
 *
 * XenoActive la gasta con Consume. Mientras dura, los golpes no dan más, pero una parte de la
 * vida que quita la propia activa sí (GainArmor).
 */
[CreateAssetMenu(menuName = "Classes/Passives/XenoPassive")]
public class XenoPassive : SOClassPassive
{
    private static readonly Color MeterColor = new Color(0.5f, 1f, 0.55f);

    [Header("Coraza (partes de 0 a 1)")]
    [Tooltip("Parte del daño recibido que se gana.")]
    public float armorPerDamage = 0.5f;
    [Tooltip("Máximo, como parte de la vida máxima.")]
    public float maxArmorPart = 0.75f;
    [Tooltip("Parte de la coraza que se suma a los dos daños.")]
    public float damagePerArmor = 0.075f;

    [Header("Pistas clave, en orden")]
    [Tooltip("1: parte de la coraza que se conserva al usar la activa.")]
    public float keptArmorPart = 0.25f;
    [Tooltip("2: sustituye a armorPerDamage.")]
    public float upgradedArmorPerDamage = 0.75f;
    [Tooltip("3: sustituye a maxArmorPart.")]
    public float upgradedMaxArmorPart = 1f;
    [Tooltip("4: sustituye a damagePerArmor.")]
    public float upgradedDamagePerArmor = 0.1f;

    private class State
    {
        public float armor;
        public bool blocked;
    }

    private readonly Dictionary<PlayerStats, State> states = new();

    public override string GetDetails(SOPlayerClass c)
    {
        float max = c.maxHP * maxArmorPart;

        return $"Al recibir daño, obtienes un {armorPerDamage * 100f:0.#} % como coraza. No reduce el daño recibido.\n" +
               $"El máximo de coraza es un {maxArmorPart * 100f:0.#} % de la vida máxima ({max:0.#} a nivel 1).\n" +
               $"Suma un {damagePerArmor * 100f:0.#} % de la coraza al daño cuerpo a cuerpo y al daño a distancia (hasta +{max * damagePerArmor:0.##} a nivel 1).\n" +
               "La coraza no se pierde con el tiempo.";
    }

    public override string[] GetUpgrades() => new[]
    {
        $"Al usar tu activa conservas un {keptArmorPart * 100f:0.#} % de la coraza que tenías.",
        $"Obtienes como coraza un {upgradedArmorPerDamage * 100f:0.#} % del daño recibido, en vez de un {armorPerDamage * 100f:0.#} %.",
        $"Tu máximo de coraza es un {upgradedMaxArmorPart * 100f:0.#} % de tu vida máxima, en vez de un {maxArmorPart * 100f:0.#} %.",
        $"Suma un {upgradedDamagePerArmor * 100f:0.#} % de la coraza a tus dos daños, en vez de un {damagePerArmor * 100f:0.#} %."
    };

    public override ClassMeter? GetMeter(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return null;

        return new ClassMeter("Coraza", state.armor, GetMaxArmor(stats), MeterColor);
    }

    public override void Activate(PlayerStats stats)
    {
        State state = states[stats] = new State();
        CombatEvents.OnPlayerDamaged += OnDamaged;
        stats.StartCoroutine(Tick(stats, state));
    }

    public override void Deactivate(PlayerStats stats)
    {
        CombatEvents.OnPlayerDamaged -= OnDamaged;
        stats.caCDmg.RemoveModifiers(this);
        stats.distDmg.RemoveModifiers(this);
        states.Remove(stats);
    }

    public float GetArmor(PlayerStats stats) => states.TryGetValue(stats, out State state) ? state.armor : 0f;

    /*
     * Gasta la coraza y devuelve cuánta había. Hasta llamar a Unblock, los golpes no dan más.
     */
    public float Consume(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return 0f;

        float armor = state.armor;
        state.armor = stats.PassiveUpgrades >= 1 ? armor * keptArmorPart : 0f;
        state.blocked = true;
        ApplyDamage(stats, state);
        return armor;
    }

    public void Unblock(PlayerStats stats)
    {
        if (states.TryGetValue(stats, out State state))
            state.blocked = false;
    }

    // Aunque los golpes estén bloqueados
    public void GainArmor(PlayerStats stats, float amount)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        state.armor += amount;
        ApplyDamage(stats, state);
    }

    private float GetMaxArmor(PlayerStats stats) => stats.maxHP.Current * (stats.PassiveUpgrades >= 3 ? upgradedMaxArmorPart : maxArmorPart);

    private void OnDamaged(PlayerStats stats, float damage)
    {
        if (states.TryGetValue(stats, out State state) && !state.blocked)
            GainArmor(stats, damage * (stats.PassiveUpgrades >= 2 ? upgradedArmorPerDamage : armorPerDamage));
    }

    private IEnumerator Tick(PlayerStats stats, State state)
    {
        while (true)
        {
            ApplyDamage(stats, state);
            yield return null;
        }
    }

    // El máximo se mira siempre: la vida máxima puede bajar al dejar un objeto
    private void ApplyDamage(PlayerStats stats, State state)
    {
        state.armor = Mathf.Min(state.armor, GetMaxArmor(stats));
        float damage = state.armor * (stats.PassiveUpgrades >= 4 ? upgradedDamagePerArmor : damagePerArmor);
        stats.caCDmg.SetFlat(this, damage);
        stats.distDmg.SetFlat(this, damage);
    }
}
