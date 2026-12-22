using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/*
 * CombatDebug (TEMPORAL)
 *
 * Comprueba en consola que OnPlayerHit y OnEnemyKilled funcionan como deben.
 * - BIEN: ocurre lo esperado.
 * - MAL: algo no cuadra (sale como error rojo).
 *
 * Solo funciona en el editor. Para ver solo estos mensajes, escribir [PRUEBA]
 * en el buscador de la consola.
 */
public static class CombatDebug
{
    // Vida del enemigo en el momento de cada OnPlayerHit, y veces que se lanzó
    private static readonly Dictionary<DamageContext, float> healthAtEvent = new();
    private static readonly Dictionary<DamageContext, int> hitEvents = new();
    private static readonly Dictionary<EnemyCombat, int> killEvents = new();

    private static readonly string[] scenarios =
    {
        "golpe normal", "golpe crítico", "golpe con vulnerabilidad",
        "muerte de enemigo", "estallido de Levee", "bonus de Caela"
    };
    private static readonly HashSet<string> seen = new();

    private static int good;
    private static int bad;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        healthAtEvent.Clear();
        hitEvents.Clear();
        killEvents.Clear();
        seen.Clear();
        good = 0;
        bad = 0;

        CombatEvents.OnPlayerHit -= OnPlayerHit;
        CombatEvents.OnPlayerHit += OnPlayerHit;
        CombatEvents.OnEnemyKilled -= OnEnemyKilled;
        CombatEvents.OnEnemyKilled += OnEnemyKilled;
        Application.quitting -= Summary;
        Application.quitting += Summary;

        Info("Comprobador de combate activo");
    }
#endif

    private static void OnPlayerHit(PlayerStats stats, DamageContext ctx)
    {
        if (ctx.target == null)
        {
            Check(false, "OnPlayerHit se ha lanzado sin enemigo (antes de aplicar el golpe)");
            return;
        }

        hitEvents.TryGetValue(ctx, out int count);
        hitEvents[ctx] = count + 1;
        healthAtEvent[ctx] = ctx.target.GetComponent<EnemyStats>().currentHealth;
    }

    private static void OnEnemyKilled(PlayerStats stats, EnemyCombat enemy)
    {
        killEvents.TryGetValue(enemy, out int count);
        killEvents[enemy] = count + 1;
    }

    /*
     * Se llama al final de EnemyCombat.ReceiveHit y revisa el golpe completo.
     */
    [Conditional("UNITY_EDITOR")]
    public static void CheckHit(
        EnemyCombat enemy,
        DamageContext original,
        DamageContext final,
        float originalDamage,
        float healthBefore,
        bool killed
    )
    {
        string problems = "";
        float tolerance = Mathf.Max(0.01f, final.damage * 0.001f);

        hitEvents.TryGetValue(final, out int hits);
        int expectedHits = final.triggersOnHit ? 1 : 0;

        if (hits != expectedHits)
            problems += $" | OnPlayerHit lanzado {hits} veces, se esperaban {expectedHits}";

        if (healthAtEvent.TryGetValue(final, out float healthThen) &&
            Mathf.Abs(healthBefore - healthThen - final.damage) > tolerance)
            problems += $" | el evento dice {final.damage:F1} de daño, pero la vida bajó {healthBefore - healthThen:F1}";

        if (Mathf.Abs(original.damage - originalDamage) > tolerance)
            problems += " | se ha modificado el golpe original";

        killEvents.TryGetValue(enemy, out int kills);
        int expectedKills = killed ? 1 : 0;

        if (kills != expectedKills)
            problems += $" | OnEnemyKilled lanzado {kills} veces, se esperaban {expectedKills}";

        hitEvents.Remove(final);
        healthAtEvent.Remove(final);

        bool vulnerable = final.damage > originalDamage + tolerance;

        string text =
            $"{(final.triggersOnHit ? "Golpe" : "Estallido de Levee")} a {enemy.name}: " +
            $"{originalDamage:F1}{(vulnerable ? " + vulnerabilidad" : "")} = {final.damage:F1} de daño" +
            $" | vida {healthBefore:F1} → {healthBefore - final.damage:F1}" +
            $"{(final.isCrit ? " | CRÍTICO" : "")}{(killed ? " | MUERTE" : "")}";

        if (final.triggersOnHit)
            seen.Add(final.isCrit ? "golpe crítico" : "golpe normal");
        else
            seen.Add("estallido de Levee");

        if (vulnerable) seen.Add("golpe con vulnerabilidad");
        if (killed) seen.Add("muerte de enemigo");

        Check(problems == "", text + problems);
    }

    /*
     * El bonus de Caela solo debe gastarse con un golpe que haya hecho daño.
     */
    [Conditional("UNITY_EDITOR")]
    public static void CheckCaelaBonus(DamageContext ctx)
    {
        seen.Add("bonus de Caela");
        bool valid = ctx.target != null && ctx.damage > 0f;

        Check(valid, valid
            ? $"Caela gasta su bonus en un golpe real a {ctx.target.name}: {ctx.damage:F1} de daño"
            : "Caela ha gastado su bonus sin golpear a nadie");
    }

    [Conditional("UNITY_EDITOR")]
    public static void Info(string message)
    {
        Debug.Log($"<color=cyan>[PRUEBA] INFO</color> {message}");
    }

    private static void Check(bool ok, string message)
    {
        if (ok)
        {
            good++;
            Debug.Log($"<color=lime>[PRUEBA] BIEN</color> {message}");
        }
        else
        {
            bad++;
            Debug.LogError($"<color=red>[PRUEBA] MAL</color> {message}");
        }
    }

    private static void Summary()
    {
        List<string> missing = new();
        foreach (string s in scenarios)
            if (!seen.Contains(s))
                missing.Add(s);

        Info(
            $"RESUMEN: {good} BIEN, {bad} MAL. " +
            (missing.Count == 0
                ? "Todos los casos probados"
                : "Sin probar: " + string.Join(", ", missing))
        );
    }
}
