using UnityEngine;

/*
 * BreakableBlock
 *
 * Bloque que se rompe con un disparo o un golpe melee del jugador y suelta munición.
 * No estorba: ni el jugador ni los enemigos chocan con él. Lo crea RoomCombat.
 */
public class BreakableBlock : MonoBehaviour
{
    // Parte de la munición máxima del arma que suelta
    private const float MinAmmo = 0.05f;
    private const float MaxAmmo = 0.20f;

    private const float Size = 1.6f;

    // Destroy espera al final del frame: evita que dos balas lo rompan a la vez
    public bool IsBroken { get; private set; }

    public static BreakableBlock Create(Vector2 position)
    {
        BreakableBlock block = new GameObject("BreakableBlock").AddComponent<BreakableBlock>();
        block.transform.position = position;
        block.transform.localScale = new Vector3(Size, Size, 1f);

        BoxCollider2D box = block.gameObject.AddComponent<BoxCollider2D>();
        box.size = Vector2.one;
        box.isTrigger = true;

        AmmoVisuals.CreateBlock(block.transform);
        return block;
    }

    public void Break(PlayerStats player, AttackType type)
    {
        if (IsBroken)
            return;

        IsBroken = true;

        int max = player.weaponRanged.maxAmmo;
        int amount = Mathf.Max(1, Mathf.RoundToInt(max * Random.Range(MinAmmo, MaxAmmo)));
        AmmoPickup.Create(transform.position, player, amount);
        CombatDebug.BlockBroken(type, amount, max);
        Destroy(gameObject);
    }
}
