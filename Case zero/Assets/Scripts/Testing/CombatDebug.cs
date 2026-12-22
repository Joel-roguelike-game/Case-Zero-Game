using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/*
 * CombatDebug (TEMPORAL)
 *
 * Comprueba en consola la tarea en curso de TASKS.md. Ahora: que las
 * invulnerabilidades de daño, dash y parry no se pisen y que cada ataque
 * cuente un solo parry.
 * - BIEN: ocurre lo esperado.
 * - MAL: algo no cuadra (sale como error rojo).
 *
 * Solo funciona en el editor. Para ver solo estos mensajes, escribir [PRUEBA]
 * en el buscador de la consola.
 */
public static class CombatDebug
{
    public const int Parry = 0;
    public const int Dash = 1;
    public const int Damage = 2;

    // Un parry normal dura 0,25 s; a partir de aquí se considera el bloqueo de Caela
    private const float LongBlock = 1f;

    private const string CaseDamage = "recibir daño";
    private const string CaseParry = "parry a un ataque";
    private const string CaseRepeat = "parry a un ataque continuo (charco o Necromancer)";
    private const string CaseAfterDamage = "parry justo después de recibir daño";
    private const string CaseBlockDash = "dash durante el bloqueo de Caela";
    private const string CaseBlockParry = "parry normal durante el bloqueo de Caela";

    private static readonly string[] scenarios =
    {
        CaseDamage, CaseParry, CaseRepeat, CaseAfterDamage, CaseBlockDash, CaseBlockParry
    };
    private static readonly HashSet<string> seen = new();

    // Seguimiento propio de cada invulnerabilidad, para compararlo con PlayerHealth
    private class Window
    {
        public string name;
        public bool active;
        public float start;
        public float end;
        public readonly List<string> overlapCases = new();
    }

    private static readonly Window[] windows =
    {
        new() { name = "parry" }, new() { name = "dash" }, new() { name = "daño" }
    };

    private static readonly Dictionary<Object, float> countedAttacks = new();
    private static readonly HashSet<string> alreadyPrinted = new();
    private static int parryEvents;
    private static int parryEventsChecked;
    private static int good;
    private static int bad;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        foreach (Window w in windows)
        {
            w.active = false;
            w.overlapCases.Clear();
        }

        seen.Clear();
        countedAttacks.Clear();
        alreadyPrinted.Clear();
        parryEvents = 0;
        parryEventsChecked = 0;
        good = 0;
        bad = 0;

        CombatEvents.OnParrySuccess -= OnParrySuccess;
        CombatEvents.OnParrySuccess += OnParrySuccess;
        Application.quitting -= Summary;
        Application.quitting += Summary;

        Info("Comprobador de invulnerabilidades activo");
    }
