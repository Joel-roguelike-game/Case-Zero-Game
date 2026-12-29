using UnityEngine;

/*
 * ItemPickup
 *
 * Un objeto en el suelo: un cuadrado con el color de su rareza. Se recoge con la tecla de
 * interactuar. Con los 6 huecos llenos, GameMenu pregunta cuál se cambia, y el que sale se
 * queda aquí en su lugar.
 *
 * ItemsHUD muestra sus datos al dejar el ratón encima.
 */
public class ItemPickup : Interactable
{
    private const float Side = 1.1f;
    private const float Border = 0.12f;
    private const float IconSide = 0.75f;

    // El ratón no tiene que estar justo encima
    private const float HoverMargin = 0.3f;
    private const int IconOrder = 87;

    // Separación con las paredes
    private const float WallMargin = 1f;
    private static readonly Color InsideColor = new Color(0.1f, 0.1f, 0.14f);

    public SOItem Item { get; private set; }

    public static ItemPickup Create(SOItem item, Vector2 position)
    {
        Vector2 inside = RoomMap.Current.PushOut(RunManager.Instance.Combat.ClampInside(position, WallMargin), WallMargin);
        ItemPickup pickup = Create<ItemPickup>(inside, Vector2.one * Side, RarityInfo.GetColor(item.rarity), () => RarityInfo.Paint(item.DisplayName, item.rarity));
        pickup.Item = item;
        pickup.BuildIcon();
        return pickup;
    }

    private void BuildIcon()
    {
        SpriteRenderer inside = AttackVisuals.CreateBox(transform);
        AttackVisuals.Place(inside, transform.position, Vector2.one * (Side - (Border * 2f)), 0f);
        inside.color = InsideColor;
        inside.sortingOrder = IconOrder - 1;

        Sprite sprite = Item.Icon;
        SpriteRenderer icon = AttackVisuals.Create("Icon", transform, sprite, IconOrder);
        icon.transform.localScale = Vector3.one * (IconSide / sprite.bounds.size.x);
    }

    public bool Contains(Vector2 point)
    {
        Vector2 offset = point - (Vector2)transform.position;
        return Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) <= (Side / 2f) + HoverMargin;
    }

    protected override void Interact()
    {
        Take();
    }

    public void Take()
    {
        if (player.Items.Has(Item))
            ShowMessage(Texts.Get("shop.owned"));
        else if (player.Items.TryAdd(Item))
            Destroy(gameObject);
        else
            GameMenu.Instance.OpenReplace(this, player);
    }

    // Lo guarda en ese hueco y deja en el suelo el que había
    public void SwapWith(int slot)
    {
        SOItem old = player.Items.Replace(slot, Item);
        Create(old, transform.position);
        Destroy(gameObject);
    }
}
