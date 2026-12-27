using UnityEngine;

/*
 * ItemBleed (Hoja cristalizada, Alma de Phel)
 *
 * Los golpes cuerpo a cuerpo hacen sangrar. El daño es por segundo, como en la Guadaña. Si ya
 * sangra por otra cosa, EnemyDotController se queda con el sangrado que más daño vaya a hacer.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Bleed")]
public class ItemBleed : SOItem
{
    [Header("Pasiva")]
    [Tooltip("Daño por segundo, sobre el daño cuerpo a cuerpo.")]
    public float damagePercent = 20f;
    public float duration = 5f;
    [Tooltip("Solo a los enemigos que no tengan ya sangrado, quemadura ni herida de Zhex.")]
    public bool onlyWithoutDot;

    public override string PassiveText =>
        $"Tus golpes cuerpo a cuerpo hacen sangrar{(onlyWithoutDot ? " a los enemigos que no tengan ya un daño con el tiempo" : "")}: " +
        $"un {damagePercent:0.#} % de tu daño cuerpo a cuerpo por segundo, durante {duration:0.#} s.";

    public override void OnHit(DamageContext ctx, bool hadDot)
    {
        if (ctx.attackType != AttackType.Melee || (onlyWithoutDot && hadDot))
            return;

        EnemyDotController.Apply(ctx.target, DotType.Bleed, owner, owner.caCDmg.Current * damagePercent / 100f, duration);
    }
}
