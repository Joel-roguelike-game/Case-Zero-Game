using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

/*
 * CombatDebug (TEMPORAL)
 *
 * Comprueba en consola, durante la partida normal:
 * - Que el HUD muestra los valores reales del jugador y cabe en la ventana.
 * - Que el robo de vida de Caela cura lo previsto.
 * - Que un enemigo muerto deja de actuar hasta que desaparece.
 *
 * - F5: recarga la escena con la misma clase. F6: cambia de clase.
 * - F7: da 25 de experiencia, para probar la barra. Matar aún no la da (fase 4).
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

    private const string SaveKey = "CaseZero.CombatDebug.Hud";

    private const string CaseHealth = "la vida baja";
    private const string CaseStamina = "la stamina baja";
    private const string CaseStaminaUp = "la stamina se recupera";
    private const string CaseFocus = "el focus baja";
    private const string CaseAmmo = "la munición baja";
    private const string CaseXp = "la experiencia sube (F7)";
    private const string CaseLevel = "sube de nivel (F7)";
    private const string CaseClass = "cambio de clase (F6)";
    private const string CaseWindow = "cambio de tamaño de la ventana";

    private static readonly string[] allCases =
    {
        CaseHealth, CaseStamina, CaseStaminaUp, CaseFocus, CaseAmmo,
        CaseXp, CaseLevel, CaseClass, CaseWindow
    };

    // Valores del jugador en el frame anterior
    private struct HudValues
    {
        public SOPlayerClass playerClass;
        public float hp;
        public float stamina;
        public float focus;
        public int ammo;
        public float xp;
        public int level;
        public Vector2Int window;
    }

    private static HudValues lastHud;
    private static bool hudFailed;
    private static float hudOutsideSince;
    private static readonly HashSet<string> tested = new();
    private static readonly HashSet<string> testedNow = new();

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
            else if (Keyboard.current.f7Key.wasPressedThisFrame)
                GiveXp(25f);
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
        hudFailed = false;
        hudOutsideSince = -1f;

        testedNow.Clear();
        tested.Clear();
        tested.UnionWith(UnityEditor.EditorPrefs.GetString(SaveKey, "").Split('|', StringSplitOptions.RemoveEmptyEntries));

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

        Info("Comprobador del HUD activo. F5: recargar. F6: cambiar de clase. F7: +25 de experiencia. Sin probar: " + MissingText());
    }

    // =========================
    // HUD
    // =========================

    /*
     * Solo para la prueba: subir de nivel de verdad, con sus mejoras, es de la fase 4.
     */
    private static void GiveXp(float amount)
    {
        player.xP += amount;

        while (player.xP >= player.XpToNextLevel)
        {
            player.xP -= player.XpToNextLevel;
            player.level++;
        }

        Info($"+{amount:F0} de experiencia: nivel {player.level}, {player.xP:F0}/{player.XpToNextLevel:F0}");
    }

    /*
     * Compara lo dibujado en el HUD con los valores reales del jugador, en cada frame.
     */
    private static void CheckHud()
    {
        PlayerHUD hud = Object.FindFirstObjectByType<PlayerHUD>();
        string error = null;

        if (hud == null)
            error = "no existe";
        else
        {
            CheckBar(hud, "Health", player.currentHp, player.maxHP.Current, ref error);
            CheckBar(hud, "Stamina", player.currentStamina, player.maxStamina.Current, ref error);
            CheckBar(hud, "Focus", player.currentFocus, player.maxFocus.Current, ref error);
            CheckBar(hud, "Experience", player.xP, player.XpToNextLevel, ref error);
            CheckText(hud, "Level", player.level, ref error);
            CheckText(hud, "Ammo", player.currentAmmo, ref error);

            // El Canvas tarda un frame en adaptarse a una ventana nueva
            if (IsInsideWindow(hud))
                hudOutsideSince = -1f;
            else if (hudOutsideSince < 0f)
                hudOutsideSince = Time.unscaledTime;
            else if (Time.unscaledTime - hudOutsideSince > 0.5f)
                error = $"se sale de la ventana de {Screen.width}x{Screen.height}";
        }

        HudValues now = new HudValues
        {
            playerClass = player.pClass,
            hp = player.currentHp,
            stamina = player.currentStamina,
            focus = player.currentFocus,
            ammo = player.currentAmmo,
            xp = player.xP,
            level = player.level,
            window = new Vector2Int(Screen.width, Screen.height)
        };
        HudValues last = lastHud;
        lastHud = now;

        if (error != null)
        {
            // Un solo aviso hasta que vuelva a estar bien
            if (!hudFailed)
                Fail("HUD: " + error);

            hudFailed = true;
            return;
        }

        hudFailed = false;

        if (last.playerClass == null)
            return;

        if (now.playerClass != last.playerClass)
        {
            PassCase(CaseClass, $"muestra los valores de {now.playerClass.name}");
            return;
        }

        if (now.hp < last.hp)
            PassCase(CaseHealth, $"vida {last.hp:F0} -> {now.hp:F0}");

        if (now.stamina < last.stamina)
            PassCase(CaseStamina, $"stamina {last.stamina:F0} -> {now.stamina:F0}");
        else if (now.stamina > last.stamina)
            PassCase(CaseStaminaUp, $"stamina {last.stamina:F0} -> {now.stamina:F0}");

        if (now.focus < last.focus)
            PassCase(CaseFocus, $"focus {last.focus:F0} -> {now.focus:F0}");

        if (now.ammo < last.ammo)
            PassCase(CaseAmmo, $"munición {last.ammo} -> {now.ammo}");

        if (now.level > last.level)
            PassCase(CaseLevel, $"nivel {last.level} -> {now.level}");
        else if (now.xp > last.xp)
            PassCase(CaseXp, $"experiencia {last.xp:F0} -> {now.xp:F0}");

        if (now.window != last.window && hudOutsideSince < 0f)
            PassCase(CaseWindow, $"cabe en la ventana de {now.window.x}x{now.window.y}");
    }

    private static void CheckBar(PlayerHUD hud, string barName, float current, float max, ref string error)
    {
        RectTransform bar = (RectTransform)hud.transform.Find("Panel/" + barName);
        RectTransform fill = (RectTransform)bar.Find("Fill");
        float shown = fill.rect.width / bar.rect.width;
        float real = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (Mathf.Abs(shown - real) > 0.005f)
            error = $"la barra {barName} está al {shown * 100f:F1} % y debería estar al {real * 100f:F1} % ({current:F1}/{max:F1})";
    }

    private static void CheckText(PlayerHUD hud, string textName, int value, ref string error)
    {
        TMP_Text text = hud.transform.Find("Panel/" + textName).GetComponent<TMP_Text>();

        // Sin forzar la malla, el texto escrito con SetText aún no se puede leer
        text.ForceMeshUpdate();

        if (!text.GetParsedText().EndsWith(" " + value))
            error = $"el texto {textName} muestra \"{text.GetParsedText()}\" y el valor es {value}";
    }

    private static bool IsInsideWindow(PlayerHUD hud)
    {
        // En un Canvas Overlay, las coordenadas de mundo son píxeles
        Vector3[] corners = new Vector3[4];
        ((RectTransform)hud.transform.Find("Panel")).GetWorldCorners(corners);

        return corners[0].x >= -0.5f && corners[0].y >= -0.5f &&
               corners[2].x <= Screen.width + 0.5f && corners[2].y <= Screen.height + 0.5f;
    }

    // Cada caso se muestra una vez por partida, para no llenar la consola
    private static void PassCase(string scenario, string message)
    {
        if (!testedNow.Add(scenario))
            return;

        Pass($"HUD, {scenario}: {message}");

        if (!tested.Add(scenario))
            return;

        UnityEditor.EditorPrefs.SetString(SaveKey, string.Join("|", tested));
        Info("Sin probar: " + MissingText());
    }

    private static string MissingText()
    {
        List<string> missing = new();

        foreach (string c in allCases)
            if (!tested.Contains(c))
                missing.Add(c);

        return missing.Count == 0 ? "nada, todos los casos probados" : string.Join(", ", missing);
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
            lastHud = default;
        }

        CheckHud();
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
        Info($"RESUMEN: {good} BIEN, {bad} MAL. Sin probar: {MissingText()}");
    }
#endif
}
