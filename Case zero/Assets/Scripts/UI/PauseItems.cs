using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static UIBuilder;

/*
 * PauseItems
 *
 * Los 6 objetos en el menú de pausa. Aquí el panel sale al momento, sin esperar.
 */
public class PauseItems : MonoBehaviour
{
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private PlayerStats player;
    private ItemBar bar;
    private ItemPanel panel;

    public static PauseItems Create(RectTransform screen)
    {
        PauseItems items = screen.gameObject.AddComponent<PauseItems>();
        RectTransform label = CreateRect("ItemsLabel", screen);
        Place(label, Center, new Vector2(MenuLayout.SidePanel.x, -175f), new Vector2(480f, 40f));
        AddText(label, 28f, TextAlignmentOptions.Center).text = Texts.Get("pause.items");
        items.bar = ItemBar.Create(screen, Center, new Vector2(MenuLayout.SidePanel.x, -255f), 100f, 112f);
        items.panel = ItemPanel.Create(screen);
        return items;
    }

    public void Open(PlayerStats stats)
    {
        player = stats;
        panel.Hide();
    }

    private void Update()
    {
        if (player == null || Mouse.current == null)
            return;

        bar.Refresh(player.Items);
        Vector2 mouse = Mouse.current.position.ReadValue();
        SOItem item = bar.GetHovered(mouse);

        if (item != null)
            panel.ShowAt(item, mouse);
        else if (panel.Shown != null)
            panel.Hide();
    }
}
