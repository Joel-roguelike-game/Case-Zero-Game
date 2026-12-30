using TMPro;
using UnityEngine;

/*
 * EnemyBars
 *
 * Barras de vida y estabilidad sobre un enemigo, y su nivel:
 * - Vida: roja; dorada mientras la estabilidad está rota.
 * - Estabilidad: blanca y muy fina, justo debajo; gris mientras está rota.
 * - Nivel: en un cuadrado, a la izquierda de las dos.
 * - Reborde amarillo oscuro en la de vida mientras el enemigo está marcado por un parry.
 * Muestran el valor actual sobre el máximo. Aparecen al golpear al enemigo o hacerle
 * parry y se desvanecen cuando pasa visibleTime sin ninguna de las dos cosas, o al morir.
 *
 * EnemyCombat las crea con el primer golpe o parry. Van en un objeto hijo para seguir
 * activas mientras el enemigo muere.
 */
public class EnemyBars : MonoBehaviour
{
    [Header("Time")]
    public float visibleTime = 3f;
    public float fadeTime = 0.75f;

    [Header("Size")]
    public float width = 1.495f;
    public float healthHeight = 0.161f;
    public float stabilityHeight = 0.0575f;
    [Tooltip("Margen del fondo, separación entre barras y grosor del reborde de parry.")]
    public float border = 0.039f;
    [Tooltip("Distancia entre el borde superior del enemigo y las barras.")]
    public float offset = 0.3f;
    [Tooltip("Lado del cuadrado del nivel.")]
    public float levelSize = 0.42f;
    public float levelFontSize = 2.8f;

