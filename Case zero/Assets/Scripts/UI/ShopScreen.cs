using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ShopScreen
 *
 * Tienda del vendedor: tres objetos arriba y, debajo, munición y pistas. GameMenu la abre y
 * la cierra; los precios y las compras son de Vendor. Al poner el ratón sobre un objeto
 * sale el mismo panel que en el suelo y en la pausa (ItemPanel).
 *
 * Al abrirse ignora las compras un instante: tras elegir una pista, el botón aparece justo
 * debajo del ratón, y un doble clic compraría otra.
 */
public class ShopScreen : MonoBehaviour
{
    private const float ReadyDelay = 0.3f;
    private const float CardSpacing = 400f;
    private static readonly Vector2 CardSize = new Vector2(380f, 260f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private class Card
    {
        public Button button;
        public Image icon;
        public TextMeshProUGUI text;
    }

    private readonly List<Card> cards = new();
    private Vendor vendor;
    private TextMeshProUGUI info;
    private Button ammoButton;
    private TextMeshProUGUI ammoText;
    private Button clueButton;
    private TextMeshProUGUI clueText;
    private ItemPanel panel;
    private float readyAt;

    // El juego está en pausa: solo avanza el tiempo sin escalar
    private bool IsReady => Time.unscaledTime >= readyAt;

    // screen ya tiene el fondo y el título
    public static ShopScreen Create(RectTransform screen, Color buttonColor, UnityAction onClose)
    {
        ShopScreen shop = screen.gameObject.AddComponent<ShopScreen>();
        shop.Build(screen, buttonColor, onClose);
        return shop;
    }

    public void Open(Vendor opened)
    {
        vendor = opened;
        readyAt = Time.unscaledTime + ReadyDelay;
        panel.Hide();
        Refresh();
    }

    private void Refresh()
    {
        PlayerStats player = vendor.Customer;
        int max = player.weaponRanged.maxAmmo;
        info.text = $"Oro: {player.gold}      Munición: {player.currentAmmo} / {max}";
        ammoButton.interactable = vendor.CanBuyAmmo;

        // Apagado también se lee el precio, para saber cuánto falta
        ammoText.text = vendor.AmmoAmount == 0
            ? "Munición llena"
            : $"Comprar munición: +{vendor.AmmoAmount} por {vendor.AmmoPrice} de oro";

        clueButton.interactable = vendor.CanBuyClue;
        clueText.text = $"Comprar una pista: {vendor.CluePrice} de oro";

        for (int i = 0; i < cards.Count; i++)
        {
            // Si el jugador ya tiene casi todos, puede ofrecer menos de tres
            bool used = i < vendor.Offers.Count;
            cards[i].button.gameObject.SetActive(used);

            if (used)
                RefreshCard(cards[i], vendor.Offers[i]);
        }
    }

    private void RefreshCard(Card card, Vendor.Offer offer)
    {
        SOItem item = offer.item;
        card.button.interactable = vendor.CanBuyItem(offer);
        card.icon.sprite = item.Icon;
        card.icon.color = offer.isSold ? new Color(1f, 1f, 1f, 0.3f) : Color.white;

        string price = offer.isSold ? "Vendido" : vendor.Customer.Items.Has(item) ? "Ya lo llevas" : $"{offer.Price} de oro";
        card.text.text = $"{RarityInfo.Paint(item.itemName, item.rarity)}\n<size=80%>{RarityInfo.GetItemName(item.rarity)}</size>\n{price}";
    }

    private void Update()
    {
        if (vendor == null || Mouse.current == null)
            return;

        Vector2 mouse = Mouse.current.position.ReadValue();
        SOItem item = GetHovered(mouse);

        if (item != null)
            panel.ShowAt(item, mouse);
        else if (panel.Shown != null)
            panel.Hide();
    }

    // Se mira el rectángulo y no el botón: apagado, por falta de oro, también se puede consultar
    private SOItem GetHovered(Vector2 mouse)
    {
        for (int i = 0; i < vendor.Offers.Count; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)cards[i].button.transform, mouse))
                return vendor.Offers[i].item;

        return null;
    }

    private void BuyAmmo()
    {
        if (!IsReady)
            return;

        vendor.BuyAmmo();
        Refresh();
    }

    // Se cambia a las cartas. Al volver, Open() actualiza el oro y el precio
    private void BuyClue()
    {
        if (IsReady)
            vendor.BuyClue();
    }

    // Con los huecos llenos se cambia a ReplaceScreen, que vuelve aquí al cerrarse
    private void BuyItem(int index)
    {
        if (!IsReady)
            return;

        vendor.BuyItem(vendor.Offers[index]);
        Refresh();
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color buttonColor, UnityAction onClose)
    {
        ((RectTransform)screen.Find("Title")).anchoredPosition = new Vector2(0f, 430f);

        RectTransform infoRect = CreateRect("Info", screen);
        Place(infoRect, Center, new Vector2(0f, 335f), new Vector2(1000f, 50f));
        info = AddText(infoRect, 32f, TextAlignmentOptions.Center);

        ammoButton = CreateButton(screen, "Ammo", -50f, buttonColor, BuyAmmo);
        ammoText = ammoButton.GetComponentInChildren<TextMeshProUGUI>();

        clueButton = CreateButton(screen, "Clue", -150f, buttonColor, BuyClue);
        clueText = clueButton.GetComponentInChildren<TextMeshProUGUI>();

        Button close = CreateButton(screen, "Back", -260f, buttonColor, onClose);
        close.GetComponentInChildren<TextMeshProUGUI>().text = "Volver";

        for (int i = 0; i < Vendor.MaxOffers; i++)
            BuildCard(screen, i, buttonColor);

        // El último, para que se dibuje encima de todo
        panel = ItemPanel.Create(screen);
    }

    private void BuildCard(RectTransform screen, int index, Color buttonColor)
    {
        RectTransform rect = CreateRect("Item" + (index + 1), screen);
        Place(rect, Center, new Vector2(CardSpacing * (index - ((Vendor.MaxOffers - 1) / 2f)), 165f), CardSize);
        Card card = new Card { button = AddButton(rect, "", 30f, buttonColor, () => BuyItem(index)) };

        RectTransform icon = CreateRect("Icon", rect);
        Place(icon, new Vector2(0.5f, 1f), new Vector2(0f, -16f), Vector2.one * 84f);
        card.icon = AddImage(icon, Color.white);

        card.text = card.button.GetComponentInChildren<TextMeshProUGUI>();
        card.text.rectTransform.offsetMin = new Vector2(12f, 10f);
        card.text.rectTransform.offsetMax = new Vector2(-12f, -108f);

        // Un nombre largo encoge la letra en vez de salirse
        card.text.enableAutoSizing = true;
        card.text.fontSizeMin = 16f;
        card.text.fontSizeMax = 30f;
        cards.Add(card);
    }

    private static Button CreateButton(RectTransform screen, string buttonName, float y, Color color, UnityAction onClick)
    {
        RectTransform rect = CreateRect(buttonName, screen);
        Place(rect, Center, new Vector2(0f, y), new Vector2(760f, 80f));
        return AddButton(rect, "", 32f, color, onClick);
    }
}
