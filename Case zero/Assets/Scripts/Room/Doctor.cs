using UnityEngine;

/*
 * Doctor
 *
 * Está en la sala de descanso. Recarga gratis las pociones.
 */
public class Doctor : Interactable
{
    private static readonly Vector2 Size = new Vector2(2f, 2.4f);
    private static readonly Color BodyColor = new Color(0.85f, 0.9f, 0.9f);

    public static void Create(Vector2 position)
    {
        Create<Doctor>(position, Size, BodyColor, "Doctor: recargar pociones");
    }

    protected override void Interact()
    {
        if (player.Potions.IsFull)
        {
            ShowMessage("Ya tienes todas");
            return;
        }

        player.Potions.Refill();
        ShowMessage("Pociones recargadas");
        CombatDebug.PotionsRefilled(player);
    }
}
