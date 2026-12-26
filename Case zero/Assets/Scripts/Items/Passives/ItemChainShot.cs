using System.Collections.Generic;
using UnityEngine;

/*
 * ItemChainShot (Munición espectral)
 *
 * Parte del daño de cada impacto a distancia pasa a otro enemigo cercano. Ese daño no es un
 * golpe: no vuelve a saltar ni rompe la estabilidad.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Chain shot")]
public class ItemChainShot : SOItem
{
    private static readonly Color LineColor = new Color(0.6f, 0.9f, 1f);

    [Header("Pasiva")]
    public float damagePercent = 25f;
    public float range = 5f;

    public override string PassiveText =>
        $"Cada impacto de tu arma a distancia daña también a otro enemigo a {range:0.#} m o menos: un {damagePercent:0.#} % de ese daño.";

    public override void OnHit(DamageContext ctx, bool hadDot)
    {
        if (ctx.attackType != AttackType.Ranged)
            return;

        Vector2 from = ctx.target.transform.position;
        EnemyCombat other = EnemyCombat.FindNearest(from, range, new HashSet<EnemyCombat> { ctx.target });

        if (other == null)
            return;

        FadingVisual.CreateLine(from, other.transform.position, LineColor);

        // Es parte de un daño que ya llevaba los aumentos del jugador
        PlayerAttack.HitDirect(owner, other, ctx.damage * damagePercent / 100f, true);
    }
}
