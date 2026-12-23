using System.Collections;
using UnityEngine;

/*
 * SORoomSafe
 *
 * Sala sin enemigos: las puertas se abren al entrar. Tal cual es la sala inicial.
 * SORoomLobby y SORoomRest heredan de ella y añaden sus objetos en CreateContent.
 */
[CreateAssetMenu(fileName = "RoomSafe", menuName = "Rooms/Safe")]
public class SORoomSafe : SORoom
{
    public override string ClearedText => $"{roomName}\nElige una puerta";

    public override IEnumerator Run(RoomCombat room)
    {
        CreateContent(room.area.bounds);
        yield break;
    }

    // Coloca los objetos de la sala. bounds es el suelo por el que se puede andar
    protected virtual void CreateContent(Bounds bounds)
    {
    }
}
