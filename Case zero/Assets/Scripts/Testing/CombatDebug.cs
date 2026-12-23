using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

/*
 * CombatDebug (TEMPORAL)
 *
 * Comprueba en consola, durante la partida normal:
 * - El menú, la elección de personaje, la pausa (Escape), la muerte del jugador y que al reiniciar todo vuelve a cero.
 * - La precisión de las armas a distancia.
 * - El golpe canalizado de los enemigos, su distancia y la pausa tras hacer daño.
 * - Las salas de combate y supervivencia, las puertas, el cambio de sala y los datos de la run.
 * - El focus que da cada golpe y cada muerte.
 * - Que el melee golpea a todos, y los bloques con munición de las esquinas.
 * - El oro, lo que sueltan las cajas y las estadísticas al terminar la run.
 * - Que la run se guarda en su archivo al terminar.
 * - Que caja, bala, moneda y aviso de enemigo se dibujan distintos en la pantalla.
 * - Los máximos de munición, la ventana del parry y la invulnerabilidad de Blade.
 * - Que las balas no atraviesan enemigos ni paredes, y las activas de Xeno y Levee.
 * - Que el HUD muestra los valores reales del jugador y cabe en la ventana.
 * - Que el robo de vida de Caela cura lo previsto.
 * - Que un enemigo muerto deja de actuar hasta que desaparece.
 *
 * - F1: menú de pruebas. F2: prepara la siguiente prueba (CombatDebugMenu.cs).
 * - F5: recarga la escena con la misma clase. F6: cambia de clase.
 * - F7: da 25 de experiencia, para probar la barra. Matar aún no la da (fase 4).
 * - F8: quita un tercio de la vida; si queda 1, la rellena.
 * - F9: quita 5 de focus. F10: da 5 de focus, sin pasar del máximo.
 * - F11: el jugador recibe un golpe mortal.
 * - BIEN: ocurre lo esperado.
 * - MAL: algo no cuadra (sale como error rojo).
 *
 * Solo funciona en el editor. Para ver solo estos mensajes, escribir [PRUEBA]
 * en el buscador de la consola.
 */
