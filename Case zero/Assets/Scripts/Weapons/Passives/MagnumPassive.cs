using UnityEngine;

/*
 * MagnumPassive
 *
 * Tambor de 6 balas: tras la sexta no dispara durante 3 s. Un disparo puede ser dorado,
 * con un tercio de la probabilidad de crítico, y el sexto siempre lo es.
 */
public class MagnumPassive : WeaponPassive
{
    private static readonly Color GoldenColor = new Color(1f, 0.85f, 0.1f);

    public int cylinder = 6;
    public float reloadTime = 3f;
    public float goldenDamagePercent = 200f;
    [Tooltip("Se suma al daño crítico del jugador: 30 pasa de 150 a 180.")]
    public float goldenCritDamage = 30f;
    [Tooltip("Entre cuánto se divide la probabilidad de crítico.")]
    public float critChanceDivider = 3f;

    private int shotsFired;
    private float readyAt;

    public override string Details =>
        $"Cada {cylinder} balas recarga durante {reloadTime:0.#} s. La última es dorada: {goldenDamagePercent:0.#} % de daño, crítico seguro y {goldenCritDamage:0.#} % más de daño crítico. " +
        $"Las demás pueden serlo, con tu probabilidad de crítico dividida entre {critChanceDivider:0.#}.";

    public override bool CanShoot => Time.time >= readyAt;

    public override void PrepareShot(Shot shot)
    {
        shotsFired++;
        bool last = shotsFired >= cylinder;

        if (last || Random.Range(0f, 100f) < owner.critChance.Current / critChanceDivider)
        {
            shot.damagePercent = goldenDamagePercent;
            shot.forceCrit = true;
            shot.extraCritDamage = goldenCritDamage;
            shot.color = GoldenColor;
        }

        if (!last)
            return;

        shotsFired = 0;
        readyAt = Time.time + reloadTime;
    }
}
