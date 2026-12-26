using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ShopScreen
 *
 * Tienda del vendedor. GameMenu la abre y la cierra; los precios y las compras son de Vendor.
 *
 * Al abrirse ignora las compras un instante: tras elegir una pista, el botón aparece justo
 * debajo del ratón, y un doble clic compraría otra.
 */
public class ShopScreen : MonoBehaviour
{
    private const float ReadyDelay = 0.3f;
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private Vendor vendor;
    private TextMeshProUGUI info;
    private Button ammoButton;
    private TextMeshProUGUI ammoText;
    private Button clueButton;
    private TextMeshProUGUI clueText;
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

    private void Build(RectTransform screen, Color buttonColor, UnityAction onClose)
    {
        RectTransform infoRect = CreateRect("Info", screen);
        Place(infoRect, Center, new Vector2(0f, 110f), new Vector2(1000f, 50f));
        info = AddText(infoRect, 32f, TextAlignmentOptions.Center);

        ammoButton = CreateButton(screen, "Ammo", 0f, buttonColor, BuyAmmo);
        ammoText = ammoButton.GetComponentInChildren<TextMeshProUGUI>();

        clueButton = CreateButton(screen, "Clue", -100f, buttonColor, BuyClue);
        clueText = clueButton.GetComponentInChildren<TextMeshProUGUI>();

        Button close = CreateButton(screen, "Back", -210f, buttonColor, onClose);
        close.GetComponentInChildren<TextMeshProUGUI>().text = "Volver";
    }

    private static Button CreateButton(RectTransform screen, string buttonName, float y, Color color, UnityAction onClick)
    {
        RectTransform rect = CreateRect(buttonName, screen);
        Place(rect, Center, new Vector2(0f, y), new Vector2(760f, 80f));
        return AddButton(rect, "", 32f, color, onClick);
    }
}
