using System;
using UnityEngine;

/*
 * RoomDoor
 *
 * Puerta de la pared superior. Muestra a dónde lleva y avisa cuando el jugador la usa. Se ve como:
 * - Una puerta, para pasar a otra sala del mismo piso. Su texto dice de qué tipo es.
 * - Un portal en espiral, para entrar en la run, bajar de piso y terminarla.
 */
public class RoomDoor : Interactable
{
    private static readonly Vector2 Size = new Vector2(3f, 2.4f);

    // Por encima de los avisos del suelo y por debajo de su texto
    private const int Order = 85;
    private const int DoorWidth = 32;
    private const int PortalWidth = 36;
    private const float PortalSpeed = 7f;

    // Lo que suben los dibujos, para apoyarse en la pared
    private const float DoorLift = 0.1f;
    private const float PortalLift = 0.3f;

    public SORoom Room { get; private set; }

    private Action<RoomDoor> onEnter;

    // Solo en un portal
    private SpriteRenderer portal;
    private Sprite[] portalFrames;

    public static RoomDoor Create(SORoom room, Func<string> getText, Vector2 position, bool isPortal, Action<RoomDoor> onEnter)
    {
        RoomDoor door = Create<RoomDoor>(position, Size, room.doorColor, getText);
        door.Room = room;
        door.onEnter = onEnter;

        if (isPortal)
            door.DrawPortal();
        else
            door.DrawDoor();

        return door;
    }

    private void DrawDoor()
    {
        SetArt(CreateArt(SpriteStrip.Load("Art/Room/Door", DoorWidth)[0], DoorLift));
    }

    private void DrawPortal()
    {
        portalFrames = SpriteStrip.Load("Art/Room/Portal", PortalWidth);
        portal = CreateArt(portalFrames[0], PortalLift);
        SetArt(portal);
    }

    private SpriteRenderer CreateArt(Sprite sprite, float lift)
    {
        SpriteRenderer art = AttackVisuals.Create("Art", transform, sprite, Order);
        art.transform.localPosition = Vector3.up * lift;
        return art;
    }

    // Update es de Interactable, que lo usa para el jugador
    private void LateUpdate()
    {
        if (portal != null)
            portal.sprite = portalFrames[(int)(Time.time * PortalSpeed) % portalFrames.Length];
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
