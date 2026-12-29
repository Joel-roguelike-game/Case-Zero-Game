using UnityEngine;

/*
 * ItemStrongestTarget (Cartel de se busca: Veyra)
 *
 * Más daño al enemigo con más vida de la sala, sin contar a los dormidos. Se comprueba en cada golpe.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Strongest target")]
public class ItemStrongestTarget : SOItem
{
    [Header("Pasiva")]
    public float damage = 12f;

    public override string PassiveText => Texts.Get("itemPassive.StrongestTarget", damage);

    public override float GetDamageBonus(EnemyCombat enemy, DamageContext ctx)
    {
        foreach (EnemyCombat other in EnemyCombat.Alive)
            if (!other.IsAsleep && other.CurrentHealth > enemy.CurrentHealth)
                return 0f;

        return damage;
    }
}
