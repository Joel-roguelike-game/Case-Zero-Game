using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 * PlayerHUD
 *
 * Panel del jugador, fijo en la esquina superior izquierda de la pantalla:
 * - Barras de vida, stamina, focus y experiencia.
 * - Nivel y munición.
 *
 * Lo crea PlayerStats al empezar. En cada frame lee los valores del jugador, así que
 * ningún otro sistema tiene que avisarle de los cambios.
 */
public class PlayerHUD : MonoBehaviour
{
    [Header("Colors")]
    public Color healthColor = new Color(0.8f, 0.12f, 0.12f);
    public Color staminaColor = new Color(0.25f, 0.65f, 0.25f);
    public Color focusColor = new Color(0.2f, 0.45f, 0.9f);
    public Color experienceColor = new Color(0.6f, 0.35f, 0.85f);
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.7f);

    // Medidas para una pantalla de 1920 x 1080; el Canvas las adapta al resto
    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
    private const float Margin = 30f;
    private const float Width = 420f;
    private const float Spacing = 6f;

    // Una barra: el relleno ocupa una parte del ancho del fondo
    private class Bar
    {
        public RectTransform fill;
        public TextMeshProUGUI text;
    }

    private PlayerStats stats;
    private RectTransform panel;
    private float nextY;

    private Bar health;
    private Bar stamina;
    private Bar focus;
    private Bar experience;
    private TextMeshProUGUI levelText;
    private TextMeshProUGUI ammoText;

    /*
     * Crea el HUD de un jugador.
     */
    public static PlayerHUD Create(PlayerStats player)
    {
        GameObject obj = new GameObject("PlayerHUD");
        PlayerHUD hud = obj.AddComponent<PlayerHUD>();
        hud.stats = player;
        hud.Build();
        return hud;
    }

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // El HUD crece o encoge con la ventana
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        panel = CreateRect("Panel", transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, 1f);
        panel.anchoredPosition = new Vector2(Margin, -Margin);

        // De arriba abajo
        levelText = CreateLabel("Level", 30f, 26f);
        health = CreateBar("Health", 32f, healthColor);
        stamina = CreateBar("Stamina", 20f, staminaColor);
        focus = CreateBar("Focus", 20f, focusColor);
        experience = CreateBar("Experience", 16f, experienceColor);
        ammoText = CreateLabel("Ammo", 30f, 24f);

        panel.sizeDelta = new Vector2(Width, nextY - Spacing);
    }

    private void LateUpdate()
    {
        if (stats == null)
            return;

        SetBar(health, stats.currentHp, stats.maxHP.Current);
        SetBar(stamina, stats.currentStamina, stats.maxStamina.Current);
        SetBar(focus, stats.currentFocus, stats.maxFocus.Current);
        SetBar(experience, stats.xP, stats.XpToNextLevel);

        // SetText no crea una cadena nueva en cada frame
        levelText.SetText("Nivel {0}", stats.level);
        ammoText.SetText("Munición {0}", stats.currentAmmo);
    }

    /*
     * El borde derecho del relleno se ancla a la fracción actual: 0 vacío y 1 lleno.
     */
    private static void SetBar(Bar bar, float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        bar.fill.anchorMax = new Vector2(ratio, 1f);

        // Hacia arriba, para no mostrar 0 mientras quede algo
        bar.text.SetText("{0} / {1}", Mathf.Ceil(current), Mathf.Ceil(max));
    }

    private Bar CreateBar(string barName, float height, Color color)
    {
        RectTransform background = CreateRow(barName, height);
        AddImage(background, backgroundColor);

        RectTransform fill = CreateRect("Fill", background);
        Stretch(fill);
        AddImage(fill, color);

        RectTransform label = CreateRect("Text", background);
        Stretch(label);

        return new Bar
        {
            fill = fill,
            text = AddText(label, height * 0.7f, TextAlignmentOptions.Center)
        };
    }

    private TextMeshProUGUI CreateLabel(string labelName, float height, float fontSize)
    {
        return AddText(CreateRow(labelName, height), fontSize, TextAlignmentOptions.Left);
    }

    /*
     * Añade una fila al panel, debajo de la anterior.
     */
    private RectTransform CreateRow(string rowName, float height)
    {
        RectTransform row = CreateRect(rowName, panel);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(0f, 1f);
        row.anchoredPosition = new Vector2(0f, -nextY);
        row.sizeDelta = new Vector2(Width, height);

        nextY += height + Spacing;
        return row;
    }

    private static RectTransform CreateRect(string rectName, Transform parent)
    {
        GameObject obj = new GameObject(rectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void AddImage(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static TextMeshProUGUI AddText(RectTransform rect, float fontSize, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }
}
