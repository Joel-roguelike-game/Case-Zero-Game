using System.Collections.Generic;
using UnityEngine;

/*
 * BossChains
 *
 * Cadenas que cruzan la sala de lado a lado, unas en vertical y otras en horizontal. Primero
 * avisan con una línea fina y después dañan a quien las toque. No dependen de lo que haga el
 * jefe: siguen puestas mientras ataca. Desaparecen con el tiempo, al morir él o al cambiar de sala.
 */
public class BossChains : MonoBehaviour
{
    // Por debajo de los enemigos (80) y de las marcas de los ataques (79)
    private const int ChainOrder = 78;

    // Segundos entre dos golpes: son un solo ataque, se toque la que se toque
    private const float HitInterval = 1f;
    private const float WarningWidth = 0.12f;
    private static readonly Color ChainColor = new Color(0.95f, 0.15f, 0.2f);

    // Dañan desde que termina el aviso
    public bool IsActive => Time.time >= startsAt;

    private readonly List<(SpriteRenderer visual, Vector2 center, Vector2 size)> chains = new();
    private EnemyCombat source;
    private Collider2D player;
    private float damage;
    private float startsAt;
    private float endsAt;
    private float nextHit;
    private bool shownActive;

    public static BossChains Create(EnemyCombat source, float damage, int count, float width, float spacing, float margin, float warning, float seconds)
    {
        BossChains chains = new GameObject("BossChains").AddComponent<BossChains>();
        chains.source = source;
        chains.damage = damage;
        chains.startsAt = Time.time + warning;
        chains.endsAt = chains.startsAt + seconds;
        chains.player = GameObject.FindGameObjectWithTag("Player").GetComponent<Collider2D>();

        Bounds room = RunManager.Instance.Combat.area.bounds;

        foreach (float x in RollPositions(room.min.x + margin, room.max.x - margin, count, spacing))
            chains.Add(new Vector2(x, room.center.y), new Vector2(width, room.size.y));

        foreach (float y in RollPositions(room.min.y + margin, room.max.y - margin, count, spacing))
            chains.Add(new Vector2(room.center.x, y), new Vector2(room.size.x, width));

        chains.Draw(false);
        return chains;
    }

    public static void Clear()
    {
        foreach (BossChains chains in FindObjectsByType<BossChains>(FindObjectsSortMode.None))
            Destroy(chains.gameObject);
    }

    /*
     * count puntos al azar entre min y max, separados al menos spacing. Se sortean en un tramo
     * más corto, sin los huecos obligatorios, y después se añaden: siempre caben a la primera.
     */
    private static List<float> RollPositions(float min, float max, int count, float spacing)
    {
        float free = Mathf.Max(0f, max - min - (spacing * (count - 1)));
        List<float> positions = new();

        for (int i = 0; i < count; i++)
            positions.Add(Random.Range(0f, free));

        positions.Sort();

        for (int i = 0; i < count; i++)
            positions[i] += min + (spacing * i);

        return positions;
    }

    private void Add(Vector2 center, Vector2 size)
    {
        SpriteRenderer visual = AttackVisuals.CreateBox(transform);
        visual.sortingOrder = ChainOrder;
        visual.color = ChainColor;
        chains.Add((visual, center, size));
    }

    // Durante el aviso, finas y casi transparentes
    private void Draw(bool active)
    {
        shownActive = active;

        foreach ((SpriteRenderer visual, Vector2 center, Vector2 size) in chains)
        {
            Vector2 shown = active ? size : new Vector2(Mathf.Max(WarningWidth, size.x < size.y ? 0f : size.x), Mathf.Max(WarningWidth, size.x < size.y ? size.y : 0f));
            AttackVisuals.Place(visual, center, shown, 0f);
            AttackVisuals.SetAlpha(visual, active ? 0.9f : 0.4f);
        }
    }

    private void Update()
    {
        if (Time.time >= endsAt)
        {
            Destroy(gameObject);
            return;
        }

        if (!IsActive)
            return;

        if (!shownActive)
            Draw(true);

        // El collider del jugador se desactiva al morir
        if (Time.time < nextHit || !player.enabled || !TouchesPlayer())
            return;

        if (player.GetComponent<PlayerHealth>().TakeDamage(damage, source, this))
            nextHit = Time.time + HitInterval;
    }

    private bool TouchesPlayer()
    {
        Rect body = new Rect(player.bounds.min, player.bounds.size);
        return chains.Exists(chain => body.Overlaps(new Rect(chain.center - (chain.size / 2f), chain.size)));
    }
}
