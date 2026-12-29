using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UIBuilder;

/*
 * FactionChangeScreen
 *
 * Tras cada jefe: seguir contra la misma facción o cambiar. La tarjeta de seguir es también el
 * aviso: dice lo que se gana y lo que se pierde antes de pulsarla. GameMenu la abre y la cierra, y
 * RunManager aplica lo elegido.
 */
public class FactionChangeScreen : MonoBehaviour
{
    private const float CardSpacing = 810f;
    private const float CardY = -20f;
    private static readonly Vector2 CardSize = new Vector2(780f, 620f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private TextMeshProUGUI stayText;
    private TextMeshProUGUI changeText;

    // onDecide recibe true con seguir. screen ya tiene el fondo y el título
    public static FactionChangeScreen Create(RectTransform screen, Color buttonColor, Action<bool> onDecide, UnityAction onClose)
    {
        FactionChangeScreen change = screen.gameObject.AddComponent<FactionChangeScreen>();
        change.stayText = AddCard(screen, "Stay", -0.5f, buttonColor, () => onDecide(true));
        change.changeText = AddCard(screen, "Change", 0.5f, buttonColor, () => onDecide(false));
        MenuLayout.AddBottomButton(screen, "Back", "Volver a la sala", false, buttonColor, onClose);
        return change;
    }

    public void Open(RunManager run)
    {
        int next = Mathf.Min(run.Obsession + 1, ObsessionInfo.Max);
        string faction = FactionInfo.GetName(run.Faction);

        stayText.text = $"{Title("Seguir: " + faction)}\n<size=130%>{ObsessionInfo.GetTitle(next)}</size>\n\n" +
                        $"{Heading("A tu favor")}\n{ObsessionInfo.GetBenefits(next)}\n\n" +
                        $"{Heading("En tu contra")}\n{ObsessionInfo.GetDrawbacks(next)}\n- El próximo jefe es el siguiente de la facción, más duro que el anterior.";

        string lost = run.Obsession > 0 ? $"- Pierdes la {ObsessionInfo.GetTitle(run.Obsession)} y todos sus efectos." : "- Sigues sin Obsesión.";
        changeText.text = $"{Title("Cambiar de facción")}\n\n{lost}\n- Vuelves a empezar por el primer jefe.\n\n" +
                          $"<color=#A0A0AA>Las demás facciones siguen bloqueadas. De momento hacen de ellas los {faction}.</color>";
    }

    private static string Title(string text) => $"<size=150%>{Heading(text)}</size>";

    private static string Heading(string text) => $"<color=#{ColorUtility.ToHtmlStringRGB(MenuLayout.AccentColor)}>{text}</color>";

    // side es -0,5 a la izquierda y 0,5 a la derecha
    private static TextMeshProUGUI AddCard(RectTransform screen, string cardName, float side, Color buttonColor, UnityAction onClick)
    {
        RectTransform rect = CreateRect(cardName, screen);
        Place(rect, Center, new Vector2(CardSpacing * side, CardY), CardSize);
        Button card = AddButton(rect, "", 26f, buttonColor, onClick);

        TextMeshProUGUI text = card.GetComponentInChildren<TextMeshProUGUI>();
        text.rectTransform.offsetMin = Vector2.one * 32f;
        text.rectTransform.offsetMax = Vector2.one * -32f;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = 26f;
        return text;
    }
}
