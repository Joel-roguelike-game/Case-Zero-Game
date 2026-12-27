using System.Linq;
using UnityEngine;

/*
 * ItemKillStacks (Adrenalina)
 *
 * Cada muerte da una carga de velocidad. Cada carga tiene su propio tiempo; con el máximo, se
 * renueva la que menos le queda.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Kill stacks")]
public class ItemKillStacks : SOItem
{
    private class Charge
    {
        public float end;
    }

    [Header("Pasiva")]
    public float moveSpeed = 5f;
    public float duration = 6f;
    public int maxStacks = 2;

    // Cada carga es un origen distinto: por eso se suman
    private Charge[] charges;

    public override string PassiveText =>
        $"Matar a un enemigo aumenta tu velocidad de movimiento un {moveSpeed:0.##} % durante {duration:0.#} s. " +
        $"Se acumula {maxStacks} veces, y cada carga tiene su propio tiempo.";

    public override void OnKill(EnemyCombat enemy)
    {
        charges ??= Enumerable.Range(0, maxStacks).Select(_ => new Charge()).ToArray();
        Charge oldest = charges.OrderBy(charge => charge.end).First();
        oldest.end = Time.time + duration;
        AddTimedBonus(StatType.MoveSpeed, moveSpeed, duration, oldest);
    }
}
