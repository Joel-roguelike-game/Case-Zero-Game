using UnityEngine;

/*
 * ItemVampire (Colmillos chupasangre)
 *
 * Matar cura, y una parte de la vida máxima se suma a los dos daños.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Vampire")]
public class ItemVampire : SOItem
{
    [Header("Pasiva")]
    public float healPercent = 1f;
    [Tooltip("Parte de la vida máxima que se suma a los dos daños.")]
    public float healthToDamage = 5f;

    public override string PassiveText =>
        $"Cada enemigo que matas te cura un {healPercent:0.#} % de la vida máxima.\n" +
        $"Tu daño cuerpo a cuerpo y a distancia aumenta en un {healthToDamage:0.#} % de tu vida máxima.";

    // La vida máxima puede cambiar en cualquier momento, como con la activa de Xeno
    public override void Tick()
    {
        float damage = owner.maxHP.Current * healthToDamage / 100f;
        owner.caCDmg.SetFlat(bonus, damage);
        owner.distDmg.SetFlat(bonus, damage);
    }

    public override void OnKill(EnemyCombat enemy)
    {
        if (enemy.givesRewards)
            owner.GetComponent<PlayerHealth>().HealPercent(healPercent / 100f);
    }
}