    [Header("Colors")]
    public Color healthColor = new Color(0.85f, 0.1f, 0.1f);
    public Color healthBrokenColor = new Color(1f, 0.78f, 0.15f);
    public Color stabilityColor = Color.white;
    public Color stabilityBrokenColor = new Color(0.5f, 0.5f, 0.5f);
    public Color parryColor = new Color(0.7f, 0.48f, 0f);
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.8f);

    // Por encima de los enemigos (80) y por debajo de los textos de daño (95)
    private const int SortingOrder = 90;

    private static Sprite barSprite;

    private EnemyStats stats;
    private EnemyHealth health;
    private EnemyCombat combat;
    private SpriteRenderer enemyRenderer;

    private SpriteRenderer background;
    private SpriteRenderer healthBar;
    private SpriteRenderer stabilityBar;
    private SpriteRenderer levelBackground;
    private TextMeshPro levelText;

    // Reborde de parry: cuatro tiras alrededor de la barra de vida
    private SpriteRenderer parryTop;
    private SpriteRenderer parryBottom;
    private SpriteRenderer parryLeft;
    private SpriteRenderer parryRight;

    private float fadeStart;

    /*
     * Crea las barras de un enemigo.
     */
    public static EnemyBars Create(EnemyStats enemy)
    {
        GameObject obj = new GameObject("EnemyBars");
        obj.transform.SetParent(enemy.transform, false);

        EnemyBars bars = obj.AddComponent<EnemyBars>();
        bars.stats = enemy;
        bars.health = enemy.GetComponent<EnemyHealth>();
        bars.combat = enemy.GetComponent<EnemyCombat>();
        bars.enemyRenderer = enemy.GetComponent<SpriteRenderer>();
        bars.background = bars.CreateBar("Background", SortingOrder);
        bars.healthBar = bars.CreateBar("Health", SortingOrder + 1);
        bars.stabilityBar = bars.CreateBar("Stability", SortingOrder + 1);
        bars.levelBackground = bars.CreateBar("LevelBackground", SortingOrder);
        bars.levelText = bars.CreateLevelText();
        bars.parryTop = bars.CreateBar("ParryTop", SortingOrder + 2);
        bars.parryBottom = bars.CreateBar("ParryBottom", SortingOrder + 2);
        bars.parryLeft = bars.CreateBar("ParryLeft", SortingOrder + 2);
        bars.parryRight = bars.CreateBar("ParryRight", SortingOrder + 2);
        return bars;
    }

    /*
     * Muestra las barras y reinicia su tiempo visible.
     */
    public void Show()
    {
        fadeStart = Time.time + visibleTime;
        levelText.text = $"{stats.level}";
    }

    private void LateUpdate()
    {
        // Al morir se desvanecen sin esperar
        if (health.isDead)
            fadeStart = Mathf.Min(fadeStart, Time.time);

        float alpha = 1f - Mathf.Clamp01((Time.time - fadeStart) / Mathf.Max(fadeTime, 0.01f));
        bool visible = alpha > 0f;

        background.enabled = visible;
        healthBar.enabled = visible;
        stabilityBar.enabled = visible;
        levelBackground.enabled = visible;
        levelText.gameObject.SetActive(visible);

        bool parried = visible && combat.IsParryAffected;
        parryTop.enabled = parried;
        parryBottom.enabled = parried;
        parryLeft.enabled = parried;
        parryRight.enabled = parried;

        if (!visible)
            return;

        FollowEnemy();
        UpdateBars(alpha);
    }

    /*
     * Coloca las barras sobre el enemigo, con el mismo tamaño sea cual sea su escala.
     */
    private void FollowEnemy()
    {
        Bounds bounds = enemyRenderer.bounds;
        transform.position = new Vector3(bounds.center.x, bounds.max.y + offset, 0f);
        transform.rotation = Quaternion.identity;

        Vector3 scale = stats.transform.lossyScale;
        transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f);
    }

    private void UpdateBars(float alpha)
    {
        // De abajo arriba: borde, estabilidad, separación, vida y borde
        float left = -width / 2f;
        float healthBottom = border + stabilityHeight + border;
        float totalHeight = healthBottom + healthHeight + border;

        Color currentHealthColor = stats.stabilityBroken ? healthBrokenColor : healthColor;
        Color currentStabilityColor = stats.stabilityBroken ? stabilityBrokenColor : stabilityColor;

        SetBar(background, left - border, 0f, width + (border * 2f), totalHeight, backgroundColor, alpha);
        SetBar(stabilityBar, left, border, width * Ratio(stats.currentStability, stats.baseStability), stabilityHeight, currentStabilityColor, alpha);
        SetBar(healthBar, left, healthBottom, width * Ratio(stats.currentHealth, stats.baseHealth), healthHeight, currentHealthColor, alpha);

        // Pegado al fondo de las barras y centrado con él en altura
        float levelLeft = left - border - levelSize;
        SetBar(levelBackground, levelLeft, (totalHeight - levelSize) / 2f, levelSize, levelSize, backgroundColor, alpha);
        levelText.transform.localPosition = new Vector3(levelLeft + (levelSize / 2f), totalHeight / 2f, 0f);
        levelText.alpha = alpha;

        // El reborde ocupa el margen del fondo, sin tapar la vida
        SetBar(parryTop, left - border, healthBottom + healthHeight, width + (border * 2f), border, parryColor, alpha);
        SetBar(parryBottom, left - border, healthBottom - border, width + (border * 2f), border, parryColor, alpha);
        SetBar(parryLeft, left - border, healthBottom, border, healthHeight, parryColor, alpha);
        SetBar(parryRight, left + width, healthBottom, border, healthHeight, parryColor, alpha);
    }

    private static float Ratio(float current, float max)
    {
        return max > 0f ? Mathf.Clamp01(current / max) : 0f;
    }

    /*
     * x e y son la esquina inferior izquierda: al vaciarse, la barra se recorta por la derecha.
     */
    private static void SetBar(SpriteRenderer bar, float x, float y, float barWidth, float height, Color color, float alpha)
    {
        bar.transform.localPosition = new Vector3(x, y, 0f);
        bar.transform.localScale = new Vector3(barWidth, height, 1f);
        color.a *= alpha;
        bar.color = color;
    }

    private SpriteRenderer CreateBar(string barName, int order)
    {
        GameObject obj = new GameObject(barName);
        obj.transform.SetParent(transform, false);

        SpriteRenderer bar = obj.AddComponent<SpriteRenderer>();
        bar.sprite = GetBarSprite();
        bar.sharedMaterial = AttackVisuals.GetMaterial(bar.sprite.texture);
        bar.sortingOrder = order;
        bar.enabled = false;
        return bar;
    }

    private TextMeshPro CreateLevelText()
    {
        GameObject obj = new GameObject("Level");
        obj.transform.SetParent(transform, false);

        TextMeshPro text = obj.AddComponent<TextMeshPro>();
        PixelFont.Apply(text);
        text.rectTransform.sizeDelta = new Vector2(levelSize, levelSize);
        text.fontSize = levelFontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = Color.white;
        text.sortingOrder = SortingOrder + 1;
        return text;
    }

    /*
     * Cuadrado blanco de 1 x 1 unidades con el origen en la esquina inferior izquierda.
     */
    private static Sprite GetBarSprite()
    {
        if (barSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            Rect rect = new Rect(0f, 0f, texture.width, texture.height);
            barSprite = Sprite.Create(texture, rect, Vector2.zero, texture.width);
        }

        return barSprite;
    }
}
