using UnityEngine;

/*
 * ItemDecoy (Máscara de Liar)
 *
 * Esquivar deja una copia del jugador que explota. Ver PlayerDecoy.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Decoy")]
public class ItemDecoy : SOItem
{
    [Header("Pasiva")]
    [Tooltip("Sobre el mayor de los dos daños.")]
    public float damagePercent = 100f;
    public float radius = 3f;
    public float delay = 0.5f;

    public override string PassiveText =>
        $"Al esquivar, dejas una copia que explota a los {delay:0.#} s: un {damagePercent:0.#} % de tu daño más alto a {radius:0.#} m o menos.";

    public override void OnDash()
    {
        PlayerDecoy.Create(owner, damagePercent, radius, delay);
    }
}
