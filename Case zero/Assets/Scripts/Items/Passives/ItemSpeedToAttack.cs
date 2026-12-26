using UnityEngine;

/*
 * ItemSpeedToAttack (Frenetismo)
 *
 * Parte de la velocidad de movimiento extra se suma a las dos velocidades de ataque. La
 * vida que quita es una estadística más del objeto, en negativo.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Speed to attack")]
public class ItemSpeedToAttack : SOItem
{
    [Header("Pasiva")]
    [Tooltip("Parte de la velocidad extra que pasa a la de ataque.")]
    public float convertedPercent = 50f;

    public override string PassiveText =>
        $"Un {convertedPercent:0.#} % de la velocidad de movimiento extra que tengas se suma a tu velocidad de ataque cuerpo a cuerpo y a distancia.";

    // Ir más lento de lo normal no quita velocidad de ataque
    public override void Tick()
    {
        float extra = Mathf.Max(0f, (owner.moveSpeed.Current / owner.moveSpeed.Base) - 1f) * convertedPercent;
        SetBonus(StatType.MeleeSpeed, extra);
        SetBonus(StatType.RangedSpeed, extra);
    }
}
