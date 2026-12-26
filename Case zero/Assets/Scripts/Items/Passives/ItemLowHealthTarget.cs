using UnityEngine;

/*
 * ItemLowHealthTarget (Munición matavampiros)
 *
 * Más daño a distancia a los enemigos con poca vida.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Low health target")]
public class ItemLowHealthTarget : SOItem
{
    [Header("Pasiva")]
    public float healthPercent = 35f;
    public float damage = 20f;

    public override string PassiveText =>
        $"Los enemigos con menos del {healthPercent:0.#} % de la vida reciben un {damage:0.#} % más de tu daño a distancia.";

    public override float GetDamageBonus(EnemyCombat enemy, DamageContext ctx)
    {
        return ctx.attackType == AttackType.Ranged && enemy.HealthPart < healthPercent / 100f ? damage : 0f;
    }
}
