using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UIBuilder;

/*
 * DangerScreen
 *
 * Elección del Peligro, en el tablón de la sala inicial: una tarjeta por cada uno, con la medalla que
 * da. Los que el personaje no ha desbloqueado se ven apagados y dicen qué medalla les falta. GameMenu
 * la abre y la cierra, y RunManager guarda lo elegido.
 */
public class DangerScreen : MonoBehaviour
{
    private const float Gap = 20f;
    private const float CardY = -25f;
    private const float CardHeight = 620f;
    private const float Padding = 20f;
    private const float IconTop = 96f;
    private const float TextTop = 210f;
    private const float LockedAlpha = 0.3f;
    private const string LockedColor = "#7A7A85";
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);

    // El tamaño del dibujo multiplicado por 4
    private static readonly Vector2 IconSize = new Vector2(120f, 88f);

    private class Card
    {
        public Button button;
        public TextMeshProUGUI title;
        public TextMeshProUGUI text;
        public Image medal;
    }

    private Card[] cards;

    // onChoose recibe de 1 a DangerInfo.Max. screen ya tiene el fondo y el título
    public static DangerScreen Create(RectTransform screen, Color buttonColor, UnityAction<int> onChoose, UnityAction onClose)
    {
        DangerScreen danger = screen.gameObject.AddComponent<DangerScreen>();
        danger.cards = new Card[DangerInfo.Max];

        for (int i = 0; i < danger.cards.Length; i++)
        {
            int level = i + 1;
            danger.cards[i] = AddCard(screen, i, buttonColor, () => onChoose(level));
        }

        MenuLayout.AddBottomButton(screen, "Back", Texts.Get("danger.back"), false, buttonColor, onClose);
        return danger;
    }

    // current es el ya elegido. 0 si no hay ninguno
    public void Open(SOPlayerClass playerClass, int current)
    {
        int unlocked = DangerInfo.GetUnlocked(Medals.Get(playerClass));

        for (int i = 0; i < cards.Length; i++)
        {
            int danger = i + 1;
            bool open = danger <= unlocked;
            Card card = cards[i];
            card.button.interactable = open;
            card.medal.color = new Color(1f, 1f, 1f, open ? 1f : LockedAlpha);
            card.title.text = Paint(DangerInfo.GetTitle(danger), open);

            string text = DangerInfo.GetEffects(danger) + "\n\n";

            if (!open)
                text += Texts.Get("danger.locked", Medals.GetName(DangerInfo.GetMedal(danger - 1)), playerClass.DisplayName);
            else if (danger == current)
                text += Paint(Texts.Get("danger.chosen"), true);

            card.text.text = open ? text : $"<color={LockedColor}>{text}</color>";
        }
    }

    private static string Paint(string text, bool open)
    {
        string color = open ? "#" + ColorUtility.ToHtmlStringRGB(MenuLayout.AccentColor) : LockedColor;
        return $"<color={color}>{text}</color>";
    }

    private static Card AddCard(RectTransform screen, int index, Color buttonColor, UnityAction onClick)
    {
        float width = ((MenuLayout.HalfWidth * 2f) - (Gap * (DangerInfo.Max - 1))) / DangerInfo.Max;
        float x = (width + Gap) * (index - ((DangerInfo.Max - 1) / 2f));
        RectTransform rect = CreateRect("Danger" + (index + 1), screen);
        Place(rect, Center, new Vector2(x, CardY), new Vector2(width, CardHeight));
        Card card = new Card { button = AddButton(rect, "", 26f, buttonColor, onClick) };

        card.text = card.button.GetComponentInChildren<TextMeshProUGUI>();
        card.text.rectTransform.offsetMin = Vector2.one * Padding;
        card.text.rectTransform.offsetMax = new Vector2(-Padding, -TextTop);
        card.text.alignment = TextAlignmentOptions.TopLeft;
        card.text.enableAutoSizing = true;
        card.text.fontSizeMin = 16f;
        card.text.fontSizeMax = 26f;

        RectTransform title = CreateRect("Title", rect);
        Place(title, TopCenter, new Vector2(0f, -24f), new Vector2(width - (Padding * 2f), 56f));
        card.title = AddText(title, 40f, TextAlignmentOptions.Center);
        FitInOneLine(card.title, 40f);

        card.medal = Medals.AddIcon(rect, TopCenter, new Vector2(0f, -IconTop), IconSize);
        card.medal.sprite = Medals.GetSprite(DangerInfo.GetMedal(index + 1));
        card.medal.raycastTarget = false;
        return card;
    }
}
