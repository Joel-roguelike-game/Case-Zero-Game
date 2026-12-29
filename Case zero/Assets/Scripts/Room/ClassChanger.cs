using UnityEngine;

/*
 * ClassChanger
 *
 * Cubo del lobby que abre la elección de personaje sin salir de él.
 */
public class ClassChanger : Interactable
{
    private static readonly Vector2 Size = new Vector2(2f, 2f);
    private static readonly Color BodyColor = new Color(0.45f, 0.35f, 0.7f);

    public static void Create(Vector2 position)
    {
        Create<ClassChanger>(position, Size, BodyColor, () => Texts.Get("place.classChanger"));
    }

    protected override void Interact()
    {
        GameMenu.Instance.OpenClassChange();
    }
}
