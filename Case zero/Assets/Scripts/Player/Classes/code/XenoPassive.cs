using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * XenoPassive
 *
 * Pasiva: El Fortalecido
 * - El daño CaC y Dist escala con la vida máxima
 * - El porcentaje depende del % de vida actual
 *   100–66% → 10%
 *   66–33%  → 12.5%
 *   33–1%   → 15%
 * - Se recalcula dinámicamente
 */
[CreateAssetMenu(menuName = "Classes/Passives/XenoPassive")]
public class XenoPassive : SOClassPassive
{
    [Header("Scaling Percentages")]
    public float highHpPercent = 0.10f;
    public float midHpPercent = 0.125f;
    public float lowHpPercent = 0.15f;

    private class State
    {
        public Coroutine routine;
        public int lastTier = -1;
    }

    private readonly Dictionary<PlayerStats, State> states = new();

    public override void Activate(PlayerStats stats)
    {
        Debug.Log("[XenoPassive] ACTIVADA");

        State state = new State();
        states[stats] = state;
        state.routine = stats.StartCoroutine(UpdateBonus(stats, state));
    }

    public override void Deactivate(PlayerStats stats)
    {
        Debug.Log("[XenoPassive] DESACTIVADA");

        if (!states.TryGetValue(stats, out State state))
            return;

        if (state.routine != null)
            stats.StopCoroutine(state.routine);

        states.Remove(stats);

        stats.caCDmg.RemoveModifiers(this);
        stats.distDmg.RemoveModifiers(this);
    }

    private IEnumerator UpdateBonus(PlayerStats stats, State state)
    {
        while (true)
        {
            float hpPercent =
                stats.currentHp / stats.maxHP.Current;

            float scale;
            int tier;

            if (hpPercent > 0.66f)
            {
                scale = highHpPercent;
                tier = 0;
            }
            else if (hpPercent > 0.33f)
            {
                scale = midHpPercent;
                tier = 1;
            }
            else
            {
                scale = lowHpPercent;
                tier = 2;
            }

            float bonus = stats.maxHP.Current * scale;

            stats.caCDmg.SetFlat(this, bonus);
            stats.distDmg.SetFlat(this, bonus);

            if (tier != state.lastTier)
            {
                Debug.Log(
                    $"[XenoPassive] Tier {tier} | HP% {(hpPercent * 100f):F1}% | Bonus {bonus:F1}"
                );
                state.lastTier = tier;
            }

            yield return null;
        }
    }
}
