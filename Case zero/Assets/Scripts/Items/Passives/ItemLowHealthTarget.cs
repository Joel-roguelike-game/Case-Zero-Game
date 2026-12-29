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
        Texts.Get("itemPassive.LowHealthTarget", healthPercent, damage);

    public override float GetDamageBonus(EnemyCombat enemy, DamageContext ctx)
    {
        return ctx.attackType == AttackType.Ranged && enemy.HealthPart < healthPercent / 100f ? damage : 0f;
    }
}
