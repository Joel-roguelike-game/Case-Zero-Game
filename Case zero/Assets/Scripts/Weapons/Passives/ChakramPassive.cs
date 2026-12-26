using UnityEngine;

/*
 * ChakramPassive
 *
 * Cada ataque golpea a un solo enemigo. Si acierta, sale un chakram que rebota entre los
 * enemigos cercanos.
 */
public class ChakramPassive : WeaponPassive
{
    public int bounces = 3;
    public float bounceRange = 5f;
    [Tooltip("Daño de cada rebote respecto al golpe: 0,5 es la mitad.")]
    public float bounceDamage = 0.5f;

    public override string Details =>
        $"Golpea a un solo enemigo. Al acertar, un chakram rebota hasta {bounces} veces entre los enemigos a menos de {bounceRange:0.#} m, " +
        $"con un {bounceDamage * 100f:0.#} % del daño.";

    public override void PrepareHit(MeleeHit hit)
    {
        hit.singleTarget = true;
    }

    public override void OnMeleeHit(EnemyCombat enemy)
    {
        ChakramBounce.Launch(owner, enemy, bounces, bounceRange, bounceDamage);
    }
}
