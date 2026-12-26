using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ItemsHUD
 *
 * Parte del HUD de los objetos:
 * - Abajo en el centro, los 6 huecos.
 * - Encima, la barra de la pasiva (PassiveMeter), si el personaje tiene.
 * - Más arriba, las ventajas y desventajas con duración (PlayerEffects): el icono de la
 *   estadística, una sombra que avanza como un reloj y una flecha, blanca hacia arriba en
 *   las ventajas y roja hacia abajo en las desventajas.
 * - El panel de un objeto, al poner el ratón encima sin atacar: al momento en uno del suelo,
 *   y tras 1 s en un hueco.
 *
 * Lo crea PlayerStats al empezar.
 */
public class ItemsHUD : MonoBehaviour
{
    private class EffectView
    {
        public GameObject root;
        public Image border;
        public Image icon;
        public Image clock;
        public Image arrow;
        public StatType? shownIcon;
    }

    // Encima del HUD (0). El panel, además, sobre el texto de la sala (50)
    private const int SortingOrder = 2;
    private const int PanelOrder = 55;

    private const float SlotHoverTime = 1f;
    private const float GroundHoverTime = 0f;

    // A 1920 x 1080. En 4:3 los huecos quedan justo entre la vida y la munición
    private const float SlotSize = 76f;
    private const float SlotSpacing = 86f;
    private const float SlotsY = 74f;
    private const float EffectSize = 46f;
    private const float EffectSpacing = 54f;
    private const float MeterY = 120f;

    // Con la barra de la pasiva suben, para dejarle sitio
    private const float EffectsY = 150f;
    private const float EffectsWithMeterY = 192f;
    private const float ArrowSize = 18f;

    private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Color EffectColor = new Color(0.08f, 0.08f, 0.12f, 0.9f);
    private static readonly Color ClockColor = new Color(0f, 0f, 0f, 0.65f);
    private static readonly Color NegativeColor = new Color(1f, 0.25f, 0.25f);

    private PlayerStats stats;
    private WeaponHandler weapons;
    private ItemBar bar;
    private ItemPanel panel;
    private PassiveMeter meter;
    private readonly List<EffectView> effectViews = new();

    private SOItem hovered;
    private float hoverStart;

    public static ItemsHUD Create(PlayerStats player)
    {
        ItemsHUD hud = new GameObject("ItemsHUD").AddComponent<ItemsHUD>();
        hud.stats = player;
        hud.weapons = player.GetComponent<WeaponHandler>();
        AddCanvas(hud.gameObject, SortingOrder);
        hud.bar = ItemBar.Create(hud.transform, BottomCenter, new Vector2(0f, SlotsY), SlotSize, SlotSpacing);
        hud.meter = PassiveMeter.Create(hud.transform, new Vector2(0f, MeterY), ItemBar.GetWidth(SlotSize, SlotSpacing));

        GameObject panelCanvas = new GameObject("ItemPanelCanvas");
        AddCanvas(panelCanvas, PanelOrder);
        hud.panel = ItemPanel.Create(panelCanvas.transform);
        return hud;
    }

    private void LateUpdate()
    {
        if (stats == null)
            return;

        bar.Refresh(stats.Items);
        UpdateEffects(meter.Refresh(stats) ? EffectsWithMeterY : EffectsY);
        UpdateHover();
    }

    // =========================
    // PANEL
    // =========================

    /*
     * Tiempo real: la cámara lenta de un parry no debe alargar la espera.
     */
    private void UpdateHover()
    {
        SOItem current = null;
        float wait = SlotHoverTime;
        bool canLook = Mouse.current != null && GameMenu.Instance.Current == GameMenu.MenuScreen.None && !weapons.AttackHeld;
        Vector2 mouse = canLook ? Mouse.current.position.ReadValue() : Vector2.zero;

        if (canLook)
        {
            current = bar.GetHovered(mouse);

            if (current == null)
            {
                current = FindOnGround(Camera.main.ScreenToWorldPoint(mouse));
                wait = GroundHoverTime;
            }
        }

        if (current != hovered)
        {
            hovered = current;
            hoverStart = Time.unscaledTime;
        }

        if (hovered != null && Time.unscaledTime - hoverStart >= wait)
            panel.ShowAt(hovered, mouse);
        else if (panel.Shown != null)
            panel.Hide();
    }

    private static SOItem FindOnGround(Vector2 point)
    {
        foreach (Interactable item in Interactable.All)
            if (item is ItemPickup pickup && pickup.Contains(point))
                return pickup.Item;

        return null;
    }

    // =========================
    // EFECTOS
    // =========================

    private void UpdateEffects(float y)
    {
        IReadOnlyList<PlayerEffects.Effect> effects = stats.Effects.Active;

        while (effectViews.Count < effects.Count)
            effectViews.Add(CreateEffectView(effectViews.Count));

        for (int i = 0; i < effectViews.Count; i++)
        {
            bool used = i < effects.Count;
            effectViews[i].root.SetActive(used);

            if (!used)
                continue;

            RectTransform rect = (RectTransform)effectViews[i].root.transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            Fill(effectViews[i], effects[i]);
        }
    }

    // La sombra tapa la parte de tiempo ya gastada
    private static void Fill(EffectView view, PlayerEffects.Effect effect)
    {
        Color color = effect.isPositive ? Color.white : NegativeColor;
        view.border.color = color;
        view.arrow.color = color;
        view.arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, effect.isPositive ? 0f : 180f);
        view.clock.fillAmount = 1f - effect.TimeLeft;

        if (view.shownIcon == effect.icon)
            return;

        view.shownIcon = effect.icon;
        view.icon.sprite = Resources.Load<Sprite>("StatIcons/" + effect.icon);
    }

    private EffectView CreateEffectView(int index)
    {
        // La primera empieza donde los huecos
        float x = (EffectSize - ItemBar.GetWidth(SlotSize, SlotSpacing)) / 2f;
        RectTransform rect = CreateRect("Effect" + (index + 1), transform);
        Place(rect, BottomCenter, new Vector2(x + (EffectSpacing * index), EffectsY), Vector2.one * EffectSize);
        rect.pivot = Center;

        EffectView view = new EffectView { root = rect.gameObject, border = AddImage(rect, Color.white) };
        AddInside(rect, "Inside", 2f).color = EffectColor;
        view.icon = AddInside(rect, "Icon", 5f);

        view.clock = AddInside(rect, "Clock", 2f);
        view.clock.color = ClockColor;
        view.clock.sprite = GetSquareSprite();
        view.clock.type = Image.Type.Filled;
        view.clock.fillMethod = Image.FillMethod.Radial360;
        view.clock.fillOrigin = (int)Image.Origin360.Top;
        view.clock.fillClockwise = true;

        RectTransform arrow = CreateRect("Arrow", rect);
        Place(arrow, Vector2.one, Vector2.zero, Vector2.one * ArrowSize);
        arrow.pivot = Center;
        view.arrow = AddImage(arrow, Color.white);
        view.arrow.sprite = GetArrowSprite();
        return view;
    }

    private static Image AddInside(RectTransform parent, string partName, float margin)
    {
        RectTransform rect = CreateRect(partName, parent);
        Stretch(rect);
        rect.offsetMin = Vector2.one * margin;
        rect.offsetMax = -Vector2.one * margin;
        return AddImage(rect, Color.white);
    }
}