#endif

    private static void OnParrySuccess(PlayerStats stats)
    {
        parryEvents++;
    }

    /*
     * PlayerHealth avisa de que empieza una invulnerabilidad.
     */
    [Conditional("UNITY_EDITOR")]
    public static void InvulnerabilityStarted(int type, float duration)
    {
        Window w = windows[type];
        Window parry = windows[Parry];
        bool blocking = IsActive(parry) && parry.end - parry.start > LongBlock;

        if (type == Parry && !IsActive(parry))
            countedAttacks.Clear();

        if (type == Dash && blocking)
            AddCase(parry, CaseBlockDash);
        else if (type == Parry && blocking)
            AddCase(parry, CaseBlockParry);
        else if (type == Parry && IsActive(windows[Damage]))
            AddCase(parry, CaseAfterDamage);

        if (!IsActive(w))
        {
            w.start = Time.time;
            w.end = Time.time + duration;
        }
        else
        {
            w.end = Mathf.Max(w.end, Time.time + duration);
        }

        w.active = true;
        alreadyPrinted.Clear();
        Info($"Empieza {w.name} ({duration:F2} s)");
    }

    /*
     * Se llama cada frame con el estado real de PlayerHealth. Comprueba que cada
     * invulnerabilidad dura lo que debe, sin cortarse ni alargarse.
     */
    [Conditional("UNITY_EDITOR")]
    public static void TrackInvulnerability(bool parry, bool dash, bool damage)
    {
        TrackWindow(windows[Parry], parry);
        TrackWindow(windows[Dash], dash);
        TrackWindow(windows[Damage], damage);
    }

    private static void TrackWindow(Window w, bool reallyActive)
    {
        if (!w.active)
            return;

        float expected = w.end - w.start;
        float lasted = Time.time - w.start;
        bool tooLong = reallyActive && Time.time > w.end + 0.05f;

        if (reallyActive && !tooLong)
            return;

        // Acaba en el primer frame posterior al final, nunca antes
        bool ok = !tooLong && Time.time >= w.end - 0.01f;
        string context = w.overlapCases.Count == 0 ? "" : " | " + string.Join(", ", w.overlapCases);

        seen.UnionWith(w.overlapCases);

        Check(ok, ok
            ? $"Termina {w.name}: ha durado {lasted:F2} s de {expected:F2} s{context}"
            : $"{w.name} {(tooLong ? "no termina" : "se ha cortado")}: {lasted:F2} s de {expected:F2} s{context}");

        w.active = false;
        w.overlapCases.Clear();
    }

    private static void AddCase(Window w, string scenario)
    {
        if (!w.overlapCases.Contains(scenario))
            w.overlapCases.Add(scenario);
    }

    /*
     * Revisa el resultado de cada ataque recibido.
     */
    [Conditional("UNITY_EDITOR")]
    public static void CheckIncomingAttack(
        EnemyCombat source,
        Object attack,
        float hpBefore,
        float hpAfter,
        float repeatInterval
    )
    {
        string name = attack != null ? attack.name : "ataque sin origen";
        int counted = parryEvents - parryEventsChecked;
        parryEventsChecked = parryEvents;
        bool lostHp = hpAfter < hpBefore;

        if (IsActive(windows[Parry]))
        {
            bool repeated =
                source != null &&
                countedAttacks.TryGetValue(attack, out float last) &&
                Time.time - last < repeatInterval;
            int expected = source == null || repeated ? 0 : 1;

            if (expected == 1)
                countedAttacks[attack] = Time.time;

            bool ok = !lostHp && counted == expected;

            if (!ok)
                Check(false, $"Parry a {name}: ha contado {counted} veces, se esperaban {expected}{(lostHp ? " | y ha perdido vida" : "")}");
            else if (source == null)
                CheckOnce("sin origen", $"{name}: bloqueado, pero no cuenta como parry porque su enemigo ya no existe");
            else if (repeated)
            {
                seen.Add(CaseRepeat);
                CheckOnce("repite " + name, $"{name} sigue golpeando durante el parry y no vuelve a contar");
            }
            else
            {
                seen.Add(CaseParry);
                Check(true, $"Parry a {name}: cuenta 1 vez");
            }

            return;
        }

        bool invulnerable = IsActive(windows[Dash]) || IsActive(windows[Damage], hpBefore, hpAfter);

        if (counted != 0)
            Check(false, $"{name}: ha contado un parry sin haber parry activo");
        else if (invulnerable && lostHp)
            Check(false, $"{name} ha hecho daño durante la invulnerabilidad");
        else if (invulnerable)
            CheckOnce("ignora " + name, $"{name}: ataque ignorado por invulnerabilidad");
        else if (lostHp)
        {
            seen.Add(CaseDamage);
            Check(true, $"{name} hace daño: vida {hpBefore:F1} → {hpAfter:F1}");
        }
        else if (hpBefore > 0f)
            Check(false, $"{name} no ha hecho daño y no había invulnerabilidad");
        else
            CheckOnce("sin vida", "El jugador está a 0 de vida: reinicia la partida para seguir probando");
    }

    private static bool IsActive(Window w)
    {
        return w.active && Time.time < w.end;
    }

    // La invulnerabilidad por daño empieza con el propio golpe: ese golpe no cuenta como ignorado
    private static bool IsActive(Window w, float hpBefore, float hpAfter)
    {
        bool startedNow = w.active && Mathf.Abs(Time.time - w.start) < 0.0001f && hpAfter < hpBefore;
        return IsActive(w) && !startedNow;
    }

    [Conditional("UNITY_EDITOR")]
    public static void Info(string message)
    {
        Debug.Log($"<color=cyan>[PRUEBA] INFO</color> {message}");
    }

    // Evita repetir el mismo mensaje en cada paso de física
    private static void CheckOnce(string key, string message)
    {
        if (alreadyPrinted.Add(key))
            Check(true, message);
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
