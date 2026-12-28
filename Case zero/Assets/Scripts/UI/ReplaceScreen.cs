using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ReplaceScreen
 *
 * Al coger o comprar un objeto con los 6 huecos llenos: a la izquierda el nuevo, a la derecha el que se
 * dejaría, y debajo los 6 para elegir. GameMenu la abre y le dice qué hacer con el hueco
 * elegido y adónde se vuelve al cerrarla.
 *
 * Los botones no responden al aparecer, como en las pistas: el jugador puede venir
 * disparando y elegiría sin querer.
 */
public class ReplaceScreen : MonoBehaviour
{
    private const float ReadyDelay = 0.5f;
    private const float ButtonSpacing = 255f;
    private const float PanelX = 360f;
    private static readonly Vector2 ButtonSize = new Vector2(240f, 120f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private readonly List<Button> buttons = new();
    private readonly List<Image> icons = new();
    private readonly List<TextMeshProUGUI> labels = new();
    private Button leaveButton;
    private ItemPanel newPanel;
    private ItemPanel oldPanel;

    private PlayerItems items;
    private Action<int> onChoose;
    private Action onClose;
    private float readyAt;
    private bool ready;

    // screen ya tiene el fondo y el título
    public static ReplaceScreen Create(RectTransform screen, Color buttonColor)
    {
        ReplaceScreen replace = screen.gameObject.AddComponent<ReplaceScreen>();
        replace.Build(screen, buttonColor);
        return replace;
    }

    public void Open(SOItem found, PlayerStats player, Action<int> choose, Action close)
    {
        onChoose = choose;
        onClose = close;
        items = player.Items;
        ready = false;
        readyAt = Time.unscaledTime + ReadyDelay;
        leaveButton.interactable = false;
        newPanel.Show(found);
        oldPanel.Show(items.Items[0]);

        for (int i = 0; i < buttons.Count; i++)
        {
            SOItem item = items.Items[i];
            buttons[i].interactable = false;
            icons[i].sprite = item.Icon;
            labels[i].text = RarityInfo.Paint(item.itemName, item.rarity);
        }
    }

    // El juego está en pausa: solo avanza el tiempo sin escalar
    private void Update()
    {
        oldPanel.Show(items.Items[GetPointedSlot()]);

        if (ready || Time.unscaledTime < readyAt)
            return;

        ready = true;
        leaveButton.interactable = true;

        foreach (Button button in buttons)
            button.interactable = true;

        // Para poder elegir también con el teclado
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
    }

    /*
     * El hueco bajo el ratón o, si no hay, el elegido con el teclado. Con ninguno, sigue el
     * que ya se veía.
     */
    private int GetPointedSlot()
    {
        int shown = 0;

        for (int i = 0; i < buttons.Count; i++)
        {
            RectTransform rect = (RectTransform)buttons[i].transform;

            if (Mouse.current != null && RectTransformUtility.RectangleContainsScreenPoint(rect, Mouse.current.position.ReadValue()))
                return i;

            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == buttons[i].gameObject)
                shown = i;
        }

        return shown;
    }

    private void Choose(int slot)
    {
        onChoose(slot);
        Close();
    }

    // Sin elegir ninguno, no cambia nada
    public void Close() => onClose();

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color buttonColor)
    {
        RectTransform title = (RectTransform)screen.Find("Title");
        title.anchoredPosition = new Vector2(0f, 440f);
        title.sizeDelta = new Vector2(1600f, 90f);
        title.GetComponent<TextMeshProUGUI>().fontSize = 60f;

        newPanel = CreatePanel(screen, "Nuevo", -PanelX);
        oldPanel = CreatePanel(screen, "Lo dejas en el suelo", PanelX);

        for (int i = 0; i < PlayerItems.MaxItems; i++)
            BuildButton(screen, i, buttonColor);

        RectTransform leave = CreateRect("Leave", screen);
        Place(leave, Center, new Vector2(0f, -330f), new Vector2(560f, 70f));
        leaveButton = AddButton(leave, "No cambiar ninguno", 30f, buttonColor, Close);
    }

    private static ItemPanel CreatePanel(RectTransform screen, string caption, float x)
    {
        RectTransform label = CreateRect("Caption", screen);
        Place(label, Center, new Vector2(x, 340f), new Vector2(ItemPanel.Width, 44f));
        AddText(label, 28f, TextAlignmentOptions.Center).text = caption;

        // Por arriba: los que no tienen pasiva son más bajos
        ItemPanel panel = ItemPanel.Create(screen);
        RectTransform rect = (RectTransform)panel.transform;
        Place(rect, Center, new Vector2(x, 310f), rect.sizeDelta);
        rect.pivot = new Vector2(0.5f, 1f);
        return panel;
    }

    private void BuildButton(RectTransform screen, int slot, Color buttonColor)
    {
        RectTransform rect = CreateRect("Slot" + (slot + 1), screen);
        Place(rect, Center, new Vector2(ButtonSpacing * (slot - ((PlayerItems.MaxItems - 1) / 2f)), -160f), ButtonSize);
        Button button = AddButton(rect, "", 22f, buttonColor, () => Choose(slot));
        buttons.Add(button);

        RectTransform icon = CreateRect("Icon", rect);
        Place(icon, new Vector2(0f, 0.5f), new Vector2(12f, 0f), Vector2.one * 56f);
        icons.Add(AddImage(icon, Color.white));

        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
        label.rectTransform.offsetMin = new Vector2(76f, 6f);
        label.rectTransform.offsetMax = new Vector2(-8f, -6f);
        labels.Add(label);
    }
}
