using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/*
 * ItemKillBoost (Cartel de Jarek, Chapa de detective senior)
 *
 * Matar mejora varias estadísticas unos segundos, y puede dar focus. Otra muerte renueva el
 * tiempo.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Kill boost")]
public class ItemKillBoost : SOItem
{
    [Header("Pasiva")]
    [Tooltip("Focus fijo: no lo cambia la ganancia de focus.")]
    public float focus;
    public List<ItemStat> boosts = new();
    public float duration = 4f;

    public override string PassiveText
    {
        get
        {
            string gain = focus > 0f ? $"Cada enemigo que matas te da {focus:0.#} de focus fijo.\n" : "";
            string list = string.Join("\n", boosts.Select(boost => $"{GetLabel(boost.stat)}: {GetValueText(boost.stat, boost.value)}"));
            return $"{gain}Al matar a un enemigo, durante {duration:0.#} s:\n{list}\nOtra muerte renueva el tiempo.";
        }
    }

    public override void OnKill(EnemyCombat enemy)
    {
        // Un Necromancer daría focus sin fin con los que invoca
        if (enemy.givesRewards)
            owner.RestoreFocus(focus);

        foreach (ItemStat boost in boosts)
            AddTimedBonus(boost.stat, boost.value, duration);
    }
}
