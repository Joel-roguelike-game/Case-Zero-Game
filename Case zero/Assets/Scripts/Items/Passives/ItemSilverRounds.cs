using UnityEngine;

/*
 * ItemSilverRounds (Munición plateada)
 *
 * Matar con un crítico a distancia devuelve munición.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Silver rounds")]
public class ItemSilverRounds : SOItem
{
    [Header("Pasiva")]
    public float ammoPercent = 3f;

    public override string PassiveText =>
        $"Matar a un enemigo con un crítico de tu arma a distancia te devuelve un {ammoPercent:0.#} % de la munición máxima.";

    public override void OnHit(DamageContext ctx, bool hadDot)
    {
        if (ctx.attackType != AttackType.Ranged || !ctx.isCrit || !ctx.target.health.isDead || !ctx.target.givesRewards)
            return;

        owner.GainAmmo(Mathf.Max(1, Mathf.RoundToInt(owner.weaponRanged.maxAmmo * ammoPercent / 100f)));
    }
}
