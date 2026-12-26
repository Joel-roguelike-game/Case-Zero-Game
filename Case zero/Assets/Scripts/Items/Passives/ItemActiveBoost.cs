using UnityEngine;

/*
 * ItemActiveBoost (Manto de la secta, Sello de Apocalips)
 *
 * Usar la activa mejora una estadística durante unos segundos.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Active boost")]
public class ItemActiveBoost : SOItem
{
    [Header("Pasiva")]
    public StatType boostedStat = StatType.MoveSpeed;
    public float boost = 20f;
    public float duration = 3f;

    public override string PassiveText =>
        boostedStat == StatType.AllDamage
            ? $"Al usar tu activa, haces un {boost:0.#} % más de daño durante {duration:0.#} s."
            : $"Al usar tu activa: {GetLabel(boostedStat)} {GetValueText(boostedStat, boost)} durante {duration:0.#} s.";

    public override void OnActiveUsed(float focus)
    {
        AddTimedBonus(boostedStat, boost, duration);
    }
}
