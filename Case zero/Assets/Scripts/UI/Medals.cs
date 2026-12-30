using UnityEngine;
using UnityEngine.UI;
using static UIBuilder;

// Una por dificultad, de la más fácil a la más difícil
public enum Medal { Bronze, Silver, Gold, Diamond, Ruby }

/*
 * Medals
 *
 * Color y dibujo de cada medalla. Los dibujos están en Resources/Medals y se llaman como en el
 * enum: para cambiar uno basta con sustituir su imagen.
 */
public static class Medals
{
    private const string Folder = "Medals/";

    // En el orden de Medal
    private static readonly Color[] colors =
    {
        new Color32(185, 122, 87, 255),
        new Color32(127, 127, 127, 255),
        new Color32(255, 201, 14, 255),
        new Color32(0, 162, 232, 255),
        new Color32(237, 28, 36, 255)
    };

    public static Color GetColor(Medal medal) => colors[(int)medal];

    public static Sprite GetSprite(Medal medal) => Resources.Load<Sprite>(Folder + medal);

    public static string GetName(Medal medal) => Texts.Get("medal." + medal);

    // La mejor de ese personaje en el archivo en uso. null si no tiene ninguna
    public static Medal? Get(SOPlayerClass c) => SaveSystem.HasSlot ? SaveSystem.Current.GetMedal(c.name) : null;

    // Sin medalla no se ve nada
    public static void Show(Image icon, Medal? medal)
    {
        icon.enabled = medal != null;

        if (medal != null)
            icon.sprite = GetSprite(medal.Value);
    }

    public static Image AddIcon(Transform parent, Vector2 corner, Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect("Medal", parent);
        Place(rect, corner, position, size);
        Image icon = AddImage(rect, Color.white);
        icon.preserveAspect = true;
        return icon;
    }
}
