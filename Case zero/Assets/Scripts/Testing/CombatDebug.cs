using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/*
 * CombatDebug (TEMPORAL)
 *
 * Comprueba en consola la tarea en curso de TASKS.md. Ahora: que al recargar la
 * escena o cambiar de clase no quede nada de la partida anterior en CombatEvents,
 * en los ScriptableObjects ni en los enemigos.
 * - F5: recarga la escena y pasa a la siguiente clase con casos por probar.
 * - F6: cambia a la siguiente clase sin recargar (opcional).
 * Los casos probados se recuerdan entre partidas y no hay que repetirlos.
 * - BIEN: ocurre lo esperado.
 * - MAL: algo no cuadra (sale como error rojo).
 *
 * Solo funciona en el editor. Para ver solo estos mensajes, escribir [PRUEBA]
 * en el buscador de la consola.
 */
public static class CombatDebug
{
#if UNITY_EDITOR
    private const BindingFlags InstanceFields =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    // Segundos tras gastar focus en los que se considera que la activa sigue en marcha
    private const float ActiveTime = 8f;

    private const string SaveKey = "CaseZero.CombatDebug.Limpieza";

    // Ya probado por Joel el 23-12-2026, antes de que se guardaran los casos
    private static readonly string[] alreadyTested =
    {
        "Class_Blade: recargar", "Class_Blade: con la activa en marcha", "Class_Blade: dash"
    };

    private static readonly List<SOPlayerClass> classes = new();
    private static readonly HashSet<string> tested = new();

    // Casos en curso: se dan por probados si las comprobaciones salen bien
    private static readonly List<string> inProgress = new();
    private static readonly HashSet<BladeEcho> knownEchoes = new();

    private static PlayerStats player;
    private static SOPlayerClass classAfterReload;
    private static float lastFocus;
    private static float lastActiveUse;
    private static int dashes;
    private static bool changed;
    private static int good;
    private static int bad;

    private class Runner : MonoBehaviour
    {
        private void Update()
        {
            if (Keyboard.current == null)
                return;

            if (Keyboard.current.f5Key.wasPressedThisFrame)
                Reload();
            else if (Keyboard.current.f6Key.wasPressedThisFrame)
                NextClass();
        }

        // Después de los Update y las corrutinas de cada frame
        private void LateUpdate()
        {
            Tick();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        player = null;
        classAfterReload = null;
        classes.Clear();
        inProgress.Clear();
        LoadTested();
        knownEchoes.Clear();
        dashes = 0;
        changed = false;
        good = 0;
        bad = 0;

        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:SOPlayerClass"))
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            classes.Add(UnityEditor.AssetDatabase.LoadAssetAtPath<SOPlayerClass>(path));
        }

        CombatEvents.OnDash -= CountDash;
        CombatEvents.OnDash += CountDash;
        Application.quitting -= Summary;
        Application.quitting += Summary;

        GameObject runner = new GameObject("CombatDebug (temporal)");
        Object.DontDestroyOnLoad(runner);
        runner.AddComponent<Runner>();

        Info("Comprobador de limpieza activo. F5: recargar y pasar a la siguiente clase por probar");
        CheckStateFields();
    }

    private static void CountDash(PlayerStats stats)
    {
        dashes++;
    }

