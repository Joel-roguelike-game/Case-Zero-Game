using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 * PlayerHUD
 *
 * Interfaz del jugador, fija en la pantalla:
 * - Abajo a la izquierda: vida, que cambia de color según lo que queda, y stamina debajo.
 * - Arriba a la izquierda: nivel en un rombo y, unida a él, la barra de experiencia.
 * - Abajo a la derecha: círculo de focus y, a su izquierda, la munición con su icono.
 *
 * El círculo se llena hasta el coste de la habilidad activa. Si el focus lo supera, un
 * reborde exterior muestra cuánto sobra respecto al máximo.
 *
 * Lo crea PlayerStats al empezar. En cada frame lee los valores del jugador, así que
 * ningún otro sistema tiene que avisarle de los cambios.
 */
public class PlayerHUD : MonoBehaviour
{
    [Header("Health (de llena a vacía)")]
    public Color healthFull = new Color(0.2f, 0.75f, 0.2f);
    public Color healthHigh = new Color(0.95f, 0.85f, 0.1f);
    public Color healthLow = new Color(0.95f, 0.5f, 0.1f);
    public Color healthEmpty = new Color(0.8f, 0.1f, 0.1f);

    [Header("Colors")]
    public Color staminaColor = new Color(0.72f, 0.53f, 0.04f);
    public Color experienceColor = new Color(0.2f, 0.5f, 0.95f);
    public Color focusColor = new Color(0.25f, 0.5f, 0.95f);
    public Color extraFocusColor = new Color(0.65f, 0.9f, 1f);
    public Color diamondColor = new Color(0.1f, 0.1f, 0.14f);
    public Color diamondBorderColor = new Color(0.8f, 0.8f, 0.85f);
    public Color borderColor = Color.white;
    public Color bulletCaseColor = new Color(0.8f, 0.6f, 0.2f);
    public Color bulletTipColor = new Color(0.75f, 0.42f, 0.25f);
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.7f);
    [Tooltip("Parte vacía de la barra de experiencia: deja ver el mapa.")]
    public Color experienceBackground = new Color(0f, 0f, 0f, 0.25f);

    // Medidas para una pantalla de 1920 x 1080; el Canvas las adapta al resto
    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
    private const float Margin = 30f;
    private const float Spacing = 10f;
    private const float BorderThickness = 3f;
    private const float TextMargin = 10f;

    private static readonly Vector2 HealthSize = new Vector2(420f, 34f);
    private static readonly Vector2 StaminaSize = new Vector2(300f, 20f);
    private static readonly Vector2 ExperienceSize = new Vector2(340f, 20f);
    private static readonly Vector2 AmmoSize = new Vector2(160f, 60f);
    private static readonly Vector2 BulletSize = new Vector2(18f, 54f);
    private const float DiamondSide = 58f;
    private const float FocusDiameter = 110f;
    private const float ExtraFocusDiameter = 134f;

    // Grosor del reborde de focus, como fracción de su radio
    private const float RingThickness = 0.12f;

    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 BottomLeft = Vector2.zero;
    private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private static Sprite circleSprite;
    private static Sprite ringSprite;

    private PlayerStats stats;

    private Image healthFill;
    private Image staminaFill;
    private Image experienceFill;
    private Image focusFill;
    private Image extraFocusBackground;
    private Image extraFocusFill;
    private RectTransform bulletIcon;
    private TextMeshProUGUI healthText;
    private TextMeshProUGUI staminaText;
    private TextMeshProUGUI focusText;
    private TextMeshProUGUI levelText;
    private TextMeshProUGUI ammoText;

    private int shownAmmo = -1;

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

    // =========================
    // ACTUALIZACIÓN
    // =========================

    private void LateUpdate()
    {
        if (stats == null)
            return;

        float healthRatio = Ratio(stats.currentHp, stats.maxHP.Current);
        SetBar(healthFill, healthRatio);
        healthFill.color = GetHealthColor(healthRatio);

        SetBar(staminaFill, Ratio(stats.currentStamina, stats.maxStamina.Current));
        SetBar(experienceFill, Ratio(stats.xP, stats.XpToNextLevel));
        UpdateFocus();

        // SetText no crea una cadena nueva en cada frame.
        // La vida se redondea hacia arriba, para no mostrar 0 mientras quede algo
        healthText.SetText("{0} / {1}", Mathf.Ceil(stats.currentHp), Mathf.Ceil(stats.maxHP.Current));
        staminaText.SetText("{0}", Mathf.Floor(stats.currentStamina));
        levelText.SetText("{0}", stats.level);
        UpdateAmmo();
    }

    /*
     * El icono se coloca justo a la izquierda del número, tenga las cifras que tenga.
     */
    private void UpdateAmmo()
    {
        if (stats.currentAmmo == shownAmmo)
            return;

        shownAmmo = stats.currentAmmo;

        float textWidth = ammoText.GetPreferredValues(shownAmmo.ToString()).x;
        ammoText.SetText("{0}", shownAmmo);

        RectTransform text = ammoText.rectTransform;
        bulletIcon.anchoredPosition = new Vector2(
            text.anchoredPosition.x - textWidth - 18f,
            text.anchoredPosition.y + ((AmmoSize.y - BulletSize.y) / 2f)
        );
    }

    /*
     * Verde con la vida llena, amarillo a 2/3, naranja a 1/3 y rojo al vaciarse.
     * Entre esos puntos mezcla los dos colores más próximos.
     */
    private Color GetHealthColor(float ratio)
    {
        float position = ratio * 3f;

        if (position >= 2f)
            return Color.Lerp(healthHigh, healthFull, position - 2f);

        if (position >= 1f)
            return Color.Lerp(healthLow, healthHigh, position - 1f);

        return Color.Lerp(healthEmpty, healthLow, position);
    }

    /*
     * El círculo mide el focus hasta el coste de la habilidad. El reborde mide lo que
     * sobra, y su máximo es lo más que puede sobrar: focus máximo - coste.
     */
    private void UpdateFocus()
    {
        float max = stats.maxFocus.Current;
        float cost = stats.classActive != null ? Mathf.Min(stats.classActive.focusCost, max) : max;
        float extra = stats.currentFocus - cost;

        focusFill.fillAmount = Ratio(stats.currentFocus, cost);
        extraFocusFill.fillAmount = Ratio(extra, max - cost);

        bool hasExtra = extra > 0f;
        extraFocusBackground.enabled = hasExtra;
        extraFocusFill.enabled = hasExtra;

        // Focus actual / coste de la habilidad: puede superarlo, como 80/60
        focusText.SetText("Focus:\n{0}/{1}", Mathf.Floor(stats.currentFocus), cost);
    }

    private static float Ratio(float current, float max)
    {
        return max > 0f ? Mathf.Clamp01(current / max) : 0f;
    }

    /*
     * El borde derecho del relleno se ancla a la fracción actual: 0 vacío y 1 lleno.
     */
    private static void SetBar(Image fill, float ratio)
    {
        fill.rectTransform.anchorMax = new Vector2(ratio, 1f);
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // El HUD crece o encoge con la ventana
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        BuildHealth();
        BuildLevel();
        BuildFocus();
    }

    private void BuildHealth()
    {
        staminaFill = CreateBar("Stamina", BottomLeft, new Vector2(Margin, Margin), StaminaSize, backgroundColor, staminaColor);

        Vector2 position = new Vector2(Margin, Margin + StaminaSize.y + Spacing);
        healthFill = CreateBar("Health", BottomLeft, position, HealthSize, backgroundColor, healthFull);

        AddBorder(staminaFill.transform.parent);
        AddBorder(healthFill.transform.parent);

        staminaText = CreateBarText(staminaFill.transform.parent, 16f);
        healthText = CreateBarText(healthFill.transform.parent, 22f);
    }

    /*
     * Texto dentro de una barra, pegado a la izquierda con un pequeño margen.
     */
    private static TextMeshProUGUI CreateBarText(Transform bar, float fontSize)
    {
        RectTransform label = CreateRect("Text", bar);
        Stretch(label);
        label.offsetMin = new Vector2(TextMargin, 0f);
        return AddText(label, fontSize, TextAlignmentOptions.Left);
    }

    /*
     * Un rombo es un cuadrado girado 45 grados: su ancho es la diagonal del cuadrado.
     */
    private void BuildLevel()
    {
        float halfDiagonal = DiamondSide * Mathf.Sqrt(2f) / 2f;
        Vector2 center = new Vector2(Margin + halfDiagonal, -Margin - halfDiagonal);

        // La barra empieza un poco dentro del rombo, que se dibuja encima: así quedan unidos
        // y el lado izquierdo del reborde no se ve
        float overlap = (ExperienceSize.y / 2f) + (BorderThickness * 2f);
        Vector2 barPosition = new Vector2(center.x + halfDiagonal - overlap, center.y + (ExperienceSize.y / 2f));
        experienceFill = CreateBar("Experience", TopLeft, barPosition, ExperienceSize, experienceBackground, experienceColor);
        AddBorder(experienceFill.transform.parent);

        RectTransform diamond = CreateDiamond("Diamond", center, DiamondSide, diamondBorderColor);
        CreateDiamond("DiamondInside", center, DiamondSide - 6f, diamondColor);

        // El texto va aparte para que no gire con el rombo
        RectTransform label = CreateRect("Level", transform);
        Place(label, TopLeft, center, diamond.sizeDelta);
        label.pivot = Center;
        levelText = AddText(label, 30f, TextAlignmentOptions.Center);
    }

    private void BuildFocus()
    {
        float radius = ExtraFocusDiameter / 2f;
        Vector2 center = new Vector2(-Margin - radius, Margin + radius);

        extraFocusBackground = CreateRound("ExtraFocusBackground", center, ExtraFocusDiameter, GetRingSprite(), backgroundColor);
        extraFocusFill = CreateRound("ExtraFocus", center, ExtraFocusDiameter, GetRingSprite(), extraFocusColor);
        CreateRound("FocusBackground", center, FocusDiameter, GetCircleSprite(), backgroundColor);
        focusFill = CreateRound("Focus", center, FocusDiameter, GetCircleSprite(), focusColor);

        // El círculo se llena de abajo arriba y el reborde, en el sentido del reloj
        focusFill.type = Image.Type.Filled;
        focusFill.fillMethod = Image.FillMethod.Vertical;
        focusFill.fillOrigin = (int)Image.OriginVertical.Bottom;

        extraFocusFill.type = Image.Type.Filled;
        extraFocusFill.fillMethod = Image.FillMethod.Radial360;
        extraFocusFill.fillOrigin = (int)Image.Origin360.Top;
        extraFocusFill.fillClockwise = true;

        RectTransform focusLabel = CreateRect("FocusText", transform);
        Place(focusLabel, BottomRight, center, new Vector2(FocusDiameter, FocusDiameter));
        focusLabel.pivot = Center;
        focusText = AddText(focusLabel, 22f, TextAlignmentOptions.Center);

        RectTransform label = CreateRect("Ammo", transform);
        Vector2 position = new Vector2(center.x - radius - 20f, center.y - (AmmoSize.y / 2f));
        Place(label, BottomRight, position, AmmoSize);
        ammoText = AddText(label, 48f, TextAlignmentOptions.Right);

        BuildBullet();
    }

    /*
     * Bala provisional: un rectángulo (el casquillo) y medio óvalo encima (la punta).
     */
    private void BuildBullet()
    {
        const float caseHeight = 36f;
        const float gap = 2f;

        bulletIcon = CreateRect("AmmoIcon", transform);
        Place(bulletIcon, BottomRight, Vector2.zero, BulletSize);

        RectTransform bulletCase = CreateRect("Case", bulletIcon);
        Place(bulletCase, BottomLeft, Vector2.zero, new Vector2(BulletSize.x, caseHeight));
        AddImage(bulletCase, bulletCaseColor);

        // Óvalo completo del que solo se dibuja la mitad superior
        float tipHeight = BulletSize.y - caseHeight - gap;
        RectTransform bulletTip = CreateRect("Tip", bulletIcon);
        Place(bulletTip, TopLeft, Vector2.zero, new Vector2(BulletSize.x, tipHeight * 2f));

        Image tip = AddImage(bulletTip, bulletTipColor);
        tip.sprite = GetCircleSprite();
        tip.type = Image.Type.Filled;
        tip.fillMethod = Image.FillMethod.Vertical;
        tip.fillOrigin = (int)Image.OriginVertical.Top;
        tip.fillAmount = 0.5f;
    }

    /*
     * Reborde por fuera de una barra: cuatro tiras que siguen su tamaño.
     */
    private void AddBorder(Transform bar)
    {
        const float t = BorderThickness;

        // Arriba y abajo cubren también las esquinas
        AddBorderSide(bar, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(t * 2f, t));
        AddBorderSide(bar, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(t * 2f, t));
        AddBorderSide(bar, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0.5f), new Vector2(t, 0f));
        AddBorderSide(bar, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(t, 0f));
    }

    private void AddBorderSide(Transform bar, string sideName, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        RectTransform side = CreateRect(sideName, bar);
        side.anchorMin = anchorMin;
        side.anchorMax = anchorMax;
        side.pivot = pivot;
        side.anchoredPosition = Vector2.zero;
        side.sizeDelta = size;
        AddImage(side, borderColor);
    }

    /*
     * Barra con fondo. Devuelve el relleno, que ocupa una parte del ancho del fondo.
     */
    private Image CreateBar(string barName, Vector2 corner, Vector2 position, Vector2 size, Color background, Color color)
    {
        RectTransform bar = CreateRect(barName, transform);
        Place(bar, corner, position, size);
        AddImage(bar, background);

        RectTransform fill = CreateRect("Fill", bar);
        Stretch(fill);
        return AddImage(fill, color);
    }

    private RectTransform CreateDiamond(string diamondName, Vector2 center, float side, Color color)
    {
        RectTransform diamond = CreateRect(diamondName, transform);
        Place(diamond, TopLeft, center, new Vector2(side, side));
        diamond.pivot = Center;
        diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
        AddImage(diamond, color);
        return diamond;
    }

    private Image CreateRound(string roundName, Vector2 center, float diameter, Sprite sprite, Color color)
    {
        RectTransform round = CreateRect(roundName, transform);
        Place(round, BottomRight, center, new Vector2(diameter, diameter));
        round.pivot = Center;

        Image image = AddImage(round, color);
        image.sprite = sprite;
        return image;
    }

    private static RectTransform CreateRect(string rectName, Transform parent)
    {
        GameObject obj = new GameObject(rectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    /*
     * Fija un elemento a una esquina de la pantalla. position se mide desde esa esquina.
     */
    private static void Place(RectTransform rect, Vector2 corner, Vector2 position, Vector2 size)
    {
        rect.anchorMin = corner;
        rect.anchorMax = corner;
        rect.pivot = corner;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Image AddImage(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI AddText(RectTransform rect, float fontSize, TextAlignmentOptions alignment)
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

    // =========================
    // SPRITES
    // =========================

    private static Sprite GetCircleSprite()
    {
        if (circleSprite == null)
            circleSprite = CreateRoundSprite(0f);

        return circleSprite;
    }

    private static Sprite GetRingSprite()
    {
        if (ringSprite == null)
            ringSprite = CreateRoundSprite(1f - RingThickness);

        return ringSprite;
    }

    /*
     * Dibuja un círculo blanco. Con innerRadius mayor que 0 queda hueco, como un anillo.
     * Cada píxel es visible según su distancia al centro, con el borde suavizado.
     */
    private static Sprite CreateRoundSprite(float innerRadius)
    {
        const int size = 256;
        float radius = size / 2f;
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x + 0.5f - radius, y + 0.5f - radius).magnitude;
                float alpha = Mathf.Clamp01(radius - distance);

                if (innerRadius > 0f)
                    alpha *= Mathf.Clamp01(distance - (innerRadius * radius));

                pixels[(y * size) + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply();

        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Center, 100f);
    }
}
