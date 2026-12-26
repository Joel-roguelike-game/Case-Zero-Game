using UnityEngine;

/*
 * Vendor
 *
 * Vendedor de la sala de descanso. Abre la tienda (ShopScreen), que vende munición y
 * pistas. Aquí están los precios y las compras.
 *
 * Cada sala crea el suyo: por eso los precios vuelven al inicial al salir.
 */
public class Vendor : Interactable
{
    private const int FirstAmmoPrice = 100;
    private const int AmmoPriceGrowth = 2;

    // La munición se encarece multiplicando; las pistas, sumando
    private const int FirstCluePrice = 150;
    private const int CluePriceGrowth = 50;

    // Parte de la munición máxima que da cada compra
    private const float AmmoPart = 0.2f;

    private static readonly Vector2 Size = new Vector2(2f, 2.4f);
    private static readonly Color BodyColor = new Color(0.3f, 0.55f, 0.75f);

    public PlayerStats Customer => player;
    public int AmmoPrice { get; private set; } = FirstAmmoPrice;
    public int CluePrice { get; private set; } = FirstCluePrice;

    // Lo que daría comprar ahora: con la munición casi llena, menos. 0 si está llena
    public int AmmoAmount
    {
        get
        {
            int max = player.weaponRanged.maxAmmo;
            return Mathf.Clamp(max - player.currentAmmo, 0, Mathf.RoundToInt(max * AmmoPart));
        }
    }

    public bool CanBuyAmmo => AmmoAmount > 0 && player.gold >= AmmoPrice;
    public bool CanBuyClue => player.gold >= CluePrice;

    public static void Create(Vector2 position)
    {
        Create<Vendor>(position, Size, BodyColor, "Vendedor");
    }

    protected override void Interact()
    {
        GameMenu.Instance.OpenShop(this);
    }

    /*
     * Cobra, da la munición y encarece la siguiente. Devuelve false si no se puede.
     */
    public bool BuyAmmo()
    {
        if (!CanBuyAmmo)
            return false;

        int goldBefore = player.gold;
        int ammoBefore = player.currentAmmo;
        int amount = AmmoAmount;
        int price = AmmoPrice;

        player.SpendGold(price);
        player.GainAmmo(amount);
        AmmoPrice *= AmmoPriceGrowth;
        CombatDebug.AmmoBought(player, goldBefore, price, ammoBefore, amount);
        return true;
    }

    /*
     * Cobra, encarece la siguiente y abre la elección entre 3 cartas. Al elegir, GameMenu
     * vuelve a la tienda. Devuelve false si no llega el oro.
     */
    public bool BuyClue()
    {
        if (!player.SpendGold(CluePrice))
            return false;

        CluePrice += CluePriceGrowth;
        GameMenu.Instance.OpenBoughtClue(this);
        return true;
    }
}
