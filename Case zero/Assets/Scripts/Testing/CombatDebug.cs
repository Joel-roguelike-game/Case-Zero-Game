using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

/*
 * CombatDebug (TEMPORAL)
 *
 * Comprueba en consola la tarea en curso de TASKS.md. Ahora: las barras de vida y
 * estabilidad de los enemigos, el relleno de la estabilidad rota, los colores de
 * rotura, el reborde de parry y la adaptación de la cámara a la ventana. Mide las barras dibujadas y las compara con los
 * valores reales del enemigo y con los tiempos esperados.
 * - F5: recarga la escena con la misma clase.
 * - F6: cambia a la siguiente clase.
 * - F7: deja la estabilidad de los enemigos a 1; el siguiente golpe la rompe.
 * - F8: quita a los enemigos un 25 % de su vida máxima, sin bajar de 1.
 * - BIEN: ocurre lo esperado.
 * - MAL: algo no cuadra (sale como error rojo).
 * Los casos probados se recuerdan entre partidas y no hay que repetirlos.
 *
 * Solo funciona en el editor. Para ver solo estos mensajes, escribir [PRUEBA]
 * en el buscador de la consola.
 */
public static class CombatDebug
{
    /*
     * EnemyCombat avisa de cada golpe recibido.
     */
    [Conditional("UNITY_EDITOR")]
    public static void EnemyHit(EnemyCombat enemy)
    {
#if UNITY_EDITOR
        Register(enemy).newHit = true;
#endif
    }

    /*
     * EnemyCombat avisa de cada parry que marca al enemigo.
     */
    [Conditional("UNITY_EDITOR")]
    public static void EnemyParried(EnemyCombat enemy)
    {
#if UNITY_EDITOR
        Register(enemy).newParry = true;
#endif
    }

#if UNITY_EDITOR
    private const string SaveKey = "CaseZero.CombatDebug.Barras";

    // Tiempo pedido en TASKS.md, independiente del configurado en EnemyBars
    private const float ExpectedVisibleTime = 3f;
    private const float ExpectedRefillTime = 5f;

    private const string CaseHit = "aparecen al golpear";
    private const string CaseFade = "desaparecen a los 3 s";
    private const string CaseAgain = "vuelven a aparecer con otro golpe";
    private const string CaseBroken = "vida dorada y estabilidad gris al romperse (F7)";
    private const string CaseRefill = "la estabilidad se rellena en 5 s";
    private const string CaseNormal = "vuelven el rojo y el blanco al recuperarse (golpear tras romperla, sin parar)";
    private const string CaseParry = "reborde al hacer parry";
    private const string CaseParryEnd = "el reborde se quita al golpear tras el parry";
    private const string CaseSeveral = "dos enemigos a la vez";
    private const string CaseDeath = "muerte del enemigo (F8)";

    private const string CaseCamNormal = "cámara en 16:9";
    private const string CaseCamWide = "cámara en ventana ancha (21:9 o más)";
    private const string CaseCamNarrow = "cámara en ventana estrecha (4:3 o menos)";
    private const string CaseCamResize = "cambiar la ventana durante la partida";

    private static readonly string[] allCases =
    {
        CaseHit, CaseFade, CaseAgain, CaseSeveral, CaseDeath,
        CaseBroken, CaseRefill, CaseNormal, CaseParry, CaseParryEnd,
        CaseCamNormal, CaseCamWide, CaseCamNarrow, CaseCamResize
    };

    private class Tracked
    {
        public EnemyCombat enemy;
        public EnemyStats stats;
        public string name;
        public float lastHit;
        public int hitFrame;
        public bool newHit;
        public bool newParry;
        public bool parried;
        public float brokenSince = -1f;
        public bool recovered;
        public bool wasHidden;
        public bool fading;
        public bool hidden;
        public bool failed;
        public bool died;
    }

    private static readonly List<Tracked> trackedEnemies = new();
    private static readonly List<SOPlayerClass> classes = new();
    private static readonly HashSet<string> tested = new();

    private static PlayerStats player;
    private static SOPlayerClass classAfterReload;
    private static float cameraAspect;
    private static float cameraAspectSince;
    private static bool cameraReported;
    private static bool cameraFailed;
    private static int cameraShapes;
    private static int good;
    private static int bad;

