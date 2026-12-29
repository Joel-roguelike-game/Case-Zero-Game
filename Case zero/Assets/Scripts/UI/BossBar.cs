using TMPro;
using UnityEngine;
using static UIBuilder;

/*
 * BossBar
 *
 * Barra del jefe, arriba a la izquierda: nivel en un rombo con pinchos, nombre, vida y
 * estabilidad debajo. Las marcas blancas de la vida son sus umbrales; las superadas se
 * apagan.
 *
 * La vida usa los colores de EnemyBars: dorada con la estabilidad rota, y reborde amarillo
 * si está marcado por un parry. En celeste, el jefe no recibe daño.
 *
 * La crea Boss y desaparece con él.
 */
public class BossBar : MonoBehaviour
{
    public Color healthColor = new Color(0.8f, 0.1f, 0.1f);
    public Color healthBrokenColor = new Color(1f, 0.78f, 0.15f);
    public Color invulnerableColor = new Color(0.6f, 0.95f, 1f);
    public Color stabilityColor = Color.white;
    public Color stabilityBrokenColor = new Color(0.5f, 0.5f, 0.5f);
    public Color parryColor = new Color(0.9f, 0.65f, 0f);
    public Color diamondColor = new Color(0.1f, 0.1f, 0.14f);
    public Color diamondBorderColor = new Color(0.8f, 0.8f, 0.85f);
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.7f);

    // Medidas para 1920 x 1080, desde la esquina superior izquierda: y es negativa
    private const float DiamondRadius = 65f;
    private const float BorderThickness = 3f;
    private static readonly Vector2 DiamondCenter = new Vector2(140f, -140f);
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

    // Las dos siguen el lado inferior derecho del rombo, como la experiencia del jugador
    private static readonly Rect HealthRect = new Rect(161f, -144f, 1080f, 40f);
    private static readonly Rect StabilityRect = new Rect(143f, -190f, 1052f, 12f);
    private static readonly float[] HealthShape = { 0f, 40f };
    private static readonly float[] StabilityShape = { 0f, 12f };
    private const float GateWidth = 5f;

    private Boss boss;
    private EnemyCombat combat;
    private SlantedBar health;
    private SlantedBar healthBorder;
    private SlantedBar stability;
    private TextMeshProUGUI levelText;
    private TextMeshProUGUI nameText;
    private int textVersion = -1;
    private readonly SlantedBar[] gates = new SlantedBar[Boss.Gates.Length];

    public static BossBar Create(Boss boss)
    {
        BossBar bar = new GameObject("BossBar").AddComponent<BossBar>();
        bar.boss = boss;
        bar.combat = boss.GetComponent<EnemyCombat>();
        bar.Build();
        return bar;
    }

    private void LateUpdate()
    {
        // Destruido al cambiar de sala, o muerto
        if (boss == null || boss.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        EnemyStats stats = boss.Stats;
        health.Ratio = Mathf.Clamp01(stats.currentHealth / stats.baseHealth);
        health.color = GetHealthColor(stats);
        healthBorder.color = combat.IsParryAffected ? parryColor : Color.white;
        stability.Ratio = Mathf.Clamp01(stats.currentStability / stats.baseStability);
        stability.color = stats.stabilityBroken ? stabilityBrokenColor : stabilityColor;
        levelText.SetText("{0}", stats.level);

        if (textVersion != Texts.Version)
        {
            textVersion = Texts.Version;
            nameText.text = boss.DisplayName;
        }

        for (int i = 0; i < gates.Length; i++)
            gates[i].color = new Color(1f, 1f, 1f, i < boss.Phase ? 0.25f : 1f);
    }

    private Color GetHealthColor(EnemyStats stats)
    {
        if (boss.IsInvulnerable)
            return invulnerableColor;

        return stats.stabilityBroken ? healthBrokenColor : healthColor;
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build()
    {
        AddCanvas(gameObject, 0);

        // Los pinchos son las esquinas de un cuadrado sin girar, detrás del rombo
        float side = DiamondRadius * Mathf.Sqrt(2f);
        CreateSquare(transform, "Spikes", TopLeft, DiamondCenter, side, 0f, diamondBorderColor);
        CreateSquare(transform, "SpikesInside", TopLeft, DiamondCenter, side - (BorderThickness * 2f), 0f, diamondColor);

        stability = CreateSlantedBar(transform, "Stability", TopLeft, StabilityRect, StabilityShape, stabilityColor, backgroundColor);
        health = CreateSlantedBar(transform, "Health", TopLeft, HealthRect, HealthShape, healthColor, backgroundColor);
        healthBorder = health.transform.parent.Find("Border").GetComponent<SlantedBar>();
        BuildGates();

        CreateSquare(transform, "Diamond", TopLeft, DiamondCenter, side, 45f, diamondBorderColor);
        CreateSquare(transform, "DiamondInside", TopLeft, DiamondCenter, side - (BorderThickness * 2f), 45f, diamondColor);

        RectTransform level = CreateRect("Level", transform);
        Place(level, TopLeft, DiamondCenter, new Vector2(side, side));
        level.pivot = new Vector2(0.5f, 0.5f);
        levelText = AddText(level, 44f, TextAlignmentOptions.Center);

        RectTransform bossName = CreateRect("Name", transform);
        Place(bossName, TopLeft, new Vector2(230f, -84f), new Vector2(1000f, 52f));
        nameText = AddText(bossName, 40f, TextAlignmentOptions.Left);
    }

    /*
     * Cada marca tiene la inclinación de la barra: así coincide con el borde del relleno
     * cuando la vida llega justo al umbral.
     */
    private void BuildGates()
    {
        float slant = HealthShape[1];
        float length = HealthRect.width - slant;

        for (int i = 0; i < gates.Length; i++)
        {
            RectTransform gate = CreateRect("Gate" + (i + 1), health.transform.parent);
            float x = (length * Boss.Gates[i]) - (GateWidth / 2f);
            Place(gate, Vector2.zero, new Vector2(x, 0f), new Vector2(GateWidth + slant, HealthRect.height));
            gates[i] = AddSlanted(gate, Color.white, HealthShape);
        }
    }
}
