using System.Collections.Generic;
using UnityEngine;

/*
 * EnemyDotController
 *
 * Daño con el tiempo de un enemigo. Se añade solo al recibir el primero.
 */
public class EnemyDotController : MonoBehaviour
{
    private List<BaseDotInstance> dots = new();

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
    }

    /*
     * Aplica una quemadura o un sangrado. Un enemigo solo tiene uno de cada tipo:
     * repetirlo renueva su duración.
     */
    public static void Apply(EnemyCombat enemy, DotType type, PlayerStats owner, float damagePerTick, float duration)
    {
        if (enemy.health.isDead)
            return;

        if (!enemy.TryGetComponent(out EnemyDotController controller))
            controller = enemy.gameObject.AddComponent<EnemyDotController>();

        StatusDot dot = (StatusDot)controller.dots.Find(d => d is StatusDot status && status.type == type);

        if (dot == null)
        {
            dot = new StatusDot(type);
            controller.dots.Add(dot);
        }

        dot.Refresh(owner, damagePerTick, duration);
    }

    public void AddDot(BaseDotInstance dot)
    {
        dots.Add(dot);
    }

    public float ExplodeAllDots(float multiplier = 1f)
    {
        float total = 0f;

        foreach (var dot in dots)
            total += dot.Explode() * multiplier;

        dots.Clear();
        return total;
    }

    public int CountTotalRemainingSeconds(int maxPerDot)
    {
        int total = 0;

        foreach (var dot in dots)
            total += Mathf.Min(maxPerDot, Mathf.CeilToInt(dot.remainingDuration));

        return total;
    }
}