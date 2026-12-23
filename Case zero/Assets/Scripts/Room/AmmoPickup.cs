using UnityEngine;

/*
 * AmmoPickup
 *
 * Munición en el suelo. Con la munición llena se queda donde está, para poder volver
 * a por ella.
 */
public class AmmoPickup : Pickup
{
    public static void Create(Vector2 position, PlayerStats player, int amount)
    {
        AmmoPickup pickup = Create<AmmoPickup>(position, player, amount);
        AmmoVisuals.CreateBullet(pickup.transform).transform.localScale = Vector3.one * 1.6f;
    }

    protected override bool Collect()
    {
        int before = player.currentAmmo;

        if (!player.GainAmmo(Amount))
            return false;

        CombatDebug.AmmoPicked(player, before, Amount);
        return true;
    }
}