    // Después de EnemyBars, para medir las barras ya actualizadas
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
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            else if (Keyboard.current.f6Key.wasPressedThisFrame && classes.Count > 0)
            {
                int next = (classes.IndexOf(player.pClass) + 1) % classes.Count;
                player.LoadClass(classes[next]);
                Info($"Clase {player.pClass.name}");
            }
            else if (Keyboard.current.f7Key.wasPressedThisFrame)
                WeakenEnemies();
            else if (Keyboard.current.f8Key.wasPressedThisFrame)
                DamageEnemies();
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
        trackedEnemies.Clear();
        classes.Clear();
        cameraAspect = 0f;
        cameraShapes = 0;
        good = 0;
        bad = 0;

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

        Info("Comprobador de barras y cámara activo. F5: recargar. F6: clase. F7: estabilidad a 1. F8: -25 % de vida. Sin probar: " + MissingText());
    }

    private static void WeakenEnemies()
    {
        foreach (EnemyStats enemy in Object.FindObjectsByType<EnemyStats>(FindObjectsSortMode.None))
            if (!enemy.stabilityBroken)
                enemy.currentStability = 1f;

        Info("Estabilidad de los enemigos a 1: el siguiente golpe la rompe");
    }

    private static void DamageEnemies()
    {
        foreach (EnemyStats enemy in Object.FindObjectsByType<EnemyStats>(FindObjectsSortMode.None))
            if (enemy.currentHealth > 0f)
                enemy.currentHealth = Mathf.Max(1f, enemy.currentHealth - (enemy.baseHealth * 0.25f));

        Info("Vida de los enemigos reducida un 25 %. Con 1 de vida, el siguiente golpe los mata");
    }

    private static Tracked Register(EnemyCombat enemy)
    {
        Tracked t = trackedEnemies.Find(x => x.enemy == enemy);

        if (t == null)
        {
            t = new Tracked { enemy = enemy, stats = enemy.GetComponent<EnemyStats>(), name = enemy.name };
            trackedEnemies.Add(t);
        }

        t.wasHidden = t.hidden;
        t.lastHit = Time.time;
        t.hitFrame = Time.frameCount;
        t.fading = false;
        t.hidden = false;
        t.failed = false;
        t.died = enemy.health.isDead;
        return t;
    }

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
        }

        CheckCamera();

        // Enemigos destruidos, por muerte o al recargar la escena
        trackedEnemies.RemoveAll(t => t.enemy == null);

        int visible = 0;

        foreach (Tracked t in trackedEnemies)
        {
            CheckRefill(t);

            if (CheckBars(t))
                visible++;
        }

        if (visible > 1 && !tested.Contains(CaseSeveral))
            Pass(CaseSeveral, $"{visible} enemigos con sus propias barras a la vez");
    }

    /*
     * Comprueba en cada frame que la vista no se sale de la imagen de la sala y que
     * el jugador está dentro. Da un único aviso por forma de ventana, tras 1 s estable.
     */
    private static void CheckCamera()
    {
        Camera cam = Camera.main;
        CameraFollow follow = cam != null ? cam.GetComponent<CameraFollow>() : null;

        if (follow == null || follow.roomCollider == null)
            return;

        SpriteRenderer room = follow.roomCollider.GetComponentInParent<SpriteRenderer>();

        if (room == null)
            return;

        if (Mathf.Abs(cam.aspect - cameraAspect) > 0.001f)
        {
            cameraAspect = cam.aspect;
            cameraAspectSince = Time.unscaledTime;
            cameraReported = false;
            cameraFailed = false;
        }

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector2 center = cam.transform.position;
        Vector2 playerPosition = player.transform.position;
        Bounds image = room.bounds;

        bool outside =
            center.x - halfWidth < image.min.x - 0.01f || center.x + halfWidth > image.max.x + 0.01f ||
            center.y - halfHeight < image.min.y - 0.01f || center.y + halfHeight > image.max.y + 0.01f;
        bool playerLost =
            Mathf.Abs(playerPosition.x - center.x) > halfWidth || Mathf.Abs(playerPosition.y - center.y) > halfHeight;

        string view = $"ventana {cam.pixelWidth}x{cam.pixelHeight} ({cam.aspect:F2}:1), se ven {halfWidth * 2f:F1} x {halfHeight * 2f:F1} unidades";

        if (outside || playerLost)
        {
            if (cameraFailed)
                return;

            cameraFailed = true;
            bad++;
            Debug.LogError($"<color=red>[PRUEBA] MAL</color> Cámara: {(outside ? "se ve el exterior de la sala" : "el jugador queda fuera de la vista")}, {view}");
            return;
        }

        if (cameraReported || cameraFailed || Time.unscaledTime - cameraAspectSince < 1f)
            return;

        cameraReported = true;
        cameraShapes++;

        string shape = cam.aspect > 2.3f ? CaseCamWide
            : cam.aspect < 1.34f ? CaseCamNarrow
            : Mathf.Abs(cam.aspect - (16f / 9f)) < 0.02f ? CaseCamNormal
            : null;

        // Otras formas también se comprueban, pero no completan ningún caso
        if (shape != null)
            Pass(shape, $"Cámara: {view}");
        else
            Info($"Cámara correcta: {view}");

        if (cameraShapes == 2)
            Pass(CaseCamResize, "Cámara: se adapta al cambiar la ventana durante la partida");
    }

    /*
     * Compara el relleno de la estabilidad rota con el esperado: de 0 al máximo en 5 s.
     * Se revisa aunque las barras ya no se vean.
     */
    private static void CheckRefill(Tracked t)
    {
        if (t.died)
            return;

        float margin = Time.deltaTime + 0.05f;

        if (t.stats.stabilityBroken)
        {
            if (t.brokenSince < 0f)
                t.brokenSince = Time.time;

            float elapsed = Time.time - t.brokenSince;
            float expected = Mathf.Clamp01(elapsed / ExpectedRefillTime);
            float real = t.stats.currentStability / t.stats.baseStability;

            // Margen de un paso de 0,1 s más un frame
            if (Mathf.Abs(real - expected) > (0.1f + margin) / ExpectedRefillTime)
                Fail(t, $"estabilidad al {real * 100f:F0} % a los {elapsed:F2} s de romperse (se espera {expected * 100f:F0} %)");
            else if (elapsed > ExpectedRefillTime + margin)
                Fail(t, $"la estabilidad sigue rota a los {elapsed:F2} s");
        }
        else if (t.brokenSince >= 0f)
        {
            float elapsed = Time.time - t.brokenSince;
            t.brokenSince = -1f;
            t.recovered = true;

            if (Mathf.Abs(elapsed - ExpectedRefillTime) > margin)
                Fail(t, $"la estabilidad se recupera a los {elapsed:F2} s (se esperan {ExpectedRefillTime:F0} s)");
            else if (!t.failed)
                Pass(CaseRefill, $"{t.name}: estabilidad de 0 a {t.stats.baseStability:F0} en {elapsed:F2} s");
        }
    }

    /*
     * Revisa las barras de un enemigo. Devuelve true si se ven por completo y son correctas.
     */
    private static bool CheckBars(Tracked t)
    {
        if (t.hidden || t.failed)
            return false;

        EnemyBars bars = t.enemy.GetComponentInChildren<EnemyBars>();

        if (bars == null)
        {
            Fail(t, "no tiene barras");
            return false;
        }

        SpriteRenderer health = bars.transform.Find("Health").GetComponent<SpriteRenderer>();
        SpriteRenderer stability = bars.transform.Find("Stability").GetComponent<SpriteRenderer>();
        SpriteRenderer parryBorder = bars.transform.Find("ParryTop").GetComponent<SpriteRenderer>();
        float alpha = health.enabled ? health.color.a : 0f;
        float elapsed = Time.time - t.lastHit;
        float margin = Time.deltaTime + 0.05f;

        // Barras recién creadas: pueden dibujarse en el frame siguiente
        if (alpha <= 0f && Time.frameCount == t.hitFrame)
            return false;

        if (alpha <= 0f)
        {
            float expectedEnd = (t.died ? 0f : ExpectedVisibleTime) + bars.fadeTime;

            if (elapsed < expectedEnd - margin)
                Fail(t, $"las barras desaparecen demasiado pronto: a los {elapsed:F2} s");
            else if (!t.fading)
                Fail(t, "las barras desaparecen de golpe, sin desvanecerse");
            else
            {
                t.hidden = true;
                Pass(t.died ? CaseDeath : CaseFade, $"{t.name}: las barras terminan de desvanecerse a los {elapsed:F2} s del último golpe{(t.died ? " (muerto)" : "")}");
            }

            return false;
        }

        if (alpha < 1f)
        {
            t.fading = true;

            if (!t.died && elapsed < ExpectedVisibleTime - margin)
                Fail(t, $"las barras empiezan a desvanecerse a los {elapsed:F2} s (se esperan {ExpectedVisibleTime:F0} s)");
        }
        else if (elapsed > ExpectedVisibleTime + margin || (t.died && elapsed > margin))
            Fail(t, $"las barras siguen visibles a los {elapsed:F2} s del último golpe");

        // Tamaño real en pantalla de cada barra respecto a su ancho completo
        float healthShown = health.bounds.size.x / bars.width;
        float stabilityShown = stability.bounds.size.x / bars.width;
        float healthReal = Mathf.Clamp01(t.stats.currentHealth / t.stats.baseHealth);
        float stabilityReal = Mathf.Clamp01(t.stats.currentStability / t.stats.baseStability);

        string values =
            $"vida {Mathf.Max(0f, t.stats.currentHealth):F0}/{t.stats.baseHealth:F0} (barra al {healthShown * 100f:F1} %), " +
            $"estabilidad {t.stats.currentStability:F0}/{t.stats.baseStability:F0} (barra al {stabilityShown * 100f:F1} %)";

        if (Mathf.Abs(healthShown - healthReal) > 0.005f || Mathf.Abs(stabilityShown - stabilityReal) > 0.005f)
            Fail(t, "las barras no coinciden: " + values);
        else if (health.bounds.min.y < t.enemy.GetComponent<SpriteRenderer>().bounds.max.y)
            Fail(t, "las barras no están por encima del enemigo");
        else if (stability.bounds.max.y > health.bounds.min.y)
            Fail(t, "la barra de estabilidad no está debajo de la de vida");
        else if (!SameColor(health.color, t.stats.stabilityBroken ? bars.healthBrokenColor : bars.healthColor))
            Fail(t, $"color de vida incorrecto con la estabilidad {(t.stats.stabilityBroken ? "rota" : "sin romper")}");
        else if (!SameColor(stability.color, t.stats.stabilityBroken ? bars.stabilityBrokenColor : bars.stabilityColor))
            Fail(t, $"color de estabilidad incorrecto con la estabilidad {(t.stats.stabilityBroken ? "rota" : "sin romper")}");
        else if (parryBorder.enabled != t.enemy.IsParryAffected)
            Fail(t, t.enemy.IsParryAffected ? "marcado por parry y sin reborde" : "tiene reborde sin estar marcado por parry");

        if (t.failed)
            return false;

        if (t.newParry)
        {
            t.newParry = false;
            t.parried = true;
            Pass(CaseParry, $"{t.name}: marcado por parry, con reborde");
        }

        if (t.recovered)
        {
            t.recovered = false;

            if (!t.stats.stabilityBroken)
                Pass(CaseNormal, $"{t.name}: vida en rojo y estabilidad en blanco tras recuperarse");
        }

        if (t.newHit)
        {
            t.newHit = false;

            if (t.parried && !t.enemy.IsParryAffected)
            {
                t.parried = false;
                Pass(CaseParryEnd, $"{t.name}: el golpe gasta el parry y quita el reborde");
            }

            Pass(CaseHit, $"{t.name}: {values}");

            if (t.wasHidden)
                Pass(CaseAgain, $"{t.name}: las barras vuelven a aparecer");

            if (t.stats.stabilityBroken && !t.died)
                Pass(CaseBroken, $"{t.name}: estabilidad rota, vida dorada y estabilidad gris");
        }

        return alpha >= 1f;
    }

    private static bool SameColor(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f;
    }

    private static void Pass(string scenario, string message)
    {
        good++;
        Debug.Log($"<color=lime>[PRUEBA] BIEN</color> {message}");

        if (!tested.Add(scenario))
            return;

        UnityEditor.EditorPrefs.SetString(SaveKey, string.Join("|", tested));
        Info("Sin probar: " + MissingText());
    }

    // Un solo aviso por golpe, para no llenar la consola
    private static void Fail(Tracked t, string message)
    {
        if (t.failed)
            return;

        t.failed = true;
        bad++;
        Debug.LogError($"<color=red>[PRUEBA] MAL</color> {t.name}: {message}");
    }

    private static string MissingText()
    {
        List<string> missing = new();

        foreach (string c in allCases)
            if (!tested.Contains(c))
                missing.Add(c);

        return missing.Count == 0 ? "nada, todos los casos probados" : string.Join(", ", missing);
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
