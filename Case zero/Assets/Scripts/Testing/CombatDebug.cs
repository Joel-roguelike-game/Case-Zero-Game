using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/*
 * CombatDebug (TEMPORAL)
 *
 * Comprueba en consola la tarea en curso de TASKS.md. Ahora: que cada efecto
 * modifique las estadísticas del jugador sin borrar ni alterar los de otros.
 * - BIEN: ocurre lo esperado.
 * - MAL: algo no cuadra (sale como error rojo).
 *
 * Solo funciona en el editor. Para ver solo estos mensajes, escribir [PRUEBA]
 * en el buscador de la consola.
 */
public static class CombatDebug
{
    // Más que cualquier efecto actual: el más largo es la activa de Xeno (18 s)
    private const float MaxEffectTime = 20f;
    private const float Tolerance = 0.01f;

    private const string CaseBlockParry = "Caela: parry durante su bloqueo";
    private const string CaseCharges = "Caela: ganar cargas y perderlas";
    private const string CaseXenoDown = "Xeno: bajar de tramo de vida";
    private const string CaseXenoUp = "Xeno: subir de tramo de vida";
    private const string CaseXenoActive = "Xeno: activa completa (18 s)";
    private const string CaseLevee = "Levee: velocidad de la pasiva";
    private const string CaseBlade = "Blade: velocidad de la activa";

    // Estadística que debe volver a su valor inicial cuando acaban los efectos
    private class Watched
    {
        public string name;
        public StatValue stat;
        public float initial;
        public float last;
        public float lastChange;
        public bool reported;
        public string scenario;
    }

    private static readonly List<Watched> watched = new();
    private static readonly List<string> scenarios = new();
    private static readonly HashSet<string> seen = new();

    private static PlayerStats player;
    private static SOPlayerClass playerClass;

    private static float blockStart;
    private static float blockEnd;
    private static bool blocking;
    private static bool blockWrong;
    private static bool blockParry;

    private static int xenoTier;
    private static int xenoWrongFrames;

    private static int good;
    private static int bad;

#if UNITY_EDITOR
    // Llama a Tick después de los Update y las corrutinas de cada frame
    private class Runner : MonoBehaviour
    {
        private void LateUpdate()
        {
            Tick();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        player = null;
        playerClass = null;
        watched.Clear();
        scenarios.Clear();
        seen.Clear();
        good = 0;
        bad = 0;

        CombatEvents.OnParry -= OnParry;
        CombatEvents.OnParry += OnParry;
        Application.quitting -= Summary;
        Application.quitting += Summary;

        GameObject runner = new GameObject("CombatDebug (temporal)");
        Object.DontDestroyOnLoad(runner);
        runner.AddComponent<Runner>();

        Info("Comprobador de estadísticas activo");
        CheckStatValue();
    }
#endif

    /*
     * Comprobación automática al arrancar, sin jugador.
     */
    private static void CheckStatValue()
    {
        object a = new object();
        object b = new object();

        StatValue stat = new StatValue(10f);
        stat.SetFlat(a, 5f);
        stat.SetFlat(b, 3f);
        stat.SetFlat(a, 6f);
        Check(Same(stat.Current, 19f), $"Dos efectos suman sin borrarse: {stat.Current} (se espera 19)");

        stat.RemoveModifiers(a);
        Check(Same(stat.Current, 13f), $"Quitar un efecto conserva el otro: {stat.Current} (se espera 13)");

        stat = new StatValue(10f);
        stat.SetPercent(a, -0.5f);
        stat.SetPercent(b, -0.8f);
        Check(Same(stat.Current, 0f), $"Dos ralentizaciones no invierten la velocidad: {stat.Current} (se espera 0)");
    }

    private static void Tick()
    {
        if (player == null)
            player = Object.FindFirstObjectByType<PlayerStats>();

        if (player == null || player.pClass == null)
            return;

        if (playerClass != player.pClass || watched.Count == 0 || watched[0].stat != player.moveSpeed)
            StartWatching();

        CheckCaelaBlock();
        CheckXenoDamage();

        foreach (Watched w in watched)
            CheckReturn(w);
    }

    /*
     * Prepara las comprobaciones según la clase del jugador.
     */
    private static void StartWatching()
    {
        playerClass = player.pClass;
        watched.Clear();
        scenarios.Clear();
        blocking = false;
        xenoTier = -1;
        xenoWrongFrames = 0;

        bool caela = player.classPassive is CaelaPassive;
        bool xeno = player.classPassive is XenoPassive;
        bool levee = player.classPassive is LeveePassive;
        bool blade = player.classPassive is BladePassive;

        Watch("Velocidad", player.moveSpeed, levee ? CaseLevee : blade ? CaseBlade : null);
        Watch("Crítico", player.critChance, null);
        Watch("Vida máxima", player.maxHP, xeno ? CaseXenoActive : null);
        Watch("Rango melee", player.caCRange, null);
        Watch("Robo de vida", player.lifestealPercent, null);

        // El daño de Xeno cambia con su vida: se comprueba en CheckXenoDamage
        if (!xeno)
        {
            Watch("Daño melee", player.caCDmg, caela ? CaseCharges : null);
            Watch("Daño a distancia", player.distDmg, null);
        }

        if (caela)
            scenarios.Add(CaseBlockParry);

        if (xeno)
        {
            scenarios.Add(CaseXenoDown);
            scenarios.Add(CaseXenoUp);
        }

        Info($"Clase {playerClass.name}. Casos por probar: {string.Join(", ", scenarios)}");
    }

