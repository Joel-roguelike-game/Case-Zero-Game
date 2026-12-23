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
 * Comprueba en consola la tarea en curso de TASKS.md. Ahora: que el daño de todos
 * los ataques del jugador sea el mismo que antes de unificar su cálculo. Calcula
 * por su cuenta el daño esperado de cada golpe y lo compara con el recibido.
 * - F5: recarga la escena con la misma clase (focus y enemigos nuevos).
 * - F6: cambia a la siguiente clase.
 * - F7: deja la estabilidad de los enemigos a 1; el siguiente golpe la rompe.
 * - BIEN: ocurre lo esperado.
 * - MAL: algo no cuadra (sale como error rojo).
 * Los casos probados se recuerdan entre partidas y no hay que repetirlos.
 *
 * Solo funciona en el editor. Para ver solo estos mensajes, escribir [PRUEBA]
 * en el buscador de la consola.
 */
public static class CombatDebug
{
    public const string Melee = "Melee";
    public const string Ranged = "Distancia";
    public const string EchoMelee = "Eco melee";
    public const string EchoRanged = "Eco a distancia";
    public const string Explosion = "Explosión de Blade";

    /*
     * Cada ataque avisa justo antes de golpear.
     */
    [Conditional("UNITY_EDITOR")]
    public static void BeforeHit(string attack, PlayerStats owner, EnemyCombat enemy)
    {
#if UNITY_EDITOR
        ExpectHit(attack, owner, enemy);
#endif
    }

#if UNITY_EDITOR
    private const BindingFlags PrivateField = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string SaveKey = "CaseZero.CombatDebug.CalculoDano";

    private const string CaseNormal = "golpe normal";
    private const string CaseCrit = "crítico";
    private const string CaseParry = "tras un parry";
    private const string CaseBroken = "con estabilidad rota (F7)";
    private const string CaseBoth = "parry y estabilidad rota a la vez";

    // Blade puede hacer todos los ataques
    private static readonly string[] allCases =
    {
        Melee, Ranged, EchoMelee, EchoRanged, Explosion,
        CaseNormal, CaseCrit, CaseParry, CaseBroken, CaseBoth
    };

    // Golpe esperado, con el estado del enemigo y del jugador antes de golpear
    private class Expected
    {
        public string attack;
        public EnemyCombat enemy;
        public float damage;
        public float critMultiplier;
        public bool parry;
        public bool broken;
        public float stability;
    }

    private static readonly List<SOPlayerClass> classes = new();
    private static readonly HashSet<string> tested = new();

