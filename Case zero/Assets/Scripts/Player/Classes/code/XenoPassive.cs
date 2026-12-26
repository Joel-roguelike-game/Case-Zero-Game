using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * XenoPassive (El Inmortal)
 *
 * - Parte del daño que recibe se convierte en coraza, hasta una parte de su vida máxima.
 * - La coraza no protege: suma daño cuerpo a cuerpo y a distancia.
 * - Tras un rato sin recibir daño, se va perdiendo poco a poco.
 *
 * XenoActive la gasta con Consume, y mientras dura no se gana más.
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

    [Header("Pérdida")]
    public float decayDelay = 15f;
    [Tooltip("Parte del máximo que se pierde por segundo.")]
    public float decayPerSecond = 0.1f;

    private class State
    {
        public float armor;
        public float lastDamageTime;
        public bool blocked;
    }

    private readonly Dictionary<PlayerStats, State> states = new();

    public override string GetDetails(SOPlayerClass c)
    {
        float max = c.maxHP * maxArmorPart;

        return $"- Al recibir daño, gana un {armorPerDamage * 100f:0.#} % como coraza. No reduce el daño recibido.\n" +
               $"- Máximo: un {maxArmorPart * 100f:0.#} % de la vida máxima ({max:0.#} a nivel 1).\n" +
               $"- Suma un {damagePerArmor * 100f:0.#} % de la coraza al daño cuerpo a cuerpo y al daño a distancia (hasta +{max * damagePerArmor:0.##} a nivel 1).\n" +
               $"- Tras {decayDelay:0.#} s sin recibir daño, pierde un {decayPerSecond * 100f:0.#} % del máximo por segundo.";
    }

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
     * Gasta toda la coraza y devuelve cuánta había. Hasta llamar a Unblock no se gana más.
     */
    public float Consume(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return 0f;

        float armor = state.armor;
        state.armor = 0f;
        state.blocked = true;
        ApplyDamage(stats, state);
        return armor;
    }

    public void Unblock(PlayerStats stats)
    {
        if (states.TryGetValue(stats, out State state))
            state.blocked = false;
    }

    private float GetMaxArmor(PlayerStats stats) => stats.maxHP.Current * maxArmorPart;

    private void OnDamaged(PlayerStats stats, float damage)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        state.lastDamageTime = Time.time;

        if (!state.blocked)
            state.armor += damage * armorPerDamage;

        ApplyDamage(stats, state);
    }

    private IEnumerator Tick(PlayerStats stats, State state)
    {
        while (true)
        {
            if (Time.time - state.lastDamageTime >= decayDelay)
                state.armor = Mathf.MoveTowards(state.armor, 0f, GetMaxArmor(stats) * decayPerSecond * Time.deltaTime);

            ApplyDamage(stats, state);
            yield return null;
        }
    }

    // El máximo se mira siempre: la vida máxima puede bajar al dejar un objeto
    private void ApplyDamage(PlayerStats stats, State state)
    {
        state.armor = Mathf.Min(state.armor, GetMaxArmor(stats));
        stats.caCDmg.SetFlat(this, state.armor * damagePerArmor);
        stats.distDmg.SetFlat(this, state.armor * damagePerArmor);
    }
}
