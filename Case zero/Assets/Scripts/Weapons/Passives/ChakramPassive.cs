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
        Texts.Get("weaponPassive.Chakram", bounces, bounceRange, bounceDamage * 100f);

    public override void PrepareHit(MeleeHit hit)
    {
        hit.singleTarget = true;
    }

    public override void OnMeleeHit(EnemyCombat enemy)
    {
        ChakramBounce.Launch(owner, enemy, bounces, bounceRange, bounceDamage);
    }
}
