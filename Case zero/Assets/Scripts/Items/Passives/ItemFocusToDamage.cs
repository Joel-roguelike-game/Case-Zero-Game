using UnityEngine;

/*
 * ItemFocusToDamage (El nacimiento de Elias)
 *
 * Usar la activa devuelve parte del focus y mejora los dos daños según lo que ha costado: las
 * habilidades caras dan más.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Focus to damage")]
public class ItemFocusToDamage : SOItem
{
    [Header("Pasiva")]
    public float refundPercent = 25f;
    public float damagePerFocus = 0.1f;
    public float duration = 5f;

    public override string PassiveText =>
        $"Al usar tu activa, recuperas un {refundPercent:0.#} % del focus gastado y, por cada punto gastado, " +
        $"tu daño cuerpo a cuerpo y a distancia aumenta un {damagePerFocus:0.##} % durante {duration:0.#} s.";

    public override void OnActiveUsed(float focus)
    {
        owner.RestoreFocus(focus * refundPercent / 100f);
        AddTimedBonus(StatType.MeleeDamage, focus * damagePerFocus, duration);
        AddTimedBonus(StatType.RangedDamage, focus * damagePerFocus, duration);
    }
}
