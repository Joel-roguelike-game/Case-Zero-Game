using System.Collections;
using UnityEngine;

/*
 * XenoActive
 *
 * Activa: El Imperecedero
 * - Estado durante 10s
 * - +30% vida máxima
 * - Cura 4% de vida máxima por segundo
 * - +50% rango CaC
 * - Cada golpe recibido:
 *      +5% vida máxima (max 6 stacks = 30%)
 * - Al terminar:
 *      La vida máxima extra se mantiene 8s más
 * - No se puede reactivar si ya está activa
 */
[CreateAssetMenu(menuName = "Classes/Actives/XenoActive")]
public class XenoActive : SOClassActive
{
    [Header("Base Effects")]
    public float duration = 10f;
    public float bonusMaxHpPercent = 0.30f;
    public float healPerSecondPercent = 0.04f;
    public float meleeRangeBonus = 0.50f;

    [Header("On Hit Scaling")]
    public float bonusMaxHpPerHit = 0.05f;
    public int maxStacks = 6;

    [Header("After Effect")]
    public float postDuration = 8f;

    public override string GetDetails(SOPlayerClass c)
    {
        return $"- Dura {duration:0.#} s: +{bonusMaxHpPercent * 100f:0.#} % de vida máxima y +{meleeRangeBonus * 100f:0.#} % de alcance cuerpo a cuerpo.\n" +
               $"- Cura un {healPerSecondPercent * 100f:0.#} % de la vida máxima por segundo.\n" +
               $"- Cada golpe que recibe suma otro {bonusMaxHpPerHit * 100f:0.#} % de vida máxima, hasta {maxStacks} veces: +{(bonusMaxHpPercent + (bonusMaxHpPerHit * maxStacks)) * 100f:0.#} % en total.\n" +
               $"- Al acabar, la vida máxima extra dura {postDuration:0.#} s más.";
    }

    public override void Activar(PlayerStats stats)
    {
        Debug.Log($"[XenoActive] Try activate | Focus:{stats.currentFocus}");

        if (!stats.IsActiveReady(this))
        {
            Debug.Log("[XenoActive] ❌ En cooldown interno");
            return;
        }

        if (!stats.ConsumeFocus(focusCost))
        {
            Debug.Log("[XenoActive] ❌ Focus insuficiente");
            return;
        }

        // Después de gastar el focus: sin focus suficiente no hay cooldown
        stats.SetActiveCooldown(this, cooldown);

        stats.StartCoroutine(Run(stats));
    }

    private IEnumerator Run(PlayerStats stats)
    {
        Debug.Log("[XenoActive] IMPERECEDERO START");

        float baseMaxHpBonus =
            stats.maxHP.Base * bonusMaxHpPercent;

        // Cada activación tiene su propio origen
        object source = new object();
        stats.maxHP.SetFlat(source, baseMaxHpBonus);
        stats.caCRange.SetFlat(source, stats.caCRange.Base * meleeRangeBonus);
        stats.Effects.Add(source, StatType.MaxHealth, duration + postDuration);

        float totalExtraHp = baseMaxHpBonus;
        int stacks = 0;

        float previousHp = stats.currentHp;
        float end = Time.time + duration;

        while (Time.time < end)
        {
            // Curación por segundo
            float heal =
                stats.maxHP.Current * healPerSecondPercent * Time.deltaTime;

            stats.currentHp = Mathf.Min(
                stats.currentHp + heal,
                stats.maxHP.Current
            );

            // Detectar golpe recibido
            if (stats.currentHp < previousHp && stacks < maxStacks)
            {
                stacks++;
                float bonus =
                    stats.maxHP.Base * bonusMaxHpPerHit;

                totalExtraHp += bonus;
                stats.maxHP.SetFlat(source, totalExtraHp);

                Debug.Log($"[XenoActive] Hit stack {stacks}/{maxStacks} | +HP {bonus:F1}");
            }

            previousHp = stats.currentHp;
            yield return null;
        }

        // Quitamos buffs temporales visuales
        stats.caCRange.RemoveModifiers(source);

        Debug.Log("[XenoActive] IMPERECEDERO END → Post duration");

        yield return new WaitForSeconds(postDuration);

        stats.maxHP.RemoveModifiers(source);
        stats.currentHp = Mathf.Min(
            stats.currentHp,
            stats.maxHP.Current
        );

        Debug.Log("[XenoActive] IMPERECEDERO FULL END");
    }
}
