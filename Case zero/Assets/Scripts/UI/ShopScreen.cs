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
 * Tienda del vendedor: pista y munición arriba y, debajo, tres objetos de menor a mayor
 * rareza. GameMenu la abre y la cierra; los precios y las compras son de Vendor. Al poner el
 * ratón sobre un objeto sale el mismo panel que en el suelo y en la pausa (ItemPanel).
 *
 * Al abrirse ignora las compras un instante: tras elegir una pista, el botón aparece justo
 * debajo del ratón, y un doble clic compraría otra.
 */
public class ShopScreen : MonoBehaviour
{
    private const float ReadyDelay = 0.3f;

    // Dos arriba y tres abajo, con el mismo ancho en total
    private const float OfferX = 410f;
    private const float OfferY = 260f;
    private static readonly Vector2 OfferSize = new Vector2(780f, 84f);
    private const float CardSpacing = 540f;
    private const float CardY = -5f;
    private static readonly Vector2 CardSize = new Vector2(520f, 360f);

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Color GoldColor = new Color(0.95f, 0.75f, 0.2f);
    private static readonly Color NextColor = new Color(0.72f, 0.72f, 0.78f);

    // Munición o pista: qué se compra a la izquierda, y a la derecha el precio y el siguiente
    private class PriceButton
    {
        public Button button;
        public TextMeshProUGUI label;
        public TextMeshProUGUI price;
        public TextMeshProUGUI nextPrice;
    }

    private class Card
    {
        public Button button;
        public Image border;
        public Image icon;
        public TextMeshProUGUI itemName;
        public TextMeshProUGUI rarity;
        public TextMeshProUGUI price;
        public GameObject coin;
    }

    private readonly List<Card> cards = new();
    private Vendor vendor;
    private PriceButton clue;
    private PriceButton ammo;

    // La bala y el paréntesis que siguen a la cantidad. Con la munición llena no hay
    private GameObject ammoIcon;
    private GameObject ammoEnd;
    private TextMeshProUGUI goldText;
    private TextMeshProUGUI ammoText;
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
        goldText.text = player.gold.ToString();
        ammoText.text = $"{player.currentAmmo} / {player.weaponRanged.maxAmmo}";

        // Apagados también se lee el precio, para saber cuánto falta
        clue.button.interactable = vendor.CanBuyClue;
        clue.price.text = vendor.CluePrice.ToString();
        clue.nextPrice.text = $"( -> {vendor.NextCluePrice}";

        bool isFull = vendor.AmmoAmount == 0;
        ammo.button.interactable = vendor.CanBuyAmmo;
        ammo.label.text = isFull ? Texts.Get("shop.ammoFull") : $"{Texts.Get("shop.buyAmmo")} ({vendor.AmmoAmount}";
        ammoIcon.SetActive(!isFull);
        ammoEnd.SetActive(!isFull);
        ammo.price.text = vendor.AmmoPrice.ToString();
        ammo.nextPrice.text = $"( -> {vendor.NextAmmoPrice}";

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
        bool isOwned = vendor.Customer.Items.Has(item);
        Color color = RarityInfo.GetColor(item.rarity);

        card.button.interactable = vendor.CanBuyItem(offer);
        card.border.color = offer.isSold ? MenuLayout.LineColor : color;
        card.icon.sprite = item.Icon;
        card.icon.color = offer.isSold ? new Color(1f, 1f, 1f, 0.3f) : Color.white;
        card.itemName.text = item.DisplayName;
        card.itemName.color = color;
        card.rarity.text = RarityInfo.GetItemName(item.rarity);

        bool hasPrice = !offer.isSold && !isOwned;
        card.price.text = hasPrice ? offer.Price.ToString() : offer.isSold ? Texts.Get("shop.sold") : Texts.Get("shop.owned");
        card.price.color = hasPrice ? GoldColor : NextColor;
        card.coin.SetActive(hasPrice);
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
        clue = BuildPriceButton(screen, "Clue", -OfferX, buttonColor, BuyClue);
        clue.label.text = Texts.Get("shop.buyClue");

        ammo = BuildPriceButton(screen, "Ammo", OfferX, buttonColor, BuyAmmo);
        Transform ammoRow = ammo.label.transform.parent;
        ammoIcon = AddRowIcon(ammoRow, AmmoVisuals.GetBulletIcon(), 38f).gameObject;
        ammoEnd = AddRowText(ammoRow, "End", 32f).gameObject;
        ammoEnd.GetComponent<TextMeshProUGUI>().text = ")";

