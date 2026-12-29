using UnityEngine;

/*
 * SORoomLobby
 *
 * Sala previa a la run. Aquí irá el progreso permanente, que se guarda en SaveData:
 * árbol de ventajas, desafíos...
 */
[CreateAssetMenu(fileName = "RoomLobby", menuName = "Rooms/Lobby")]
public class SORoomLobby : SORoomSafe
{
    public override string ClearedText => Texts.Get("objective.lobby");

    protected override void CreateContent(Bounds bounds)
    {
        ClassChanger.Create(new Vector2(bounds.center.x - 10f, bounds.center.y + 2f));
    }
}
