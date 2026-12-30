using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/*
 * UIBuilder
 *
 * Piezas comunes para crear interfaz por código. Las usan PlayerHUD, ItemsHUD, BossBar,
 * StatsPanel, RoomCombat y GameMenu. El aspecto de píxeles sale de aquí: los dibujos son
 * diminutos, se amplían sin suavizar y cada píxel suyo mide PixelSize.
 */
public static class UIBuilder
{
    // Las medidas de la interfaz son para esta pantalla; el Canvas las adapta al resto
    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    // Grosor del reborde de las barras
    private const float BarBorder = 3f;

    // Lo que mide en la interfaz cada píxel de un dibujo
    public const float PixelSize = 3f;

    // En píxeles de cada dibujo. Las esquinas se cortan en escalera, de CornerCut píxeles
    private const int CornerCut = 2;
    private const int CornerPixels = 4;
    private const int ButtonShadow = 2;
    private const int ArrowPixels = 8;
    private const int EdgePixels = 12;
    private const int PatternPixels = 8;

    private static readonly Color BorderColor = new Color(0.36f, 0.36f, 0.44f);

    private static Sprite squareSprite;
    private static Sprite roundedSprite;
    private static Sprite outlineSprite;
    private static Sprite buttonSprite;
    private static Sprite patternSprite;
    private static Sprite enterSprite;
    private static readonly System.Collections.Generic.Dictionary<int, Sprite> diamondSprites = new();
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

    // Le corta las esquinas en escalera, sea cual sea su tamaño
    public static void SetRounded(Image image)
    {
        if (roundedSprite == null)
            roundedSprite = CreateRoundedSprite();

        image.sprite = roundedSprite;
        image.type = Image.Type.Sliced;
    }

    // Solo la línea de fuera, de un píxel, con las mismas esquinas
    public static void SetOutline(Image image)
    {
        if (outlineSprite == null)
            outlineSprite = CreateRoundedSprite(true);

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

    // Puntos sueltos que se repiten, para que un fondo grande no sea liso
    public static void SetPattern(Image image)
    {
        if (patternSprite == null)
        {
            patternSprite = CreateSprite(PatternPixels, 0f, (x, y) =>
                ((int)x == 0 && (int)y == 0) || ((int)x == PatternPixels / 2 && (int)y == PatternPixels / 2) ? 1f : 0f, 100f / PixelSize);
            patternSprite.texture.wrapMode = TextureWrapMode.Repeat;
        }

        image.sprite = patternSprite;
        image.type = Image.Type.Tiled;
    }

    // La flecha doblada de la tecla Intro
    public static Sprite GetEnterSprite()
    {
        if (enterSprite == null)
        {
            string[] rows = { "......#", "......#", "..#...#", ".##...#", "#######", ".##....", "..#...." };
            enterSprite = CreateSprite(rows.Length, 0f, (x, y) => rows[rows.Length - 1 - (int)y][(int)x] == '#' ? 1f : 0f);
        }

        return enterSprite;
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
     * Un cuadrado con las 4 esquinas en escalera. CornerPixels le dice a Unity qué parte son
     * esquinas: al estirarlo solo crece el centro. dx y dy son los píxeles que faltan hasta el
     * borde más cercano: cerca de una esquina, los dos son pequeños. shadow oscurece las filas
     * de abajo, como el canto de una tecla.
     */
    private static Sprite CreateRoundedSprite(bool outline = false, int shadow = 0)
    {
        const int size = (CornerPixels * 2) + 2;

        return CreateSprite(size, CornerPixels, (x, y) =>
        {
            int dx = Mathf.Min((int)x, size - 1 - (int)x);
            int dy = Mathf.Min((int)y, size - 1 - (int)y);

            if (dx + dy < CornerCut)
                return 0f;

            return !outline || dx == 0 || dy == 0 || dx + dy == CornerCut ? 1f : 0f;
        }, 100f / PixelSize, shadow);
    }

    // Rombo de tantos píxeles de ancho. Hay pocos tamaños distintos: se guarda uno de cada
    private static Sprite GetDiamondSprite(int size)
    {
        if (!diamondSprites.TryGetValue(size, out Sprite sprite) || sprite == null)
        {
            float half = size / 2f;
            sprite = CreateSprite(size, 0f, (x, y) => Mathf.Abs(x - half) + Mathf.Abs(y - half) <= half ? 1f : 0f);
            diamondSprites[size] = sprite;
        }

        return sprite;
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

    // Dibujo blanco. getAlpha dice cuánto se ve cada píxel, medido en su centro. Las filas de
    // shadow, las de abajo, son grises
    private static Sprite CreateSprite(int size, float border, Func<float, float, float> getAlpha, float pixelsPerUnit = 100f, int shadow = 0)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        // Sin suavizar: los píxeles se ven
        texture.filterMode = FilterMode.Point;

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float gray = y < shadow ? 0.55f : 1f;
                texture.SetPixel(x, y, new Color(gray, gray, gray, getAlpha(x + 0.5f, y + 0.5f)));
            }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, pixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.one * border);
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
     * Cuadrado colocado por su centro. A 45 grados es un rombo, y su ancho es la diagonal del
     * cuadrado. No se gira: un dibujo de píxeles girado deja de parecerlo.
     */
    public static void CreateSquare(Transform parent, string squareName, Vector2 corner, Vector2 center, float side, float angle, Color color)
    {
        RectTransform square = CreateRect(squareName, parent);
        bool diamond = angle == 45f;
        float size = diamond ? side * Mathf.Sqrt(2f) : side;
        Place(square, corner, center, new Vector2(size, size));
        square.pivot = new Vector2(0.5f, 0.5f);
        Image image = AddImage(square, color);

        if (diamond)
            image.sprite = GetDiamondSprite(Mathf.RoundToInt(size / PixelSize));
    }

    public static Button AddButton(RectTransform rect, string text, float fontSize, Color color, UnityAction onClick)
    {
        // El color de la imagen se multiplica por el del estado del botón
        Image image = AddImage(rect, Color.white);
        image.raycastTarget = true;

        if (buttonSprite == null)
            buttonSprite = CreateRoundedSprite(false, ButtonShadow + 1);

        image.sprite = buttonSprite;
        image.type = Image.Type.Sliced;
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
     * Dibujo de una tecla, para decir cuál hace lo mismo que un botón. Con key vacío es la de
     * Intro.
     */
    public static void AddKey(Transform parent, Vector2 corner, Vector2 position, string key)
    {
        RectTransform rect = CreateRect("Key", parent);
        Place(rect, corner, position, new Vector2(key.Length > 1 ? 63f : 39f, 36f));
        SetRounded(AddImage(rect, new Color(0.03f, 0.03f, 0.05f)));
        AddBorder(rect);

        RectTransform inside = CreateRect("Text", rect);

        if (key != "")
        {
            Stretch(inside);
            AddText(inside, 20f, TextAlignmentOptions.Center).text = key;
            return;
        }

        Place(inside, Vector2.one * 0.5f, Vector2.zero, Vector2.one * (7f * PixelSize));
        AddImage(inside, Color.white).sprite = GetEnterSprite();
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

        PixelFont.Apply(text);
        return text;
    }
}
