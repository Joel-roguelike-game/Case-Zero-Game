using UnityEngine;

/*
 * SORoomRest
 *
 * Sala de descanso. De momento solo tiene un vendedor provisional; más adelante, también
 * el herrero que evoluciona armas.
 */
[CreateAssetMenu(fileName = "RoomRest", menuName = "Rooms/Rest")]
public class SORoomRest : SORoomSafe
{
    protected override void CreateContent(Bounds bounds)
    {
        Vendor.Create(new Vector2(bounds.center.x, bounds.center.y + 3f));
    }
}
