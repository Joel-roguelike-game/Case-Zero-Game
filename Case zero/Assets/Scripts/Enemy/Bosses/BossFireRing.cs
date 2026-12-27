using UnityEngine;

/*
 * BossFireRing
 *
 * Anillo de fuego que deja un jefe en el suelo. Solo daña al jugador, y solo si pisa el
 * borde: por dentro y por fuera se puede andar. Desaparece con el tiempo, al morir el jefe
 * o al cambiar de sala.
 */
public class BossFireRing : MonoBehaviour
{
    // Por debajo de los enemigos (80) y de las marcas de los ataques (79)
    private const int RingOrder = 78;

    // Segundos entre dos quemaduras del mismo anillo
    private const float HitInterval = 1f;

    private EnemyCombat source;
    private Collider2D player;
    private SpriteRenderer visual;
    private float radius;
    private float width;
    private float damage;
    private float endsAt;
    private float nextHit;

    // radius es el del centro del fuego: ocupa medio ancho hacia cada lado
    public static BossFireRing Create(EnemyCombat source, Vector2 center, float radius, float width, float damage, float seconds, Color color)
    {
        BossFireRing ring = new GameObject("BossFireRing").AddComponent<BossFireRing>();
        ring.transform.position = center;
        ring.source = source;
        ring.radius = radius;
        ring.width = width;
        ring.damage = damage;
        ring.endsAt = Time.time + seconds;
        ring.player = GameObject.FindGameObjectWithTag("Player").GetComponent<Collider2D>();

        float outer = radius + (width / 2f);
        ring.visual = AttackVisuals.CreateSector(ring.transform, 360f, (radius - (width / 2f)) / outer);
        ring.visual.sortingOrder = RingOrder;
        ring.visual.color = color;
        AttackVisuals.Place(ring.visual, center, Vector2.one * (outer * 2f), 0f);
        return ring;
    }

    public static void Clear()
    {
        foreach (BossFireRing ring in FindObjectsByType<BossFireRing>(FindObjectsSortMode.None))
            Destroy(ring.gameObject);
    }

    private void Update()
    {
        if (Time.time >= endsAt)
        {
            Destroy(gameObject);
            return;
        }

        // Tiembla como una llama, y se apaga en el último segundo
        float flicker = 0.65f + (0.2f * Mathf.Sin(Time.time * 14f));
        AttackVisuals.SetAlpha(visual, flicker * Mathf.Clamp01(endsAt - Time.time));

        // El collider del jugador se desactiva al morir
        if (Time.time < nextHit || !player.enabled || !TouchesPlayer())
            return;

        if (player.GetComponent<PlayerHealth>().TakeDamage(damage, source, this))
            nextHit = Time.time + HitInterval;
    }

    private bool TouchesPlayer()
    {
        float distance = Vector2.Distance(transform.position, player.bounds.center);
        return Mathf.Abs(distance - radius) <= (width / 2f) + player.bounds.extents.x;
    }
}
