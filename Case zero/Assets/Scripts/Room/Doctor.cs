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
        Create<Doctor>(position, Size, BodyColor, () => Texts.Get("place.doctor"));
    }

    protected override void Interact()
    {
        if (player.Potions.IsFull)
        {
            ShowMessage(Texts.Get("place.potionsFull"));
            return;
        }

        player.Potions.Refill();
        ShowMessage(Texts.Get("place.potionsRefilled"));
        CombatDebug.PotionsRefilled(player);
    }
}
