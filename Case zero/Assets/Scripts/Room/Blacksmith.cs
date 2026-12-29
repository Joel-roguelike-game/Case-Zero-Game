using System.Collections.Generic;
using UnityEngine;

/*
 * Blacksmith (herrero)
 *
 * Evoluciona un arma en las salas de descanso. Solo aparece si el jugador puede evolucionar:
 * SOProgression dice cuántas evoluciones permiten su piso y su nivel, y aquí se comparan con
 * las que ya lleva. Abre SmithScreen, donde se elige.
 */
public class Blacksmith : Interactable
{
    private static readonly Vector2 Size = new Vector2(2f, 2.4f);
    private static readonly Color BodyColor = new Color(0.8f, 0.45f, 0.2f);
    private static readonly Color DoneColor = new Color(0.35f, 0.25f, 0.2f);

    public PlayerStats Customer => player;

    protected override bool CanInteract => CanEvolve(player, RunManager.Instance.Floor);

    public static void Create(Vector2 position)
    {
        Create<Blacksmith>(position, Size, BodyColor, () => Texts.Get("place.smith"));
    }

    public static bool CanEvolve(PlayerStats player, int floor)
    {
        int done = (player.weaponMelee.isEvolution ? 1 : 0) + (player.weaponRanged.isEvolution ? 1 : 0);
        return done < SOProgression.Current.GetEvolutionsAllowed(floor, player.level) && GetOptions(player).Count > 0;
    }

    /*
     * Las dos evoluciones de cada arma que siga siendo base. Una evolución no tiene opciones.
     */
    public static List<SOWeapon> GetOptions(PlayerStats player)
    {
        List<SOWeapon> options = new();

        foreach (SOWeapon weapon in new[] { player.weaponMelee, player.weaponRanged })
            foreach (SOWeapon option in new[] { weapon.evolveOptionA, weapon.evolveOptionB })
                if (option != null)
                    options.Add(option);

        return options;
    }

    protected override void Interact()
    {
        GameMenu.Instance.OpenSmith(this);
    }

    public void Evolve(SOWeapon evolution)
    {
        if (!CanInteract)
            return;

        player.EquipWeapon(evolution);
        ShowMessage(Texts.Get("place.weaponEvolved", evolution.DisplayName));

        // Puede quedar otra, si el jugador llega aquí con las dos pendientes
        if (!CanInteract)
            SetLook(() => Texts.Get("place.smithDone"), DoneColor);

        CombatDebug.WeaponEvolved(player, evolution);
    }
}
