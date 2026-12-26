using UnityEngine;

/*
 * ItemDodgeDamage (Figurita de Whus)
 *
 * Más daño un momento después de esquivar.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Dodge damage")]
public class ItemDodgeDamage : SOItem
{
    [Header("Pasiva")]
    public float damage = 20f;
    public float duration = 1f;

    public override string PassiveText => $"Tras esquivar, haces un {damage:0.#} % más de daño durante {duration:0.#} s.";

    // OnDash llega al empezar la esquiva: se suma lo que tarda, para que el tiempo cuente después
    public override void OnDash()
    {
        AddTimedBonus(StatType.AllDamage, damage, duration + owner.GetComponent<PlayerMovement>().dashDuration);
    }
}
