using UnityEngine;

/*
 * SORoomRest
 *
 * Sala de descanso, al empezar cada piso desde el 2 y antes del último jefe. Tiene un vendedor y un doctor que
 * recarga las pociones, y un maletín (alwaysHasCase) en el centro. El herrero que evoluciona
 * armas solo está cuando el jugador puede evolucionar una (Blacksmith).
 */
[CreateAssetMenu(fileName = "RoomRest", menuName = "Rooms/Rest")]
public class SORoomRest : SORoomSafe
{
    protected override void CreateContent(Bounds bounds)
    {
        Vector2 center = bounds.center;
        Vendor.Create(center + new Vector2(-5f, 3f));
        Doctor.Create(center + new Vector2(5f, 3f));

        PlayerStats player = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerStats>();

        if (Blacksmith.CanEvolve(player, RunManager.Instance.Floor))
            Blacksmith.Create(center + new Vector2(0f, -5f));
    }
}
