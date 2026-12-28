using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/*
 * UIBuilder
 *
 * Piezas comunes para crear interfaz por código. Las usan PlayerHUD, ItemsHUD, BossBar,
 * StatsPanel, RoomCombat y GameMenu.
 */
public static class UIBuilder
{
    // Las medidas de la interfaz son para esta pantalla; el Canvas las adapta al resto
    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    // Grosor del reborde de las barras
    private const float BarBorder = 3f;

    // Radio de las esquinas redondeadas y tamaño de los dibujos hechos por código
    private const int CornerRadius = 14;
    private const float OutlineWidth = 2f;
    private const int ArrowPixels = 32;
    private const int EdgePixels = 64;

    private static readonly Color BorderColor = new Color(0.36f, 0.36f, 0.44f);

    private static Sprite squareSprite;
    private static Sprite roundedSprite;
    private static Sprite outlineSprite;
    private static Sprite arrowSprite;
    private static Sprite edgeSprite;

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

    // Le pone las esquinas redondeadas, sea cual sea su tamaño
    public static void SetRounded(Image image)
    {
        if (roundedSprite == null)
            roundedSprite = CreateRoundedSprite();

        image.sprite = roundedSprite;
        image.type = Image.Type.Sliced;
    }

    // Solo la línea de fuera, con las esquinas redondeadas
    public static void SetOutline(Image image)
    {
        if (outlineSprite == null)
            outlineSprite = CreateRoundedSprite(OutlineWidth);

        image.sprite = outlineSprite;
        image.type = Image.Type.Sliced;
    }

    public static Image AddBorder(RectTransform parent)
    {
        RectTransform rect = CreateRect("Border", parent);
        Stretch(rect);
        Image border = AddImage(rect, BorderColor);
        SetOutline(border);
        return border;
    }

    /*
     * Deja solo el borde de la imagen, que se desvanece hacia dentro. thickness es lo que
     * ocupa: es el mismo en los cuatro lados, tenga la imagen la forma que tenga.
     */
    public static void SetEdges(Image image, float thickness)
    {
        if (edgeSprite == null)
            edgeSprite = CreateEdgeSprite();

        image.sprite = edgeSprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = EdgePixels / thickness;
    }

    // Liso. Una imagen sin sprite no se puede rellenar a medias
    public static Sprite GetSquareSprite()
    {
        if (squareSprite == null)
        {
            Texture2D white = Texture2D.whiteTexture;
            squareSprite = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), Vector2.one * 0.5f);
        }

        return squareSprite;
    }

    // Triángulo que apunta hacia arriba
    public static Sprite GetArrowSprite()
    {
        if (arrowSprite == null)
            arrowSprite = CreateSprite(ArrowPixels, 0f, (x, y) =>
                Mathf.Abs(x - (ArrowPixels / 2f)) <= (ArrowPixels - y) / 2f ? 1f : 0f);

        return arrowSprite;
    }

    /*
     * Un cuadrado con las 4 esquinas redondas. border le dice a Unity qué parte son esquinas:
     * al estirarlo solo crece el centro. Un punto está dentro si dista menos del radio del
     * centro de la esquina más cercana. Con thickness, solo se pinta esa franja del borde.
     */
    private static Sprite CreateRoundedSprite(float thickness = 0f)
    {
        const int size = (CornerRadius * 2) + 4;

        return CreateSprite(size, CornerRadius, (x, y) =>
        {
            float dx = x - Mathf.Clamp(x, CornerRadius, size - CornerRadius);
            float dy = y - Mathf.Clamp(y, CornerRadius, size - CornerRadius);
            float depth = CornerRadius - new Vector2(dx, dy).magnitude;
            float alpha = Mathf.Clamp01(depth + 0.5f);
            return thickness > 0f ? alpha * Mathf.Clamp01(thickness - depth + 0.5f) : alpha;
        });
    }

    // Transparente en el centro. Al cuadrado, para que se note sobre todo al llegar al borde
    private static Sprite CreateEdgeSprite()
    {
        const int size = (EdgePixels * 2) + 4;

        return CreateSprite(size, EdgePixels, (x, y) =>
        {
            float dx = x - Mathf.Clamp(x, EdgePixels, size - EdgePixels);
            float dy = y - Mathf.Clamp(y, EdgePixels, size - EdgePixels);
            float distance = Mathf.Clamp01(new Vector2(dx, dy).magnitude / EdgePixels);
            return distance * distance;
        });
    }

    // Dibujo blanco. getAlpha dice cuánto se ve cada píxel, medido en su centro
    private static Sprite CreateSprite(int size, float border, Func<float, float, float> getAlpha)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, getAlpha(x + 0.5f, y + 0.5f)));

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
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
        SetRounded(image);
        AddBorder(rect);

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

    /*
     * Fila de textos e iconos, uno detrás de otro. Unity los coloca según lo que ocupa cada
     * uno: si cambia un número, los demás se corren solos.
     */
    public static RectTransform AddRow(Transform parent, string rowName, TextAnchor alignment)
    {
        RectTransform rect = CreateRect(rowName, parent);
        HorizontalLayoutGroup row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = alignment;
        row.spacing = 8f;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        return rect;
    }

    public static TextMeshProUGUI AddRowText(Transform row, string textName, float fontSize)
    {
        TextMeshProUGUI text = AddText(CreateRect(textName, row), fontSize, TextAlignmentOptions.Center);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    // Con el ancho que le toca según la forma del dibujo
    public static Image AddRowIcon(Transform row, Sprite sprite, float height)
    {
        Image icon = AddImage(CreateRect("Icon", row), Color.white);
        icon.sprite = sprite;
        LayoutElement size = icon.gameObject.AddComponent<LayoutElement>();
        size.preferredHeight = height;
        size.preferredWidth = height * sprite.rect.width / sprite.rect.height;
        return icon;
    }

    public static void AddRowSpace(Transform row, float width)
    {
        CreateRect("Space", row).gameObject.AddComponent<LayoutElement>().preferredWidth = width;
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