    private static void Reload()
    {
        if (player == null)
            return;

        inProgress.Add($"{player.pClass.name}: recargar");
        MarkChange("recargar (F5)");
        classAfterReload = NextPendingClass();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /*
     * Siguiente clase con casos por probar, sin contar los que se están probando ahora.
     * Si no queda ninguna, simplemente la siguiente.
     */
    private static SOPlayerClass NextPendingClass()
    {
        int current = classes.IndexOf(player.pClass);

        for (int i = 1; i <= classes.Count; i++)
        {
            SOPlayerClass candidate = classes[(current + i) % classes.Count];

            if (PendingCases(candidate).Count > 0)
                return candidate;
        }

        return classes[(current + 1) % classes.Count];
    }

    private static List<string> PendingCases(SOPlayerClass c)
    {
        List<string> cases = new() { $"{c.name}: recargar", $"{c.name}: con la activa en marcha" };

        if (c.passive is BladePassive)
            cases.Add($"{c.name}: dash");

        cases.RemoveAll(x => tested.Contains(x) || inProgress.Contains(x));
        return cases;
    }

    private static void LoadTested()
    {
        tested.Clear();
        tested.UnionWith(alreadyTested);
        tested.UnionWith(UnityEditor.EditorPrefs.GetString(SaveKey, "").Split('|', StringSplitOptions.RemoveEmptyEntries));
    }

    private static void MarkTested(string scenario)
    {
        if (tested.Add(scenario))
            UnityEditor.EditorPrefs.SetString(SaveKey, string.Join("|", tested));
    }

    /*
     * Indica qué hay que hacer con la clase actual.
     */
    private static void ShowInstructions()
    {
        if (PendingCases(player.pClass).Count == 0)
        {
            Info($"{player.pClass.name}: ya está todo probado. F5 para seguir");
            return;
        }

        string steps = player.classPassive switch
        {
            CaelaPassive => "usa la activa, haz un parry durante el bloqueo y pulsa F5 cuando termine",
            LeveePassive => "pon el cursor sobre un enemigo, usa la activa y pulsa F5 sin matarlo",
            BladePassive => "haz un dash, usa la activa y pulsa F5",
            _ => "usa la activa y pulsa F5"
        };

        Info($"AHORA {player.pClass.name}: {steps} (antes de {ActiveTime:F0} s)");
    }

    private static void NextClass()
    {
        if (player == null || classes.Count == 0)
            return;

        MarkChange("cambiar de clase (F6)");
        int next = (classes.IndexOf(player.pClass) + 1) % classes.Count;
        player.LoadClass(classes[next]);
        AfterChange();
    }

    /*
     * Anota qué caso se está probando, según lo que haya en marcha.
     */
    private static void MarkChange(string action)
    {
        string name = player.pClass.name;
        bool active = Time.time - lastActiveUse < ActiveTime;

        if (active)
            inProgress.Add($"{name}: con la activa en marcha");

        Info($"{name}: {action}{(active ? ", con la activa en marcha" : "")}");
        changed = true;
    }

    private static void AfterChange()
    {
        lastFocus = player.currentFocus;
        lastActiveUse = -999f;
        dashes = 0;
        ShowInstructions();
    }

    private static void Tick()
    {
        // La escena termina de recargar en el frame siguiente: hasta entonces sigue el jugador anterior
        if (classAfterReload != null && player != null)
            return;

        if (player == null)
        {
            player = Object.FindFirstObjectByType<PlayerStats>();

            if (player == null || player.pClass == null)
                return;

            // Al arrancar, empieza por una clase con casos por probar
            if (classAfterReload == null && PendingCases(player.pClass).Count == 0)
                classAfterReload = NextPendingClass();

            if (classAfterReload != null && player.pClass != classAfterReload)
                player.LoadClass(classAfterReload);

            classAfterReload = null;
            AfterChange();
        }

        if (player.currentFocus < lastFocus - 1f)
            lastActiveUse = Time.time;

        lastFocus = player.currentFocus;

        if (changed)
        {
            changed = false;
            int badBefore = bad;

            CheckSubscriptions();
            CheckLeftoverState();
            CheckEnemies();

            if (bad == badBefore)
                foreach (string scenario in inProgress)
                    MarkTested(scenario);

            inProgress.Clear();
        }

        CheckEchoes();
    }

    /*
     * Cuenta las habilidades suscritas a CombatEvents. Debe haber solo las de la clase actual.
     */
    private static void CheckSubscriptions()
    {
        int count = 0;
        List<string> names = new();

        foreach (FieldInfo field in typeof(CombatEvents).GetFields(BindingFlags.Static | BindingFlags.Public))
        {
            if (field.GetValue(null) is not Delegate subscribers)
                continue;

            foreach (Delegate subscriber in subscribers.GetInvocationList())
            {
                Type owner = subscriber.Method.DeclaringType;

                if (owner == typeof(CombatDebug))
                    continue;

                count++;

                // Las funciones locales pertenecen a una clase interna de la habilidad
                names.Add($"{(owner.DeclaringType ?? owner).Name} en {field.Name}");
            }
        }

        int expected = player.classPassive switch
        {
            BladePassive => 2,
            CaelaPassive => 1,
            LeveePassive => 1,
            ZhexPassive => 1,
            _ => 0
        };

        Check(count == expected,
            $"{player.pClass.name}: {count} suscripciones a eventos (se esperan {expected})" +
            (count == 0 ? "" : ": " + string.Join(", ", names)));
    }

    /*
     * Los ScriptableObjects solo pueden guardar estado del jugador actual.
     */
    private static void CheckLeftoverState()
    {
        List<string> leftovers = new();

        foreach (ScriptableObject ability in Abilities())
        {
            foreach (FieldInfo field in ability.GetType().GetFields(InstanceFields))
            {
                if (field.GetValue(ability) is not IDictionary states)
                    continue;

                foreach (object key in states.Keys)
                {
                    bool current =
                        key as PlayerStats == player &&
                        (ability == player.classPassive || ability == player.classActive);

                    if (!current)
                        leftovers.Add($"{ability.GetType().Name}.{field.Name}");
                }
            }
        }

        Check(leftovers.Count == 0, leftovers.Count == 0
            ? "Las habilidades no guardan datos de la partida o clase anterior"
            : "Quedan datos anteriores en " + string.Join(", ", leftovers));
    }

    /*
     * Un cambio de clase no debe dejar enemigos marcados por la activa de Levee.
     */
    private static void CheckEnemies()
    {
        FieldInfo field = typeof(EnemyCombat).GetField("damageTakenModifiers", InstanceFields);
        int marked = 0;

        foreach (EnemyCombat enemy in Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None))
            if (((IDictionary)field.GetValue(enemy)).Count > 0)
                marked++;

        Check(marked == 0, $"Enemigos con vulnerabilidad de la activa anterior: {marked} (se esperan 0)");
    }

