using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static UIBuilder;

/*
 * RunIcon
 *
 * Cuadrado con un número romano, debajo del objetivo de la sala. Con el ratón encima 1 s, y sin
 * atacar, se leen sus efectos. Hay dos, y los crea RunManager: el morado del Peligro, que no sale en
 * el I, y el rojo de la Obsesión, que no sale sin ella y se pone a la izquierda del otro.
 */
public class RunIcon : MonoBehaviour
{
    // La del panel de los objetos: por encima del texto de la sala y por debajo de los menús
    private const int SortingOrder = 55;
    private const float HoverTime = 1f;

    // El texto de la sala, de 3 líneas como mucho, acaba en 160
    private const float Right = 30f;
    private const float Top = 170f;
    private const float IconSize = 64f;
    private const float IconGap = 12f;
    private const float PanelWidth = 640f;
    private const float PanelMargin = 24f;
    private static readonly Color PanelColor = new Color(0.07f, 0.07f, 0.1f, 0.96f);

    // De dónde salen el nivel que toca, su número y su texto. Con nivel 0 no se ve
    private Func<int> getLevel;
    private Func<int, string> getNumber;
    private Func<int, string> getSummary;
    private Color color;

    // El que tiene a la derecha, o null
    private RunIcon neighbour;

    private WeaponHandler weapons;
    private RectTransform icon;
    private TextMeshProUGUI number;
    private RectTransform panel;
    private TextMeshProUGUI details;
    private int shownLevel;
    private int textVersion;
    private float hoverStart;

    // Para el comprobador
    public string Number => icon.gameObject.activeSelf ? number.text : "";
    public string Details => details.text;

    public static RunIcon CreateDanger(RunManager run)
    {
        return Create("DangerIcon", DangerInfo.MainColor, null, () => run.Danger > 1 ? run.Danger : 0, DangerInfo.GetRoman, DangerInfo.GetSummary);
    }

    public static RunIcon CreateObsession(RunManager run, RunIcon neighbour)
    {
        return Create("ObsessionIcon", ObsessionInfo.MainColor, neighbour, () => run.Obsession, ObsessionInfo.GetRoman, ObsessionInfo.GetSummary);
    }

    private static RunIcon Create(string name, Color color, RunIcon neighbour, Func<int> getLevel, Func<int, string> getNumber, Func<int, string> getSummary)
    {
        RunIcon hud = new GameObject(name).AddComponent<RunIcon>();
        hud.color = color;
        hud.neighbour = neighbour;
        hud.getLevel = getLevel;
        hud.getNumber = getNumber;
        hud.getSummary = getSummary;
        hud.weapons = GameObject.FindGameObjectWithTag("Player").GetComponent<WeaponHandler>();
        hud.Build();
        return hud;
    }

    private void LateUpdate()
    {
        int level = getLevel();

        if (level != shownLevel || textVersion != Texts.Version)
            Refresh(level);

        // Sin el de al lado, ocupa su sitio
        float shift = neighbour != null && neighbour.getLevel() > 0 ? IconSize + IconGap : 0f;
        icon.anchoredPosition = new Vector2(-Right - shift, -Top);

        // Tiempo real: la cámara lenta de un parry no debe alargar la espera
        if (!IsHovered())
            hoverStart = Time.unscaledTime;

        panel.gameObject.SetActive(Time.unscaledTime - hoverStart >= HoverTime);
    }

    private bool IsHovered()
    {
        return shownLevel > 0 && Mouse.current != null && GameMenu.Instance.Current == GameMenu.MenuScreen.None && !weapons.AttackHeld &&
               RectTransformUtility.RectangleContainsScreenPoint(icon, Mouse.current.position.ReadValue());
    }

    private void Refresh(int level)
    {
        shownLevel = level;
        textVersion = Texts.Version;
        icon.gameObject.SetActive(level > 0);
        number.text = level > 0 ? getNumber(level) : "";
        details.text = level > 0 ? getSummary(level) : "";

        // La altura, según lo que ocupa el texto
        float height = details.GetPreferredValues(details.text, PanelWidth - (PanelMargin * 2f), 0f).y;
        panel.sizeDelta = new Vector2(PanelWidth, height + (PanelMargin * 2f));
    }

    private void Build()
    {
        AddCanvas(gameObject, SortingOrder);

        icon = CreateRect("Icon", transform);
        Place(icon, Vector2.one, new Vector2(-Right, -Top), Vector2.one * IconSize);
        AddImage(icon, color);
        AddBorder(icon);

        RectTransform label = CreateRect("Number", icon);
        Stretch(label);
        number = AddText(label, 38f, TextAlignmentOptions.Center);

        panel = CreateRect("Panel", transform);
        Place(panel, Vector2.one, new Vector2(-Right, -Top - IconSize - IconGap), new Vector2(PanelWidth, 100f));
        SetRounded(AddImage(panel, PanelColor));
        AddBorder(panel).color = color;

        RectTransform text = CreateRect("Details", panel);
        Stretch(text);
        text.offsetMin = Vector2.one * PanelMargin;
        text.offsetMax = -Vector2.one * PanelMargin;
        details = AddText(text, 24f, TextAlignmentOptions.TopLeft);

        icon.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);
    }
}
