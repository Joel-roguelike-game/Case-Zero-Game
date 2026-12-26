using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UIBuilder;

/*
 * PassiveMeter
 *
 * Barra de la pasiva del personaje, encima de los huecos de objetos: su nombre a la
 * izquierda y las cargas a la derecha. La crea ItemsHUD. Los personajes sin medidor no la
 * muestran.
 */
public class PassiveMeter : MonoBehaviour
{
    private const float BarHeight = 16f;
    private const float Border = 3f;
    private const float TextHeight = 26f;
    private const float FontSize = 20f;

    // Más clara que el fondo de la partida: sobre ella se distingue hasta el negro de Blade
    private static readonly Color BackgroundColor = new Color(0.45f, 0.45f, 0.5f, 0.85f);

    private Image border;
    private Image fill;
    private TextMeshProUGUI label;
    private TextMeshProUGUI amount;

    // bottom: centro del borde de abajo de la barra, desde el borde de abajo de la pantalla
    public static PassiveMeter Create(Transform parent, Vector2 bottom, float width)
    {
        RectTransform rect = CreateRect("PassiveMeter", parent);
        Place(rect, new Vector2(0.5f, 0f), bottom, new Vector2(width, BarHeight + TextHeight));
        PassiveMeter meter = rect.gameObject.AddComponent<PassiveMeter>();
        meter.Build(width);
        return meter;
    }

    /*
     * Dibuja el medidor del jugador. Devuelve si tiene.
     */
    public bool Refresh(PlayerStats stats)
    {
        ClassMeter? current = stats.classPassive != null ? stats.classPassive.GetMeter(stats) : null;
        gameObject.SetActive(current.HasValue);

        if (!current.HasValue)
            return false;

        ClassMeter meter = current.Value;
        border.color = meter.color;
        fill.color = meter.color;
        fill.rectTransform.anchorMax = new Vector2(meter.max > 0f ? Mathf.Clamp01(meter.value / meter.max) : 0f, 1f);
        label.text = meter.name;
        label.color = meter.textColor;
        amount.color = meter.textColor;
        amount.enabled = meter.seconds != 0f;

        if (meter.seconds.HasValue)
            amount.SetText("{0} s", Mathf.Ceil(meter.seconds.Value));
        else
            amount.SetText("{0}/{1}", Mathf.Floor(meter.value), Mathf.Floor(meter.max));

        return true;
    }

    private void Build(float width)
    {
        RectTransform bar = CreateRect("Bar", transform);
        Place(bar, Vector2.zero, Vector2.zero, new Vector2(width, BarHeight));
        border = AddImage(bar, Color.white);

        RectTransform inside = CreateRect("Background", bar);
        Stretch(inside);
        inside.offsetMin = Vector2.one * Border;
        inside.offsetMax = -Vector2.one * Border;

        // Tapa el borde por dentro antes de poner el color de la barra
        AddImage(inside, new Color(0.1f, 0.1f, 0.12f));
        RectTransform empty = CreateRect("Empty", inside);
        Stretch(empty);
        AddImage(empty, BackgroundColor);

        RectTransform fillRect = CreateRect("Fill", inside);
        Stretch(fillRect);
        fill = AddImage(fillRect, Color.white);

        label = AddLabel("Name", Vector2.up, TextAlignmentOptions.Left, width);
        amount = AddLabel("Amount", Vector2.one, TextAlignmentOptions.Right, width);
    }

    private TextMeshProUGUI AddLabel(string labelName, Vector2 corner, TextAlignmentOptions alignment, float width)
    {
        RectTransform rect = CreateRect(labelName, transform);
        Place(rect, corner, Vector2.zero, new Vector2(width / 2f, TextHeight));
        return AddText(rect, FontSize, alignment);
    }
}
