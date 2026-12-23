using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

/*
 * CombatDebug (TEMPORAL)
 *
 * Comprueba en consola, durante la partida normal:
 * - Que el robo de vida de Caela cura lo previsto.
 * - Que un enemigo muerto deja de actuar hasta que desaparece.
 *
 * - F5: recarga la escena con la misma clase. F6: cambia de clase.
 * - BIEN: ocurre lo esperado.
 * - MAL: algo no cuadra (sale como error rojo).
 *
 * Solo funciona en el editor. Para ver solo estos mensajes, escribir [PRUEBA]
 * en el buscador de la consola.
 */
public static class CombatDebug
{
    /*
     * PlayerAttack avisa antes y después de intentar el robo de vida de cada golpe.
     */
    [Conditional("UNITY_EDITOR")]
    public static void BeforeLifesteal(PlayerStats owner)
    {
#if UNITY_EDITOR
        hpBeforeLifesteal = owner.currentHp;
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void AfterLifesteal(PlayerStats owner)
    {
#if UNITY_EDITOR
        CheckLifesteal(owner);
#endif
    }

    /*
     * EnemyCombat avisa de cada golpe que mata a un enemigo.
     */
    [Conditional("UNITY_EDITOR")]
    public static void EnemyKilled(EnemyCombat enemy)
    {
#if UNITY_EDITOR
        WatchDeath(enemy);
#endif
    }

#if UNITY_EDITOR
    // Valores pedidos en el diseño, independientes de los configurados en el juego
    private const float ExpectedLifesteal = 0.025f;
    private const float ExpectedCooldown = 1f;

    // Seguimiento de un enemigo desde que muere hasta que desaparece
    private class DeathWatch
    {
        public EnemyCombat enemy;
        public string name;
        public MonoBehaviour ai;
        public readonly Dictionary<FieldInfo, bool> aiState = new();
        public readonly HashSet<EnemyCombat> known = new();
        public float time;
        public bool positionSaved;
        public Vector3 position;
        public bool failed;
    }

    private static readonly List<DeathWatch> watches = new();
    private static readonly List<SOPlayerClass> classes = new();

    private static PlayerStats player;
    private static SOPlayerClass classAfterReload;
    private static int good;
    private static int bad;

    private static float hpBeforeLifesteal;
    private static float lastHealTime;

    private static float previousHp;

    [DefaultExecutionOrder(1000)]
    private class Runner : MonoBehaviour
    {
        private void Update()
        {
            if (Keyboard.current == null || player == null)
                return;

            if (Keyboard.current.f5Key.wasPressedThisFrame)
            {
                classAfterReload = player.pClass;
                watches.Clear();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            else if (Keyboard.current.f6Key.wasPressedThisFrame && classes.Count > 0)
            {
                int next = (classes.IndexOf(player.pClass) + 1) % classes.Count;
                player.LoadClass(classes[next]);
                Info($"Clase {player.pClass.name}");
            }
        }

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
        lastHealTime = -999f;
        watches.Clear();
        classes.Clear();
        good = 0;
        bad = 0;

        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:SOPlayerClass"))
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            classes.Add(UnityEditor.AssetDatabase.LoadAssetAtPath<SOPlayerClass>(path));
        }

        Application.quitting -= Summary;
        Application.quitting += Summary;

        GameObject runner = new GameObject("CombatDebug (temporal)");
        Object.DontDestroyOnLoad(runner);
        runner.AddComponent<Runner>();

        Info("Comprobador de robo de vida y muerte activo. F5: recargar. F6: cambiar de clase");
    }

    // =========================
    // ROBO DE VIDA
    // =========================

    private static void CheckLifesteal(PlayerStats owner)
    {
        int charges = GetCharges(owner);
        bool onCooldown = Time.time < lastHealTime + ExpectedCooldown;
        bool shouldHeal = charges > 0 && !onCooldown;

        float full = owner.maxHP.Current * ExpectedLifesteal * charges;
        float room = owner.maxHP.Current - hpBeforeLifesteal;
        float expected = shouldHeal ? Mathf.Min(full, room) : 0f;
        float healed = owner.currentHp - hpBeforeLifesteal;

        if (shouldHeal)
            lastHealTime = Time.time;

        string detail =
            $"{charges} cargas, vida {hpBeforeLifesteal:F1} -> {owner.currentHp:F1} de {owner.maxHP.Current:F0}: " +
            $"cura {healed:F2} (se espera {expected:F2}{(charges > 0 && onCooldown ? ", ya curó hace menos de 1 s" : "")})";

        if (Mathf.Abs(healed - expected) > 0.01f)
            Fail("Robo de vida: " + detail);
        else if (charges > 0)
            Pass("Robo de vida: " + detail);
    }

    private static int GetCharges(PlayerStats owner)
    {
        return owner.classPassive is CaelaPassive passive ? passive.GetCharges(owner) : 0;
    }

    // =========================
    // MUERTE DE ENEMIGOS
    // =========================

    /*
     * Guarda el estado del enemigo al morir. Hasta que desaparezca no debe cambiar nada.
     */
    private static void WatchDeath(EnemyCombat enemy)
    {
        DeathWatch w = new DeathWatch
        {
            enemy = enemy,
            name = enemy.name,
            time = Time.time
        };

        foreach (MonoBehaviour script in enemy.GetComponents<MonoBehaviour>())
        {
            string type = script.GetType().Name;

            if (type.EndsWith("AI") || type == nameof(EnemyMovement))
                w.ai = script;
        }

        if (w.ai != null)
            foreach (FieldInfo field in w.ai.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (field.FieldType == typeof(bool) && field.DeclaringType == w.ai.GetType())
                    w.aiState[field] = (bool)field.GetValue(w.ai);

        w.known.UnionWith(Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None));
        watches.Add(w);
    }

    private static void CheckDeaths()
    {
        if (watches.Count > 0)
        {
            EnemyCombat[] enemies = Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None);
            bool livingNecromancer = false;
            bool anyLiving = false;

            foreach (EnemyCombat e in enemies)
            {
                if (e.health.isDead)
                    continue;

                anyLiving = true;
                livingNecromancer |= e.GetComponent<EnemyNecromancerAI>() != null;
            }

            // Si no queda nada vivo ni ataques sueltos, solo un muerto puede haber hecho daño
            bool nothingElse = !anyLiving &&
                Object.FindFirstObjectByType<EnemyProjectile>() == null &&
                Object.FindFirstObjectByType<ToxicPuddle>() == null;

            foreach (DeathWatch w in watches)
                CheckDeath(w, enemies, livingNecromancer, nothingElse);

            watches.RemoveAll(w => w.enemy == null || w.failed);
        }

        previousHp = player.currentHp;
    }

