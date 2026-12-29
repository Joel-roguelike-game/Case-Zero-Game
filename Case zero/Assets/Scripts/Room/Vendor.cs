using System.Collections.Generic;
using UnityEngine;

/*
 * Vendor
 *
 * Vendedor de la sala de descanso. Abre la tienda (ShopScreen), que vende munición,
 * pistas y tres objetos. Aquí están los precios y las compras.
 *
 * Cada sala crea el suyo: por eso los precios vuelven al inicial al salir, y los objetos son otros.
 */
public class Vendor : Interactable
{
    private const int FirstAmmoPrice = 100;
    private const int AmmoPriceGrowth = 2;

    // La munición se encarece multiplicando; las pistas, sumando
    private const int FirstCluePrice = 150;
    private const int CluePriceGrowth = 50;

    // De común a reliquia, en el orden de Rarity
    private static readonly int[] ItemPrices = { 50, 100, 250, 500, 1000 };
    public const int MaxOffers = 3;

    // Dónde deja el objeto que se cambia por el comprado: debajo de él, cada uno en su sitio
    private static readonly Vector2 DropOffset = new Vector2(-3f, -4.5f);
    private const float DropSpacing = 3f;

    // Parte de la munición máxima que da cada compra
    private const float AmmoPart = 0.2f;

    private static readonly Vector2 Size = new Vector2(2f, 2.4f);
    private static readonly Color BodyColor = new Color(0.3f, 0.55f, 0.75f);

    // Un objeto a la venta
    public class Offer
    {
        public SOItem item;
        public bool isSold;
        public int Price => ItemPrices[(int)item.rarity];
    }

    private readonly List<Offer> offers = new();

    public PlayerStats Customer => player;
    public IReadOnlyList<Offer> Offers => offers;
    public int AmmoPrice { get; private set; } = FirstAmmoPrice;
    public int CluePrice { get; private set; } = FirstCluePrice;

    // Lo que costará la siguiente si se compra una
    public int NextAmmoPrice => AmmoPrice * AmmoPriceGrowth;
    public int NextCluePrice => CluePrice + CluePriceGrowth;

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
        Create<Vendor>(position, Size, BodyColor, () => Texts.Get("place.vendor")).RollOffers();
    }

    // Con las rarezas del piso, como los maletines, y sin repetir ninguno. De menor a mayor rareza
    private void RollOffers()
    {
        List<SOItem> rolled = new();

        for (int i = 0; i < MaxOffers; i++)
        {
            SOItem item = SOItem.Roll(player.Items, RunManager.Instance.Floor, rolled);

            if (item == null)
                break;

            rolled.Add(item);
            offers.Add(new Offer { item = item });
        }

        offers.Sort((a, b) => a.item.rarity.CompareTo(b.item.rarity));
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
        AmmoPrice = NextAmmoPrice;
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

        CluePrice = NextCluePrice;
        GameMenu.Instance.OpenBoughtClue(this);
        return true;
    }

    // El del maletín de la sala puede ser igual que uno de estos, y no se pueden llevar dos
    public bool CanBuyItem(Offer offer)
    {
        return !offer.isSold && player.gold >= offer.Price && !player.Items.Has(offer.item);
    }

    /*
     * Cobra y da el objeto. Con los 6 huecos llenos no cobra todavía: GameMenu pregunta cuál
     * se cambia y llama a SwapItem. Devuelve false si no se ha comprado.
     */
    public bool BuyItem(Offer offer)
    {
        if (!CanBuyItem(offer))
            return false;

        if (player.Items.IsFull)
        {
            GameMenu.Instance.OpenBoughtItem(this, offer);
            return false;
        }

        Pay(offer);
        player.Items.TryAdd(offer.item);
        CombatDebug.ItemBought(offer);
        return true;
    }

    // Lo guarda en ese hueco y deja en el suelo el que había
    public void SwapItem(Offer offer, int slot)
    {
        if (!CanBuyItem(offer))
            return;

        Pay(offer);
        SOItem old = player.Items.Replace(slot, offer.item);
        Vector2 position = (Vector2)transform.position + DropOffset + (Vector2.right * (DropSpacing * offers.IndexOf(offer)));
        ItemPickup.Create(old, position);
        CombatDebug.ItemBought(offer);
    }

    private void Pay(Offer offer)
    {
        player.SpendGold(offer.Price);
        offer.isSold = true;
    }
}
