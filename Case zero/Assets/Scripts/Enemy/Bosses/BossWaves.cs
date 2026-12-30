using System.Collections.Generic;
using UnityEngine;

/*
 * BossWaves
 *
 * Ondas que salen de un jefe y crecen hasta cruzar la sala. Atraviesan los muros. Solo daña el
 * borde, una vez cada onda: se pasan con el dash o con un parry. Las lanzadas siguen aunque se
 * interrumpa el ataque.
 *
 * Cada onda se dibuja con tramos rectos. Un solo dibujo estirado haría más grueso el borde al crecer.
 */
public class BossWaves : MonoBehaviour
{
    // Por encima de los muros (88): los atraviesan, y se tiene que ver
    private const int WaveOrder = 89;
    private const int Segments = 48;
    private static readonly Color WaveColor = new Color(1f, 0.2f, 0.3f, 0.9f);

    private class Wave
    {
        public readonly SpriteRenderer[] segments = new SpriteRenderer[Segments];
        public float radius;
        public bool spent;
    }

    // Cuándo ha salido cada una. Para las pruebas
    public readonly List<float> launchTimes = new();

    private readonly List<Wave> waves = new();
    private EnemyCombat source;
    private Collider2D player;
    private float damage;
    private float speed;
    private float width;
    private float maxRadius;
    private bool finished;

    public static BossWaves Create(EnemyCombat source, Vector2 center, float damage, float speed, float width)
    {
        BossWaves group = new GameObject("BossWaves").AddComponent<BossWaves>();
        group.transform.position = center;
        group.source = source;
        group.damage = damage;
        group.speed = speed * (1f + DangerInfo.Current.projectileSpeed);
        group.width = width;
        group.player = GameObject.FindGameObjectWithTag("Player").GetComponent<Collider2D>();

        // Hasta pasar la esquina más lejana
        Bounds room = RunManager.Instance.Combat.area.bounds;
        group.maxRadius = Vector2.Distance(center, room.center) + ((Vector2)room.extents).magnitude + width;
        return group;
    }

    public static void Clear()
    {
        foreach (BossWaves group in FindObjectsByType<BossWaves>(FindObjectsSortMode.None))
            Destroy(group.gameObject);
    }

    public void Launch(float radius)
    {
        Wave wave = new Wave { radius = radius };

        for (int i = 0; i < Segments; i++)
        {
            wave.segments[i] = AttackVisuals.CreateBox(transform);
            wave.segments[i].sortingOrder = WaveOrder;
            wave.segments[i].color = WaveColor;
        }

        waves.Add(wave);
        launchTimes.Add(Time.time);
        Draw(wave);
    }

    // No salen más: desaparece con la última
    public void Finish()
    {
        finished = true;
    }

    private void Update()
    {
        for (int i = waves.Count - 1; i >= 0; i--)
        {
            Wave wave = waves[i];
            wave.radius += speed * Time.deltaTime;

            if (wave.radius > maxRadius)
            {
                foreach (SpriteRenderer segment in wave.segments)
                    Destroy(segment.gameObject);

                waves.RemoveAt(i);
                continue;
            }

            Draw(wave);

            if (wave.spent || !player.enabled || !TouchesPlayer(wave))
                continue;

            // Cada onda es un ataque distinto para el parry, y la que bloquea ya no daña
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            bool parried = health.IsParrying;
            wave.spent = health.TakeDamage(damage, source, wave.segments[0]) || parried;
        }

        if (finished && waves.Count == 0)
            Destroy(gameObject);
    }

    private bool TouchesPlayer(Wave wave)
    {
        float distance = Vector2.Distance(transform.position, player.bounds.center);
        return Mathf.Abs(distance - wave.radius) <= (width / 2f) + player.bounds.extents.x;
    }

    private void Draw(Wave wave)
    {
        // Un poco más largos que su parte, para que no se vean huecos por fuera
        float length = (2f * Mathf.PI * (wave.radius + (width / 2f)) / Segments) * 1.02f;

        for (int i = 0; i < Segments; i++)
        {
            float angle = 360f * i / Segments;
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
            AttackVisuals.Place(wave.segments[i], (Vector2)transform.position + (direction * wave.radius), new Vector2(width, length), angle);
        }
    }
}
