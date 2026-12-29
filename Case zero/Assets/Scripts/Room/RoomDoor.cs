using System;
using UnityEngine;

/*
 * RoomDoor
 *
 * Puerta de la pared superior. Muestra a dónde lleva y avisa cuando el jugador la usa.
 */
public class RoomDoor : Interactable
{
    private static readonly Vector2 Size = new Vector2(3f, 2.4f);

    public SORoom Room { get; private set; }

    private Action<RoomDoor> onEnter;

    public static RoomDoor Create(SORoom room, Func<string> getText, Vector2 position, Action<RoomDoor> onEnter)
    {
        RoomDoor door = Create<RoomDoor>(position, Size, room.doorColor, getText);
        door.Room = room;
        door.onEnter = onEnter;
        return door;
    }

    // Dice por qué no se puede pasar
    public void Refuse(string reason)
    {
        ShowMessage(reason);
    }

    protected override void Interact()
    {
        onEnter(this);
    }
}
