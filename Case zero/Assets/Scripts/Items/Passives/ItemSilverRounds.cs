using UnityEngine;

/*
 * ItemSilverRounds (Munición plateada)
 *
 * Matar con un crítico a distancia devuelve munición, una vez cada cooldown segundos.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Silver rounds")]
public class ItemSilverRounds : SOItem
{
    [Header("Pasiva")]
    public float ammoPercent = 2f;
    public float cooldown = 15f;

    // Va con el objeto: soltarlo y volver a cogerlo no quita la espera
    private float readyAt;

    public override string PassiveText =>
        $"Matar a un enemigo con un crítico de tu arma a distancia te devuelve un {ammoPercent:0.#} % de la munición máxima, una vez cada {cooldown:0.#} s.";

    public override void OnHit(DamageContext ctx, bool hadDot)
    {
        if (Time.time < readyAt || ctx.attackType != AttackType.Ranged || !ctx.isCrit || !ctx.target.health.isDead || !ctx.target.givesRewards)
            return;

        readyAt = Time.time + cooldown;
        owner.GainAmmo(Mathf.Max(1, Mathf.RoundToInt(owner.weaponRanged.maxAmmo * ammoPercent / 100f)));
    }
}
