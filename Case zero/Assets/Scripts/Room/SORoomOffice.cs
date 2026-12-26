using System.Collections;
using UnityEngine;

/*
 * SORoomOffice
 *
 * Despacho: sin enemigos, solo cajas y un maletín. Las puertas se abren al entrar. Solo sale
 * en las salas a las que RunManager ha dado un maletín.
 */
[CreateAssetMenu(fileName = "RoomOffice", menuName = "Rooms/Office")]
public class SORoomOffice : SORoomSafe
{
    [Header("Despacho")]
    [Tooltip("Aquí siempre hay cajas. Caben 6.")]
    public int minBlocks = 3;
    public int maxBlocks = 6;

    public override IEnumerator Run(RoomCombat room)
    {
        room.SpawnBlocks(Random.Range(minBlocks, maxBlocks + 1));
        yield break;
    }
}