    private static Expected pending;
    private static PlayerStats player;
    private static SOPlayerClass classAfterReload;
    private static int good;
    private static int bad;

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
        }

        private void LateUpdate()
        {
            Tick();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        pending = null;
        player = null;
        classAfterReload = null;
        classes.Clear();
        good = 0;
        bad = 0;

        tested.Clear();
        tested.UnionWith(UnityEditor.EditorPrefs.GetString(SaveKey, "").Split('|', StringSplitOptions.RemoveEmptyEntries));

        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:SOPlayerClass"))
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            classes.Add(UnityEditor.AssetDatabase.LoadAssetAtPath<SOPlayerClass>(path));
        }

        CombatEvents.OnPlayerHit -= CheckHit;
        CombatEvents.OnPlayerHit += CheckHit;
        Application.quitting -= Summary;
        Application.quitting += Summary;

        GameObject runner = new GameObject("CombatDebug (temporal)");
        Object.DontDestroyOnLoad(runner);
        runner.AddComponent<Runner>();

        Info("Comprobador de daño activo. F5: recargar. F6: siguiente clase. F7: romper estabilidad con el siguiente golpe");
    }

    private static void Tick()
    {
        if (player == null)
        {
            player = Object.FindFirstObjectByType<PlayerStats>();

            if (player == null || player.pClass == null)
                return;

            // Al arrancar, empieza con Blade si queda algo por probar
            if (classAfterReload == null && MissingCases().Count > 0)
                classAfterReload = classes.Find(c => c.passive is BladePassive);

            if (classAfterReload != null && player.pClass != classAfterReload)
                player.LoadClass(classAfterReload);

            classAfterReload = null;
            Info($"Clase {player.pClass.name}. Sin probar: {MissingText()}");
        }

        if (pending != null)
        {
            Check(false, $"{pending.attack}: el golpe no ha llegado al enemigo");
            pending = null;
        }
    }

    private static void WeakenEnemies()
    {
        foreach (EnemyStats enemy in Object.FindObjectsByType<EnemyStats>(FindObjectsSortMode.None))
            if (!enemy.stabilityBroken)
                enemy.currentStability = 1f;

        Info("Estabilidad de los enemigos a 1: el siguiente golpe la rompe y los de los 5 s siguientes hacen más daño");
    }

    /*
     * Daño esperado, calculado aquí sin usar PlayerAttack ni DamageCalculator.
     */
    private static void ExpectHit(string attack, PlayerStats owner, EnemyCombat enemy)
    {
        if (enemy.health.isDead)
            return;

        SOWeapon melee = owner.weaponMelee;
        SOWeapon ranged = owner.weaponRanged;
        float meleeDamage = owner.caCDmg.Current;
        float rangedDamage = owner.distDmg.Current;

        float damage = attack switch
        {
            Melee => melee.flatDamage + melee.damagePercent / 100f * meleeDamage,
            Ranged => ranged.flatDamage + ranged.damagePercent / 100f * rangedDamage,
            EchoMelee => (melee.flatDamage + melee.damagePercent / 100f * meleeDamage) * 1.25f,
            EchoRanged => (ranged.flatDamage + ranged.damagePercent / 100f * rangedDamage) * 1.25f,
            _ => (melee.flatDamage + ranged.flatDamage +
                  (melee.damagePercent + ranged.damagePercent) / 100f * (meleeDamage * 2f + rangedDamage * 2f)) * 1.25f
        };

        float stabilityBreak = attack switch
        {
            Melee or EchoMelee => melee.stabilityBreak,
            Ranged or EchoRanged => ranged.stabilityBreak,
            _ => melee.stabilityBreak + ranged.stabilityBreak
        };

        EnemyStats stats = enemy.GetComponent<EnemyStats>();
        bool parry = (bool)typeof(EnemyCombat).GetField("parryAffected", PrivateField).GetValue(enemy);
        bool broken = stats.stabilityBroken;

        // Parry y rotura no se acumulan: solo cuenta el mayor
        float extra = 1f;

        if (parry)
            extra = Mathf.Max(extra, owner.parryMultiplier.Current);

        if (broken)
            extra = Mathf.Max(extra, owner.stabilityMultiplier.Current);

        // Vulnerabilidad de la activa de Levee
        var modifiers = (Dictionary<object, float>)typeof(EnemyCombat)
            .GetField("damageTakenModifiers", PrivateField).GetValue(enemy);

        foreach (float modifier in modifiers.Values)
            extra *= 1f + modifier;

        pending = new Expected
        {
            attack = attack,
            enemy = enemy,
            damage = damage * extra,
            critMultiplier = owner.critDamage.Current / 100f,
            parry = parry,
            broken = broken,
            stability = broken ? stats.currentStability : Mathf.Max(0f, stats.currentStability - stabilityBreak)
        };
    }

    /*
     * Compara el golpe recibido con el esperado.
     */
    private static void CheckHit(PlayerStats source, DamageContext ctx)
    {
        if (pending == null || ctx.target != pending.enemy)
            return;

        Expected e = pending;
        pending = null;

        float expected = ctx.isCrit ? e.damage * e.critMultiplier : e.damage;
        float stability = e.enemy.GetComponent<EnemyStats>().currentStability;
        bool damageOk = Mathf.Abs(ctx.damage - expected) <= Mathf.Max(0.01f, expected * 0.0001f);
        bool stabilityOk = Mathf.Abs(stability - e.stability) <= 0.01f;

        List<string> cases = new();

        if (e.parry && e.broken)
            cases.Add(CaseBoth);
        else if (e.parry)
            cases.Add(CaseParry);
        else if (e.broken)
            cases.Add(CaseBroken);

        if (ctx.isCrit)
            cases.Add(CaseCrit);

        if (cases.Count == 0)
            cases.Add(CaseNormal);

        string text = $"{e.attack} a {e.enemy.name}, {string.Join(", ", cases)}: {ctx.damage:F2} de daño";

        if (!damageOk || !stabilityOk)
        {
            Check(false,
                text + $" (se esperan {expected:F2})" +
                (stabilityOk ? "" : $" | estabilidad {stability:F1} (se espera {e.stability:F1})"));
            return;
        }

        int before = tested.Count;
        tested.Add(e.attack);
        tested.UnionWith(cases);

        Check(true, text);

        if (tested.Count > before)
        {
            UnityEditor.EditorPrefs.SetString(SaveKey, string.Join("|", tested));
            Info("Sin probar: " + MissingText());
        }
    }

    private static List<string> MissingCases()
    {
        List<string> missing = new();

        foreach (string c in allCases)
            if (!tested.Contains(c))
                missing.Add(c);

        return missing;
    }

    private static string MissingText()
    {
        List<string> missing = MissingCases();
        return missing.Count == 0 ? "nada, todos los casos probados" : string.Join(", ", missing);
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
        Info($"RESUMEN: {good} BIEN, {bad} MAL. Sin probar: {MissingText()}");
    }
#endif
}
