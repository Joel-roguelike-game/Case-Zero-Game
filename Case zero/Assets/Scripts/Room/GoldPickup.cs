using UnityEngine;

/*
 * GoldPickup
 *
 * Oro en el suelo. Lo sueltan las cajas y algunos enemigos.
 */
public class GoldPickup : Pickup
{
    public static void Create(Vector2 position, PlayerStats player, int amount)
    {
        GoldPickup pickup = Create<GoldPickup>(position, player, amount);
        AmmoVisuals.CreateCoin(pickup.transform);
    }

    protected override bool Collect()
    {
        int before = player.gold;
        player.GainGold(Amount);
        CombatDebug.GoldPicked(player, before, Amount);
        return true;
    }
}
