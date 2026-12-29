using UnityEngine;

/*
 * ItemVampire (Colmillos chupasangre)
 *
 * Matar cura, y cuanta más vida máxima tiene el jugador, más aumentan sus dos daños.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Vampire")]
public class ItemVampire : SOItem
{
    [Header("Pasiva")]
    public float healPercent = 1f;
    [Tooltip("Vida máxima que hace falta por cada 1 % más de los dos daños.")]
    public float healthPerPercent = 15f;

    public override string PassiveText
    {
        get
        {
            string now = owner != null ? $"\n<b>Ahora: +{Damage} %</b>" : "";
            return $"Cada enemigo que matas te cura un {healPercent:0.#} % de la vida máxima.\n" +
                   $"Tu daño cuerpo a cuerpo y a distancia aumenta un 1 % por cada {healthPerPercent:0.#} de vida máxima.{now}";
        }
    }

    // Solo cuentan los tramos completos
    private int Damage => Mathf.FloorToInt(owner.maxHP.Current / healthPerPercent);

    // La vida máxima puede cambiar en cualquier momento, como con la activa de Xeno
    public override void Tick()
    {
        SetBonus(StatType.MeleeDamage, Damage);
        SetBonus(StatType.RangedDamage, Damage);
    }

    public override void OnKill(EnemyCombat enemy)
    {
        if (enemy.givesRewards)
            owner.GetComponent<PlayerHealth>().HealPercent(healPercent / 100f);
    }
}
