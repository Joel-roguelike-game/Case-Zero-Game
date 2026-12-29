using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UIBuilder;

/*
 * FactionScreen
 *
 * Elección de la primera facción, al salir del lobby: "Aleatoria" y una tarjeta por facción.
 * Las que no están abiertas se ven apagadas y no se pueden pulsar. GameMenu la abre y la cierra;
 * quien empieza la run es RunManager.
 */
public static class FactionScreen
{
    private const int Columns = 3;
    private const float CardSpacing = 540f;
    private const float RowSpacing = 300f;
    private const float FirstRow = 160f;
    private const string LockedColor = "#7A7A85";
    private static readonly Vector2 CardSize = new Vector2(520f, 280f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // onChoose recibe null con "Aleatoria". screen ya tiene el fondo y el título
    public static void Build(RectTransform screen, Color buttonColor, Action<Faction?> onChoose, UnityAction onClose)
    {
        string bonus = $"Una facción al azar.\n\n+{RunManager.RandomFocusBonus * 100f:0.#} % de focus durante toda la run.";
        AddCard(screen, 0, "Aleatoria", bonus, true, buttonColor, () => onChoose(null));

        for (int i = 0; i < FactionInfo.Count; i++)
        {
            Faction faction = (Faction)i;
            bool open = FactionInfo.IsOpen(faction);
            string text = open ? "Te enfrentas a sus jefes en orden, cada uno más duro que el anterior." : "Bloqueada";
            AddCard(screen, i + 1, FactionInfo.GetName(faction), text, open, buttonColor, () => onChoose(faction));
        }

        MenuLayout.AddBottomButton(screen, "Back", "Volver al lobby", false, buttonColor, onClose);
    }

    private static void AddCard(RectTransform screen, int index, string title, string text, bool open, Color buttonColor, UnityAction onClick)
    {
        float x = CardSpacing * ((index % Columns) - ((Columns - 1) / 2f));
        float y = FirstRow - (RowSpacing * (index / Columns));
        string color = open ? "#" + ColorUtility.ToHtmlStringRGB(MenuLayout.AccentColor) : LockedColor;
        string body = open ? text : $"<color={LockedColor}>{text}</color>";

        RectTransform rect = CreateRect("Faction" + index, screen);
        Place(rect, Center, new Vector2(x, y), CardSize);
        Button card = AddButton(rect, $"<size=160%><color={color}>{title}</color></size>\n\n{body}", 27f, buttonColor, onClick);
        card.interactable = open;

        RectTransform label = (RectTransform)rect.Find("Text");
        label.offsetMin = Vector2.one * 24f;
        label.offsetMax = Vector2.one * -24f;
    }
}