        for (int i = 0; i < Vendor.MaxOffers; i++)
            BuildCard(screen, i, buttonColor);

        MenuLayout.AddBottomButton(screen, "Back", Texts.Get("menu.back"), false, buttonColor, onClose);

        // Lo que tiene el jugador, enfrente del botón de volver
        RectTransform wallet = AddRow(screen, "Wallet", TextAnchor.MiddleRight);
        Place(wallet, Center, new Vector2(450f, MenuLayout.BottomButtonY), new Vector2(700f, 70f));
        goldText = AddRowText(wallet, "Gold", 40f);
        goldText.color = GoldColor;
        AddRowIcon(wallet, AmmoVisuals.GetCoinIcon(), 36f);
        AddRowSpace(wallet, 36f);
        ammoText = AddRowText(wallet, "AmmoLeft", 40f);
        AddRowIcon(wallet, AmmoVisuals.GetBulletIcon(), 40f);

        // El último, para que se dibuje encima de todo
        panel = ItemPanel.Create(screen);
    }

    private static PriceButton BuildPriceButton(RectTransform screen, string buttonName, float x, Color color, UnityAction onClick)
    {
        RectTransform rect = CreateRect(buttonName, screen);
        Place(rect, Center, new Vector2(x, OfferY), OfferSize);
        PriceButton result = new PriceButton { button = AddButton(rect, "", 32f, color, onClick) };

        RectTransform left = AddButtonRow(rect, "Offer", TextAnchor.MiddleLeft);
        result.label = AddRowText(left, "Label", 32f);

        RectTransform right = AddButtonRow(rect, "Price", TextAnchor.MiddleRight);
        result.price = AddRowText(right, "Now", 36f);
        result.price.color = GoldColor;
        AddRowIcon(right, AmmoVisuals.GetCoinIcon(), 32f);
        result.nextPrice = AddRowText(right, "Next", 24f);
        result.nextPrice.color = NextColor;
        AddRowIcon(right, AmmoVisuals.GetCoinIcon(), 20f);
        TextMeshProUGUI end = AddRowText(right, "End", 24f);
        end.color = NextColor;
        end.text = ")";
        return result;
    }

    // Ocupa el botón entero, con margen a los lados
    private static RectTransform AddButtonRow(RectTransform button, string rowName, TextAnchor alignment)
    {
        RectTransform row = AddRow(button, rowName, alignment);
        Stretch(row);
        row.offsetMin = new Vector2(24f, 0f);
        row.offsetMax = new Vector2(-24f, 0f);
        return row;
    }

    private void BuildCard(RectTransform screen, int index, Color buttonColor)
    {
        RectTransform rect = CreateRect("Item" + (index + 1), screen);
        Place(rect, Center, new Vector2(CardSpacing * (index - ((Vendor.MaxOffers - 1) / 2f)), CardY), CardSize);
        Card card = new Card { button = AddButton(rect, "", 30f, buttonColor, () => BuyItem(index)) };
        card.border = rect.Find("Border").GetComponent<Image>();

        RectTransform icon = CreateRect("Icon", rect);
        PlaceFromTop(icon, 28f, new Vector2(120f, 120f));
        card.icon = AddImage(icon, Color.white);

        // Un nombre largo encoge la letra en vez de salirse
        card.itemName = AddCardText(rect, "Name", 164f, 48f, 38f);
        FitInOneLine(card.itemName, 38f);
        card.rarity = AddCardText(rect, "Rarity", 212f, 36f, 26f);
        card.rarity.color = NextColor;

        RectTransform row = AddRow(rect, "Price", TextAnchor.MiddleCenter);
        PlaceFromTop(row, 276f, new Vector2(CardSize.x - 40f, 56f));
        card.price = AddRowText(row, "Now", 40f);
        card.coin = AddRowIcon(row, AmmoVisuals.GetCoinIcon(), 36f).gameObject;
        cards.Add(card);
    }

    private static TextMeshProUGUI AddCardText(RectTransform card, string textName, float top, float height, float fontSize)
    {
        RectTransform rect = CreateRect(textName, card);
        PlaceFromTop(rect, top, new Vector2(CardSize.x - 40f, height));
        return AddText(rect, fontSize, TextAlignmentOptions.Center);
    }

    private static void PlaceFromTop(RectTransform rect, float top, Vector2 size)
    {
        Place(rect, new Vector2(0.5f, 1f), new Vector2(0f, -top), size);
    }
}
