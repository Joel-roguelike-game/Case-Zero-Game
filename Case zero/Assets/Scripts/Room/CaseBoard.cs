using UnityEngine;

/*
 * CaseBoard
 *
 * Tablón del caso, en la sala inicial: abre la elección del Peligro. Se puede cambiar hasta que se
 * sale de la sala.
 */
public class CaseBoard : Interactable
{
    private static readonly Vector2 Size = new Vector2(4f, 2.4f);
    private static readonly Color BodyColor = new Color(0.45f, 0.3f, 0.18f);

    public static void Create(Vector2 position)
    {
        Create<CaseBoard>(position, Size, BodyColor, () => Texts.Get("place.board"));
    }

    protected override void Interact()
    {
        GameMenu.Instance.OpenDanger(player, RunManager.Instance.ChooseDanger);
    }
}
