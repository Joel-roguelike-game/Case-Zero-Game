using UnityEngine;

/*
 * SORoomRest
 *
 * Sala de descanso, al principio y a mitad de cada piso. Tiene un vendedor y un doctor que
 * recarga las pociones, y un maletín (alwaysHasCase) en el centro; más adelante, también el herrero que evoluciona armas.
 */
[CreateAssetMenu(fileName = "RoomRest", menuName = "Rooms/Rest")]
public class SORoomRest : SORoomSafe
{
    protected override void CreateContent(Bounds bounds)
    {
        Vector2 center = bounds.center;
        Vendor.Create(center + new Vector2(-5f, 3f));
        Doctor.Create(center + new Vector2(5f, 3f));
    }
}
