using UnityEngine;

/*
 * SORoomStart
 *
 * Sala inicial de la run. En su tablón se elige el Peligro, y sin elegirlo las puertas no dejan
 * pasar (RunManager.EnterDoor).
 */
[CreateAssetMenu(fileName = "RoomStart", menuName = "Rooms/Start")]
public class SORoomStart : SORoomSafe
{
    public override string ClearedText => RunManager.Instance.Danger == 0 ? Texts.Get("objective.danger") : base.ClearedText;

    protected override void CreateContent(Bounds bounds)
    {
        CaseBoard.Create(new Vector2(bounds.center.x, bounds.center.y + 1f));
    }
}
