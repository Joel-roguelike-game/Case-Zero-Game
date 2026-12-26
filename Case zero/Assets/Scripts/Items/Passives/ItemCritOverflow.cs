using UnityEngine;

/*
 * ItemCritOverflow (Ojo de Virelia)
 *
 * La probabilidad de crítico que pasa del 100 % se convierte en daño crítico.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Crit overflow")]
public class ItemCritOverflow : SOItem
{
    [Header("Pasiva")]
    public float critDamagePerPoint = 2.5f;

    public override string PassiveText =>
        $"Cada punto de probabilidad de crítico por encima de 100 te da {critDamagePerPoint:0.#} puntos de daño crítico.";

    public override void Tick()
    {
        SetBonus(StatType.CritDamage, Mathf.Max(0f, owner.critChance.Current - 100f) * critDamagePerPoint);
    }
}
