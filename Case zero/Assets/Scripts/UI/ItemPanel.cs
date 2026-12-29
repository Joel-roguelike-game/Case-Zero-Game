using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ItemPanel
 *
 * Datos de un objeto: nombre y rareza arriba, estadísticas a la izquierda y, si tiene
 * pasiva, un recuadro a la derecha que la explica. Lo usan ItemsHUD, la pausa y la pantalla
 * de cambiar un objeto.
 */
public class ItemPanel : MonoBehaviour
{
    public const float Width = 680f;

    private const float FullHeight = 300f;
    private const float Border = 4f;
    private const float Margin = 26f;
    private const float StatsTop = 78f;
    private const float LineHeight = 32f;
    private const float StatsWidth = 320f;

    // Separación con el ratón y con los bordes de la pantalla
    private const float MouseGap = 26f;
    private const float ScreenGap = 12f;

    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = Vector2.one;
    private static readonly Color BackgroundColor = new Color(0.07f, 0.07f, 0.1f, 0.96f);
    private static readonly Color PassiveColor = new Color(0.17f, 0.17f, 0.23f, 1f);

    public SOItem Shown { get; private set; }

    private RectTransform rect;
    private Image border;
    private TextMeshProUGUI nameText;
    private TextMeshProUGUI rarityText;
    private TextMeshProUGUI statsText;
    private RectTransform passiveBox;
    private TextMeshProUGUI passiveText;

    public static ItemPanel Create(Transform parent)
    {
        RectTransform rect = CreateRect("ItemPanel", parent);
        ItemPanel panel = rect.gameObject.AddComponent<ItemPanel>();
        panel.rect = rect;
        panel.Build();
        panel.Hide();
        return panel;
    }

    public void Hide()
    {
        Shown = null;
        gameObject.SetActive(false);
    }

    public void Show(SOItem item)
    {
        gameObject.SetActive(true);

        // La pasiva puede llevar datos que cambian, como el oro del Peluche de foca
        string passive = item.PassiveText;

        if (passiveText.text != passive)
            passiveText.text = passive;

        if (item == Shown)
            return;

        Shown = item;
        Color color = RarityInfo.GetColor(item.rarity);
        border.color = color;
        nameText.text = item.DisplayName;
        rarityText.text = RarityInfo.GetItemName(item.rarity);
        rarityText.color = color;
        statsText.text = item.StatsText;

        // Sin pasiva no hay recuadro, y el panel es más bajo
        bool hasPassive = passive != "";
        passiveBox.gameObject.SetActive(hasPassive);
        rect.sizeDelta = new Vector2(Width, hasPassive ? FullHeight : StatsTop + (item.stats.Count * LineHeight) + Margin);
    }

    /*
     * Junto al ratón, en el lado en el que quepa entero: por eso no sale siempre en el mismo
     * sitio.
     */
    public void ShowAt(SOItem item, Vector2 mouse)
    {
        Show(item);

        Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
        Vector2 screen = ((RectTransform)canvas.transform).rect.size;
        Vector2 point = mouse / canvas.scaleFactor;
        Vector2 size = rect.sizeDelta;

        float x = point.x + MouseGap;

        if (x + size.x > screen.x - ScreenGap)
            x = point.x - MouseGap - size.x;

        float y = Mathf.Min(point.y + MouseGap, screen.y - ScreenGap - size.y);
        Place(rect, Vector2.zero, new Vector2(Mathf.Max(ScreenGap, x), Mathf.Max(ScreenGap, y)), size);
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build()
    {
        border = AddImage(rect, Color.white);
        SetRounded(border);

        RectTransform inside = CreateRect("Inside", rect);
        Stretch(inside);
        inside.offsetMin = Vector2.one * Border;
        inside.offsetMax = -Vector2.one * Border;
        SetRounded(AddImage(inside, BackgroundColor));

        nameText = AddLabel("Name", TopLeft, new Vector2(Margin, -20f), new Vector2(430f, 44f), 32f, TextAlignmentOptions.Left);
        FitInOneLine(nameText, 32f);
        rarityText = AddLabel("Rarity", TopRight, new Vector2(-Margin, -20f), new Vector2(180f, 44f), 28f, TextAlignmentOptions.Right);
        statsText = AddLabel("Stats", TopLeft, new Vector2(Margin, -StatsTop), new Vector2(StatsWidth, 200f), 22f, TextAlignmentOptions.TopLeft);

        passiveBox = CreateRect("Passive", rect);
        Place(passiveBox, TopRight, new Vector2(-Margin, -StatsTop), new Vector2(Width - StatsWidth - (Margin * 2.5f), FullHeight - StatsTop - Margin));
        SetRounded(AddImage(passiveBox, PassiveColor));

        // Si el texto es largo, la letra encoge hasta que cabe
        RectTransform label = CreateRect("Text", passiveBox);
        Stretch(label);
        label.offsetMin = Vector2.one * 14f;
        label.offsetMax = Vector2.one * -14f;
        passiveText = AddText(label, 21f, TextAlignmentOptions.TopLeft);
        passiveText.enableAutoSizing = true;
        passiveText.fontSizeMin = 14f;
        passiveText.fontSizeMax = 21f;
    }

    private TextMeshProUGUI AddLabel(string labelName, Vector2 corner, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform label = CreateRect(labelName, rect);
        Place(label, corner, position, size);
        return AddText(label, fontSize, alignment);
    }
}
