using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static UIBuilder;

/*
 * ObsessionHUD
 *
 * Cuadrado rojo con el número romano de la Obsesión, debajo del objetivo de la sala. Con el ratón
 * encima 1 s, y sin atacar, se leen sus efectos. Sin Obsesión no se ve.
 *
 * Lo crea RunManager.
 */
public class ObsessionHUD : MonoBehaviour
{
    // La del panel de los objetos: por encima del texto de la sala y por debajo de los menús
    private const int SortingOrder = 55;
    private const float HoverTime = 1f;

    // El texto de la sala, de 3 líneas como mucho, acaba en 160
    private const float Right = 30f;
    private const float Top = 170f;
    private const float IconSize = 64f;
    private const float PanelWidth = 640f;
    private const float PanelMargin = 24f;
    private static readonly Color PanelColor = new Color(0.07f, 0.07f, 0.1f, 0.96f);

    private RunManager run;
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

    public static ObsessionHUD Create(RunManager run)
    {
        ObsessionHUD hud = new GameObject("ObsessionHUD").AddComponent<ObsessionHUD>();
        hud.run = run;
        hud.weapons = GameObject.FindGameObjectWithTag("Player").GetComponent<WeaponHandler>();
        hud.Build();
        return hud;
    }

    private void LateUpdate()
    {
        if (run.Obsession != shownLevel || textVersion != Texts.Version)
            Refresh(run.Obsession);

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
        number.text = ObsessionInfo.GetRoman(level);
        details.text = ObsessionInfo.GetSummary(level);

        // La altura, según lo que ocupa el texto
        float height = details.GetPreferredValues(details.text, PanelWidth - (PanelMargin * 2f), 0f).y;
        panel.sizeDelta = new Vector2(PanelWidth, height + (PanelMargin * 2f));
    }

    private void Build()
    {
        AddCanvas(gameObject, SortingOrder);

        icon = CreateRect("Icon", transform);
        Place(icon, Vector2.one, new Vector2(-Right, -Top), Vector2.one * IconSize);
        AddImage(icon, ObsessionInfo.MainColor);
        AddBorder(icon);

        RectTransform label = CreateRect("Number", icon);
        Stretch(label);
        number = AddText(label, 38f, TextAlignmentOptions.Center);

        panel = CreateRect("Panel", transform);
        Place(panel, Vector2.one, new Vector2(-Right, -Top - IconSize - 12f), new Vector2(PanelWidth, 100f));
        SetRounded(AddImage(panel, PanelColor));
        AddBorder(panel).color = ObsessionInfo.MainColor;

        RectTransform text = CreateRect("Details", panel);
        Stretch(text);
        text.offsetMin = Vector2.one * PanelMargin;
        text.offsetMax = -Vector2.one * PanelMargin;
        details = AddText(text, 24f, TextAlignmentOptions.TopLeft);

        icon.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);
    }
}
