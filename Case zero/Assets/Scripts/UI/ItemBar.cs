using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ItemBar
 *
 * Fila con los 6 huecos de objetos. La usan ItemsHUD, durante la partida, y la pausa.
 */
public class ItemBar : MonoBehaviour
{
    private class Slot
    {
        public RectTransform rect;
        public Image border;
        public Image icon;
    }

    private const float Border = 3f;
    private const float IconPart = 0.7f;
    private static readonly Color EmptyColor = new Color(0.5f, 0.5f, 0.55f, 0.7f);
    private static readonly Color InsideColor = new Color(0.08f, 0.08f, 0.12f, 0.9f);

    private readonly List<Slot> slots = new();
    private PlayerItems items;
    private int shownVersion = -1;

    // center se mide desde corner, un punto de la pantalla como el centro o un borde
    public static ItemBar Create(Transform parent, Vector2 corner, Vector2 center, float size, float spacing)
    {
        RectTransform rect = CreateRect("ItemBar", parent);
        Place(rect, corner, center, new Vector2(GetWidth(size, spacing), size));
        rect.pivot = Vector2.one * 0.5f;
        ItemBar bar = rect.gameObject.AddComponent<ItemBar>();
        bar.Build(size, spacing);
        return bar;
    }

    public static float GetWidth(float size, float spacing) => size + (spacing * (PlayerItems.MaxItems - 1));

    /*
     * Dibuja los objetos del jugador. Si no han cambiado no hace nada.
     */
    public void Refresh(PlayerItems playerItems)
    {
        if (items == playerItems && shownVersion == playerItems.Version)
            return;

        items = playerItems;
        shownVersion = items.Version;

        for (int i = 0; i < slots.Count; i++)
        {
            bool used = i < items.Items.Count;
            slots[i].border.color = used ? RarityInfo.GetColor(items.Items[i].rarity) : EmptyColor;
            slots[i].icon.enabled = used;

            if (used)
                slots[i].icon.sprite = items.Items[i].Icon;
        }
    }

    // El objeto que hay bajo el ratón, o null
    public SOItem GetHovered(Vector2 mouse)
    {
        for (int i = 0; items != null && i < items.Items.Count; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(slots[i].rect, mouse))
                return items.Items[i];

        return null;
    }

    private void Build(float size, float spacing)
    {
        for (int i = 0; i < PlayerItems.MaxItems; i++)
        {
            Slot slot = new Slot { rect = CreateRect("Slot" + (i + 1), transform) };
            Place(slot.rect, new Vector2(0f, 0.5f), new Vector2(spacing * i, 0f), Vector2.one * size);
            slot.border = AddImage(slot.rect, EmptyColor);
            SetRounded(slot.border);

            RectTransform inside = CreateRect("Inside", slot.rect);
            Stretch(inside);
            inside.offsetMin = Vector2.one * Border;
            inside.offsetMax = -Vector2.one * Border;
            SetRounded(AddImage(inside, InsideColor));

            RectTransform icon = CreateRect("Icon", slot.rect);
            Place(icon, Vector2.one * 0.5f, Vector2.zero, Vector2.one * (size * IconPart));
            slot.icon = AddImage(icon, Color.white);
            slot.icon.enabled = false;
            slots.Add(slot);
        }
    }
}
