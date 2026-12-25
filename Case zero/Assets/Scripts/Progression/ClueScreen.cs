using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ClueScreen
 *
 * Cartas para elegir una pista y botón para cambiarlas por oro. GameMenu la abre y la
 * cierra; aquí se dibujan y se avisa de lo que pulsa el jugador.
 *
 * Las cartas y el botón no responden al aparecer: el jugador puede venir disparando y elegiría sin
 * querer.
 */
public class ClueScreen : MonoBehaviour
{
    private class Card
    {
        public Button button;
        public Image stripe;
        public Image icon;
        public TextMeshProUGUI rarity;
        public TextMeshProUGUI value;
        public TextMeshProUGUI label;
        public TextMeshProUGUI preview;
    }

    private const float ReadyDelay = 0.5f;
    private const string IconFolder = "StatIcons/";
    private const float CardSpacing = 400f;
    private static readonly Vector2 CardSize = new Vector2(370f, 400f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);

    private static readonly string[] RarityNames = { "Común", "Rara", "Única", "Legendaria", "Reliquia" };
    private static readonly Color[] RarityColors =
    {
        new Color(0.75f, 0.75f, 0.78f), new Color(0.35f, 0.6f, 1f), new Color(0.75f, 0.4f, 1f),
        new Color(1f, 0.6f, 0.15f), new Color(1f, 0.25f, 0.25f)
    };

    private readonly List<Card> cards = new();
    private List<Clue> clues = new();
    private TextMeshProUGUI info;
    private Button rerollButton;
    private TextMeshProUGUI rerollText;
    private bool canReroll;
    private Action<Clue> onChosen;
    private float readyAt;
    private bool ready;

    // screen ya tiene el fondo y el título
    public static ClueScreen Create(RectTransform screen, Color cardColor, Action<Clue> onChosen, UnityAction onReroll)
    {
        ClueScreen clueScreen = screen.gameObject.AddComponent<ClueScreen>();
        clueScreen.onChosen = onChosen;
        clueScreen.Build(screen, cardColor, onReroll);
        return clueScreen;
    }

    public void SetClues(List<Clue> offered, PlayerStats player, string text)
    {
        clues = offered;
        info.text = text;
        ready = false;
        readyAt = Time.unscaledTime + ReadyDelay;

        // Sin oro suficiente se queda apagado, pero se lee cuánto falta
        canReroll = player.gold >= player.RerollCost;
        rerollButton.interactable = false;
        rerollText.text = $"Otras cartas: {player.RerollCost} de oro   (tienes {player.gold})";

        for (int i = 0; i < cards.Count; i++)
        {
            bool used = i < clues.Count;
            cards[i].button.gameObject.SetActive(used);
            cards[i].button.interactable = false;

            if (used)
                Fill(cards[i], clues[i], player);
        }
    }

    // El juego está en pausa: solo avanza el tiempo sin escalar
    private void Update()
    {
        if (ready || Time.unscaledTime < readyAt)
            return;

        ready = true;

        foreach (Card card in cards)
            card.button.interactable = true;

        rerollButton.interactable = canReroll;

        // Para poder elegir también con el teclado
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(cards[0].button.gameObject);
    }

    private static void Fill(Card card, Clue clue, PlayerStats player)
    {
        Color color = RarityColors[(int)clue.Rarity];
        card.stripe.color = color;
        card.rarity.text = RarityNames[(int)clue.Rarity];
        card.rarity.color = color;
        card.icon.sprite = Resources.Load<Sprite>(IconFolder + clue.Data.stat);
        card.value.text = clue.ValueText;
        card.label.text = clue.Data.label;
        card.preview.text = clue.GetPreview(player.GetStat(clue.Data.stat));
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color cardColor, UnityAction onReroll)
    {
        int count = SOProgression.Current.cluesOffered;

        for (int i = 0; i < count; i++)
            cards.Add(BuildCard(screen, i, CardSpacing * (i - ((count - 1) / 2f)), cardColor));

        RectTransform infoRect = CreateRect("Info", screen);
        Place(infoRect, Center, new Vector2(0f, -330f), new Vector2(1200f, 60f));
        info = AddText(infoRect, 32f, TextAlignmentOptions.Center);

        RectTransform rerollRect = CreateRect("Reroll", screen);
        Place(rerollRect, Center, new Vector2(0f, -410f), new Vector2(620f, 64f));
        rerollButton = AddButton(rerollRect, "", 28f, cardColor, onReroll);
        rerollText = rerollButton.GetComponentInChildren<TextMeshProUGUI>();
    }

    private Card BuildCard(RectTransform screen, int index, float x, Color cardColor)
    {
        RectTransform rect = CreateRect("Card" + (index + 1), screen);
        Place(rect, Center, new Vector2(x, -70f), CardSize);

        Card card = new Card { button = AddButton(rect, "", 27f, cardColor, () => onChosen(clues[index])) };

        RectTransform stripe = CreateRect("Stripe", rect);
        Place(stripe, TopCenter, Vector2.zero, new Vector2(CardSize.x, 10f));
        card.stripe = AddImage(stripe, Color.white);

        RectTransform icon = CreateRect("Icon", rect);
        Place(icon, TopCenter, new Vector2(0f, -90f), new Vector2(64f, 64f));
        card.icon = AddImage(icon, Color.white);

        card.rarity = AddLine(rect, "Rarity", -28f, 44f, 32f);
        card.value = AddLine(rect, "Value", -170f, 80f, 64f);
        card.label = AddLine(rect, "Label", -260f, 44f, 28f);
        card.preview = AddLine(rect, "Preview", -325f, 40f, 26f);
        return card;
    }

    private static TextMeshProUGUI AddLine(RectTransform card, string lineName, float y, float height, float fontSize)
    {
        RectTransform rect = CreateRect(lineName, card);
        Place(rect, TopCenter, new Vector2(0f, y), new Vector2(CardSize.x - 20f, height));
        return AddText(rect, fontSize, TextAlignmentOptions.Center);
    }
}
