using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/*
 * UIBuilder
 *
 * Piezas comunes para crear interfaz por código. Las usan PlayerHUD, BossBar, StatsPanel,
 * RoomCombat y GameMenu.
 */
public static class UIBuilder
{
    // Las medidas de la interfaz son para esta pantalla; el Canvas las adapta al resto
    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    // Grosor del reborde de las barras
    private const float BarBorder = 3f;

    /*
     * Canvas fijo en la pantalla que crece o encoge con la ventana.
     * El de mayor sortingOrder se dibuja encima.
     */
    public static void AddCanvas(GameObject obj, int sortingOrder)
    {
        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;
    }

    public static RectTransform CreateRect(string rectName, Transform parent)
    {
        GameObject obj = new GameObject(rectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    /*
     * Fija un elemento a un punto de la pantalla, como una esquina o el centro.
     * position se mide desde ese punto.
     */
    public static void Place(RectTransform rect, Vector2 corner, Vector2 position, Vector2 size)
    {
        rect.anchorMin = corner;
        rect.anchorMax = corner;
        rect.pivot = corner;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static Image AddImage(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // Ver SlantedBar. Con border, solo el reborde
    public static SlantedBar AddSlanted(RectTransform rect, Color color, float[] offsets, float border = 0f)
    {
        SlantedBar bar = rect.gameObject.AddComponent<SlantedBar>();
        bar.color = color;
        bar.raycastTarget = false;
        bar.SetShape(offsets, border);
        return bar;
    }

    /*
     * Barra con fondo, relleno y reborde ("Border"), los tres con la misma forma. area se
     * mide desde corner. Devuelve el relleno.
     */
    public static SlantedBar CreateSlantedBar(Transform parent, string barName, Vector2 corner, Rect area, float[] shape, Color color, Color background)
    {
        RectTransform bar = CreateRect(barName, parent);
        Place(bar, corner, area.position, area.size);
        AddSlanted(bar, background, shape);

        RectTransform fillRect = CreateRect("Fill", bar);
        Stretch(fillRect);
        SlantedBar fill = AddSlanted(fillRect, color, shape);

        RectTransform border = CreateRect("Border", bar);
        Stretch(border);
        AddSlanted(border, Color.white, shape, BarBorder);
        return fill;
    }

    /*
     * Cuadrado colocado por su centro. Girado 45 grados es un rombo, y su ancho es la
     * diagonal del cuadrado.
     */
    public static void CreateSquare(Transform parent, string squareName, Vector2 corner, Vector2 center, float side, float angle, Color color)
    {
        RectTransform square = CreateRect(squareName, parent);
        Place(square, corner, center, new Vector2(side, side));
        square.pivot = new Vector2(0.5f, 0.5f);
        square.localRotation = Quaternion.Euler(0f, 0f, angle);
        AddImage(square, color);
    }

    public static Button AddButton(RectTransform rect, string text, float fontSize, Color color, UnityAction onClick)
    {
        // El color de la imagen se multiplica por el del estado del botón
        Image image = AddImage(rect, Color.white);
        image.raycastTarget = true;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = color * 1.6f;
        colors.selectedColor = color * 1.6f;
        colors.pressedColor = color * 0.7f;
        colors.disabledColor = color * 0.5f;
        button.colors = colors;

        RectTransform label = CreateRect("Text", rect);
        Stretch(label);
        AddText(label, fontSize, TextAlignmentOptions.Center).text = text;

        return button;
    }

    // Para textos que pueden cambiar de largo, como el nombre de una tecla: encoge la letra
    public static void FitInOneLine(TextMeshProUGUI text, float maxSize)
    {
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = 8f;
        text.fontSizeMax = maxSize;
    }

    public static TextMeshProUGUI AddText(RectTransform rect, float fontSize, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;

        // Contorno negro: se lee sobre cualquier color de fondo
        Material outline = Resources.Load<Material>("Fonts & Materials/LiberationSans SDF - Outline");

        if (outline != null)
            text.fontSharedMaterial = outline;

        return text;
    }
}