    /*
     * Cada dash de Blade debe crear un solo eco.
     */
    private static void CheckEchoes()
    {
        int created = 0;

        foreach (BladeEcho echo in Object.FindObjectsByType<BladeEcho>(FindObjectsSortMode.None))
            if (knownEchoes.Add(echo))
                created++;

        if (dashes > 0 && player.classPassive is BladePassive)
        {
            if (created == dashes)
                MarkTested($"{player.pClass.name}: dash");

            Check(created == dashes, $"Blade: {dashes} dash crea {created} eco(s)");
        }

        dashes = 0;
    }

    /*
     * Comprobación al arrancar: un campo privado que no sea readonly es estado
     * compartido por todas las partidas.
     */
    private static void CheckStateFields()
    {
        List<string> found = new();

        foreach (ScriptableObject ability in Abilities())
            foreach (FieldInfo field in ability.GetType().GetFields(InstanceFields))
                if (field.IsPrivate && !field.IsInitOnly && field.DeclaringType == ability.GetType())
                    found.Add($"{ability.GetType().Name}.{field.Name}");

        Check(found.Count == 0, found.Count == 0
            ? "Ninguna habilidad guarda estado compartido en su ScriptableObject"
            : "Estado compartido en " + string.Join(", ", found));
    }

    private static IEnumerable<ScriptableObject> Abilities()
    {
        foreach (SOPlayerClass c in classes)
        {
            if (c.passive != null)
                yield return c.passive;

            if (c.active != null)
                yield return c.active;
        }
    }

    private static void Info(string message)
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

        foreach (SOPlayerClass c in classes)
            missing.AddRange(PendingCases(c));

        Info(
            $"RESUMEN: {good} BIEN, {bad} MAL. " +
            (missing.Count == 0
                ? "Todos los casos probados"
                : "Sin probar: " + string.Join(", ", missing))
        );
    }
#endif
}
