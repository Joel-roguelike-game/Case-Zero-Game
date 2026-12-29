using UnityEngine;

/*
 * ItemGoldDamage (Peluche de foca)
 *
 * Cuanto más oro lleva el jugador, más daño hace. Gastarlo lo baja.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Gold damage")]
public class ItemGoldDamage : SOItem
{
    [Header("Pasiva")]
    public int goldStep = 200;
    public float damagePerStep = 2.5f;
    public float maxDamage = 40f;

    public override string PassiveText
    {
        get
        {
            string now = owner != null ? $"\n<b>Ahora: +{Damage:0.#} %</b>" : "";
            return $"Tu daño cuerpo a cuerpo y a distancia aumenta un {damagePerStep:0.#} % por cada {goldStep} de oro que lleves encima. Máximo: {maxDamage:0.#} %.{now}";
        }
    }

    // División entre enteros: solo cuentan los tramos completos
    private float Damage => Mathf.Min(owner.gold / goldStep * damagePerStep, maxDamage);

    public override void Tick()
    {
        SetBonus(StatType.MeleeDamage, Damage);
        SetBonus(StatType.RangedDamage, Damage);
    }
}
