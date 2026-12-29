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
            string gain = focus > 0f ? Texts.Get("itemPassive.KillBoost.focus", focus) + "\n" : "";
            string list = string.Join("\n", boosts.Select(boost => $"{GetLabel(boost.stat)}: {GetValueText(boost.stat, boost.value)}"));
            return gain + Texts.Get("itemPassive.KillBoost", duration, list);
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