    private static void Watch(string name, StatValue stat, string scenario)
    {
        watched.Add(new Watched
        {
            name = name,
            stat = stat,
            initial = stat.Current,
            last = stat.Current,
            lastChange = Time.time,
            scenario = scenario
        });

        if (scenario != null)
            scenarios.Add(scenario);
    }

    /*
     * Informa de cada cambio y comprueba que la estadística vuelve al valor inicial.
     */
    private static void CheckReturn(Watched w)
    {
        float current = w.stat.Current;

        if (!Same(current, w.last))
        {
            if (current < 0f)
                Check(false, $"{w.name} es negativa: {current:F2}");
            else if (Same(current, w.initial))
            {
                if (w.scenario != null)
                    seen.Add(w.scenario);

                Check(true, $"{w.name} vuelve a su valor inicial: {current:F2}");
            }
            else
                Info($"{w.name}: {w.last:F2} → {current:F2} (inicial {w.initial:F2})");

            w.last = current;
            w.lastChange = Time.time;
            w.reported = false;
        }
        else if (!Same(current, w.initial) && !w.reported && Time.time - w.lastChange > MaxEffectTime)
        {
            Check(false, $"{w.name} no vuelve a su valor inicial: {current:F2} en lugar de {w.initial:F2}");
            w.reported = true;
        }
    }

    /*
     * CaelaActive avisa de que empieza su bloqueo.
     */
    [Conditional("UNITY_EDITOR")]
    public static void CaelaBlockStarted(float duration)
    {
        blocking = true;
        blockWrong = false;
        blockParry = false;
        blockStart = Time.time;
        blockEnd = Time.time + duration;
    }

    private static void OnParry(PlayerStats stats)
    {
        if (blocking && Time.time < blockEnd)
            blockParry = true;
    }

    /*
     * Durante el bloqueo, la velocidad debe ser siempre la mitad de la base.
     */
    private static void CheckCaelaBlock()
    {
        if (!blocking)
            return;

        float expected = player.moveSpeed.Base * 0.5f;

        // Margen al final: la corrutina puede retirarlo en este mismo frame
        if (Time.time < blockEnd - 0.02f)
        {
            if (!blockWrong && !Same(player.moveSpeed.Current, expected))
            {
                blockWrong = true;
                Check(false, $"Velocidad durante el bloqueo: {player.moveSpeed.Current:F2} (se espera {expected:F2}) a los {Time.time - blockStart:F2} s");
            }

            return;
        }

        blocking = false;

        if (blockParry)
            seen.Add(CaseBlockParry);

        if (!blockWrong)
            Check(true, $"Velocidad fija en {expected:F2} todo el bloqueo{(blockParry ? ", con un parry en medio" : "")}");
    }

    /*
     * El daño de Xeno debe ser la base más el porcentaje de vida máxima de su tramo.
     */
    private static void CheckXenoDamage()
    {
        if (player.classPassive is not XenoPassive passive)
            return;

        float hp = player.currentHp / player.maxHP.Current;
        int tier = hp > 0.66f ? 0 : hp > 0.33f ? 1 : 2;
        float percent = tier == 0 ? passive.highHpPercent : tier == 1 ? passive.midHpPercent : passive.lowHpPercent;
        float bonus = player.maxHP.Current * percent;

        bool ok =
            Same(player.caCDmg.Current, player.caCDmg.Base + bonus) &&
            Same(player.distDmg.Current, player.distDmg.Base + bonus);

        if (!ok)
        {
            // La pasiva y la vida pueden actualizarse con unos frames de diferencia
            xenoWrongFrames++;

            if (xenoWrongFrames == 5)
                Check(false, $"Daño de Xeno: melee {player.caCDmg.Current:F2} (se espera {player.caCDmg.Base + bonus:F2}), distancia {player.distDmg.Current:F2} (se espera {player.distDmg.Base + bonus:F2})");

            return;
        }

        xenoWrongFrames = 0;

        if (tier == xenoTier)
            return;

        if (xenoTier >= 0)
            seen.Add(tier > xenoTier ? CaseXenoDown : CaseXenoUp);

        xenoTier = tier;
        Check(true, $"Xeno con {hp * 100f:F0} % de vida: melee {player.caCDmg.Current:F2}, distancia {player.distDmg.Current:F2} (+{percent * 100f:F1} % de la vida máxima)");
    }

    private static bool Same(float a, float b)
    {
        return Mathf.Abs(a - b) < Tolerance;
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

        // Estadísticas que siguen cambiadas al parar: solo es un fallo si no hay efectos activos
        List<string> changed = new();
        foreach (Watched w in watched)
            if (!Same(w.last, w.initial))
                changed.Add(w.name);

        Info(
            $"RESUMEN: {good} BIEN, {bad} MAL. " +
            (missing.Count == 0
                ? "Todos los casos de esta clase probados"
                : "Sin probar: " + string.Join(", ", missing)) +
            (changed.Count == 0
                ? ""
                : ". Efectos aún activos al parar en: " + string.Join(", ", changed))
        );
    }
}
