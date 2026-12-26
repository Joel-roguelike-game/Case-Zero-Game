using UnityEngine;

/*
 * ItemLowHealthDamage (Ganas de vivir)
 *
 * Más daño con poca vida.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Low health damage")]
public class ItemLowHealthDamage : SOItem
{
    [Header("Pasiva")]
    public float healthPercent = 50f;
    public float damage = 12f;

    public override string PassiveText => $"Con el {healthPercent:0.#} % de la vida o menos, haces un {damage:0.#} % más de daño.";

    public override float GetDamageBonus(EnemyCombat enemy, DamageContext ctx)
    {
        return owner.currentHp <= owner.maxHP.Current * healthPercent / 100f ? damage : 0f;
    }
}