public static partial class CombatDebug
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
     * WeaponHandler avisa de cada disparo; EnemyMeleeAttack y EnemyCombat, de los golpes enemigos.
     */
    [Conditional("UNITY_EDITOR")]
    public static void PlayerShot(SOWeapon weapon, float spread, float widestAngle, float cooldown)
    {
#if UNITY_EDITOR
        CheckShot(weapon, spread, widestAngle, cooldown);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void EnemyWindup(EnemyMeleeAttack attack)
    {
#if UNITY_EDITOR
        CheckWindup(attack);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void EnemyStrike(EnemyMeleeAttack attack, bool playerInside)
    {
#if UNITY_EDITOR
        CheckStrike(attack, playerInside);
#endif
    }

    // RunManager avisa al abrir las puertas y al salir y entrar en una sala
    [Conditional("UNITY_EDITOR")]
    public static void DoorsOpened(RunManager run, List<RoomDoor> doors)
    {
#if UNITY_EDITOR
        CheckDoors(run, doors);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void RoomLeft(RunManager run, SORoom next)
    {
#if UNITY_EDITOR
        chosenRoom = next;
        roomLeft = run.RoomNumber;
        classLeft = player.pClass;
        ammoLeft = player.currentAmmo;
        hpLeft = player.currentHp;
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void RoomEntered(RunManager run)
    {
#if UNITY_EDITOR
        CheckRoomEntered(run);
#endif
    }

    // RoomCombat avisa al marcar y al crear cada grupo de enemigos
    [Conditional("UNITY_EDITOR")]
    public static void GroupMarked(RoomCombat room, List<Vector2> positions)
    {
#if UNITY_EDITOR
        CheckGroupMarked(room, positions);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void GroupSpawned()
    {
#if UNITY_EDITOR
        CheckGroupSpawned();
#endif
    }

    // SORoomWaves avisa al empezar, crear y completar sus oleadas
    [Conditional("UNITY_EDITOR")]
    public static void WaveStarted(int wave)
    {
#if UNITY_EDITOR
        lastWave = wave;

        if (EnemyCombat.Alive.Count > 0)
            Fail($"Oleada {wave}: empieza con {EnemyCombat.Alive.Count} enemigos vivos");
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void WaveSpawned(int wave, int total, int count)
    {
#if UNITY_EDITOR
        CheckWaveSpawned(wave, total, count);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void WavesCleared(int total)
    {
#if UNITY_EDITOR
        CheckWavesCleared(total);
#endif
    }

    // SORoomSurvival avisa al empezar, en cada grupo y al terminar
    [Conditional("UNITY_EDITOR")]
    public static void SurvivalStarted(float duration)
    {
#if UNITY_EDITOR
        survivalStart = Time.time;
        survivalGroups = 0;
        Info($"Supervivencia de {duration:F0} s");
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void SurvivalGroup()
    {
#if UNITY_EDITOR
        CheckSurvivalGroup();
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void SurvivalEnded(float duration)
    {
#if UNITY_EDITOR
        CheckSurvivalEnded(duration);
#endif
    }

    // RunManager avisa después de guardar, con lo que debería haber en el archivo
    [Conditional("UNITY_EDITOR")]
    public static void RunSaved(float expectedTime, int expectedKnowledge)
    {
#if UNITY_EDITOR
        CheckRunSaved(expectedTime, expectedKnowledge);
#endif
    }

    // RoomCombat, BreakableBlock y AmmoPickup avisan de los bloques y su munición
    [Conditional("UNITY_EDITOR")]
    public static void BlocksSpawned(RoomCombat room, List<Vector2> positions)
    {
#if UNITY_EDITOR
        CheckBlocksSpawned(room, positions);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void BlockBroken(AttackType type, BlockContent content, int ammo, int maxAmmo, int gold)
    {
#if UNITY_EDITOR
        CheckBlockBroken(type, content, ammo, maxAmmo, gold);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void GoldPicked(PlayerStats owner, int before, int amount)
    {
#if UNITY_EDITOR
        if (owner.gold != before + amount)
            Fail($"Oro: {before} + {amount} da {owner.gold}");
        else
            PassCase(CaseGoldPicked, $"{before} -> {owner.gold}");
#endif
    }

    // El vendedor avisa después de cobrar o de negarse
    [Conditional("UNITY_EDITOR")]
    public static void GoldSpent(PlayerStats owner, int before, int cost, bool paid)
    {
#if UNITY_EDITOR
        int expected = before >= cost ? before - cost : before;

        if (owner.gold != expected || paid != before >= cost)
            Fail($"Vendedor: con {before} de oro cobra {cost} y quedan {owner.gold}. Deberían quedar {expected}");
        else
            PassCase(paid ? CaseVendor : CaseVendorPoor, $"{before} -> {owner.gold}");
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void AmmoPicked(PlayerStats owner, int before, int amount)
    {
#if UNITY_EDITOR
        CheckAmmoPicked(owner, before, amount);
#endif
    }

    // EnemyCombat avisa tras dar el focus de cada golpe
    [Conditional("UNITY_EDITOR")]
    public static void FocusGained(EnemyCombat enemy, PlayerStats owner, bool killed, float healthBefore, float focusBefore)
    {
#if UNITY_EDITOR
        CheckFocusGained(enemy, owner, killed, healthBefore, focusBefore);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void LeveeMarked(EnemyCombat target)
    {
#if UNITY_EDITOR
        PassCase(CaseLevee, $"marca a {target.name}");
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void PlayerDamaged(EnemyCombat enemy)
    {
#if UNITY_EDITOR
        lastPlayerDamage[enemy] = Time.time;
        CheckDamageSource(enemy);
#endif
    }

    /*
     * EnemyCombat avisa de cada golpe que mata a un enemigo.
     */
    [Conditional("UNITY_EDITOR")]
    public static void EnemyKilled(EnemyCombat enemy)
    {
#if UNITY_EDITOR
        killsCounted++;
        WatchDeath(enemy);
#endif
    }

#if UNITY_EDITOR
    // Valores pedidos en el diseño, independientes de los configurados en el juego
    private const float ExpectedLifesteal = 0.025f;
    private const float ExpectedCooldown = 1f;

    private const string SaveKey = "CaseZero.CombatDebug.Hud2";

    private const string CaseGreen = "vida verde (llena)";
    private const string CaseYellow = "vida amarilla (F8)";
    private const string CaseOrange = "vida naranja (F8)";
    private const string CaseRed = "vida roja (F8)";
    private const string CaseStamina = "la stamina baja";
    private const string CaseStaminaUp = "la stamina se recupera";
    private const string CaseFocus = "el círculo de focus baja (F9)";
    private const string CaseFocusUp = "el focus sube (F10)";
    private const string CaseExtra = "reborde de focus sobrante (Blade)";
    private const string CaseNoExtra = "sin reborde al gastar el sobrante (Blade, F9)";
    private const string CaseAmmo = "la munición baja";
    private const string CaseXp = "la experiencia sube (F7)";
    private const string CaseLevel = "sube de nivel (F7)";
    private const string CaseClass = "cambio de clase (F6)";
    private const string CaseWindow = "cambio de tamaño de la ventana";

    private const string CaseMenu = "menú principal en pausa";
    private const string CaseSettings = "cambiar la configuración";
    private const string CaseStart = "entrar en el lobby";
    private const string CaseDeath = "muerte del jugador (F11)";
    private const string CaseRestart = "volver al lobby al terminar la run";
    private const string CaseChangeClass = "cambiar de personaje en el lobby";
    private const string CaseBeginRun = "comenzar la run desde el lobby";
    private const string CaseBackToMenu = "volver al menú tras morir";
    private const string CaseClassSelect = "elegir personaje";
    private const string CasePause = "pausar (Escape)";
    private const string CaseResume = "continuar tras la pausa";
    private const string CaseQuitRun = "terminar la run desde la pausa";

    private const string CaseSpread = "perder precisión poco a poco";
    private const string CaseSpreadBack = "recuperar la precisión";
    private const string CaseEnemyGap = "el enemigo se para antes de tocarte";
    private const string CaseWindup = "el golpe enemigo te sigue";
    private const string CaseStrikeHit = "recibir un golpe en ángulo";
    private const string CaseStrikeMiss = "evitar un golpe alejándote";
    private const string CaseStrikeParry = "parry a un golpe en ángulo";
    private const string CaseAttackPause = "1,5 s sin atacar tras hacerte daño";

    private const string CaseWaveFirst = "combate: primera oleada";
    private const string CaseWaveNext = "combate: segunda oleada";
    private const string CaseWavesDone = "combate: completar las oleadas";

    private const string CaseSurvivalGroups = "supervivencia: grupo cada 8 o 10 s";
    private const string CaseSurvivalEnd = "supervivencia: al acabar mueren todos";

    private const string CaseNoReward = "morir por tiempo no da nada";
    private const string CaseBullets = "las balas no atraviesan enemigos";
    private const string CaseWall = "los disparos enemigos paran en la pared";
    private const string CaseXeno = "Xeno sin focus no bloquea la activa";
    private const string CaseLevee = "Levee marca al enemigo del cursor";
    private const string CaseFocusHit = "focus al quitar un 25 % de vida";
    private const string CaseFocusKill = "focus al matar";
    private const string CaseFocusSummon = "un enemigo invocado no da focus";
    private const string CaseMeleeAll = "el melee golpea a todos a la vez";
    private const string CaseCaela = "el bonus de Caela vale para todos";
    private const string CaseBlocks = "cajas en las esquinas";
    private const string CaseGold = "algunos enemigos sueltan oro";
    private const string CaseGoldPicked = "recoger oro";
    private const string CaseBlockContent = "contenido de las cajas";
    private const string CaseRunStats = "daño y conocimiento de la run";
    private const string CaseRunEnd = "estadísticas al terminar";
    private const string CaseSaveFile = "guardar, leer y detectar daños";
    private const string CaseRunSaved = "guardar la run al terminarla";
    private const string CaseSprites = "cada dibujo es distinto";
    private const string CaseMaxAmmo = "máximos de munición";
    private const string CaseParryWindow = "el parry protege 0,35 s";
    private const string CaseBladeInvul = "Blade invulnerable 0,5 s al volver al eco";
    private const string CaseBlockShot = "romper una caja de un disparo";
    private const string CaseBlockMelee = "romper una caja de un golpe";
    private const string CaseAmmoPicked = "recoger munición de una caja";

    private const string CaseDoors = "puertas con el tipo de sala";
    private const string CaseNextRoom = "pasar a la sala elegida";
    private const string CaseDoorTouch = "tocar una puerta no la abre";
    private const string CaseVendor = "gastar 50 de oro en el vendedor";
    private const string CaseVendorPoor = "vendedor sin oro suficiente";
    private const string CaseRunInfo = "datos de la run en la pausa";

    private const float ExpectedParryWindow = 0.35f;
    private const float ExpectedWarning = 1.3f;
    private const float ExpectedSpawnDistance = 7f;

    private const float ExpectedWindup = 0.6f;
    private const float ExpectedAngle = 90f;
    private const float ExpectedSpreadLimit = 25f;
    private const float ExpectedAttackPause = 1.5f;

    private static readonly string[] allCases =
    {
        CaseGreen, CaseYellow, CaseOrange, CaseRed, CaseStamina, CaseStaminaUp,
        CaseFocus, CaseFocusUp, CaseExtra, CaseNoExtra, CaseAmmo, CaseXp, CaseLevel, CaseClass, CaseWindow,
        CaseMenu, CaseSettings, CaseStart, CaseDeath, CaseRestart, CaseBackToMenu,
        CaseChangeClass, CaseBeginRun, CaseDoorTouch, CaseVendor, CaseVendorPoor,
        CaseClassSelect, CasePause, CaseResume, CaseQuitRun,
        CaseSprites, CaseGold, CaseGoldPicked, CaseBlockContent, CaseRunStats, CaseRunEnd, CaseSaveFile, CaseRunSaved,
        CaseMaxAmmo, CaseParryWindow, CaseBladeInvul,
        CaseSpread, CaseSpreadBack, CaseEnemyGap, CaseWindup, CaseStrikeHit, CaseStrikeMiss, CaseStrikeParry, CaseAttackPause,
        CaseBullets, CaseWall, CaseXeno, CaseLevee, CaseFocusHit, CaseFocusKill,
        CaseFocusSummon, CaseMeleeAll, CaseCaela, CaseBlocks, CaseBlockShot, CaseBlockMelee, CaseAmmoPicked,
        CaseWaveFirst, CaseWaveNext, CaseWavesDone, CaseSurvivalGroups, CaseSurvivalEnd, CaseNoReward,
        CaseDoors, CaseNextRoom, CaseRunInfo
    };

    // Valores del jugador en el frame anterior
    private struct HudValues
    {
        public SOPlayerClass playerClass;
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
    private static GameMenu.MenuScreen lastScreen;
    private static float screenSince;
    private static bool screenFailed;
    private static GameMenu.MenuScreen screenBeforeMain;
    private static PlayerStats pausedPlayer;
    private static Vector3 pausedPosition;
    private static string pausedValues;
    private static Vector3 deathPosition;
    private static string settingsBefore;

    private static SOWeapon lastShotWeapon;
    private static float lastShotTime;
    private static float lastShotSpread;
    private static float lastShotCooldown;
    private static bool reachedMaxSpread;

    private class MeleeWatch
    {
        public float time;
        public Vector3 start;
        public bool marked;
        public Vector3 lastPosition;
        public float stillTime;
        public bool failed;
    }

    private static readonly Dictionary<EnemyMeleeAttack, MeleeWatch> melees = new();
    private static readonly Dictionary<EnemyCombat, float> lastPlayerDamage = new();
    private static Vector3 lastPlayerPosition;
    private static float groupMarkedAt;
    private static int lastWave;
    private static float survivalStart;
    private static float lastGroupTime;
    private static int survivalGroups;
    private static bool blocksSpawned;

    // Focus que debe dar cada enemigo al morir
    private static readonly Dictionary<string, float> expectedKillFocus = new()
    {
        { "Squishy", 2f }, { "Bruiser", 3f }, { "Shooter", 4f },
        { "Trapper", 5f }, { "Necromancer", 8f }, { "Abomination", 10f }
    };

    // Cuentas propias, para compararlas con las de RunManager
    private static int killsCounted;
    private static int roomsCounted;
    private static float timeCounted;
    private static SORoom chosenRoom;
    private static int roomLeft;
    private static SOPlayerClass classLeft;
    private static int ammoLeft;
    private static float hpLeft;

    // Suscriptores de CombatEvents al empezar una run con cada clase
    private static readonly Dictionary<SOPlayerClass, int> listenersAtStart = new();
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

    private static Runner runner;
    private static PlayerStats player;
    private static SOPlayerClass classAfterReload;
    private static int good;
    private static int bad;

    private static float hpBeforeLifesteal;
    private static float lastHealTime;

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
            else if (GameMenu.Instance != null && GameMenu.Instance.Current != GameMenu.MenuScreen.None)
            {
                // Con un menú abierto solo funciona F5
                UpdateTestMenu();
            }
            else if (UpdateTestMenu())
            {
                // El menú de pruebas se maneja con el ratón, F1 y F2
            }
            else if (Keyboard.current.f6Key.wasPressedThisFrame)
                NextClass();
            else if (Keyboard.current.f7Key.wasPressedThisFrame)
                GiveXp(25f);
            else if (Keyboard.current.f8Key.wasPressedThisFrame)
            {
                float max = player.maxHP.Current;
                player.currentHp = player.currentHp <= 1f ? max : Mathf.Max(1f, player.currentHp - (max / 3f));
                Info($"Vida {player.currentHp:F0}/{max:F0}");
            }
            else if (Keyboard.current.f9Key.wasPressedThisFrame)
                AddFocus(-5f);
            else if (Keyboard.current.f10Key.wasPressedThisFrame)
                AddFocus(5f);
            else if (Keyboard.current.f11Key.wasPressedThisFrame)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();
                health.TakeDamage(99999f);

                if (!health.IsDead)
                    Info("El jugador era invulnerable en ese momento: pulsa F11 otra vez");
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
        keepTestOnLoad = false;
        lastHealTime = -999f;
        watches.Clear();
        classes.Clear();
        good = 0;
        bad = 0;
        hudFailed = false;
        hudOutsideSince = -1f;

        lastScreen = GameMenu.MenuScreen.None;
        screenFailed = false;
        screenBeforeMain = GameMenu.MenuScreen.None;
        pausedPlayer = null;
        listenersAtStart.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        lastShotWeapon = null;
        melees.Clear();
        lastPlayerDamage.Clear();
        ResetRunCounts();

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

        runner = new GameObject("CombatDebug (temporal)").AddComponent<Runner>();
        Object.DontDestroyOnLoad(runner.gameObject);
        BuildTestMenu(runner.transform);

        Info("Comprobador activo. F1: menú de pruebas. F2: siguiente prueba. F5: recargar. F6: cambiar de clase. F7: +25 de experiencia. F8: vida. F9 y F10: -5 y +5 de focus. F11: morir. Sin probar: " + MissingText());
    }

    // Los enemigos vigilados desaparecen con la escena, no por terminar su muerte
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        runner.StopAllCoroutines();
        watches.Clear();
        melees.Clear();
        lastPlayerDamage.Clear();
        lastShotWeapon = null;

        ResetRunCounts();

        // Las pruebas del lobby recargan la escena para volver a él
        if (keepTestOnLoad)
        {
            keepTestOnLoad = false;
            return;
        }

        // La sala preparada para la prueba ya no existe
        currentTest = null;
        ClearTestText();
    }

    // =========================
    // PRECISIÓN
    // =========================

    private static void CheckShot(SOWeapon weapon, float spread, float widestAngle, float cooldown)
    {
        bool sameWeapon = weapon == lastShotWeapon;
        float elapsed = Time.time - lastShotTime;
        float step = (weapon.maxSpread - weapon.minSpread) / weapon.shotsToMaxSpread;
        bool variable = weapon.maxSpread > weapon.minSpread;
        string error = null;

        if (!sameWeapon)
            reachedMaxSpread = false;

        if (widestAngle > (spread / 2f) + 0.05f)
            error = $"un proyectil se desvía {widestAngle:F1} grados y el límite es {spread / 2f:F1}";
        else if (spread > ExpectedSpreadLimit)
            error = $"apertura de {spread:F1} grados y el límite es {ExpectedSpreadLimit:F0}";
        else if (spread < weapon.minSpread - 0.01f || spread > weapon.maxSpread + 0.01f)
            error = $"apertura {spread:F1}, fuera de {weapon.minSpread:F0}-{weapon.maxSpread:F0}";
        else if (sameWeapon && elapsed < lastShotCooldown + 0.1f && spread < Mathf.Min(weapon.maxSpread, lastShotSpread + step) - 0.05f)
            error = $"no pierde precisión al disparar seguido ({lastShotSpread:F1} -> {spread:F1})";
        else if (sameWeapon && elapsed > lastShotCooldown + 2f && spread > weapon.minSpread + 0.05f)
            error = $"no recupera la precisión tras {elapsed:F1} s ({spread:F1})";

        if (error != null)
            Fail($"{weapon.weaponName}: {error}");
        else if (variable && spread >= weapon.maxSpread - 0.01f)
        {
            reachedMaxSpread = true;
            PassCase(CaseSpread, $"{weapon.weaponName}: de {weapon.minSpread:F0} a {spread:F0} grados");
        }
        else if (variable && reachedMaxSpread && spread <= weapon.minSpread + 0.01f)
            PassCase(CaseSpreadBack, $"{weapon.weaponName}: vuelve a {spread:F0} grados");

        lastShotWeapon = weapon;
        lastShotTime = Time.time;
        lastShotSpread = spread;
        lastShotCooldown = cooldown;
    }

    // =========================
    // SALAS
    // =========================

    private static void CheckGroupMarked(RoomCombat room, List<Vector2> positions)
    {
        groupMarkedAt = Time.time;
        Bounds bounds = room.area.bounds;

        foreach (Vector2 position in positions)
        {
            float distance = Vector2.Distance(position, player.transform.position);

            if (!bounds.Contains(new Vector3(position.x, position.y, bounds.center.z)))
                Fail($"Aparición: marca fuera de la sala, en {position}");
            else if (distance < ExpectedSpawnDistance - 0.01f)
                Fail($"Aparición: marca a {distance:F1} del jugador");
        }
    }

    private static void CheckGroupSpawned()
    {
        // Los enemigos nuevos no los ha creado ningún muerto
        KnowAllEnemies();

        float warning = Time.time - groupMarkedAt;

        if (warning < ExpectedWarning - 0.01f)
            Fail($"Aparición: solo avisa {warning:F2} s");
    }

    private static void CheckWaveSpawned(int wave, int total, int count)
    {
        if (EnemyCombat.Alive.Count != count)
            Fail($"Oleada {wave}: hay {EnemyCombat.Alive.Count} enemigos vivos y deberían ser {count}");
        else if (wave == 1)
            PassCase(CaseWaveFirst, $"{count} enemigos");
        else if (wave == 2)
            PassCase(CaseWaveNext, $"{count} enemigos");
        else
            Info($"Oleada {wave}/{total}: {count} enemigos");
    }

    private static void CheckWavesCleared(int total)
    {
        if (lastWave != total || EnemyCombat.Alive.Count > 0)
            Fail($"Sala completada en la oleada {lastWave}/{total} con {EnemyCombat.Alive.Count} enemigos vivos");
        else
            PassCase(CaseWavesDone, $"{total} oleadas y ningún enemigo vivo");
    }

    /*
     * Un tirón del juego puede retrasar un grupo: se aceptan 0,4 s de diferencia.
     */
    private static void CheckSurvivalGroup()
    {
        float elapsed = Time.time - lastGroupTime;
        lastGroupTime = Time.time;
        survivalGroups++;

        if (survivalGroups == 1)
            return;

        if (Mathf.Abs(elapsed - 8f) > 0.4f && Mathf.Abs(elapsed - 10f) > 0.4f)
            Fail($"Supervivencia: el grupo {survivalGroups} llega a los {elapsed:F1} s del anterior");
        else if (survivalGroups >= 3)
            PassCase(CaseSurvivalGroups, $"{elapsed:F1} s entre los dos últimos");
    }

    private static void CheckSurvivalEnded(float duration)
    {
        float elapsed = Time.time - survivalStart;
        int alive = 0;

        foreach (EnemyCombat enemy in Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None))
            if (!enemy.health.isDead)
                alive++;

        if (duration != 30f && duration != 45f && duration != 60f)
            Fail($"Supervivencia: dura {duration:F0} s");
        else if (Mathf.Abs(elapsed - duration) > 0.4f)
            Fail($"Supervivencia: termina a los {elapsed:F1} s y son {duration:F0}");
        else if (alive > 0 || EnemyCombat.Alive.Count > 0)
            Fail($"Supervivencia: quedan {alive} enemigos vivos al terminar");
        else
            PassCase(CaseSurvivalEnd, $"{duration:F0} s, {survivalGroups} grupos y ningún enemigo vivo");
    }

    // =========================
    // FOCUS
    // =========================

    /*
     * Calcula por su cuenta el focus que toca y lo compara con el recibido.
     */
    private static void CheckFocusGained(EnemyCombat enemy, PlayerStats owner, bool killed, float healthBefore, float focusBefore)
    {
        EnemyStats stats = enemy.GetComponent<EnemyStats>();
        string enemyName = enemy.name.Replace("(Clone)", "");
        int quarters = CountQuarters(stats.currentHealth, stats.baseHealth) - CountQuarters(healthBefore, stats.baseHealth);
        float expected = quarters;

        // RoomCombat quita "(Clone)" del nombre a los suyos: si lo tiene, es un invocado
        bool summoned = enemy.name.EndsWith("(Clone)");

        if (killed)
        {
            if (!expectedKillFocus.TryGetValue(enemyName, out float killFocus))
                return;

            expected += killFocus;
        }

        if (summoned)
            expected = 0f;

        // Con el focus casi lleno solo cabe una parte
        float expectedFocus = Mathf.Min(focusBefore + expected, owner.maxFocus.Current);
        string detail = $"{enemyName} pasa de {healthBefore:F0} a {Mathf.Max(0f, stats.currentHealth):F0} de {stats.baseHealth:F0}: " +
            $"focus {focusBefore:F0} -> {owner.currentFocus:F0}";

        if (Mathf.Abs(owner.currentFocus - expectedFocus) > 0.01f)
            Fail($"Focus: {detail} y debería ser {expectedFocus:F0}");
        else if (summoned && killed && focusBefore < owner.maxFocus.Current)
            PassCase(CaseFocusSummon, detail);
        else if (owner.currentFocus <= focusBefore)
            return;
        else if (killed)
            PassCase(CaseFocusKill, detail);
        else
            PassCase(CaseFocusHit, detail);
    }

    // =========================
    // GUARDADO
    // =========================

    // Lee el archivo del disco: lo que hay en memoria no demuestra que se haya guardado
    private static void CheckRunSaved(float expectedTime, int expectedKnowledge)
    {
        int slot = SaveSystem.CurrentSlot;

        if (!SaveSystem.Exists(slot) || !SaveSystem.TryRead(slot, out SaveData data))
            Fail($"Guardado: el archivo {slot} no existe o no se puede leer");
        else if (Mathf.Abs(data.playTime - expectedTime) > 0.1f || data.knowledge != expectedKnowledge)
            Fail($"Guardado: hay {data.playTime:F1} s y {data.knowledge}, y debería haber {expectedTime:F1} s y {expectedKnowledge}");
        else
            PassCase(CaseRunSaved, $"archivo {slot}: {RunManager.FormatTime(data.playTime)} y {data.knowledge} de conocimiento");
    }

    // =========================
    // BLOQUES Y MUNICIÓN
    // =========================

    private static void CheckBlocksSpawned(RoomCombat room, List<Vector2> positions)
    {
        blocksSpawned = true;
        Bounds bounds = room.area.bounds;
        string error = null;

        if (positions.Count < 1 || positions.Count > 3)
            error = $"hay {positions.Count}";

        HashSet<Vector2Int> corners = new();

        foreach (Vector2 position in positions)
        {
            float gapX = bounds.extents.x - Mathf.Abs(position.x - bounds.center.x);
            float gapY = bounds.extents.y - Mathf.Abs(position.y - bounds.center.y);

            if (gapX < 0f || gapY < 0f)
                error = $"uno está fuera de la sala, en {position}";
            else if (gapX > 4f || gapY > 4f)
                error = $"uno no está en una esquina, sino en {position}";
            else if (!corners.Add(new Vector2Int(position.x > bounds.center.x ? 1 : 0, position.y > bounds.center.y ? 1 : 0)))
                error = $"hay dos en la misma esquina, en {position}";
        }

        if (error != null)
            Fail($"Bloques: {error}");
        else
            PassCase(CaseBlocks, $"{positions.Count}");
    }

    private static void CheckBlockBroken(AttackType type, BlockContent content, int ammo, int maxAmmo, int gold)
    {
        bool hasAmmo = content is BlockContent.Ammo or BlockContent.Both;
        bool hasGold = content is BlockContent.Gold or BlockContent.Both;

        // Medio punto de margen por el redondeo
        bool ammoRight = hasAmmo ? ammo >= (maxAmmo * 0.05f) - 0.51f && ammo <= (maxAmmo * 0.2f) + 0.51f : ammo == 0;
        bool goldRight = hasGold ? gold >= BreakableBlock.MinGold && gold <= BreakableBlock.MaxGold : gold == 0;
        string detail = $"{content}: {ammo} de munición (máximo {maxAmmo}) y {gold} de oro";

        if (!ammoRight || !goldRight)
            Fail("Caja: " + detail);
        else
            PassCase(type == AttackType.Melee ? CaseBlockMelee : CaseBlockShot, detail);
    }

    /*
     * Lo que se lee en la pantalla final. El conocimiento sale del oro conseguido.
     */
    private static void CheckRunEnd(GameMenu menu)
    {
        RunManager run = RunManager.Instance;
        string text = menu.RunEndText;
        string error = null;

        if (run == null)
            error = "no existe RunManager";
        else if (!text.Contains($"Daño total: {run.DamageDealt:F0}\n"))
            error = $"el daño no es {run.DamageDealt:F0}";
        else if (!text.Contains($"Enemigos asesinados: {killsCounted}\n"))
            error = $"las bajas no son {killsCounted}";
        else if (!text.Contains($"{SaveSystem.KnowledgeName}: +{player.goldEarned / 100}"))
            error = $"con {player.goldEarned} de oro el conocimiento no es {player.goldEarned / 100}";

        string shown = text.Replace("\n", ", ");

        if (error != null)
            Fail($"Final de la run: {error}. Se lee: {shown}");
        else
            PassCase(CaseRunEnd, shown);
    }

    private static void CheckAmmoPicked(PlayerStats owner, int before, int amount)
    {
        int max = owner.weaponRanged.maxAmmo;
        int expected = Mathf.Min(before + amount, max);

        if (owner.currentAmmo != expected)
            Fail($"Munición: {before} + {amount} da {owner.currentAmmo} y debería ser {expected}");
        else
            PassCase(CaseAmmoPicked, $"{before} -> {owner.currentAmmo}, máximo {max}");
    }

    private static int CountQuarters(float health, float max)
    {
        return Mathf.Clamp(Mathf.FloorToInt((1f - (health / max)) * 4f + 0.0001f), 0, 4);
    }

    // =========================
    // PUERTAS Y DATOS DE LA RUN
    // =========================

    private static void ResetRunCounts()
    {
        killsCounted = 0;
        roomsCounted = 0;
        timeCounted = 0f;
    }

    private static void CountRunTime()
    {
        if (InRun && Time.timeScale > 0f && player.currentHp > 0f)
            timeCounted += Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);
    }

    private static bool InRun => RunManager.Instance != null && RunManager.Instance.RunStarted;

    private static void CheckDoors(RunManager run, List<RoomDoor> doors)
    {
        Bounds bounds = run.Combat.area.bounds;
        HashSet<SORoom> options = new();
        string error = null;

        if (!run.RunStarted)
        {
            if (doors.Count != 1 || doors[0].Room.roomName != "Inicial")
                Fail($"Lobby: hay {doors.Count} puertas y debería haber una, a la sala inicial");

            return;
        }

        if (doors.Count < 2)
            error = $"hay {doors.Count} y debería haber varias";

        foreach (RoomDoor door in doors)
        {
            Vector3 position = door.transform.position;

            if (!options.Add(door.Room))
                error = $"{door.Room.roomName} está repetida";
            else if (door.Room == run.Combat.room)
                error = $"{door.Room.roomName} es la sala actual";
            else if (door.Room.roomName is not ("Combate" or "Supervivencia" or "Descanso"))
                error = $"{door.Room.roomName} no es un tipo de sala";
            else if (position.y < bounds.max.y || position.x < bounds.min.x || position.x > bounds.max.x)
                error = $"{door.Room.roomName} no está en la pared superior";
        }

        if (error != null)
            Fail($"Puertas: {error}");
        else
            PassCase(CaseDoors, $"{string.Join(", ", doors.ConvertAll(d => d.Room.roomName))}");
    }

    private static void CheckRoomEntered(RunManager run)
    {
        roomsCounted++;

        // Desde el lobby el jugador empieza de cero, no conserva lo que tenía
        bool begins = roomLeft == 0;
        float entrance = run.Combat.area.bounds.min.y;
        string error = null;

        if (run.RoomNumber != roomLeft + 1)
            error = $"pasa de la sala {roomLeft} a la {run.RoomNumber}";
        else if (run.Combat.room != chosenRoom)
            error = $"entra en {run.Combat.room.roomName} y la puerta era {chosenRoom.roomName}";
        else if (EnemyCombat.Alive.Count > 0)
            error = $"quedan {EnemyCombat.Alive.Count} enemigos";
        else if (player.transform.position.y > entrance + 3f)
            error = "el jugador no está en la entrada";
        else if (!IsInputActive() || Time.timeScale != 1f)
            error = "los controles o el tiempo siguen detenidos";
        else if (player.pClass != classLeft)
            error = $"la clase cambia de {classLeft.name} a {player.pClass.name}";
        else if (begins && (!run.RunStarted || run.Combat.room.roomName != "Inicial" || run.RunTime > 0f))
            error = $"la run no empieza en la sala inicial y a cero: {run.Combat.room.roomName}, {run.RunTime:F1} s";
        else if (!begins && (player.currentAmmo != ammoLeft || player.currentHp < hpLeft - 0.01f))
            error = $"el jugador no conserva lo suyo: vida {hpLeft:F0} -> {player.currentHp:F0}, munición {ammoLeft} -> {player.currentAmmo}";

        if (error != null)
            Fail($"Cambio de sala: {error}");
        else if (begins)
            CheckInitialValues(CaseBeginRun);
        else
            PassCase(CaseNextRoom, $"sala {run.RoomNumber}, {run.Combat.room.roomName}. {GetPlayerValues()}");
    }

    /*
     * Compara lo que se lee en la pausa con las cuentas propias.
     */
    private static void CheckRunInfo()
    {
        RunManager run = RunManager.Instance;
        string text = GameMenu.Instance.RunInfoText;
        string error = null;

        // En el lobby todavía no hay datos de la run
        if (run != null && !run.RunStarted)
            return;

        if (run == null)
            error = "no existe RunManager";
        else if (Mathf.Abs(run.RunTime - timeCounted) > 1f)
            error = $"tiempo {run.RunTime:F1} s y han pasado {timeCounted:F1} s";
        else if (!text.Contains(RunManager.FormatTime(run.RunTime)))
            error = "el tiempo no se ve";
        else if (!text.Contains($"Bajas: {killsCounted}\n"))
            error = $"las bajas no son {killsCounted}";
        else if (!text.Contains($"Sala: {roomsCounted}\n"))
            error = $"la sala no es la {roomsCounted}";

        string shown = text.Replace("\n", ", ");

        if (error != null)
            Fail($"Datos de la run: {error}. Se lee: {shown}");
        else if (killsCounted > 0)
            PassCase(CaseRunInfo, shown);
    }

    private static void KnowAllEnemies()
    {
        foreach (DeathWatch w in watches)
            w.known.UnionWith(Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None));
    }

    // =========================
    // GOLPES ENEMIGOS
    // =========================

    private static MeleeWatch GetMeleeWatch(EnemyMeleeAttack attack)
    {
        if (!melees.TryGetValue(attack, out MeleeWatch w))
        {
            w = new MeleeWatch { lastPosition = attack.transform.position };
            melees[attack] = w;
        }

        return w;
    }

    private static void CheckWindup(EnemyMeleeAttack attack)
    {
        EnemyCombat enemy = attack.GetComponent<EnemyCombat>();
        MeleeWatch w = GetMeleeWatch(attack);
        w.time = Time.time;
        w.start = attack.transform.position;
        w.marked = enemy.IsParryAffected;

        if (!lastPlayerDamage.TryGetValue(enemy, out float damageTime))
            return;

        float elapsed = Time.time - damageTime;

        if (elapsed < ExpectedAttackPause - 0.01f)
            Fail($"{attack.name} vuelve a atacar {elapsed:F2} s después de hacerte daño");
        else
            PassCase(CaseAttackPause, $"{attack.name} espera {elapsed:F2} s");
    }

    private static void CheckStrike(EnemyMeleeAttack attack, bool playerInside)
    {
        EnemyCombat enemy = attack.GetComponent<EnemyCombat>();
        MeleeWatch w = GetMeleeWatch(attack);
        float elapsed = Time.time - w.time;
        float moved = Vector3.Distance(attack.transform.position, w.start);
        float speed = attack.GetComponent<EnemyStats>().moveSpeed;

        // Se acepta un frame de más: el golpe no puede caer entre dos frames
        if (elapsed < ExpectedWindup - 0.01f || elapsed > ExpectedWindup + Time.deltaTime + 0.02f)
            Fail($"{attack.name} golpea a los {elapsed:F2} s");
        else if (moved > speed * 0.3f * elapsed + 0.1f)
            Fail($"{attack.name} no se ralentiza: avanza {moved:F2} en {elapsed:F2} s");
        else if (IsWrongArea(attack, playerInside, out string areaError))
            Fail($"{attack.name}: {areaError}");
        else
            PassCase(CaseWindup, $"{attack.name} golpea a los {elapsed:F2} s con alcance {attack.Range:F1} y avanza {moved:F2}");

        bool damaged = lastPlayerDamage.TryGetValue(enemy, out float damageTime) && damageTime == Time.time;

        if (!playerInside)
            PassCase(CaseStrikeMiss, attack.name);
        else if (damaged)
            PassCase(CaseStrikeHit, $"{attack.name}, vida {player.currentHp:F0}");
        else if (enemy.IsParryAffected && !w.marked)
            PassCase(CaseStrikeParry, attack.name);
    }

    /*
     * Compara el resultado del golpe con la posición del centro del jugador. En los
     * bordes no se decide: ahí depende de cuánto cuerpo queda dentro.
     */
    private static bool IsWrongArea(EnemyMeleeAttack attack, bool playerInside, out string error)
    {
        Vector2 offset = player.transform.position - attack.transform.position;
        float angle = Vector2.Angle(attack.AttackDirection, offset);
        bool clearlyInside = offset.magnitude < attack.Range && angle < ExpectedAngle / 2f;
        bool clearlyOutside = offset.magnitude > attack.Range + 1f;
        error = null;

        if (offset.magnitude > 0.1f && angle > 1f)
            error = $"no apunta al jugador: se desvía {angle:F0} grados";
        else if (clearlyInside && !playerInside)
            error = $"falla con el jugador dentro, a {offset.magnitude:F1} y {angle:F0} grados";
        else if (clearlyOutside && playerInside)
            error = $"acierta con el jugador fuera, a {offset.magnitude:F1} y {angle:F0} grados";

        return error != null;
    }

    /*
     * Con el jugador quieto, un enemigo que persigue no puede acercarse más de stopGap.
     * El jugador sí puede echarse encima de él.
     */
    private static void CheckEnemyGap()
    {
        bool playerStill = Vector3.Distance(player.transform.position, lastPlayerPosition) < 0.001f;
        lastPlayerPosition = player.transform.position;

        if (Time.timeScale == 0f || player.currentHp <= 0f)
            return;

        foreach (EnemyMeleeAttack attack in Object.FindObjectsByType<EnemyMeleeAttack>(FindObjectsSortMode.None))
        {
            // El Necromancer no se mueve
            if (!attack.enabled || attack.GetComponent<EnemyNecromancerAI>() != null)
                continue;

            MeleeWatch w = GetMeleeWatch(attack);
            bool moved = Vector3.Distance(attack.transform.position, w.lastPosition) > 0.001f;
            float gap = attack.GetGap();
            w.lastPosition = attack.transform.position;

            if (playerStill && moved && gap < attack.stopGap - 0.05f && !w.failed)
            {
                w.failed = true;
                Fail($"{attack.name} se acerca a {gap:F2} y debería parar a {attack.stopGap:F2}");
            }

            bool waiting = playerStill && !moved && Mathf.Abs(gap - attack.stopGap) < 0.05f;
            w.stillTime = waiting ? w.stillTime + Time.deltaTime : 0f;

            if (w.stillTime > 0.3f)
                PassCase(CaseEnemyGap, $"{attack.name} se queda a {gap:F2}");
        }
    }

    // =========================
    // MENÚ, MUERTE Y REINICIO
    // =========================

    private static void CheckMenu()
    {
        GameMenu menu = GameMenu.Instance;

        if (menu == null)
        {
            if (!screenFailed)
                Fail("No existe el menú");

            screenFailed = true;
            return;
        }

        GameMenu.MenuScreen screen = menu.Current;
        GameMenu.MenuScreen previous = lastScreen;
        bool changed = screen != previous;
        lastScreen = screen;

        if (changed)
        {
            screenSince = Time.unscaledTime;
            screenFailed = false;
        }

        if (changed && previous == GameMenu.MenuScreen.Settings)
            CheckSettings();

        if (screenFailed)
            return;

        float elapsed = Time.unscaledTime - screenSince;
        string error = null;

        switch (screen)
        {
            case GameMenu.MenuScreen.None:
                // Tras F5 en pausa el jugador es otro: no es la misma partida
                if (changed && previous == GameMenu.MenuScreen.Pause && player == pausedPlayer)
                    CheckResume();
                else if (changed && previous == GameMenu.MenuScreen.ClassSelect && menu.ClassWasChosen)
                {
                    CheckInitialValues(GetLobbyCase());
                    CheckClassChosen(menu);
                }
                return;

            case GameMenu.MenuScreen.Main:
            case GameMenu.MenuScreen.SaveSelect:
            case GameMenu.MenuScreen.ClassSelect:
            case GameMenu.MenuScreen.Settings:
                if (changed && screen == GameMenu.MenuScreen.Settings)
                    settingsBefore = GetSettings();

                if (changed)
                    screenBeforeMain = previous;

                if (Time.timeScale != 0f)
                    error = "el juego no está en pausa";
                else if (IsInputActive())
                    error = "los controles del jugador siguen activos";
                else if (screen == GameMenu.MenuScreen.Main && elapsed > 0.5f)
                    PassCase(GetMainMenuCase(), "juego en pausa y controles bloqueados");
                break;

            case GameMenu.MenuScreen.Pause:
                if (changed)
                {
                    pausedPlayer = player;
                    pausedPosition = player.transform.position;
                    pausedValues = GetPlayerValues();
                    CheckRunInfo();
                }

                if (Time.timeScale != 0f)
                    error = $"el tiempo va a x{Time.timeScale:F2}";
                else if (IsInputActive())
                    error = "los controles del jugador siguen activos";
                else if (Vector3.Distance(player.transform.position, pausedPosition) > 0.05f)
                    error = "el jugador se mueve";
                else if (GetPlayerValues() != pausedValues)
                    error = $"cambian los valores del jugador: {pausedValues} -> {GetPlayerValues()}";
                else if (elapsed > 1f)
                    PassCase(CasePause, "1 s sin que cambie nada y con los controles bloqueados");
                break;

            case GameMenu.MenuScreen.RunEnd:
                if (changed)
                    CheckRunEnd(menu);

                if (Time.timeScale != 0f)
                    error = "el juego no está en pausa";
                else if (IsInputActive())
                    error = "los controles del jugador siguen activos";
                break;

            case GameMenu.MenuScreen.Death:
                if (changed)
                {
                    deathPosition = player.transform.position;
                    CheckRunEnd(menu);
                }

                if (player.currentHp != 0f)
                    error = $"la vida cambia después de morir ({player.currentHp:F1})";
                else if (IsInputActive())
                    error = "los controles siguen activos";
                else if (elapsed > 0.1f && Vector3.Distance(player.transform.position, deathPosition) > 0.05f)
                    error = "el jugador se mueve";
                else if (menu.DeathReady && Time.timeScale != 0f)
                    error = "el juego no se pausa";
                else if (menu.DeathReady)
                    PassCase(CaseDeath, $"controles bloqueados, sin más daño y pantalla completa a los {elapsed:F1} s");
                else if (elapsed > menu.deathFadeTime + 1f)
                    error = "la pantalla de muerte no termina de aparecer";
                break;
        }

        if (error == null)
            return;

        screenFailed = true;
        Fail($"Pantalla {screen}: {error}");
    }

    private static void CheckClassChosen(GameMenu menu)
    {
        if (menu.Classes.Count != classes.Count)
            Fail($"Elegir personaje: salen {menu.Classes.Count} y hay {classes.Count} clases");
        else if (player.pClass != menu.ChosenClass)
            Fail($"Elegir personaje: se elige {menu.ChosenClass.name} y se juega con {player.pClass.name}");
        else
            PassCase(CaseClassSelect, $"{menu.Classes.Count} personajes; se juega con {player.pClass.name}");
    }

    private static string GetMainMenuCase()
    {
        if (screenBeforeMain == GameMenu.MenuScreen.Death)
            return CaseBackToMenu;

        return screenBeforeMain == GameMenu.MenuScreen.RunEnd ? CaseQuitRun : CaseMenu;
    }

    // Según desde dónde se haya abierto la elección de personaje
    private static string GetLobbyCase()
    {
        if (screenBeforeMain == GameMenu.MenuScreen.None)
            return CaseChangeClass;

        return screenBeforeMain is GameMenu.MenuScreen.Death or GameMenu.MenuScreen.RunEnd ? CaseRestart : CaseStart;
    }

    private static string GetPlayerValues()
    {
        return $"vida {player.currentHp:F1}, stamina {player.currentStamina:F1}, focus {player.currentFocus:F1}, munición {player.currentAmmo}";
    }

    private static void CheckResume()
    {
        if (Time.timeScale != 1f)
            Fail($"Continuar: el tiempo va a x{Time.timeScale:F2}");
        else if (!IsInputActive())
            Fail("Continuar: los controles no responden");
        else
            PassCase(CaseResume, $"sigue la misma partida: {GetPlayerValues()}");
    }

    /*
     * Al entrar en el lobby y al comenzar la run todo está como dice la clase, y no
     * quedan restos de la partida anterior.
     */
    private static void CheckInitialValues(string scenario)
    {
        SOPlayerClass c = player.pClass;
        int listeners = CountListeners();
        string error = null;

        if (Time.timeScale != 1f)
            error = $"el tiempo va a x{Time.timeScale:F2}";
        else if (!IsInputActive())
            error = "los controles no responden";
        else if (player.GetComponent<PlayerHealth>().IsDead)
            error = "el jugador sigue muerto";
        else if (player.currentHp != player.maxHP.Current || player.currentStamina != player.maxStamina.Current)
            error = $"vida {player.currentHp:F0}/{player.maxHP.Current:F0}, stamina {player.currentStamina:F0}/{player.maxStamina.Current:F0}";
        else if (player.currentFocus != player.maxFocus.Current || player.currentAmmo != c.actualAmmo)
            error = $"focus {player.currentFocus:F0}/{player.maxFocus.Current:F0}, munición {player.currentAmmo}/{c.actualAmmo}";
        else if (player.level != c.level || player.xP != c.xP)
            error = $"nivel {player.level}, experiencia {player.xP:F0}";
        else if (player.gold != c.gold)
            error = $"quedan {player.gold} de oro";
        else if (listenersAtStart.TryGetValue(c, out int before) && before != listeners)
            error = $"CombatEvents tiene {listeners} suscriptores y antes tenía {before}";

        listenersAtStart.TryAdd(c, listeners);

        if (error != null)
            Fail($"{scenario}: {error}");
        else
            PassCase(scenario, $"{c.name} con todo a su valor inicial");
    }

    private static void CheckSettings()
    {
        int vSync = GameSettings.VSync ? 1 : 0;

        if (QualitySettings.vSyncCount != vSync || Application.targetFrameRate != GameSettings.FrameLimit)
            Fail($"Configuración sin aplicar: VSync {QualitySettings.vSyncCount}, límite {Application.targetFrameRate}. Guardado: {GetSettings()}");
        else if (GetSettings() != settingsBefore)
            PassCase(CaseSettings, $"{settingsBefore} -> {GetSettings()}");
    }

    private static string GetSettings()
    {
        return $"pantalla completa {GameSettings.Fullscreen}, VSync {GameSettings.VSync}, límite {GameSettings.FrameLimit}";
    }

    private static bool IsInputActive()
    {
        return player.GetComponent<PlayerInputController>().inputActions.Gameplay.enabled;
    }

    private static int CountListeners()
    {
        Delegate[] events =
        {
            CombatEvents.OnPlayerHit, CombatEvents.OnParrySuccess, CombatEvents.OnDash, CombatEvents.OnParry,
            CombatEvents.OnDamageDealt, CombatEvents.OnDashEvade, CombatEvents.OnEnemyKilled, CombatEvents.OnPlayerAttack, CombatEvents.OnPlayerDeath
        };
        int count = 0;

        foreach (Delegate e in events)
            if (e != null)
                count += e.GetInvocationList().Length;

        return count;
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

    private static void AddFocus(float amount)
    {
        float max = player.maxFocus.Current;
        player.currentFocus = Mathf.Clamp(player.currentFocus + amount, 0f, max);
        Info($"Focus {player.currentFocus:F0}, máximo {max:F0}, la habilidad cuesta {GetFocusCost():F0}");
    }

    /*
     * Compara lo dibujado en el HUD con los valores reales del jugador, en cada frame.
     */
    private static void CheckHud()
    {
        PlayerHUD hud = Object.FindFirstObjectByType<PlayerHUD>();
        string error = null;
        string healthCase = null;

        if (hud == null)
            error = "no existe";
        else
        {
            CheckBar(hud, "Health", player.currentHp, player.maxHP.Current, ref error);
            CheckBar(hud, "Stamina", player.currentStamina, player.maxStamina.Current, ref error);
            CheckBar(hud, "Experience", player.xP, player.XpToNextLevel, ref error);
            CheckText(hud, "Level", $"{player.level}", ref error);
            CheckText(hud, "Gold", $"{(InRun ? player.gold : SaveSystem.HasSlot ? SaveSystem.Current.knowledge : 0)}", ref error);
            CheckText(hud, "Ammo", $"{player.currentAmmo}", ref error);
            CheckText(hud, "Health/Text", $"{Mathf.Ceil(player.currentHp)}/{Mathf.Ceil(player.maxHP.Current)}", ref error);
            CheckText(hud, "Stamina/Text", $"{Mathf.Floor(player.currentStamina)}", ref error);
            CheckText(hud, "FocusText", $"Focus:{Mathf.Floor(player.currentFocus)}/{GetFocusCost()}", ref error);
            CheckFocus(hud, ref error);
            CheckHealthColor(hud, out healthCase, ref error);

            // El Canvas tarda un frame en adaptarse a una ventana nueva
            if (FitsWindow(hud))
                hudOutsideSince = -1f;
            else if (hudOutsideSince < 0f)
                hudOutsideSince = Time.unscaledTime;
            else if (Time.unscaledTime - hudOutsideSince > 0.5f)
                error = $"se sale o se solapa en la ventana de {Screen.width}x{Screen.height}";
        }

        HudValues now = new HudValues
        {
            playerClass = player.pClass,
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

        if (healthCase != null)
            PassCase(healthCase, $"vida {player.currentHp:F0}/{player.maxHP.Current:F0}");

        if (now.stamina < last.stamina)
            PassCase(CaseStamina, $"stamina {last.stamina:F0} -> {now.stamina:F0}");
        else if (now.stamina > last.stamina)
            PassCase(CaseStaminaUp, $"stamina {last.stamina:F0} -> {now.stamina:F0}");

        float cost = GetFocusCost();

        if (now.focus < last.focus)
            PassCase(CaseFocus, $"focus {last.focus:F0} -> {now.focus:F0}, la habilidad cuesta {cost:F0}");

        if (now.focus > last.focus)
            PassCase(CaseFocusUp, $"focus {last.focus:F0} -> {now.focus:F0}, la habilidad cuesta {cost:F0}");

        if (now.focus > cost)
            PassCase(CaseExtra, $"sobran {now.focus - cost:F0} de {player.maxFocus.Current - cost:F0}");
        else if (last.focus > cost)
            PassCase(CaseNoExtra, $"focus {now.focus:F0}, la habilidad cuesta {cost:F0}");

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
        RectTransform bar = (RectTransform)hud.transform.Find(barName);
        RectTransform fill = (RectTransform)bar.Find("Fill");
        float shown = fill.rect.width / bar.rect.width;
        float real = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (Mathf.Abs(shown - real) > 0.005f)
            error = $"la barra {barName} está al {shown * 100f:F1} % y debería estar al {real * 100f:F1} % ({current:F1}/{max:F1})";
    }

    private static void CheckText(PlayerHUD hud, string textName, string value, ref string error)
    {
        TMP_Text text = hud.transform.Find(textName).GetComponent<TMP_Text>();

        // Sin forzar la malla, el texto escrito con SetText aún no se puede leer
        text.ForceMeshUpdate();

        // Se comparan sin espacios ni saltos de línea
        string shown = string.Concat(text.GetParsedText().Split((char[])null, StringSplitOptions.RemoveEmptyEntries));

        if (shown != value)
            error = $"el texto {textName} muestra \"{shown}\" y debería mostrar \"{value}\"";
    }

    private static float GetFocusCost()
    {
        return player.classActive != null ? player.classActive.focusCost : player.maxFocus.Current;
    }

    /*
     * Círculo: focus hasta el coste. Reborde: lo que sobra, y solo si sobra algo.
     */
    private static void CheckFocus(PlayerHUD hud, ref string error)
    {
        Image circle = hud.transform.Find("Focus").GetComponent<Image>();
        Image ring = hud.transform.Find("ExtraFocus").GetComponent<Image>();
        float cost = GetFocusCost();
        float extra = player.currentFocus - cost;
        float realCircle = Mathf.Clamp01(player.currentFocus / cost);

        if (Mathf.Abs(circle.fillAmount - realCircle) > 0.005f)
            error = $"el círculo de focus está al {circle.fillAmount * 100f:F0} % y debería estar al {realCircle * 100f:F0} %";
        else if (ring.enabled != extra > 0f)
            error = ring.enabled ? "se ve el reborde sin focus sobrante" : "falta el reborde de focus sobrante";
        else if (ring.enabled && Mathf.Abs(ring.fillAmount - (extra / (player.maxFocus.Current - cost))) > 0.005f)
            error = $"el reborde está al {ring.fillAmount * 100f:F0} % y sobran {extra:F0} de {player.maxFocus.Current - cost:F0}";
    }

    /*
     * Comprueba el tono de la vida (0 rojo, 30 naranja, 60 amarillo y 120 verde) cerca
     * de cada color pedido. Entre medias es una mezcla y no completa ningún caso.
     */
    private static void CheckHealthColor(PlayerHUD hud, out string healthCase, ref string error)
    {
        Color color = hud.transform.Find("Health/Fill").GetComponent<Image>().color;
        Color.RGBToHSV(color, out float hue, out _, out _);
        hue *= 360f;

        float ratio = player.currentHp / player.maxHP.Current;
        bool correct;

        if (ratio > 0.97f)
        {
            healthCase = CaseGreen;
            correct = hue > 90f && hue < 150f;
        }
        else if (ratio > 0.63f && ratio < 0.7f)
        {
            healthCase = CaseYellow;
            correct = hue > 42f && hue < 75f;
        }
        else if (ratio > 0.3f && ratio < 0.37f)
        {
            healthCase = CaseOrange;
            correct = hue > 18f && hue < 42f;
        }
        else if (ratio < 0.05f)
        {
            healthCase = CaseRed;
            correct = hue < 15f || hue > 345f;
        }
        else
        {
            healthCase = null;
            return;
        }

        if (!correct)
            error = $"color incorrecto en \"{healthCase}\" (tono {hue:F0}, vida al {ratio * 100f:F0} %)";
    }

    /*
     * Todos los elementos caben en la ventana, y la vida no se solapa con la munición.
     */
    private static bool FitsWindow(PlayerHUD hud)
    {
        // Margen de 1 píxel por redondeos
        foreach (RectTransform element in hud.transform)
        {
            Rect r = GetScreenRect(element);

            if (r.xMin < -1f || r.yMin < -1f || r.xMax > Screen.width + 1f || r.yMax > Screen.height + 1f)
                return false;
        }

        Rect health = GetScreenRect((RectTransform)hud.transform.Find("Health"));
        Rect ammo = GetScreenRect((RectTransform)hud.transform.Find("AmmoIcon"));
        return !health.Overlaps(ammo);
    }

    // En un Canvas Overlay, las coordenadas de mundo son píxeles
    private static Rect GetScreenRect(RectTransform element)
    {
        Vector3[] corners = new Vector3[4];
        element.GetWorldCorners(corners);

        Vector2 min = corners[0];
        Vector2 max = corners[0];

        // El rombo está girado: hay que mirar las cuatro esquinas
        foreach (Vector3 corner in corners)
        {
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
        }

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // Cada caso se muestra una vez por partida, para no llenar la consola
    private static void PassCase(string scenario, string message)
    {
        if (!testedNow.Add(scenario))
            return;

        Pass($"{scenario}: {message}");
        OnCasePassed(scenario);

        if (!tested.Add(scenario))
            return;

        SaveTested();
        Info("Sin probar: " + MissingText());
    }

    private static void SaveTested()
    {
        UnityEditor.EditorPrefs.SetString(SaveKey, string.Join("|", tested));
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

    /*
     * Un muerto no puede golpear, pero sus balas y charcos siguen en la sala. Shooter y
     * Trapper son los únicos que los dejan.
     */
    private static void CheckDamageSource(EnemyCombat enemy)
    {
        if (!enemy.health.isDead)
            return;

        if (enemy.GetComponent<EnemyShooterAI>() != null || enemy.GetComponent<EnemyTrapperAI>() != null)
            Info($"Te ha dado una bala o un charco de {enemy.name}, que ya había muerto");
        else
            Fail($"{enemy.name} hace daño al jugador después de morir");
    }

    private static void CheckDeaths()
    {
        if (watches.Count > 0)
        {
            EnemyCombat[] enemies = Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None);
            bool livingNecromancer = false;

            foreach (EnemyCombat e in enemies)
                livingNecromancer |= !e.health.isDead && e.GetComponent<EnemyNecromancerAI>() != null;

            foreach (DeathWatch w in watches)
                CheckDeath(w, enemies, livingNecromancer);

            watches.RemoveAll(w => w.enemy == null || w.failed);
        }
    }

    private static void CheckDeath(DeathWatch w, EnemyCombat[] enemies, bool livingNecromancer)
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
            lastHud = default;
        }

        CountRunTime();
        CheckMenu();
        CheckHud();
        CheckEnemyGap();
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
