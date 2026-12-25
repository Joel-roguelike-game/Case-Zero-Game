using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UIBuilder;

/*
 * PlayerHUD
 *
 * Interfaz del jugador, fija en la pantalla:
 * - Abajo a la izquierda: nivel en un rombo y, a su derecha, tres barras que siguen su
 *   forma: stamina, vida (cambia de color según lo que queda) y experiencia.
 * - Abajo a la derecha: círculo de focus y, a su izquierda, munición y oro.
 *
 * El círculo se llena hasta el coste de la habilidad activa. Si el focus lo supera, un
 * reborde exterior muestra cuánto sobra respecto al máximo.
 *
 * El objetivo de la sala lo muestra RoomCombat, y las estadísticas, StatsPanel. Arriba en
 * el centro no hay nada: es el sitio de la barra del jefe.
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
    public Color goldColor = new Color(0.95f, 0.75f, 0.2f);
    public Color knowledgeColor = new Color(0.35f, 0.35f, 0.4f);

    // Medidas para una pantalla de 1920 x 1080; el Canvas las adapta al resto
    private const float Margin = 30f;
    private const float BorderThickness = 3f;

    // Del centro del rombo a sus puntas. Las barras empiezan donde acaba su lado derecho
    private const float DiamondRadius = 65f;
    private static readonly Vector2 DiamondCenter = new Vector2(Margin + DiamondRadius, Margin + DiamondRadius);

    // Esquina inferior izquierda de cada barra. El ancho incluye lo que se desplaza su forma
    // La de experiencia toca el rombo; las otras dos quedan a 20 de él
    private static readonly Rect StaminaRect = new Rect(121f, 130f, 410f, 24f);
    private static readonly Rect HealthRect = new Rect(157f, 72f, 420f, 46f);
    private static readonly Rect ExperienceRect = new Rect(101f, 36f, 440f, 24f);

    // Ver SlantedBar: en flecha, y las otras dos inclinadas como el lado del rombo
    private static readonly float[] HealthShape = { 0f, 23f, 0f };
    private static readonly float[] StaminaShape = { 24f, 0f };
    private static readonly float[] ExperienceShape = { 0f, 24f };

    // Munición y oro: dos filas con los iconos en la misma columna
    private const float CountersRight = Margin + ExtraFocusDiameter + 20f;
    private const float AmmoY = 92f;
    private const float GoldY = 34f;
    private const float CounterHeight = 56f;
    private const float IconColumn = 50f;
    private const float CoinSize = 36f;
    private static readonly Vector2 BulletSize = new Vector2(18f, 54f);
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

    private SlantedBar healthFill;
    private SlantedBar staminaFill;
    private SlantedBar experienceFill;
    private Image focusFill;
    private Image extraFocusBackground;
    private Image extraFocusFill;
    private RectTransform bulletIcon;
    private TextMeshProUGUI healthText;
    private TextMeshProUGUI staminaText;
    private TextMeshProUGUI experienceText;
    private TextMeshProUGUI focusText;
    private TextMeshProUGUI levelText;
    private TextMeshProUGUI ammoText;

    private Image coin;
    private TextMeshProUGUI goldText;

    private int shownAmmo = -1;
    private int shownMaxAmmo = -1;
    private int shownGold = -1;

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
        healthFill.Ratio = healthRatio;
        healthFill.color = GetHealthColor(healthRatio);

        staminaFill.Ratio = Ratio(stats.currentStamina, stats.maxStamina.Current);
        experienceFill.Ratio = Ratio(stats.xP, stats.XpToNextLevel);
        UpdateFocus();

        // SetText no crea una cadena nueva en cada frame.
        // La vida se redondea hacia arriba, para no mostrar 0 mientras quede algo
        healthText.SetText("{0} / {1}", Mathf.Ceil(stats.currentHp), Mathf.Ceil(stats.maxHP.Current));
        staminaText.SetText("{0}", Mathf.Floor(stats.currentStamina));
        experienceText.SetText("{0} / {1}", Mathf.Floor(stats.xP), stats.XpToNextLevel);
        levelText.SetText("{0}", stats.level);
        UpdateCounters();
    }

    /*
     * Munición actual y máxima, y debajo la moneda: en el lobby, la permanente, y durante la
     * run, el oro. Se colocan de nuevo solo cuando cambia algún número.
     */
    private void UpdateCounters()
    {
        bool inRun = RunManager.Instance != null && RunManager.Instance.RunStarted;
        int knowledge = SaveSystem.HasSlot ? SaveSystem.Current.knowledge : 0;
        int gold = inRun ? stats.gold : knowledge;
        int maxAmmo = stats.weaponRanged.maxAmmo;

        coin.color = inRun ? goldColor : knowledgeColor;
        goldText.color = inRun ? goldColor : Color.white;

        if (stats.currentAmmo == shownAmmo && maxAmmo == shownMaxAmmo && gold == shownGold)
            return;

        shownAmmo = stats.currentAmmo;
        shownMaxAmmo = maxAmmo;
        shownGold = gold;

        // La máxima, más pequeña: la que importa al disparar es la actual
        ammoText.text = $"{shownAmmo}<size=65%> / {shownMaxAmmo}</size>";
        goldText.text = $"{shownGold}";
        PlaceCounters();
    }

    /*
     * Los dos textos empiezan en la misma línea, según el más ancho: así los iconos quedan
     * en columna, tengan las cifras que tengan.
     */
    private void PlaceCounters()
    {
        float width = Mathf.Max(ammoText.GetPreferredValues().x, goldText.GetPreferredValues().x);
        Vector2 size = new Vector2(width, CounterHeight);
        float iconX = -CountersRight - width - (IconColumn / 2f);

        Place(ammoText.rectTransform, BottomRight, new Vector2(-CountersRight, AmmoY), size);
        Place(goldText.rectTransform, BottomRight, new Vector2(-CountersRight, GoldY), size);
        bulletIcon.anchoredPosition = new Vector2(iconX, AmmoY + (CounterHeight / 2f));
        coin.rectTransform.anchoredPosition = new Vector2(iconX, GoldY + (CounterHeight / 2f));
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

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build()
    {
        AddCanvas(gameObject, 0);

        BuildBars();
        BuildLevel();
        BuildFocus();
        BuildCounters();
    }

    private void BuildBars()
    {
        staminaFill = CreateBar("Stamina", StaminaRect, StaminaShape, staminaColor);
        healthFill = CreateBar("Health", HealthRect, HealthShape, healthFull);
        experienceFill = CreateBar("Experience", ExperienceRect, ExperienceShape, experienceColor);

        staminaText = CreateBarText(staminaFill, 34f, 16f);
        healthText = CreateBarText(healthFill, 40f, 30f);
        experienceText = CreateBarText(experienceFill, 40f, 16f);
    }

    /*
     * Barra con fondo, relleno y reborde, los tres con la misma forma. Devuelve el relleno.
     */
    private SlantedBar CreateBar(string barName, Rect area, float[] shape, Color color)
    {
        RectTransform bar = CreateRect(barName, transform);
        Place(bar, BottomLeft, area.position, area.size);
        AddSlanted(bar, backgroundColor, shape);

        RectTransform fillRect = CreateRect("Fill", bar);
        Stretch(fillRect);
        SlantedBar fill = AddSlanted(fillRect, color, shape);

        RectTransform border = CreateRect("Border", bar);
        Stretch(border);
        AddSlanted(border, borderColor, shape, BorderThickness);
        return fill;
    }

    /*
     * Texto dentro de una barra, pegado a la izquierda. margin deja sitio a la inclinación.
     */
    private static TextMeshProUGUI CreateBarText(SlantedBar fill, float margin, float fontSize)
    {
        RectTransform label = CreateRect("Text", fill.transform.parent);
        Stretch(label);
        label.offsetMin = new Vector2(margin, 0f);
        return AddText(label, fontSize, TextAlignmentOptions.Left);
    }

    /*
     * Un rombo es un cuadrado girado 45 grados: su ancho es la diagonal del cuadrado. Se
     * dibuja después de las barras y tapa el reborde izquierdo de la de experiencia: así quedan
     * unidos.
     */
    private void BuildLevel()
    {
        float side = DiamondRadius * Mathf.Sqrt(2f);
        CreateDiamond("Diamond", side, diamondBorderColor);
        CreateDiamond("DiamondInside", side - (BorderThickness * 2f), diamondColor);

        // El texto va aparte para que no gire con el rombo
        RectTransform label = CreateRect("Level", transform);
        Place(label, BottomLeft, DiamondCenter, new Vector2(side, side));
        label.pivot = Center;
        levelText = AddText(label, 44f, TextAlignmentOptions.Center);
    }

    private void BuildCounters()
    {
        ammoText = CreateCounter("Ammo");
        goldText = CreateCounter("Gold");
        BuildBullet();

        // Moneda provisional: un círculo
        RectTransform icon = CreateRect("Coin", transform);
        Place(icon, BottomRight, Vector2.zero, new Vector2(CoinSize, CoinSize));
        icon.pivot = Center;
        coin = AddImage(icon, goldColor);
        coin.sprite = GetCircleSprite();
    }

    private TextMeshProUGUI CreateCounter(string counterName)
    {
        TextMeshProUGUI text = AddText(CreateRect(counterName, transform), 42f, TextAlignmentOptions.Left);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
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
        bulletIcon.pivot = Center;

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

    private void CreateDiamond(string diamondName, float side, Color color)
    {
        RectTransform diamond = CreateRect(diamondName, transform);
        Place(diamond, BottomLeft, DiamondCenter, new Vector2(side, side));
        diamond.pivot = Center;
        diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
        AddImage(diamond, color);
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
