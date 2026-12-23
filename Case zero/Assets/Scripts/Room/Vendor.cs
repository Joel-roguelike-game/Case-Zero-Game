using UnityEngine;

/*
 * Vendor (PROVISIONAL)
 *
 * Vendedor de la sala de descanso. De momento solo cobra: aún no hay nada que comprar.
 */
public class Vendor : Interactable
{
    private const int Cost = 50;

    private static readonly Vector2 Size = new Vector2(2f, 2.4f);
    private static readonly Color BodyColor = new Color(0.3f, 0.55f, 0.75f);

    public static void Create(Vector2 position)
    {
        Create<Vendor>(position, Size, BodyColor, $"Vendedor: {Cost} de oro");
    }

    protected override void Interact()
    {
        int before = player.gold;
        bool paid = player.SpendGold(Cost);
        ShowMessage(paid ? $"-{Cost} de oro" : "No tienes suficiente oro");
        CombatDebug.GoldSpent(player, before, Cost, paid);
    }
}
