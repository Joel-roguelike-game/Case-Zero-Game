using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UIBuilder;

/*
 * MenuLayout
 *
 * Aspecto común de las pantallas de GameMenu: fondo que tapa el juego, marco, título arriba a
 * la izquierda, descripción a la derecha y una línea debajo. Abajo, los botones de salir o
 * confirmar. Cada pantalla solo coloca lo suyo entre la línea y esos botones.
 *
 * Las medidas son desde el centro, a 1920 x 1080. En 4:3 se ven unos 830 a cada lado, y en
 * una pantalla muy ancha, unos 465 hacia arriba y hacia abajo: por eso no llegan más lejos.
 */
public static class MenuLayout
{
    // El contenido va de -HalfWidth a HalfWidth, y de Top hacia abajo
    public const float HalfWidth = 800f;
    public const float Top = 305f;
    public const float BottomButtonY = -410f;

    // Columna de botones pegada a la izquierda y panel de datos que ocupa el resto
    public const float ColumnX = -560f;
    public const float ButtonSpacing = 90f;
    public static readonly Vector2 ButtonSize = new Vector2(480f, 70f);
    public static readonly Rect SidePanel = new Rect(270f, -20f, 1060f, 650f);

    public static readonly Color AccentColor = new Color(1f, 0.82f, 0.5f);
    public static readonly Color LineColor = new Color(0.36f, 0.36f, 0.44f);

    private const float HeaderY = 400f;
    private const float LineY = 345f;
    private const float AccentWidth = 260f;
    private const float FrameGap = 12f;
    private static readonly Color SubtitleColor = new Color(0.72f, 0.72f, 0.78f);
    private static readonly Color PanelColor = new Color(0.1f, 0.1f, 0.14f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    /*
     * Pantalla vacía. El fondo recibe los clics para que no lleguen a lo de detrás.
     */
    public static RectTransform CreateScreen(Transform parent, string screenName, string title, string subtitle, Color background)
    {
        RectTransform screen = CreateRect(screenName, parent);
        Stretch(screen);
        AddImage(screen, background).raycastTarget = true;

        RectTransform pattern = CreateRect("Pattern", screen);
        Stretch(pattern);
        SetPattern(AddImage(pattern, new Color(1f, 1f, 1f, 0.05f)));

        RectTransform frame = CreateRect("Frame", screen);
        Stretch(frame);
        frame.offsetMin = Vector2.one * FrameGap;
        frame.offsetMax = -Vector2.one * FrameGap;
        SetOutline(AddImage(frame, LineColor));

        // Un título largo encoge la letra en vez de pisar la descripción
        TextMeshProUGUI titleText = AddHeaderText(screen, "Title", -HalfWidth, 960f, 72f, TextAlignmentOptions.Left);
        FitInOneLine(titleText, 72f);
        titleText.text = title;

        TextMeshProUGUI subtitleText = AddHeaderText(screen, "Subtitle", HalfWidth - 600f, 600f, 27f, TextAlignmentOptions.Right);
        subtitleText.color = SubtitleColor;
        subtitleText.text = subtitle;

        AddLine(screen, "Line", HalfWidth * 2f, PixelSize, LineColor);
        AddLine(screen, "Accent", AccentWidth, PixelSize * 2f, AccentColor);
        return screen;
    }

    /*
     * Imagen que llena la pantalla, detrás de todo. En una ventana con otra forma se recorta en
     * lugar de estirarse. path es su sitio dentro de Resources, y light, de 0 a 1, cuánto se ve:
     * con mucho texto encima conviene menos.
     */
    public static void AddBackground(RectTransform screen, string path, float light = 1f)
    {
        Sprite sprite = Resources.Load<Sprite>(path);

        if (sprite == null)
            return;

        RectTransform rect = CreateRect("Background", screen);
        rect.SetAsFirstSibling();
        AddImage(rect, new Color(light, light, light)).sprite = sprite;

        AspectRatioFitter fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
    }

    // Recuadro para textos. Se crea antes que ellos, para que quede detrás
    public static RectTransform AddPanel(RectTransform screen, Rect area)
    {
        RectTransform panel = CreateRect("Panel", screen);
        Place(panel, Center, area.position, area.size);
        SetRounded(AddImage(panel, PanelColor));
        AddBorder(panel);
        return panel;
    }

    // Texto que ocupa un panel, con margen. Si es largo, la letra encoge hasta que cabe
    public static TextMeshProUGUI AddPanelText(RectTransform panel, float fontSize)
    {
        RectTransform rect = CreateRect("PanelText", panel);
        Stretch(rect);
        rect.offsetMin = Vector2.one * 36f;
        rect.offsetMax = Vector2.one * -36f;
        TextMeshProUGUI text = AddText(rect, fontSize, TextAlignmentOptions.TopLeft);
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = fontSize;
        return text;
    }

    // index 0 es el de arriba
    public static Button AddColumnButton(RectTransform screen, string buttonName, string text, int index, Color color, UnityAction onClick)
    {
        float y = Top - (ButtonSize.y / 2f) - (ButtonSpacing * index);
        return AddButtonAt(screen, buttonName, text, new Vector2(ColumnX, y), color, onClick);
    }

    // Volver o salir, a la izquierda. Lo que confirma algo, a la derecha
    public static Button AddBottomButton(RectTransform screen, string buttonName, string text, bool right, Color color, UnityAction onClick)
    {
        return AddButtonAt(screen, buttonName, text, new Vector2(right ? -ColumnX : ColumnX, BottomButtonY), color, onClick);
    }

    private static Button AddButtonAt(RectTransform screen, string buttonName, string text, Vector2 position, Color color, UnityAction onClick)
    {
        RectTransform rect = CreateRect(buttonName, screen);
        Place(rect, Center, position, ButtonSize);
        return AddButton(rect, text, 32f, color, onClick);
    }

    // left es su borde izquierdo
    private static TextMeshProUGUI AddHeaderText(RectTransform screen, string textName, float left, float width, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(textName, screen);
        Place(rect, Center, new Vector2(left + (width / 2f), HeaderY), new Vector2(width, 90f));
        return AddText(rect, fontSize, alignment);
    }

    private static void AddLine(RectTransform screen, string lineName, float width, float height, Color color)
    {
        RectTransform rect = CreateRect(lineName, screen);
        Place(rect, Center, new Vector2((width / 2f) - HalfWidth, LineY), new Vector2(width, height));
        AddImage(rect, color);
    }
}
