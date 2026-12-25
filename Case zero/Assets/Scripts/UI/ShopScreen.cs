using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ShopScreen
 *
 * Tienda del vendedor. GameMenu la abre y la cierra; el precio y la compra son de Vendor.
 */
public class ShopScreen : MonoBehaviour
{
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private Vendor vendor;
    private TextMeshProUGUI info;
    private Button ammoButton;
    private TextMeshProUGUI ammoText;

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
    }

    private void BuyAmmo()
    {
        vendor.BuyAmmo();
        Refresh();
    }

    private void Build(RectTransform screen, Color buttonColor, UnityAction onClose)
    {
        RectTransform infoRect = CreateRect("Info", screen);
        Place(infoRect, Center, new Vector2(0f, 110f), new Vector2(1000f, 50f));
        info = AddText(infoRect, 32f, TextAlignmentOptions.Center);

        ammoButton = CreateButton(screen, "Ammo", 0f, buttonColor, BuyAmmo);
        ammoText = ammoButton.GetComponentInChildren<TextMeshProUGUI>();

        Button close = CreateButton(screen, "Back", -110f, buttonColor, onClose);
        close.GetComponentInChildren<TextMeshProUGUI>().text = "Volver";
    }

    private static Button CreateButton(RectTransform screen, string buttonName, float y, Color color, UnityAction onClick)
    {
        RectTransform rect = CreateRect(buttonName, screen);
        Place(rect, Center, new Vector2(0f, y), new Vector2(760f, 80f));
        return AddButton(rect, "", 32f, color, onClick);
    }
}
