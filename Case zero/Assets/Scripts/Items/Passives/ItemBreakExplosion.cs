using UnityEngine;

/*
 * ItemBreakExplosion (Figurita de Rhak)
 *
 * Romper la estabilidad de un enemigo provoca una explosión en él. No quita estabilidad, así
 * que una explosión no puede provocar otra.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Break explosion")]
public class ItemBreakExplosion : SOItem
{
    private static readonly Color ExplosionColor = new Color(1f, 0.55f, 0.15f);

    [Header("Pasiva")]
    [Tooltip("Sobre el mayor de los dos daños.")]
    public float damagePercent = 200f;
    public float diameter = 3f;

    public override string PassiveText =>
        Texts.Get("itemPassive.BreakExplosion", damagePercent, diameter);

    public override void OnStabilityBroken(EnemyCombat enemy)
    {
        PlayerAttack.Explode(owner, enemy.transform.position, diameter / 2f, HighestDamage * damagePercent / 100f, ExplosionColor);
    }
}
