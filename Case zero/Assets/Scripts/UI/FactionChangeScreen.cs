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
        MenuLayout.AddBottomButton(screen, "Back", Texts.Get("obsessionChoice.back"), false, buttonColor, onClose);
        return change;
    }

    public void Open(RunManager run)
    {
        int next = Mathf.Min(run.Obsession + 1, ObsessionInfo.Max);
        string bosses = FactionInfo.GetName(run.Faction);

        stayText.text = $"{Title(Texts.Get("obsessionChoice.stay", bosses))}\n<size=130%>{ObsessionInfo.GetTitle(next)}</size>\n\n" +
                        $"{Heading(Texts.Get("obsessionChoice.benefits"))}\n{ObsessionInfo.GetBenefits(next)}\n\n" +
                        $"{Heading(Texts.Get("obsessionChoice.drawbacks"))}\n{ObsessionInfo.GetDrawbacks(next)}\n{Texts.Get("obsessionChoice.nextBoss")}";

        string lost = run.Obsession > 0 ? Texts.Get("obsessionChoice.lost", ObsessionInfo.GetTitle(run.Obsession)) : Texts.Get("obsessionChoice.nothingLost");
        changeText.text = $"{Title(Texts.Get("obsessionChoice.change"))}\n\n{lost}\n{Texts.Get("obsessionChoice.firstBoss")}\n\n" +
                          $"<color=#A0A0AA>{Texts.Get("obsessionChoice.locked", bosses)}</color>";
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
