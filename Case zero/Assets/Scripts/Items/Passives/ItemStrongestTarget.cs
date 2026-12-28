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

    public override string PassiveText => $"El enemigo con más vida actual de la sala recibe un {damage:0.#} % más de daño.";

    public override float GetDamageBonus(EnemyCombat enemy, DamageContext ctx)
    {
        foreach (EnemyCombat other in EnemyCombat.Alive)
            if (!other.IsAsleep && other.CurrentHealth > enemy.CurrentHealth)
                return 0f;

        return damage;
    }
}
