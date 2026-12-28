using System.Collections.Generic;
using UnityEngine;

/*
 * BossBlasts
 *
 * Círculos que un jefe marca en el suelo. Avisan, estallan y siguen dañando un momento a quien
 * los pise. Cada uno golpea una vez como mucho. Salen del suelo: los muros no los tapan. Los ya
 * marcados siguen aunque se interrumpa el ataque.
 */
public class BossBlasts : MonoBehaviour
{
    // Por debajo de los enemigos (80)
    private const int BlastOrder = 79;
    private static readonly Color BlastColor = new Color(1f, 0.5f, 0.1f);

    private class Blast
    {
        public SpriteRenderer visual;
        public Vector2 position;
        public float explodesAt;
        public bool spent;
    }

    // Dónde ha salido cada uno, en orden. Para las pruebas
    public readonly List<Vector2> positions = new();

    private readonly List<Blast> blasts = new();
    private EnemyCombat source;
    private Collider2D player;
    private float damage;
    private float radius;
    private float warning;
    private float seconds;
    private bool finished;

    public static BossBlasts Create(EnemyCombat source, float damage, float radius, float warning, float seconds)
    {
        BossBlasts group = new GameObject("BossBlasts").AddComponent<BossBlasts>();
        group.source = source;
        group.damage = damage;
        group.radius = radius;
        group.warning = warning;
        group.seconds = seconds;
        group.player = GameObject.FindGameObjectWithTag("Player").GetComponent<Collider2D>();
        return group;
    }

    public static void Clear()
    {
        foreach (BossBlasts group in FindObjectsByType<BossBlasts>(FindObjectsSortMode.None))
            Destroy(group.gameObject);
    }

    public void Add(Vector2 position)
    {
        SpriteRenderer visual = AttackVisuals.CreateSector(transform, 360f);
        visual.sortingOrder = BlastOrder;
        visual.color = BlastColor;
        AttackVisuals.Place(visual, position, Vector2.one * (radius * 2f), 0f);
        AttackVisuals.SetAlpha(visual, 0f);
        blasts.Add(new Blast { visual = visual, position = position, explodesAt = Time.time + warning });
        positions.Add(position);
    }

    // No salen más: desaparece con el último
    public void Finish()
    {
        finished = true;
    }

    private void Update()
    {
        for (int i = blasts.Count - 1; i >= 0; i--)
        {
            Blast blast = blasts[i];
            float elapsed = Time.time - blast.explodesAt;

            if (elapsed < 0f)
            {
                AttackVisuals.SetAlpha(blast.visual, Mathf.Lerp(0.5f, 0.15f, -elapsed / warning));
                continue;
            }

            if (elapsed >= seconds)
            {
                Destroy(blast.visual.gameObject);
                blasts.RemoveAt(i);
                continue;
            }

            AttackVisuals.SetAlpha(blast.visual, Mathf.Lerp(0.95f, 0.6f, elapsed / seconds));

            if (!blast.spent && player.enabled && TouchesPlayer(blast))
                blast.spent = player.GetComponent<PlayerHealth>().TakeDamage(damage, source, blast.visual);
        }

        if (finished && blasts.Count == 0)
            Destroy(gameObject);
    }

    private bool TouchesPlayer(Blast blast)
    {
        return Vector2.Distance(player.bounds.ClosestPoint(blast.position), blast.position) <= radius;
    }
}