    private static void CheckDeath(DeathWatch w, EnemyCombat[] enemies, bool livingNecromancer, bool nothingElse)
    {
        if (w.enemy == null)
        {
            Pass($"{w.name} no hace nada tras morir ({Time.time - w.time:F1} s)");
            return;
        }

        string error = null;

        foreach (KeyValuePair<FieldInfo, bool> state in w.aiState)
            if ((bool)state.Key.GetValue(w.ai) != state.Value)
                error = $"su IA sigue activa ({state.Key.Name} pasa a {!state.Value})";

        // Se espera un momento para que termine el último paso de física
        if (!w.positionSaved && Time.time - w.time > 0.1f)
        {
            w.positionSaved = true;
            w.position = w.enemy.transform.position;
        }
        else if (w.positionSaved && Vector3.Distance(w.position, w.enemy.transform.position) > 0.05f)
            error = "se mueve";

        if (nothingElse && player.currentHp < previousHp - 0.01f)
            error = "hace daño al jugador";

        if (!livingNecromancer)
            foreach (EnemyCombat e in enemies)
                if (!w.known.Contains(e))
                    error = $"ha aparecido {e.name}";

        if (error == null)
            return;

        w.failed = true;
        Fail($"{w.name} muerto hace {Time.time - w.time:F2} s: {error}");
    }

    // =========================
    // COMÚN
    // =========================

    private static void Tick()
    {
        if (player == null)
        {
            player = Object.FindFirstObjectByType<PlayerStats>();

            if (player == null || player.pClass == null)
                return;

            if (classAfterReload != null && player.pClass != classAfterReload)
                player.LoadClass(classAfterReload);

            classAfterReload = null;
            lastHealTime = -999f;
            previousHp = player.currentHp;
        }

        CheckDeaths();
    }

    private static void Pass(string message)
    {
        good++;
        Debug.Log($"<color=lime>[PRUEBA] BIEN</color> {message}");
    }

    private static void Fail(string message)
    {
        bad++;
        Debug.LogError($"<color=red>[PRUEBA] MAL</color> {message}");
    }

    private static void Info(string message)
    {
        Debug.Log($"<color=cyan>[PRUEBA] INFO</color> {message}");
    }

    private static void Summary()
    {
        Info($"RESUMEN: {good} BIEN, {bad} MAL");
    }
#endif
}
