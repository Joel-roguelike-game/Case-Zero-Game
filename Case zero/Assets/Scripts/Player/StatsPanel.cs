using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static UIBuilder;

/*
 * StatsPanel
 *
 * Panel a la derecha con las estadísticas actuales del jugador. TAB lo saca y lo guarda;
 * guardado, solo se ve su pestaña.
 *
 * Para añadir una estadística basta con una línea más en Build y su icono en
 * Resources/StatIcons. Tiene su propio Canvas:
 * cuando se mueve o cambia un número, Unity no tiene que redibujar el resto del HUD.
 */
public class StatsPanel : MonoBehaviour
{
    // Por encima del HUD (0) y por debajo del texto de la sala (50)
    private const int SortingOrder = 1;

    // Medidas para una pantalla de 1920 x 1080; el Canvas las adapta al resto
    private const float Width = 480f;
    private const float RowHeight = 46f;
    private const float IconSize = 40f;
    private const float IconGap = 12f;
    private const string IconFolder = "StatIcons/";
    private const float Padding = 20f;
    private const float BorderThickness = 3f;
    private const float FontSize = 22f;
    private const float SlideTime = 0.2f;
    private static readonly Vector2 TabSize = new Vector2(44f, 130f);

    // Un poco por encima del centro: deja sitio a la munición y al focus
    private const float CenterOffset = 20f;

    private static readonly Color BackgroundColor = new Color(0f, 0f, 0f, 0.4f);
    private static readonly Color BorderColor = new Color(1f, 1f, 1f, 0.6f);

    private static readonly Vector2 MiddleRight = new Vector2(1f, 0.5f);
    private static readonly Vector2 MiddleLeft = new Vector2(0f, 0.5f);
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

    private class Row
    {
        public Func<float> getValue;
        public string prefix;
        public string suffix;
        public TextMeshProUGUI text;
        public float shown = float.NaN;
    }

    public bool IsOpen { get; private set; }

    private PlayerStats stats;
    private PlayerInputController input;
    private RectTransform panel;
    private TextMeshProUGUI tabText;
    private int shownKeyVersion = -1;
    private readonly List<Row> rows = new();

    public static StatsPanel Create(PlayerStats player)
    {
        StatsPanel statsPanel = new GameObject("StatsPanel").AddComponent<StatsPanel>();
        statsPanel.stats = player;
        statsPanel.input = player.GetComponent<PlayerInputController>();
        statsPanel.Build();
        return statsPanel;
    }

    private void LateUpdate()
    {
        if (stats == null)
            return;

        // En los menús los controles de juego están bloqueados, y TAB no hace nada
        if (input.StatsPressed)
            IsOpen = !IsOpen;

        if (shownKeyVersion != ControlBindings.Version)
        {
            shownKeyVersion = ControlBindings.Version;
            tabText.text = ControlBindings.GetKeyName(GameControl.Stats).ToUpper();
        }

        Slide();

        foreach (Row row in rows)
            UpdateRow(row);
    }

    // Guardado queda justo fuera de la pantalla; la pestaña sobresale por su izquierda
    private void Slide()
    {
        float target = IsOpen ? 0f : Width;
        float x = Mathf.MoveTowards(panel.anchoredPosition.x, target, Width / SlideTime * Time.unscaledDeltaTime);

        if (x != panel.anchoredPosition.x)
            panel.anchoredPosition = new Vector2(x, CenterOffset);
    }

    // Escribir un texto crea una cadena nueva: solo cuando el valor cambia
    private static void UpdateRow(Row row)
    {
        float value = row.getValue();

        if (value == row.shown)
            return;

        row.shown = value;
        row.text.text = $"{row.prefix}{value:0.##}{row.suffix}";
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build()
    {
        AddCanvas(gameObject, SortingOrder);
        panel = CreateRect("Panel", transform);

        AddRow("MeleeDamage", "Daño cuerpo a cuerpo", () => stats.caCDmg.Current);
        AddRow("RangedDamage", "Daño a distancia", () => stats.distDmg.Current);
        AddRow("CritChance", "Probabilidad de crítico", () => stats.critChance.Current, "", " %");
        AddRow("CritDamage", "Daño crítico", () => stats.critDamage.Current, "", " %");
        AddRow("MeleeSpeed", "Vel. de ataque CaC", () => stats.atkSpeedCaC.Current * 100f, "", " %");
        AddRow("RangedSpeed", "Vel. de ataque a distancia", () => stats.atkSpeedDist.Current * 100f, "", " %");
        AddRow("MoveSpeed", "Velocidad de movimiento", () => stats.moveSpeed.Current);
        AddRow("FocusGain", "Ganancia de focus", () => stats.focusGain.Current, "x");
        AddRow("StaminaRegen", "Regeneración de energía", () => stats.StaminaPerSecond, "", " /s");
        AddRow("ParryMultiplier", "Multiplicador de parry", () => stats.parryMultiplier.Current, "x");
        AddRow("StabilityMultiplier", "Mult. de rotura de estabilidad", () => stats.stabilityMultiplier.Current, "x");

        Place(panel, MiddleRight, new Vector2(Width, CenterOffset), new Vector2(Width, (rows.Count * RowHeight) + (Padding * 2f)));
        AddBackground(panel);
        BuildTab();
    }

    private void AddRow(string iconName, string label, Func<float> getValue, string prefix = "", string suffix = "")
    {
        RectTransform rect = CreateRect(label, panel);
        Place(rect, TopLeft, new Vector2(Padding, -Padding - (rows.Count * RowHeight)), new Vector2(Width - (Padding * 2f), RowHeight));

        TextMeshProUGUI labelText = AddText(rect, FontSize, TextAlignmentOptions.Left);
        labelText.text = label;
        labelText.margin = new Vector4(IconSize + IconGap, 0f, 0f, 0f);

        RectTransform icon = CreateRect("Icon", rect);
        Place(icon, MiddleLeft, Vector2.zero, new Vector2(IconSize, IconSize));
        AddImage(icon, Color.white).sprite = Resources.Load<Sprite>(IconFolder + iconName);

        RectTransform valueRect = CreateRect("Value", rect);
        Stretch(valueRect);

        rows.Add(new Row
        {
            getValue = getValue,
            prefix = prefix,
            suffix = suffix,
            text = AddText(valueRect, FontSize, TextAlignmentOptions.Right)
        });
    }

    private void BuildTab()
    {
        // Es hija del panel y se mueve con él, pero queda por fuera de su lado izquierdo
        RectTransform tab = CreateRect("Tab", panel);
        Place(tab, MiddleLeft, Vector2.zero, TabSize);
        tab.pivot = MiddleRight;
        AddBackground(tab);

        // Girado: su ancho es el alto de la pestaña
        RectTransform label = CreateRect("Text", tab);
        Place(label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TabSize.y, TabSize.x));
        label.localRotation = Quaternion.Euler(0f, 0f, 90f);
        tabText = AddText(label, 28f, TextAlignmentOptions.Center);
        FitInOneLine(tabText, 28f);
    }

    private static void AddBackground(RectTransform rect)
    {
        AddImage(rect, BackgroundColor);

        RectTransform border = CreateRect("Border", rect);
        Stretch(border);
        AddSlanted(border, BorderColor, new[] { 0f, 0f }, BorderThickness);
    }
}
