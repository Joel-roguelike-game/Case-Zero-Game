using UnityEngine;

public enum BlockContent { Empty, Ammo, Gold, Both }

/*
 * BreakableBlock
 *
 * Caja que se rompe con un disparo o un golpe melee del jugador. Puede contener munición,
 * oro, las dos cosas o nada. No estorba: ni el jugador ni los enemigos chocan con ella.
 * La crea RoomCombat.
 */
public class BreakableBlock : MonoBehaviour
{
    // Probabilidad de cada contenido. Lo que falta hasta 1 es Both. Provisional
    private const float EmptyChance = 0.25f;
    private const float AmmoChance = 0.30f;
    private const float GoldChance = 0.30f;

    // Parte de la munición máxima del arma que suelta
    private const float MinAmmo = 0.0125f;
    private const float MaxAmmo = 0.05f;

    // Provisional
    public const int MinGold = 20;
    public const int MaxGold = 50;

    private const float Size = 1.6f;

    // Separación entre las dos recompensas, para que no caigan una encima de otra
    private const float BothOffset = 0.8f;

    // Destroy espera al final del frame: evita que dos balas la rompan a la vez
    public bool IsBroken { get; private set; }

    private BlockContent content;

    // Parte de la munición máxima que lleva. Con 0 se sortea al romperla
    private float ammoPart;

    // Lo que ocupa una caja con ese centro
    public static Rect GetArea(Vector2 center) => new Rect(center - (Vector2.one * Size / 2f), Vector2.one * Size);

    public static BreakableBlock Create(Vector2 position, BlockContent content, float ammoPart = 0f)
    {
        BreakableBlock block = new GameObject("BreakableBlock").AddComponent<BreakableBlock>();
        block.content = content;
        block.ammoPart = ammoPart;
        block.transform.position = position;
        block.transform.localScale = new Vector3(Size, Size, 1f);

        BoxCollider2D box = block.gameObject.AddComponent<BoxCollider2D>();
        box.size = Vector2.one;
        box.isTrigger = true;

        AmmoVisuals.CreateBlock(block.transform);
        return block;
    }

    /*
     * Un solo número al azar para todo: cada contenido ocupa un tramo entre 0 y 1.
     */
    public static BlockContent RollContent()
    {
        float roll = Random.value;

        if (roll < EmptyChance)
            return BlockContent.Empty;

        if (roll < EmptyChance + AmmoChance)
            return BlockContent.Ammo;

        return roll < EmptyChance + AmmoChance + GoldChance ? BlockContent.Gold : BlockContent.Both;
    }

    public static int RollAmmo(int maxAmmo)
    {
        return Mathf.Max(1, Mathf.RoundToInt(maxAmmo * Random.Range(MinAmmo, MaxAmmo)));
    }

    public void Break(PlayerStats player, AttackType type)
    {
        if (IsBroken)
            return;

        IsBroken = true;

        int maxAmmo = player.weaponRanged.maxAmmo;
        int ammo = 0;
        int gold = 0;
        Vector2 offset = content == BlockContent.Both ? Vector2.right * BothOffset : Vector2.zero;

        if (content is BlockContent.Ammo or BlockContent.Both)
        {
            ammo = ammoPart > 0f ? Mathf.Max(1, Mathf.RoundToInt(maxAmmo * ammoPart)) : RollAmmo(maxAmmo);
            AmmoPickup.Create((Vector2)transform.position - offset, player, ammo);
        }

        if (content is BlockContent.Gold or BlockContent.Both)
        {
            // Con enteros, Random.Range no incluye el máximo
            gold = Random.Range(MinGold, MaxGold + 1);
            GoldPickup.Create((Vector2)transform.position + offset, player, gold);
        }

        // La prueba de las cajas solo conoce las cantidades sorteadas
        if (ammoPart <= 0f)
            CombatDebug.BlockBroken(type, content, ammo, maxAmmo, gold);
        Destroy(gameObject);
    }
}
