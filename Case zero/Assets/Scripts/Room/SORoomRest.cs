using UnityEngine;

/*
 * SORoomRest
 *
 * Sala de descanso, al principio y a mitad de cada piso. Al entrar se recargan las pociones.
 * De momento solo tiene un vendedor provisional; más adelante, también
 * el herrero que evoluciona armas.
 */
[CreateAssetMenu(fileName = "RoomRest", menuName = "Rooms/Rest")]
public class SORoomRest : SORoomSafe
{
    protected override void CreateContent(Bounds bounds)
    {
        FindFirstObjectByType<PlayerPotions>().Refill();
        Vendor.Create(new Vector2(bounds.center.x, bounds.center.y + 3f));
    }
}
