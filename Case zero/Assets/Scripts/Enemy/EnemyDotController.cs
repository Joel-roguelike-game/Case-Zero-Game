using System.Collections.Generic;
using UnityEngine;

/*
 * EnemyDotController
 *
 * Daño con el tiempo de un enemigo. Se añade solo al recibir el primero.
 */
public class EnemyDotController : MonoBehaviour
{
    private const float SeedMarkSize = 0.3f;
    private const float SeedMarkSpacing = 0.4f;
    private static readonly Color SeedMarkColor = new Color(0.5f, 0f, 0.05f);

    private List<BaseDotInstance> dots = new();
    private readonly List<SpriteRenderer> seedMarks = new();

    private EnemyCombat enemy;

    private void Awake()
    {
        enemy = GetComponent<EnemyCombat>();
    }

    private void Update()
    {
        for (int i = dots.Count - 1; i >= 0; i--)
        {
            dots[i].Tick(enemy);

            if (dots[i].remainingDuration <= 0)
                dots.RemoveAt(i);
        }

        // El propio daño de esta vuelta puede haberlo matado
        if (!enemy.health.isDead)
            UpdateSeedMarks();
    }

    /*
     * Aplica daño con el tiempo. Un enemigo solo tiene uno de cada tipo: repetirlo renueva
     * su duración y, si maxStacks lo permite, suma acumulaciones. Sin acumulaciones, uno
     * flojo no sustituye a otro al que le quede más daño: pueden venir de dos sitios, como
     * la Guadaña y un objeto.
     */
    public static void Apply(EnemyCombat enemy, DotType type, PlayerStats owner, float damagePerTick, float duration, int stacks = 1, int maxStacks = 1)
    {
        if (enemy.health.isDead)
            return;

        if (!enemy.TryGetComponent(out EnemyDotController controller))
            controller = enemy.gameObject.AddComponent<EnemyDotController>();

        StatusDot dot = controller.Find(type);

        if (dot == null)
        {
            dot = new StatusDot(type);
            controller.dots.Add(dot);
        }
        else if (maxStacks == 1 && damagePerTick * duration < dot.RemainingDamage)
            return;

        dot.Refresh(owner, damagePerTick, duration, stacks, maxStacks);
    }

    public static bool HasAny(EnemyCombat enemy)
    {
        return enemy.TryGetComponent(out EnemyDotController controller) && controller.dots.Count > 0;
    }

    public static int GetStacks(EnemyCombat enemy, DotType type)
    {
        StatusDot dot = enemy.TryGetComponent(out EnemyDotController controller) ? controller.Find(type) : null;
        return dot != null ? dot.Stacks : 0;
    }

    // Quita los de ese tipo y devuelve el daño que les quedaba
    public float Consume(DotType type)
    {
        StatusDot dot = Find(type);

        if (dot == null)
            return 0f;

        dots.Remove(dot);
        return dot.Explode();
    }

    private StatusDot Find(DotType type)
    {
        return (StatusDot)dots.Find(d => d is StatusDot status && status.type == type);
    }

    // Un punto bajo el enemigo por semilla: Zhex necesita saber si tiene suficientes
    private void UpdateSeedMarks()
    {
        int seeds = GetStacks(enemy, DotType.Seed);

        while (seedMarks.Count > seeds)
            RemoveSeedMark();

        while (seedMarks.Count < seeds)
        {
            Bounds body = GetComponent<Collider2D>().bounds;
            float x = body.center.x + ((seedMarks.Count - 1) * SeedMarkSpacing);
            SpriteRenderer mark = AttackVisuals.CreateSector(transform, 360f);
            AttackVisuals.Place(mark, new Vector2(x, body.min.y - 0.25f), Vector2.one * SeedMarkSize, 0f);
            mark.color = SeedMarkColor;
            seedMarks.Add(mark);
        }
    }

    private void RemoveSeedMark()
    {
        SpriteRenderer mark = seedMarks[^1];
        seedMarks.RemoveAt(seedMarks.Count - 1);

        if (mark != null)
            Destroy(mark.gameObject);
    }

    // Al morir. Las semillas siguen en la lista: las lee la plaga de Zhex
    private void OnDisable()
    {
        while (seedMarks.Count > 0)
            RemoveSeedMark();
    }
}
