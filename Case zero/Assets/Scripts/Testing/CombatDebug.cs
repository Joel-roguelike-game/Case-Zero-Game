using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
 * - Las armas base melee y las 10 evoluciones (CombatDebugWeapons.cs), y los bloques con munición de las esquinas.
 * - El oro, lo que sueltan las cajas y las estadísticas al terminar la run.
 * - Que la run se guarda en su archivo al terminar.
 * - La activa de Levee.
 * - Caela y Zhex (CombatDebugCaela.cs y CombatDebugZhex.cs).
 * - El jefe Nhoi (CombatDebugBoss.cs).
 * - El doctor, la tienda, el focus de los jefes y la ficha de personaje (CombatDebugRest.cs).
 * - Las pociones, los cooldowns de las habilidades y la munición (CombatDebugPotions.cs).
 * - La experiencia, los niveles, los enemigos por piso y las pistas (CombatDebugProgress.cs).
 * - Los objetos, los maletines y el despacho (CombatDebugItems.cs).
 * - Que el HUD se dibuja, muestra los valores reales del jugador y cabe en la ventana.
 * - Que un enemigo muerto deja de actuar hasta que desaparece.
 *
 * - F1: menú de pruebas. F2: prepara la siguiente prueba (CombatDebugMenu.cs).
 * - F3 y F4: siguiente arma melee y a distancia.
 * - F5: recarga la escena con la misma clase. F6: cambia de clase.
 * - F7: da 25 de experiencia.
 * - F8: quita un tercio de la vida; si queda 1, la rellena.
 * - F9: quita 25 de focus. F10: da 25 de focus, sin pasar del máximo.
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
    public static void WaveSpawned(int wave, int size, List<GameObject> prefabs)
    {
#if UNITY_EDITOR
        CheckWaveSpawned(wave, size, prefabs);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void WavesCleared(int total)
    {
#if UNITY_EDITOR
        CheckWavesCleared(total);
#endif
    }

    // SORoomCrimeScene avisa al colocar a sus enemigos
    [Conditional("UNITY_EDITOR")]
    public static void CrimeSceneStarted(RoomCombat room, List<List<EnemyCombat>> groups)
    {
#if UNITY_EDITOR
        CheckCrimeScene(room, groups);
#endif
    }

    // RunManager avisa al repartir los maletines de un piso, y Briefcase, al abrirse
    [Conditional("UNITY_EDITOR")]
    public static void CasesPlaced(int floor, HashSet<int> rooms)
    {
#if UNITY_EDITOR
        CheckCasesPlaced(floor, rooms);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void CaseOpened(Briefcase briefcase, int gold, SOItem item)
    {
#if UNITY_EDITOR
        CheckCaseOpened(briefcase, gold, item);
#endif
    }

    // SORoomSurvival avisa al empezar, en cada grupo y al terminar
    [Conditional("UNITY_EDITOR")]
    public static void SurvivalStarted(float duration)
    {
#if UNITY_EDITOR
        survivalStart = Time.time;
        survivalGroups = 0;
        survivalSkipped = 0f;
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

    // Al matar al último, el contador salta esos segundos. Para las cuentas de aquí es como si
    // la sala hubiera empezado antes
    [Conditional("UNITY_EDITOR")]
    public static void SurvivalSkipped(float seconds)
    {
#if UNITY_EDITOR
        survivalStart -= seconds;
        lastGroupTime -= seconds;
        survivalSkipped += seconds;
        Info($"Supervivencia: sin enemigos, se saltan {seconds:F1} s");
#endif
    }

    // EnemySeparation lo ha apartado: ese movimiento no es suyo
    [Conditional("UNITY_EDITOR")]
    public static void EnemySeparated(EnemyCombat enemy, Vector3 moved)
    {
#if UNITY_EDITOR
        if (!enemy.TryGetComponent(out EnemyMeleeAttack attack) || !melees.TryGetValue(attack, out MeleeWatch w))
            return;

        w.start += moved;
        w.lastPosition += moved;
#endif
    }

    // Blacksmith avisa después de cambiar el arma
    [Conditional("UNITY_EDITOR")]
    public static void WeaponEvolved(PlayerStats owner, SOWeapon evolution)
    {
#if UNITY_EDITOR
        CheckWeaponEvolved(owner, evolution);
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

    [Conditional("UNITY_EDITOR")]
    public static void AmmoBought(PlayerStats owner, int goldBefore, int price, int ammoBefore, int amount)
    {
#if UNITY_EDITOR
        CheckAmmoBought(goldBefore, price, ammoBefore, amount);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void ItemBought(Vendor.Offer offer)
    {
#if UNITY_EDITOR
        CheckItemBought(offer);
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void PotionsRefilled(PlayerStats owner)
    {
#if UNITY_EDITOR
        CheckPotionsRefilled();
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void AmmoPicked(PlayerStats owner, int before, int amount)
    {
#if UNITY_EDITOR
        CheckAmmoPicked(owner, before, amount);
#endif
    }

    // RoomCombat avisa al repartir el focus de la sala y al completarla
    [Conditional("UNITY_EDITOR")]
    public static void FocusShared(int total)
    {
#if UNITY_EDITOR
        roomFocus = total;
        focusTaken = 0f;
        focusReceived = 0f;
#endif
    }

    [Conditional("UNITY_EDITOR")]
    public static void RoomCompleted()
    {
#if UNITY_EDITOR
        ShowRoomFocus();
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
    public static void BossAttacked(Boss boss)
    {
#if UNITY_EDITOR
        bossAttackTimes.Add(Time.time);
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
        CheckBossKilled(enemy);
#endif
    }

#if UNITY_EDITOR
    private const string SaveKey = "CaseZero.CombatDebug.Hud2";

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
    private const string CaseStrikeMiss = "evitar un golpe alejándote";
    private const string CaseStrikeParry = "parry a un golpe en ángulo";

    private const string CaseWavesDone = "combate: completar las oleadas";

    private const string CaseSurvivalEnd = "supervivencia de 30 s: al acabar mueren todos";

    private const string CaseNoReward = "morir por tiempo no da nada";
    private const string CaseLevee = "Levee marca al enemigo del cursor";
    private const string CaseFocusHit = "focus al quitar un 25 % de vida";
    private const string CaseFocusKill = "focus al matar";
    private const string CaseFocusSummon = "un enemigo invocado no da focus";
    private const string CaseStatsPanel = "panel de estadísticas (TAB)";
    private const string CaseDefense = "esquiva y parry comparten cooldown";
    private const string CaseBlocks = "6 cajas: repartidas y sin pisarse";
    private const string CaseGold = "algunos enemigos sueltan oro";
    private const string CaseGoldPicked = "recoger oro";
    private const string CaseRunStats = "daño y conocimiento de la run";
    private const string CaseRunEnd = "estadísticas al terminar";
    private const string CaseSaveFile = "guardar, leer y detectar daños";
    private const string CaseRunSaved = "guardar la run al terminarla";
    private const string CaseBlockMelee = "romper una caja de un golpe";

    private const string CaseFloors = "8 pisos de 6 a 8 salas";
    private const string CaseSurvivalPlus = "supervivencia mejorada de 45 s";
    private const string CaseBossDoor = "puerta al jefe en el piso 2";
    private const string CaseRunComplete = "terminar la run tras el último jefe";
    private const string CaseNextRoom = "pasar a la sala elegida";
    private const string CaseRunInfo = "datos de la run en la pausa";

    private const float ExpectedWarning = 1.3f;
    private const float ExpectedSpawnDistance = 7f;

    private const float ExpectedWindup = 0.6f;
    private const float ExpectedAngle = 90f;
    private const float ExpectedSpreadLimit = 25f;
    private const float ExpectedAttackPause = 1.5f;

    private static readonly string[] allCases =
    {
        CaseMenu, CaseSettings, CaseStart, CaseDeath, CaseRestart, CaseBackToMenu,
        CaseClassSelect, CasePause, CaseResume, CaseQuitRun, CaseChangeClass, CaseBeginRun,
        CaseLevee, CaseFocusHit, CaseFocusKill, CaseFocusSummon,
        CaseSpread, CaseStrikeMiss, CaseStrikeParry,
        CaseBlocks, CaseBlockMelee, CaseGoldPicked, CaseGold, CaseNoReward,
        CaseWavesDone, CaseSurvivalEnd, CaseNextRoom, CaseVendor,
        CaseOpenCase, CaseItemHover, CaseItemReplace,
        CaseRunInfo, CaseRunStats, CaseRunEnd, CaseSaveFile, CaseRunSaved
    };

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

    private class MeleeWatch
    {
        public float time;
        public Vector3 start;
        public bool marked;

        // Si en el frame anterior no había un muro entre él y el jugador
        public bool canReach;
        public Vector3 lastPosition;
        public bool failed;
    }

    private static readonly Dictionary<EnemyMeleeAttack, MeleeWatch> melees = new();
    private static readonly Dictionary<EnemyCombat, float> lastPlayerDamage = new();
    private static Vector3 lastPlayerPosition;
    private static float groupMarkedAt;
    private static int lastWave;

    // Por cuántos cuentan los enemigos de todas las oleadas de la sala
    private static int wavesSize;
    private static float survivalStart;
    private static float lastGroupTime;
    private static int survivalGroups;
    private static float survivalSkipped;
    private static bool blocksFailed;

    // Focus que debe dar cada enemigo al morir
    // El focus repartido en la sala, el que han soltado los enemigos y el que ha llegado al jugador
    private static int roomFocus;
    private static float focusTaken;
    private static float focusReceived;

    // Cuentas propias, para compararlas con las de RunManager
    private static int killsCounted;
    private static int roomsCounted;
    private static bool doorsFailed;

    // Número en la run de la última sala de cada piso: 6, 6, 7, 7, 7, 7, 7 y 8 salas
    private static readonly int[] floorEnds = { 6, 12, 19, 26, 33, 40, 47, 55 };

    // Salas de descanso: la primera de cada piso desde el 2, y la anterior al último jefe
    private static readonly int[] restRooms = { 7, 13, 20, 27, 34, 41, 48, 54 };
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
            else if (Keyboard.current.f3Key.wasPressedThisFrame)
                NextWeapon(WeaponCategory.Melee);
            else if (Keyboard.current.f4Key.wasPressedThisFrame)
                NextWeapon(WeaponCategory.Ranged);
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
                AddFocus(-25f);
            else if (Keyboard.current.f10Key.wasPressedThisFrame)
                AddFocus(25f);
            else if (Keyboard.current.f11Key.wasPressedThisFrame)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();
                health.TakeDamage(99999f);

                if (!health.IsDead)
                    Info("El jugador era invulnerable en ese momento: pulsa F11 otra vez");
            }
            else
                UpdateArtTest();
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

        MarkAllTested();
        MarkPlayedTests();
        ResetBossFights();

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

        Info("Comprobador activo. F1: menú de pruebas. F2: siguiente prueba. F3 y F4: cambiar de arma. F5: recargar. F6: cambiar de clase. F7: +25 de experiencia. F8: vida. F9 y F10: -25 y +25 de focus. F11: morir. Sin probar: " + MissingText());
    }

    // Los enemigos vigilados desaparecen con la escena, no por terminar su muerte
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        runner.StopAllCoroutines();
        StopRecording();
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
        // Las evoluciones cambian su precisión con otras reglas, y tienen su propia prueba
        if (weapon.isEvolution)
            return;

        bool sameWeapon = weapon == lastShotWeapon;
        float elapsed = Time.time - lastShotTime;
        float step = (weapon.maxSpread - weapon.minSpread) / weapon.shotsToMaxSpread;
        string error = null;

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
            Fail($"{weapon.DisplayName}: {error}");
        else if (weapon.maxSpread > weapon.minSpread && spread >= weapon.maxSpread - 0.01f)
            PassCase(CaseSpread, $"{weapon.DisplayName}: de {weapon.minSpread:F0} a {spread:F0} grados");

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
            else if (RoomMap.Current.Overlaps(position, RoomCombat.ObstacleMargin - 0.01f))
                Fail($"Aparición: marca encima de un muro o casi, en {position}");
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

    private static void CheckWaveSpawned(int wave, int size, List<GameObject> prefabs)
    {
        wavesSize = wave == 1 ? size : wavesSize + size;

        if (EnemyCombat.Alive.Count != prefabs.Count)
            Fail($"Oleada {wave}: hay {EnemyCombat.Alive.Count} enemigos vivos y deberían ser {prefabs.Count}");
        else if (GetSize(prefabs) != size)
            Fail($"Oleada {wave}: cuenta como {GetSize(prefabs)} y debería contar como {size}");
        else
            Info($"Oleada {wave}: {string.Join(", ", prefabs.ConvertAll(prefab => prefab.name))}");
    }

    // Por cuántos cuenta cada uno al repartir una sala
    private static int GetExpectedCost(string enemyName) => enemyName switch
    {
        "Abomination" or "Necromancer" or "Kamikaze" or "FallenDivinity" => 2,
        "FallenGuardian" => 3,
        _ => 1
    };

    private static int GetSize(List<GameObject> prefabs)
    {
        int size = 0;

        foreach (GameObject prefab in prefabs)
            size += GetExpectedCost(prefab.name);

        return size;
    }

    private static void CheckWavesCleared(int total)
    {
        RoomCombat combat = RunManager.Instance.Combat;
        int min = combat.HasExtraCase ? 22 : 12;
        int max = combat.HasExtraCase ? 30 : 15;

        if (combat.HasExtraCase ? total is not (3 or 4) : total is not (2 or 3))
            Fail($"La sala tiene {total} oleadas y deberían ser 2 o 3, y 3 o 4 con maletín");
        else if (wavesSize < min || wavesSize > max)
            Fail($"La sala tiene {wavesSize} enemigos y deberían ser de {min} a {max}");
        else if (lastWave != total || EnemyCombat.Alive.Count > 0)
            Fail($"Sala completada en la oleada {lastWave}/{total} con {EnemyCombat.Alive.Count} enemigos vivos");
        else
            PassCase(CaseWavesDone, $"{total} oleadas, {wavesSize} enemigos y ninguno vivo");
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
    }

    private static void CheckSurvivalEnded(float duration)
    {
        float elapsed = Time.time - survivalStart;
        int alive = 0;

        foreach (EnemyCombat enemy in Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None))
            if (!enemy.health.isDead)
                alive++;

        RoomCombat combat = RunManager.Instance.Combat;
        bool isUpgraded = combat.HasExtraCase || combat.room.placement == RoomPlacement.EndOfOddFloor;

        if (duration != (isUpgraded ? 45f : 30f))
            Fail($"Supervivencia: dura {duration:F0} s");
        else if (Mathf.Abs(elapsed - duration) > 0.4f)
            Fail($"Supervivencia: termina a los {elapsed:F1} s y son {duration:F0}");
        else if (alive > 0 || EnemyCombat.Alive.Count > 0)
            Fail($"Supervivencia: quedan {alive} enemigos vivos al terminar");
        else
            PassCase(isUpgraded ? CaseSurvivalPlus : CaseSurvivalEnd, $"{duration:F0} s, {survivalGroups} grupos y ningún enemigo vivo");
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
        int quarters = CountParts(stats.currentHealth, stats.baseHealth, 4) - CountParts(healthBefore, stats.baseHealth, 4);
        // La mitad de lo suyo al herirlo, en cuatro partes, y la otra mitad al matarlo
        float expected = enemy.FocusReward * ((quarters / 8f) + (killed ? 0.5f : 0f));

        // Los de un Necromancer o un jefe
        bool summoned = !enemy.givesRewards;

        if (summoned)
            expected = 0f;

        // Cada 1 % de un jefe se sortea: solo se puede comprobar que esté entre dos valores
        if (enemy.TryGetComponent(out Boss _))
        {
            CheckBossFocus(stats, owner, killed, healthBefore, focusBefore);
            return;
        }

        focusTaken += expected;
        focusReceived += owner.currentFocus - focusBefore;

        // Las pistas y los objetos lo aumentan
        expected *= owner.focusGain.Current;

        // Con el focus casi lleno solo cabe una parte
        float expectedFocus = Mathf.Min(focusBefore + expected, owner.maxFocus.Current);
        string detail = $"{enemyName} pasa de {healthBefore:F0} a {Mathf.Max(0f, stats.currentHealth):F0} de {stats.baseHealth:F0}: " +
            $"focus {focusBefore:F1} -> {owner.currentFocus:F1}";

        if (Mathf.Abs(owner.currentFocus - expectedFocus) > 0.01f)
            Fail($"Focus: {detail} y debería ser {expectedFocus:F1}");
        else if (summoned && killed && focusBefore < owner.maxFocus.Current)
            PassCase(CaseFocusSummon, detail);
        else if (owner.currentFocus <= focusBefore)
            return;
        else if (killed)
            PassCase(CaseFocusKill, detail);
        else
            PassCase(CaseFocusHit, detail);
    }

    // Para ajustarlo jugando. Las salas sin reparto, como las de jefe, no muestran nada
    private static void ShowRoomFocus()
    {
        if (roomFocus > 0)
            Info($"Focus de la sala: {focusTaken:F0} de {roomFocus}. Con tu ganancia y sin pasar del máximo, recibes {focusReceived:F0}");

        roomFocus = 0;
    }

    private static void CheckBossFocus(EnemyStats stats, PlayerStats owner, bool killed, float healthBefore, float focusBefore)
    {
        int percents = CountParts(stats.currentHealth, stats.baseHealth, 100) - CountParts(healthBefore, stats.baseHealth, 100);
        float onKill = killed ? 75f : 0f;
        float gain = owner.focusGain.Current;
        float min = Mathf.Min(focusBefore + (((percents * 2f) + onKill) * gain), owner.maxFocus.Current);
        float max = Mathf.Min(focusBefore + (((percents * 8f) + onKill) * gain), owner.maxFocus.Current);

        if (owner.currentFocus < min - 0.01f || owner.currentFocus > max + 0.01f)
            Fail($"Focus: quitar un {percents} % al jefe lo deja en {owner.currentFocus:F0} y debería estar entre {min:F0} y {max:F0}");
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
        Bounds bounds = room.area.bounds;
        string error = null;

        // Las salas con sitios marcados solo usan esos, que pueden estar más cerca de las paredes
        List<Vector2> marked = room.GetMarkedBlocks();
        bool isMarked = marked.Count > 0;
        float gap = isMarked ? RoomCombat.MarkedBlockSpacing : RoomCombat.BlockSpacing;

        if (positions.Count < 1 || positions.Count > (isMarked ? 8 : 6))
            error = $"hay {positions.Count}";

        // Todo lo que hay en el suelo, con las cajas incluidas
        List<Rect> others = new(RoomMap.Current.Obstacles) { Briefcase.GetArea(room.GetCasePosition()) };

        foreach (Pickup pickup in Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            others.Add(pickup.Area);

        foreach (Interactable item in Interactable.All)
            others.Add(item.Area);

        foreach (Vector2 position in positions)
        {
            float gapX = bounds.extents.x - Mathf.Abs(position.x - bounds.center.x);
            float gapY = bounds.extents.y - Mathf.Abs(position.y - bounds.center.y);

            if (isMarked && !marked.Contains(position))
                error = $"uno no está en un sitio marcado, en {position}";
            else if (!isMarked && (gapX < 2.99f || gapY < 2.99f))
                error = $"uno está a menos de 3 de una pared, en {position}";

            // El margen es por los decimales
            Rect area = BreakableBlock.GetArea(position);
            Rect wide = new Rect(area.min - (Vector2.one * (gap - 0.01f)), area.size + (Vector2.one * ((gap - 0.01f) * 2f)));

            if (others.Exists(other => other.Overlaps(wide)))
                error = $"uno está a menos de {gap:F1} de otra cosa, en {position}";

            others.Add(area);
        }

        if (error != null)
            Fail($"Bloques: {error}");
        else
            Info($"Bloques: {positions.Count}, bien colocados");

        blocksFailed = error != null;
    }

    private static void CheckBlockBroken(AttackType type, BlockContent content, int ammo, int maxAmmo, int gold)
    {
        bool hasAmmo = content is BlockContent.Ammo or BlockContent.Both;
        bool hasGold = content is BlockContent.Gold or BlockContent.Both;

        // Medio punto de margen por el redondeo
        bool ammoRight = hasAmmo ? ammo >= (maxAmmo * 0.0125f) - 0.51f && ammo <= (maxAmmo * 0.05f) + 0.51f : ammo == 0;
        bool goldRight = hasGold ? gold >= BreakableBlock.MinGold && gold <= BreakableBlock.MaxGold : gold == 0;
        string detail = $"{content}: {ammo} de munición (máximo {maxAmmo}) y {gold} de oro";

        if (!ammoRight || !goldRight)
            Fail("Caja: " + detail);
        else
        {
            Info($"Caja rota: {detail}");

            if (type == AttackType.Melee)
                PassCase(CaseBlockMelee, detail);
        }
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
        else if (!text.Contains(Texts.Get("run.statistics", $"{run.DamageDealt:F0}", killsCounted, player.goldEarned)))
            error = $"deberían leerse {run.DamageDealt:F0} de daño, {killsCounted} bajas y {player.goldEarned} de oro";
        else if (!text.Contains(Texts.Get("run.knowledge", "+" + GetExpectedKnowledge(player.goldEarned))))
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
    }

    private static int CountParts(float health, float max, int parts)
    {
        return Mathf.Clamp(Mathf.FloorToInt(((1f - (health / max)) * parts) + 0.0001f), 0, parts);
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
        HashSet<string> options = new();
        string error = null;

        if (!run.RunStarted)
        {
            if (doors.Count != 1 || GetKind(doors[0].Room) != "Room_Start")
                Fail($"Lobby: hay {doors.Count} puertas y debería haber una, a la sala inicial");

            return;
        }

        // Impar: jefe, porque la lista empieza en 0 con el piso 1
        int floorEnd = System.Array.IndexOf(floorEnds, run.RoomNumber + 1);
        string onlyRoom = floorEnd < 0 ? null : floorEnd % 2 == 1 ? "Boss" : "Room_SurvivalPlus";

        if (System.Array.IndexOf(restRooms, run.RoomNumber + 1) >= 0)
            onlyRoom = "Room_Rest";

        if (run.RoomNumber == floorEnds[^1])
            onlyRoom = "Room_Lobby";

        if (onlyRoom != null && (doors.Count != 1 || GetKind(doors[0].Room) != onlyRoom))
            error = $"tras la sala {run.RoomNumber} solo debería haber una, a {onlyRoom}, y hay {doors.Count}";
        else if (onlyRoom == null && doors.Count is < 1 or > 3)
            error = $"hay {doors.Count} y deberían ser de 1 a 3";

        foreach (RoomDoor door in doors)
        {
            Vector3 position = door.transform.position;

            if (!options.Add(door.Room.DisplayName))
                error = $"{door.Room.DisplayName} está repetida";
            else if (door.Room == run.Combat.room && door.Room is not SORoomWaves)
                error = $"{door.Room.DisplayName} es la sala actual";
            else if (onlyRoom == null && GetKind(door.Room) is not ("Room_Basic" or "Room_Survival" or "Room_Office" or "Room_CrimeScene"))
                error = $"{door.Room.DisplayName} no puede salir tras la sala {run.RoomNumber}";
            else if (position.y < bounds.max.y || position.x < bounds.min.x || position.x > bounds.max.x)
                error = $"{door.Room.DisplayName} no está en la pared superior";
            else if (doors.Exists(other => other != door && Mathf.Abs(other.transform.position.x - position.x) < 4.4f))
                error = $"{door.Room.DisplayName} está pegada a otra puerta";
        }

        doorsFailed = error != null;

        if (doorsFailed)
            Fail($"Puertas: {error}");
    }

    // El nombre del asset, que no cambia con el idioma. Todas las de jefe cuentan como la misma
    private static string GetKind(SORoom room) => room is SORoomBoss ? "Boss" : room.name;

    // "Piso: 2 de 8" y "Sala: 3 de 8", con las cuentas propias
    private static string GetExpectedPlace(int roomNumber, int kills)
    {
        int index = System.Array.FindIndex(floorEnds, end => roomNumber <= end);
        int before = index > 0 ? floorEnds[index - 1] : 0;
        string time = RunManager.FormatTime(RunManager.Instance.RunTime);
        return Texts.Get("run.summary", time, kills, index + 1, 8, roomNumber - before, floorEnds[index] - before) + "\n";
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
            error = $"entra en {run.Combat.room.DisplayName} y la puerta era {chosenRoom.DisplayName}";
        else if (EnemyCombat.Alive.Count > 0 && run.Combat.room is not SORoomCrimeScene)
            error = $"quedan {EnemyCombat.Alive.Count} enemigos";
        else if (player.transform.position.y > entrance + 3f)
            error = "el jugador no está en la entrada";
        else if (!IsInputActive() || Time.timeScale != 1f)
            error = "los controles o el tiempo siguen detenidos";
        else if (player.pClass != classLeft)
            error = $"la clase cambia de {classLeft.name} a {player.pClass.name}";
        else if (begins && (!run.RunStarted || GetKind(run.Combat.room) != "Room_Start" || run.RunTime > 0f))
            error = $"la run no empieza en la sala inicial y a cero: {run.Combat.room.DisplayName}, {run.RunTime:F1} s";
        else if (!begins && (player.currentAmmo != ammoLeft || player.currentHp < hpLeft - 0.01f))
            error = $"el jugador no conserva lo suyo: vida {hpLeft:F0} -> {player.currentHp:F0}, munición {ammoLeft} -> {player.currentAmmo}";

        if (error != null)
            Fail($"Cambio de sala: {error}");
        else if (begins)
        {
            CheckInitialValues(CaseBeginRun);
            CheckFactionChosen(run);
        }
        else if (run.RoomNumber == floorEnds[1] && run.Combat.room is SORoomBoss)
            PassCase(CaseBossDoor, "la última sala del piso 2 es la del jefe");
        else
            PassCase(CaseNextRoom, $"sala {run.RoomNumber}, {run.Combat.room.DisplayName}. {GetPlayerValues()}");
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
        else if (!text.Contains(GetExpectedPlace(roomsCounted, killsCounted)))
            error = $"en la sala {roomsCounted} de la run debería leerse {GetExpectedPlace(roomsCounted, killsCounted).Replace("\n", " ")}";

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
    }

    private static void CheckStrike(EnemyMeleeAttack attack, bool playerInside)
    {
        // Un golpe que ya estaba en marcha cuando el jugador murió no le da, y es lo correcto
        if (player.GetComponent<PlayerHealth>().IsDead)
            return;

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

        if (!playerInside)
            PassCase(CaseStrikeMiss, attack.name);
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
        bool blocked = RoomMap.Current.Blocks(attack.transform.position, player.transform.position);
        bool clearlyInside = offset.magnitude < attack.Range && angle < ExpectedAngle / 2f && !blocked;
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
     * El jugador sí puede echarse encima de él. Con un muro en medio tampoco cuenta: tiene que
     * pasar junto a él para rodearlo.
     */
    private static void CheckEnemyGap()
    {
        bool playerStill = Vector3.Distance(player.transform.position, lastPlayerPosition) < 0.001f;
        lastPlayerPosition = player.transform.position;

        if (Time.timeScale == 0f || player.currentHp <= 0f)
            return;

        foreach (EnemyMeleeAttack attack in Object.FindObjectsByType<EnemyMeleeAttack>(FindObjectsSortMode.None))
        {
            MeleeWatch w = GetMeleeWatch(attack);

            // El Necromancer no se mueve. Un aturdido tampoco, pero hay que saber dónde está al
            // despertar: el jugador puede haberse puesto a su lado. El Shooter bloquea su golpe
            // mientras se aleja: entonces se mueve pegado al jugador, pero no se acerca
            if (!attack.enabled || attack.IsBlocked || attack.GetComponent<EnemyNecromancerAI>() != null)
            {
                w.lastPosition = attack.transform.position;
                continue;
            }

            bool moved = Vector3.Distance(attack.transform.position, w.lastPosition) > 0.001f;
            float gap = attack.GetGap();
            w.lastPosition = attack.transform.position;

            bool couldReach = w.canReach;
            w.canReach = RoomMap.Current.CanReach(attack.transform.position, player.GetComponent<Collider2D>().bounds);

            if (playerStill && moved && couldReach && w.canReach && gap < attack.stopGap - 0.05f && !w.failed)
            {
                w.failed = true;
                Fail($"{attack.name} se acerca a {gap:F2} y debería parar a {attack.stopGap:F2}");
            }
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
                else if (changed && previous == GameMenu.MenuScreen.ClassDetails && menu.ClassWasChosen)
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

                // Ir y volver de la ficha, de los archivos o de la confirmación de salir no cambia
                // desde dónde se abrió la elección
                bool sameVisit = screen == GameMenu.MenuScreen.ClassSelect
                    ? previous is GameMenu.MenuScreen.ClassDetails or GameMenu.MenuScreen.SaveSelect or GameMenu.MenuScreen.QuitConfirm
                    : screen == GameMenu.MenuScreen.SaveSelect && previous == GameMenu.MenuScreen.ClassSelect;

                if (changed && !sameVisit)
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

            case GameMenu.MenuScreen.ClueSelect:
            case GameMenu.MenuScreen.KeyClue:
            case GameMenu.MenuScreen.FactionSelect:
            case GameMenu.MenuScreen.FactionChange:
            case GameMenu.MenuScreen.ClassDetails:
            case GameMenu.MenuScreen.Shop:
            case GameMenu.MenuScreen.Controls:
            case GameMenu.MenuScreen.Tutorial:
            case GameMenu.MenuScreen.ItemReplace:
            case GameMenu.MenuScreen.Smith:
            case GameMenu.MenuScreen.QuitConfirm:
                if (Time.timeScale != 0f)
                    error = "el juego no está en pausa";
                else if (IsInputActive())
                    error = "los controles del jugador siguen activos";
                break;

            case GameMenu.MenuScreen.RunEnd:
                if (changed)
                {
                    CheckRunEnd(menu);

                    if (menu.RunEndTitle == Texts.Get("end.complete") && RunManager.Instance.RoomNumber == floorEnds[^1])
                        PassCase(CaseRunComplete, "la puerta termina la run y salen las estadísticas");
                }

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
            CombatEvents.OnPlayerHit, CombatEvents.OnParrySuccess, CombatEvents.OnDash, CombatEvents.OnParry, CombatEvents.OnPotion,
            CombatEvents.OnMeleeHit, CombatEvents.OnPlayerShot, CombatEvents.OnStabilityBroken, CombatEvents.OnActiveUsed,
            CombatEvents.OnPlayerDamaged, CombatEvents.OnRoomStarted,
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

    private static void GiveXp(float amount)
    {
        player.GainXp(amount);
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

        if (hud == null)
            error = "no existe";
        else
        {
            CheckBar(hud, "Health", player.currentHp, player.maxHP.Current, ref error);
            CheckBar(hud, "Stamina", player.currentStamina, player.maxStamina.Current, ref error);
            CheckExperience(hud, ref error);
            CheckText(hud, "Level", $"{player.level}", ref error);
            CheckText(hud, "Gold", $"{(InRun ? player.gold : SaveSystem.HasSlot ? SaveSystem.Current.knowledge : 0)}", ref error);
            CheckText(hud, "Ammo", $"{player.currentAmmo}/{player.weaponRanged.maxAmmo}", ref error);
            CheckText(hud, "Health/Text", $"{Mathf.Ceil(player.currentHp)}/{Mathf.Ceil(player.maxHP.Current)}", ref error);
            CheckText(hud, "Stamina/Text", $"{Mathf.Floor(player.currentStamina)}", ref error);
            CheckText(hud, "FocusText", $"Focus:{Mathf.Floor(player.currentFocus)}/{GetFocusCost()}", ref error);
            CheckFocus(hud, ref error);
            CheckHealthColor(hud, ref error);

            string drawError = FitsWindow(hud) ? CheckDrawn(hud) : $"se sale o se solapa en la ventana de {Screen.width}x{Screen.height}";

            // El Canvas tarda un frame en dibujarse y en adaptarse a una ventana nueva
            if (drawError == null)
                hudOutsideSince = -1f;
            else if (hudOutsideSince < 0f)
                hudOutsideSince = Time.unscaledTime;
            else if (Time.unscaledTime - hudOutsideSince > 0.5f)
                error = drawError;
        }

        if (error != null)
        {
            // Un solo aviso hasta que vuelva a estar bien
            if (!hudFailed)
                Fail("HUD: " + error);

            hudFailed = true;
            return;
        }

        hudFailed = false;
    }

    /*
     * depth es el puesto de la pieza en el orden de dibujo, o -1 si el Canvas no la dibuja.
     * Un relleno vacío no tiene nada que dibujar: no se mira.
     */
    private static string CheckDrawn(PlayerHUD hud)
    {
        foreach (SlantedBar bar in hud.GetComponentsInChildren<SlantedBar>())
        {
            if (bar.name != "Fill" && bar.depth < 0)
                return $"no se dibuja {bar.transform.parent.name}/{bar.name}";
        }

        return null;
    }

    // En el nivel máximo no hay siguiente: barra llena
    private static void CheckExperience(PlayerHUD hud, ref string error)
    {
        bool isMax = player.level >= 30;
        CheckBar(hud, "Experience", isMax ? 1f : player.xP, isMax ? 1f : player.XpToNextLevel, ref error);
        CheckText(hud, "Experience/Text", isMax ? "Nivelmáximo" : $"{Mathf.Floor(player.xP)}/{player.XpToNextLevel}", ref error);
    }

    private static void CheckBar(PlayerHUD hud, string barName, float current, float max, ref string error)
    {
        float shown = hud.transform.Find(barName + "/Fill").GetComponent<SlantedBar>().Ratio;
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
        return player.classActive != null ? player.classActive.GetFocusCost(player) : player.maxFocus.Current;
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
     * Espera a que se abra con TAB, cambia tres estadísticas con el panel abierto, las
     * devuelve y espera a que se guarde.
     */
    private static IEnumerator TestStatsPanel()
    {
        StatsPanel panel = Object.FindFirstObjectByType<StatsPanel>();

        while (!panel.IsOpen)
            yield return null;

        // Lo que tarda en salir
        yield return new WaitForSeconds(0.4f);
        Rect area = GetScreenRect((RectTransform)panel.transform.Find("Panel"));
        string error = CheckStatsPanel(panel, "al abrirlo");

        if (area.xMin < 0f || area.yMin < 0f || area.xMax > Screen.width + 1f || area.yMax > Screen.height + 1f)
            error = $"no cabe en la ventana de {Screen.width}x{Screen.height}";

        object source = new();
        player.caCDmg.SetFlat(source, 5f);
        player.critChance.SetFlat(source, 12.5f);
        player.moveSpeed.SetPercent(source, -0.25f);
        yield return new WaitForSeconds(1f);
        error ??= CheckStatsPanel(panel, "al cambiar tres estadísticas");

        player.caCDmg.RemoveModifiers(source);
        player.critChance.RemoveModifiers(source);
        player.moveSpeed.RemoveModifiers(source);
        yield return new WaitForSeconds(0.1f);
        error ??= CheckStatsPanel(panel, "al devolverlas");

        if (error != null)
        {
            Fail($"{CaseStatsPanel}: {error}");
            yield break;
        }

        while (panel.IsOpen)
            yield return null;

        PassCase(CaseStatsPanel, "las 11 coinciden, cambian al momento, y se abre y se guarda");
    }

    private static string CheckStatsPanel(StatsPanel panel, string moment)
    {
        (string stat, string value)[] expected =
        {
            ("MeleeDamage", $"{player.caCDmg.Current:0.##}"),
            ("RangedDamage", $"{player.distDmg.Current:0.##}"),
            ("CritChance", $"{player.critChance.Current:0.##} %"),
            ("CritDamage", $"{player.critDamage.Current:0.##} %"),
            ("MeleeSpeed", $"{player.atkSpeedCaC.Current * 100f:0.##} %"),
            ("RangedSpeed", $"{player.atkSpeedDist.Current * 100f:0.##} %"),
            ("MoveSpeed", $"{player.moveSpeed.Current:0.##}"),
            ("FocusGain", $"x{player.focusGain.Current:0.##}"),
            ("StaminaRegen", $"{player.staminaRegen.Current * 10f:0.##} /s"),
            ("ParryMultiplier", $"x{player.parryMultiplier.Current:0.##}"),
            ("StabilityMultiplier", $"x{player.stabilityMultiplier.Current:0.##}")
        };

        foreach (var row in expected)
        {
            Transform value = panel.transform.Find($"Panel/{row.stat}/Value");
            string shown = value != null ? value.GetComponent<TMP_Text>().text : "nada";

            if (value != null && value.parent.Find("Icon").GetComponent<Image>().sprite == null)
                return $"{row.stat} no tiene icono";

            if (shown != row.value)
                return $"{moment}, {row.stat} muestra \"{shown}\" y debería mostrar \"{row.value}\"";
        }

        return null;
    }

    /*
     * Usa el dash e intenta el parry en cada frame hasta que sale, y después al revés. Entre
     * los dos debe pasar lo que dura el primero más su cooldown. Después mide cuánto protege
     * cada uno.
     */
    private static IEnumerator TestDefense()
    {
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        string error = null;

        foreach (bool dashFirst in new[] { true, false })
        {
            string order = dashFirst ? "parry tras el dash" : "dash tras el parry";
            float expected = (dashFirst ? movement.dashDuration : PlayerMovement.ParryDuration) + 1f;

            // Que no quede cooldown de antes
            yield return new WaitForSeconds(2f);
            player.currentStamina = player.maxStamina.Current;

            if (!(dashFirst ? movement.TryDash(Vector2.right) : movement.TryParry()))
            {
                error ??= $"{order}: el primero no ha salido";
                continue;
            }

            float start = Time.time;
            bool done = false;

            while (!done && Time.time - start < 3f)
            {
                yield return null;
                player.currentStamina = player.maxStamina.Current;
                done = dashFirst ? movement.TryParry() : movement.TryDash(Vector2.left);
            }

            float waited = Time.time - start;

            if (!done || Mathf.Abs(waited - expected) > 0.15f)
                error ??= $"{order}: disponible a los {waited:F2} s y debería a los {expected:F2} s";
        }

        PlayerHealth health = player.GetComponent<PlayerHealth>();

        foreach (bool dash in new[] { true, false })
        {
            string move = dash ? "el dash" : "el parry";
            float protection = dash ? 0.5f : 0.3f;

            yield return new WaitForSeconds(2f);
            player.currentStamina = player.maxStamina.Current;

            if (!(dash ? movement.TryDash(Vector2.left) : movement.TryParry()))
            {
                error ??= $"{move} no sale al medir cuánto protege";
                continue;
            }

            float end = Time.time + protection;

            while (Time.time < end - 0.05f)
                yield return null;

            // Un frame lento podría pasarse del final: entonces no se mira
            if (Time.time < end && health.TakeDamage(1f))
                error ??= $"{move} protege menos de {protection} s";

            while (Time.time < end + 0.05f)
                yield return null;

            if (!health.TakeDamage(1f))
                error ??= $"{move} protege más de {protection} s";
        }

        if (error != null)
            Fail($"{CaseDefense}: {error}");
        else
            PassCase(CaseDefense, "usar uno bloquea el otro durante 1 s. El dash protege 0,5 s y el parry, 0,3");
    }

    /*
     * Comprueba el tono de la vida (0 rojo, 30 naranja, 60 amarillo y 120 verde) cerca
     * de cada color pedido. Entre medias es una mezcla y no se comprueba.
     */
    private static void CheckHealthColor(PlayerHUD hud, ref string error)
    {
        Color color = hud.transform.Find("Health/Fill").GetComponent<Graphic>().color;
        Color.RGBToHSV(color, out float hue, out _, out _);
        hue *= 360f;

        float ratio = player.currentHp / player.maxHP.Current;
        bool correct = true;

        if (ratio > 0.97f)
            correct = hue > 90f && hue < 150f;
        else if (ratio > 0.63f && ratio < 0.7f)
            correct = hue > 42f && hue < 75f;
        else if (ratio > 0.3f && ratio < 0.37f)
            correct = hue > 18f && hue < 42f;
        else if (ratio < 0.05f)
            correct = hue < 15f || hue > 345f;

        if (!correct)
            error = $"color de la vida incorrecto (tono {hue:F0}, vida al {ratio * 100f:F0} %)";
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

    /*
     * Una sola vez: Joel las da todas por hechas (28-12-2026), después de resetearlas sin querer. Para
     * repetirlo otro día basta con cambiar la clave.
     */
    private static void MarkAllTested()
    {
        const string markedKey = SaveKey + ".AllTested20261228";

        if (UnityEditor.EditorPrefs.GetBool(markedKey))
            return;

        tested.UnionWith(allCases);

        foreach (MenuTest test in menuTests)
            tested.Add(test.name);

        UnityEditor.EditorPrefs.SetBool(markedKey, true);
        SaveTested();
    }

    /*
     * También una sola vez: las peleas largas, que Joel da por buenas tras jugarlas en runs normales
     * (28-12-2026).
     */
    private static void MarkPlayedTests()
    {
        const string markedKey = SaveKey + ".Played20261228";

        if (UnityEditor.EditorPrefs.GetBool(markedKey))
            return;

        foreach (MenuTest test in menuTests)
            if (test.name is CaseCrime + "1" or CaseCrime + "2" or CaseMapFight or CasePhelFight || test.name.StartsWith(CaseShapeFight))
                tested.Add(test.name);

        UnityEditor.EditorPrefs.SetBool(markedKey, true);
        SaveTested();
    }

    /*
     * También una sola vez: con el arte nuevo de los jefes, Joel quiere repetir sus peleas (30-12-2026).
     */
    private static void ResetBossFights()
    {
        const string resetKey = SaveKey + ".ResetFights20261230";

        if (UnityEditor.EditorPrefs.GetBool(resetKey))
            return;

        tested.ExceptWith(new[] { CaseBossFight, CaseWhusFight, CaseRhakFight, CasePhelFight });
        UnityEditor.EditorPrefs.SetBool(resetKey, true);
        SaveTested();
    }

    private static void SaveTested()
    {
        UnityEditor.EditorPrefs.SetString(SaveKey, string.Join("|", tested));
    }

    private static string MissingText()
    {
        List<string> missing = new();

        foreach (MenuTest test in menuTests)
            if (!tested.Contains(test.name) && !allCases.Contains(test.name))
                missing.Add(test.name);

        foreach (string c in allCases)
            if (!tested.Contains(c))
                missing.Add(c);

        return missing.Count == 0 ? "nada, todos los casos probados" : string.Join(", ", missing);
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
     * Un muerto no puede golpear, pero sus balas y charcos siguen en la sala. Solo los
     * dejan el Shooter, el Trapper, los árboles de Phel, el Gladiator y la Divinity. El Kamikaze
     * explota al morir en rojo.
     */
    private static void CheckDamageSource(EnemyCombat enemy)
    {
        if (!enemy.health.isDead)
            return;

        if (enemy.GetComponent<EnemyShooterAI>() != null || enemy.GetComponent<EnemyTrapperAI>() != null || enemy.GetComponent<EnemyTurretAI>() != null || enemy.GetComponent<EnemyKamikazeAI>() != null ||
            enemy.GetComponent<EnemyGladiatorAI>() != null || enemy.GetComponent<EnemyDivinityAI>() != null)
            Info($"Te ha dado una bala, un charco o la explosión de {enemy.name}, que ya había muerto");
        else
            Fail($"{enemy.name} hace daño al jugador después de morir");
    }

    private static void CheckDeaths()
    {
        if (watches.Count > 0)
        {
            EnemyCombat[] enemies = Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None);
            bool livingSummoner = false;

            foreach (EnemyCombat e in enemies)
                livingSummoner |= !e.health.isDead && (e.GetComponent<EnemyNecromancerAI>() != null || e.GetComponent<PhelAI>() != null);

            foreach (DeathWatch w in watches)
                CheckDeath(w, enemies, livingSummoner);

            watches.RemoveAll(w => w.enemy == null || w.failed);
        }
    }

    private static void CheckDeath(DeathWatch w, EnemyCombat[] enemies, bool livingSummoner)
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

        // Los demás no invocan: si aparece alguien es de un Necromancer que ha muerto después
        bool isSummoner = w.enemy.GetComponent<EnemyNecromancerAI>() != null || w.enemy.GetComponent<PhelAI>() != null;

        if (isSummoner && !livingSummoner)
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
