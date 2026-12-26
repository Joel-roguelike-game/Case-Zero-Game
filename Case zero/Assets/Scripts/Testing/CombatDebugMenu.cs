#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UIBuilder;
using Object = UnityEngine.Object;

/*
 * CombatDebugMenu (TEMPORAL)
 *
 * Menú de pruebas de CombatDebug, solo en el editor:
 * - F1: abre o cierra el menú, con la partida en pausa. A la izquierda se elige el
 *   apartado, y en el centro salen sus pruebas.
 * - F2: prepara la siguiente prueba pendiente.
 *
 * Preparar una prueba deja la sala vacía, rellena al jugador, lo lleva al centro y
 * crea el enemigo necesario. Un texto arriba dice qué hacer y avisa al superarla.
 */
public static partial class CombatDebug
{
    private class MenuTest
    {
        public string name;
        public string help;
        public Action prepare;
        public TextMeshProUGUI label;
    }

    // Un apartado del menú: solo se ven las pruebas del que está abierto
    private class TestGroup
    {
        public readonly string name;
        public readonly List<MenuTest> tests;
        public RectTransform panel;
        public TextMeshProUGUI label;

        public TestGroup(string name, IEnumerable<MenuTest> tests)
        {
            this.name = name;
            this.tests = tests.ToList();
        }
    }

    // Por debajo del menú del juego (100) y por encima del HUD
    private const int TestMenuOrder = 90;
    private const float SpawnDistance = 7f;
    private const float RowHeight = 36f;

    // Las de apartados y pruebas son más grandes: solo se ve un apartado a la vez
    private const float TestRowHeight = 46f;
    private const float ButtonHeight = 34f;
    private const float FirstRow = 310f;
    private const float ColumnWidth = 445f;
    private const float ColumnSpacing = 460f;
    private const string EnemyFolder = "Assets/Prefabs/Enemy/BaseTypes/";

    private static readonly Vector2 MenuCenter = new Vector2(0.5f, 0.5f);
    private static readonly Color MenuButtonColor = new Color(0.2f, 0.2f, 0.26f);
    private static readonly string[] enemyNames =
        { "Bruiser", "Trapper", "Necromancer", "Squishy", "Shooter", "Abomination" };

    // Cada apartado del menú. F2 sigue este mismo orden
    private static readonly List<TestGroup> testGroups = new()
    {
        new TestGroup("Pociones y descanso", CreatePotionTests().Append(CreateDoctorTest()).Concat(CreateShopTests()).Append(CreateLowHealthTest())),
        new TestGroup("Habilidades", CreateSkillTests().Append(CreateCooldownTest()).Append(CreateEchoTest()).Append(CreateEchoAttackTest()).Concat(CreateZhexTests()).Append(CreateRitualDeathTest())),
        new TestGroup("Levee, Xeno y medidor", CreateClassTests()),
        new TestGroup("Armas y munición", CreateWeaponTests().Concat(CreateShootingTests()).Append(CreateAmmoTest())),
        new TestGroup("Objetos y maletines", CreateItemTests()),
        new TestGroup("Niveles y pistas", CreateProgressTests().Append(CreateLevelSpreadTest())),
        new TestGroup("Enemigos y jefe", CreateEnemyTests().Concat(CreateStunTests()).Append(CreateParryStabilityTest()).Append(CreateBossFocusTest()).Concat(CreateBossTests())),
        new TestGroup("Enemigos en grupo y avisos", CreateGroupTests()),
        new TestGroup("Salas y puertas", CreateRoomTests().Append(CreateSurvivalSkipTest()).Append(CreateDropsTest())),
        new TestGroup("Herrero", CreateSmithTests()),
        new TestGroup("Cajas y oro", CreateBlockTests()),
        new TestGroup("Lobby, run y guardado", CreateRunTests().Prepend(CreateBindingTest()).Prepend(CreateClassInfoTest()))
    };

    private static readonly List<MenuTest> menuTests = testGroups.SelectMany(group => group.tests).ToList();
    private static TestGroup openGroup = testGroups[0];

    private static GameObject testMenu;
    private static TextMeshProUGUI testText;
    private static MenuTest currentTest;

    // Al recargar para volver al lobby no se olvida la prueba en marcha
    private static bool keepTestOnLoad;

    private static bool IsTestMenuOpen => testMenu != null && testMenu.activeSelf;

    // =========================
    // ABRIR Y CERRAR
    // =========================

    /*
     * Devuelve true si este menú se queda con las teclas de este frame.
     */
    private static bool UpdateTestMenu()
    {
        // Con el menú del juego abierto es él quien controla la pausa
        if (GameMenu.Instance == null || GameMenu.Instance.Current != GameMenu.MenuScreen.None)
        {
            testMenu.SetActive(false);
            return false;
        }

        // Preparar una prueba a mitad del cambio de sala mezclaría las dos cosas
        if (RunManager.Instance == null || RunManager.Instance.IsChangingRoom)
            return false;

        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            if (IsTestMenuOpen)
                CloseTestMenu();
            else
                OpenTestMenu();
        }
        else if (Keyboard.current.f2Key.wasPressedThisFrame)
            StartNextTest();

        return IsTestMenuOpen;
    }

    private static void OpenTestMenu()
    {
        // Al terminar, la cámara lenta quitaría la pausa
        if (SlowMotionController.Instance != null)
            SlowMotionController.Instance.Cancel();

        // Por el apartado de la prueba en marcha
        openGroup = testGroups.Find(group => group.tests.Contains(currentTest)) ?? openGroup;

        Time.timeScale = 0f;
        player.GetComponent<PlayerInputController>().SetInputActive(false);
        RefreshTestMenu();
        testMenu.SetActive(true);
    }

    private static void CloseTestMenu()
    {
        testMenu.SetActive(false);
        Time.timeScale = 1f;
        player.GetComponent<PlayerInputController>().SetInputActive(true);
    }

    private static void RefreshTestMenu()
    {
        foreach (TestGroup group in testGroups)
        {
            int done = group.tests.Count(test => tested.Contains(test.name));
            string text = $"{group.name}  {done}/{group.tests.Count}";
            group.label.text = done == group.tests.Count ? $"<color=#7CFC7C>{text}</color>" : text;
            group.label.fontStyle = group == openGroup ? FontStyles.Bold | FontStyles.Underline : FontStyles.Normal;
            group.panel.gameObject.SetActive(group == openGroup);
        }

        foreach (MenuTest test in menuTests)
            test.label.text = (tested.Contains(test.name) ? "<color=#7CFC7C>[BIEN]</color> " : "[    ] ") + test.name;
    }

    // =========================
    // PRUEBAS
    // =========================

    private static void StartTest(MenuTest test)
    {
        currentTest = test;

        // Permite que vuelva a salir BIEN aunque ya se probara en esta partida
        testedNow.Remove(test.name);
        test.prepare();
        CloseTestMenu();
        ShowTestText(test.help);
        Info($"Prueba preparada: {test.name}. {test.help}");
    }

    /*
     * Busca desde la prueba actual, y al llegar al final sigue por el principio.
     */
    private static void StartNextTest()
    {
        int current = menuTests.IndexOf(currentTest);

        for (int i = 1; i <= menuTests.Count; i++)
        {
            MenuTest test = menuTests[(current + i) % menuTests.Count];

            if (tested.Contains(test.name))
                continue;

            StartTest(test);
            return;
        }

        currentTest = null;
        testText.text = "Todas las pruebas hechas. F1: menú de pruebas";
    }

    // PassCase avisa de cada caso superado
    private static void OnCasePassed(string scenario)
    {
        if (currentTest != null && currentTest.name == scenario)
            ShowTestText("<color=#7CFC7C>BIEN.</color> Pulsa F2 para la siguiente.");
    }

    private static void ResetTests()
    {
        foreach (MenuTest test in menuTests)
        {
            tested.Remove(test.name);
            testedNow.Remove(test.name);
        }

        SaveTested();
        currentTest = null;
        ClearTestText();
        RefreshTestMenu();
    }

    private static void ShowTestText(string message)
    {
        int number = menuTests.IndexOf(currentTest) + 1;
        testText.text = $"Prueba {number}/{menuTests.Count}. {testGroups.Find(group => group.tests.Contains(currentTest)).name}: {currentTest.name}\n{message}\n<size=75%>F1: menú de pruebas   F2: siguiente</size>";
    }

    private static void ClearTestText()
    {
        testText.text = "<size=75%>F1: menú de pruebas   F2: siguiente prueba</size>";
    }

    // =========================
    // LISTA DE PRUEBAS
    // =========================

    private static List<MenuTest> CreateSkillTests() => new()
    {
        new MenuTest { name = CaseDefense, prepare = PrepareDefense,
            help = "Automática: dash y parry, al revés, y cuánto protege cada uno. Espera 13 segundos sin tocar nada." },
        new MenuTest { name = CaseCaela, prepare = PrepareCaela,
            help = "Automática: activa de Caela y golpe a 3 enemigos. Espera 5 segundos sin atacar." },
        new MenuTest { name = CaseLevee, prepare = PrepareLevee,
            help = "Pon el cursor cerca del enemigo y pulsa E: se marca al más cercano. La barra se llena de rojo." },
        new MenuTest { name = CaseFocusHit, prepare = () => PrepareFocus("Bruiser"),
            help = "Empiezas sin focus. Dispara al enemigo quieto: +5 por cada cuarto de vida." },
        new MenuTest { name = CaseFocusKill, prepare = () => PrepareFocus("Abomination"),
            help = "Empiezas sin focus. Mata a la Abomination quieta: +50, más 5 por cada cuarto." },
        new MenuTest { name = CaseFocusSummon, prepare = PrepareSummon,
            help = "Automática: un Necromancer invoca y se mata a un invocado. Espera unos segundos." }
    };

    private static List<MenuTest> CreateShootingTests() => new()
    {
        new MenuTest { name = CaseSpread, prepare = PrepareShooting,
            help = "Mantén el clic izquierdo hasta que salga BIEN (5 o 6 segundos)." }
    };

    private static List<MenuTest> CreateEnemyTests() => new()
    {
        new MenuTest { name = CaseStrikeMiss, prepare = () => PrepareEnemy("Bruiser"),
            help = "Cuando salga la estrella, corre en dirección contraria." },
        new MenuTest { name = CaseStrikeParry, prepare = () => PrepareEnemy("Bruiser"),
            help = "Pulsa Ctrl justo antes de que caiga el golpe." }
    };

    private static List<MenuTest> CreateRoomTests() => new()
    {
        new MenuTest { name = CaseFloors, prepare = PrepareFloors,
            help = "Automática (2 s): recorre las 87 salas y mira qué puertas salen en cada una." },
        new MenuTest { name = CaseBossDoor, prepare = () => PrepareDoorsAt(15),
            help = "Hay una sola puerta, al jefe. Acércate y pulsa Espacio." },
        new MenuTest { name = CaseSurvivalPlus, prepare = PrepareSurvivalPlus,
            help = "Aguanta hasta que el contador llegue a 0. F1 permite rellenar la vida." },
        new MenuTest { name = CaseRunComplete, prepare = () => PrepareDoorsAt(87),
            help = "Hay una sola puerta, Terminar run. Acércate y pulsa Espacio. La run se guarda." },
        new MenuTest { name = CaseWavesDone, prepare = PrepareWaves,
            help = "Supera las 3 oleadas. F1 permite quitar enemigos o rellenar la vida." },
        new MenuTest { name = CaseSurvivalEnd, prepare = PrepareSurvival,
            help = "Aguanta hasta que el contador llegue a 0: todos deben morir de golpe." },
        new MenuTest { name = CaseNextRoom, prepare = PrepareDoors,
            help = "Acércate a una de las puertas y pulsa Espacio." }
    };

    private static List<MenuTest> CreateBlockTests() => new()
    {
        new MenuTest { name = CaseBlocks, prepare = PrepareSixBlocks,
            help = "Mira las 4 esquinas y las 2 paredes laterales: el HUD no debe tapar ninguna caja." },
        new MenuTest { name = CaseBlockMelee, prepare = () => PrepareBlocks(BlockContent.Both),
            help = "Rompe una caja de un golpe melee: suelta munición y oro." },
        new MenuTest { name = CaseGoldPicked, prepare = () => PrepareBlocks(BlockContent.Gold),
            help = "Rompe una caja y pasa por encima del oro. Míralo abajo a la derecha." },
        new MenuTest { name = CaseGold, prepare = PrepareGold,
            help = "Automática: mata a 3 enemigos. Solo el que debe soltar oro lo deja en el suelo." },
        new MenuTest { name = CaseNoReward, prepare = PrepareNoReward,
            help = "Automática: Levee marca a un enemigo y lo mata el final de la sala." }
    };

    private static List<MenuTest> CreateRunTests() => new()
    {
        new MenuTest { name = CaseStatsPanel, prepare = PrepareStatsPanel,
            help = "Pulsa TAB y mira el panel 2 segundos: cambian 3 números y vuelven. Después, TAB otra vez." },
        new MenuTest { name = CaseChangeClass, prepare = PrepareLobby,
            help = "Acércate al cubo morado, pulsa Espacio, elige otro personaje, mira su ficha y pulsa Confirmar." },
        new MenuTest { name = CaseBeginRun, prepare = PrepareLobby,
            help = "Ve a la puerta Comenzar run y pulsa Espacio. La moneda pasa de gris a dorada." },
        new MenuTest { name = CaseRunInfo, prepare = PrepareWaves,
            help = "Elimina al menos a un enemigo y pulsa Escape." },
        new MenuTest { name = CaseRunStats, prepare = PrepareRunStats,
            help = "Automática: golpea a un enemigo, gana oro y gasta una parte." },
        new MenuTest { name = CaseSaveFile, prepare = PrepareSaveFile,
            help = "Automática: usa un archivo de prueba aparte, no los tuyos." },
        new MenuTest { name = CaseRunSaved, prepare = PrepareRoom,
            help = "Pulsa Escape y Terminar run, o F11 para morir. Mira las estadísticas y tu archivo." }
    };

    // =========================
    // PREPARAR LA SALA
    // =========================

    private static void PrepareShooting()
    {
        PrepareRoom();
        UseClass("Class_Blade");
    }

    // Carga la clase aunque ya sea la actual: así la activa no está en cooldown
    private static void UseClass(string className)
    {
        SOPlayerClass wanted = classes.Find(c => c.name == className);

        if (wanted == null)
            Fail($"No se encuentra la clase {className}");
        else
            player.LoadClass(wanted);
    }

    private static void PrepareStatsPanel()
    {
        PrepareRoom();
        runner.StartCoroutine(TestStatsPanel());
    }

    private static void PrepareDefense()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        runner.StartCoroutine(TestDefense());
    }

    private static void PrepareLevee()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        SpawnStillEnemy("Bruiser");
    }

    private static void PrepareFocus(string enemyName)
    {
        PrepareRoom();
        SpawnStillEnemy(enemyName);
        player.currentFocus = 0f;
    }

    private static void PrepareNoReward()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        SpawnStillEnemy("Bruiser");
        runner.StartCoroutine(TestNoReward());
    }

    private static void PrepareGold()
    {
        PrepareRoom();
        runner.StartCoroutine(TestGold());
    }

    private static void PrepareRunStats()
    {
        PrepareRoom();
        runner.StartCoroutine(TestRunStats());
    }

    private static void PrepareSaveFile()
    {
        PrepareRoom();
        runner.StartCoroutine(TestSaveFile());
    }

    private static void PrepareCaela()
    {
        PrepareRoom();
        UseClass("Class_Caela");
        runner.StartCoroutine(TestCaela());
    }

    private static void PrepareSummon()
    {
        PrepareRoom();
        runner.StartCoroutine(TestSummon());
    }

    // Con media munición, para que quepa la que se recoja
    private static void PrepareBlocks(BlockContent content)
    {
        PrepareRoom();
        player.currentAmmo = player.weaponRanged.maxAmmo / 2;
        RunManager.Instance.Combat.SpawnBlocks(3, content);
    }

    /*
     * Coloca 6 cajas y sortea 20.000 salas: cada grupo debe salir lo pedido, con un margen
     * del 2 % por el azar.
     */
    private static void PrepareSixBlocks()
    {
        const int rolls = 20000;

        PrepareRoom();
        RunManager.Instance.Combat.SpawnBlocks(6);

        float[] expected = { 30f, 17.5f, 17.5f, 20f, 5f, 5f, 5f };
        float[] real = new float[expected.Length];

        for (int i = 0; i < rolls; i++)
            real[RoomCombat.RollBlockCount()] += 100f / rolls;

        string error = blocksFailed ? "mal colocadas" : null;

        for (int i = 0; i < expected.Length; i++)
            if (Mathf.Abs(real[i] - expected[i]) > 2f)
                error = $"salen {i} en el {real[i]:F1} % de las salas, y debería ser el {expected[i]} %";

        Report(CaseBlocks, error, $"probabilidad de 0 a 6: {ToText(real)}");
    }

    private static void PrepareSurvival()
    {
        PrepareRoom();
        StartRoom("Room_Survival");
    }

    private static void PrepareSurvivalPlus()
    {
        PrepareRoom();
        SetRoomNumber(8);
        StartRoom("Room_SurvivalPlus");
    }

    // Abre las puertas como si se acabara de completar esa sala de la run
    private static void PrepareDoorsAt(int roomNumber)
    {
        PrepareRoom();
        SetRoomNumber(roomNumber);
        CompleteRoom();
    }

    private static void SetRoomNumber(int roomNumber)
    {
        RunManager.Instance.SetRoomNumber(roomNumber);
        roomsCounted = roomNumber;
    }

    private static void PrepareFloors()
    {
        PrepareRoom();
        runner.StartCoroutine(TestFloors());
    }

    // CheckDoors mira las puertas de cada sala, y GetSummary da el piso
    private static IEnumerator TestFloors()
    {
        string error = null;

        for (int number = 1; number <= floorEnds[^1]; number++)
        {
            SetRoomNumber(number);
            CompleteRoom();

            if (doorsFailed)
                error ??= $"puertas mal tras la sala {number}";
            else if (!RunManager.Instance.GetSummary().Contains(GetExpectedPlace(number)))
                error ??= $"la sala {number} no se lee como {GetExpectedPlace(number).Replace("\n", " ")}";

            yield return null;
        }

        SetRoomNumber(1);
        CompleteRoom();
        Report(CaseFloors, error, "87 salas, con supervivencia mejorada en los pisos impares y jefe en los pares");
    }

    private static void PrepareEnemy(string enemyName)
    {
        PrepareRoom();
        SpawnEnemy(enemyName);
    }

    private static void PrepareWaves()
    {
        PrepareRoom();
        StartRoom("Room_Basic");
    }

    /*
     * De la run solo se vuelve al lobby recargando la escena, como hace el menú.
     */
    private static void PrepareLobby()
    {
        if (!InRun)
            return;

        keepTestOnLoad = true;
        classAfterReload = player.pClass;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private static void PrepareDoors()
    {
        PrepareRoom();
        CompleteRoom();
    }

    // Quita a los enemigos y abre las puertas sin jugar la sala
    private static void CompleteRoom()
    {
        StopRoom();
        RemoveEnemies();
        RunManager.Instance.Combat.Complete();
    }

    private static void StartRoom(string roomName)
    {
        RunManager.Instance.Combat.room = Resources.Load<SORoom>("Rooms/" + roomName);
        RestartRoom();
    }

    private static void RestartRoom()
    {
        RunManager.Instance.CloseDoors();
        RunManager.Instance.Combat.StartRoom();
    }

    private static void StopRoom()
    {
        RunManager.Instance.CloseDoors();
        RunManager.Instance.Combat.StopRoom();
    }

    /*
     * La sala se para para que no meta enemigos en mitad de otra prueba.
     */
    private static void PrepareRoom()
    {
        runner.StopAllCoroutines();
        StopRecording();

        // Desde el lobby la run empieza aquí, sin pasar por la puerta
        if (!InRun)
        {
            RunManager.Instance.BeginRun();
        }

        // Otra prueba puede haberlo dejado en el último piso
        SetRoomNumber(1);
        RunManager.Instance.Combat.room = Resources.Load<SORoom>("Rooms/Room_Basic");
        RunManager.Instance.Combat.HasExtraCase = false;
        countingCases = false;
        StopRoom();
        RoomCombat.ClearInteractables();
        BossVolley.Clear();
        RemoveEnemies();

        // Los niveles y las pistas de otra prueba cambiarían los daños esperados
        player.LoadClass(player.pClass);
        ResetWeapons();
        RefillPlayer();

        BoxCollider2D room = player.GetComponent<PlayerMovement>().roomCollider;

        if (room != null)
            player.transform.position = new Vector3(room.bounds.center.x, room.bounds.center.y, player.transform.position.z);
    }

    private static void RemoveEnemies()
    {
        // Ya no hay que vigilar a los enemigos que se quitan
        watches.Clear();
        melees.Clear();

        foreach (EnemyCombat enemy in Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None))
        {
            // Destroy espera al final del frame: así no actúan mientras tanto
            enemy.gameObject.SetActive(false);
            Object.Destroy(enemy.gameObject);
        }

        foreach (EnemyProjectile projectile in Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None))
            Object.Destroy(projectile.gameObject);

        RoomCombat.ClearBlocks();

        foreach (ToxicPuddle puddle in Object.FindObjectsByType<ToxicPuddle>(FindObjectsSortMode.None))
            Object.Destroy(puddle.gameObject);
    }

    // Otra prueba o F3 y F4 pueden haber dejado una evolución
    private static void ResetWeapons()
    {
        player.EquipWeapon(player.pClass.weaponMelee);
        player.EquipWeapon(player.pClass.weaponRanged);
    }

    private static void RefillPlayer()
    {
        player.currentHp = player.maxHP.Current;
        player.currentStamina = player.maxStamina.Current;
        player.currentFocus = player.maxFocus.Current;
        player.currentAmmo = player.pClass.actualAmmo;
        player.Potions.Refill();
    }

    /*
     * Crea el enemigo en horizontal, hacia el lado con más espacio.
     */
    private static GameObject SpawnEnemy(string enemyName)
    {
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}{enemyName}.prefab");

        if (prefab == null)
        {
            Fail($"No se encuentra el prefab de {enemyName}");
            return null;
        }

        BoxCollider2D room = player.GetComponent<PlayerMovement>().roomCollider;
        bool playerOnRight = room != null && player.transform.position.x > room.bounds.center.x;
        Vector3 offset = (playerOnRight ? Vector3.left : Vector3.right) * SpawnDistance;

        GameObject enemy = Object.Instantiate(prefab, player.transform.position + offset, Quaternion.identity);
        enemy.name = enemyName;
        KnowAllEnemies();
        return enemy;
    }

    /*
     * Enemigo que recibe golpes pero no se mueve ni ataca: solo conserva sus
     * estadísticas, su vida y su combate.
     */
    private static GameObject SpawnStillEnemy(string enemyName)
    {
        GameObject enemy = SpawnEnemy(enemyName);

        if (enemy != null)
            StopActing(enemy);

        return enemy;
    }

    private static void StopActing(GameObject enemy)
    {
        foreach (MonoBehaviour script in enemy.GetComponents<MonoBehaviour>())
            if (script is not (EnemyStats or EnemyHealth or EnemyCombat))
            {
                script.StopAllCoroutines();
                script.enabled = false;
            }
    }

    // =========================
    // PRUEBAS AUTOMÁTICAS
    // =========================

    /*
     * Enemigos quietos en esas posiciones respecto al jugador. No mueren ni se les rompe
     * la estabilidad, que cambiaría el daño.
     */
    private static List<EnemyCombat> SpawnMeleeTargets(params Vector2[] offsets)
    {
        List<EnemyCombat> targets = new();

        foreach (Vector2 offset in offsets)
        {
            GameObject enemy = SpawnStillEnemy("Squishy");

            if (enemy == null)
                break;

            enemy.transform.position = player.transform.position + (Vector3)offset;
            EnemyStats stats = enemy.GetComponent<EnemyStats>();
            stats.baseHealth = 100000f;
            stats.currentHealth = stats.baseHealth;
            stats.baseStability = 100000f;
            stats.currentStability = stats.baseStability;
            targets.Add(enemy.GetComponent<EnemyCombat>());
        }

        return targets;
    }

    /*
     * Da un golpe melee hacia la derecha y apunta quién lo recibe y cuánto daño.
     */
    private static IEnumerator Slash(List<DamageContext> hits)
    {
        void OnHit(PlayerStats source, DamageContext ctx)
        {
            hits.Add(ctx);
        }

        WeaponHandler handler = Handler;
        MeleeSlash slash = handler.Strike(Vector2.right, handler.CreateMeleeHit());
        CombatEvents.OnPlayerHit += OnHit;

        // Con tiempo límite, para no dejar OnHit suscrito si algo falla
        float end = Time.time + 2f;

        while (slash != null && Time.time < end)
            yield return null;

        CombatEvents.OnPlayerHit -= OnHit;
    }

    // Cada uno de los 3 enemigos debe recibir exactamente un golpe
    private static bool HitsAllOnce(List<DamageContext> hits)
    {
        HashSet<EnemyCombat> targets = new();

        foreach (DamageContext hit in hits)
            targets.Add(hit.target);

        return hits.Count == 3 && targets.Count == 3;
    }

    /*
     * Peor caso: con la activa de Levee en marcha, que recompensa la muerte de su marca.
     */
    private static IEnumerator TestNoReward()
    {
        yield return new WaitForSeconds(0.3f);

        player.TryActivate();

        if (((LeveeActive)player.classActive).GetTarget(player) == null)
        {
            Fail("Sin recompensa: la activa de Levee no marca al enemigo");
            yield break;
        }

        yield return null;
        float focus = player.currentFocus;
        float crit = player.critChance.Current;
        int kills = RunManager.Instance.Kills;
        int ammo = player.currentAmmo;
        float xp = player.xP;
        int gold = player.gold;

        RunManager.Instance.Combat.KillAll();
        yield return new WaitForSeconds(0.3f);

        if (player.currentFocus != focus || player.critChance.Current != crit || RunManager.Instance.Kills != kills || player.currentAmmo != ammo || player.xP != xp || player.gold != gold)
            Fail($"Sin recompensa: focus {focus:F0} -> {player.currentFocus:F0}, crítico {crit:F0} -> {player.critChance.Current:F0}, bajas {kills} -> {RunManager.Instance.Kills}, munición {ammo} -> {player.currentAmmo}, experiencia {xp:F0} -> {player.xP:F0}, oro {gold} -> {player.gold}");
        else
            PassCase(CaseNoReward, "focus, crítico, bajas, munición, experiencia y oro iguales");
    }

    // Al preparar otra prueba, CloseTestMenu devuelve los controles
    private static void SetPlayerControls(bool active)
    {
        player.GetComponent<PlayerInputController>().SetInputActive(active);
    }

    /*
     * Un enemigo que siempre suelta oro, otro que nunca y un invocado que lo soltaría.
     * Matar no da oro directamente: solo lo deja en el suelo.
     */
    private static IEnumerator TestGold()
    {
        int start = player.gold;
        List<int> always = new();
        List<int> never = new();
        List<int> summoned = new();

        yield return KillForGold(true, 1f, always);
        yield return KillForGold(true, 0f, never);
        yield return KillForGold(false, 1f, summoned);

        if (always.Count != 1 || always[0] < 5 || always[0] > 15)
            Fail($"Oro: debería haber un montón de 5 a 15 y hay {always.Count}: {string.Join(", ", always)}");
        else if (never.Count > 0 || summoned.Count > 0)
            Fail($"Oro: lo sueltan un enemigo sin oro ({never.Count}) o un invocado ({summoned.Count})");
        else if (player.gold != start)
            Fail($"Oro: matar lo da sin recogerlo: {start} -> {player.gold}");
        else
            PassCase(CaseGold, $"suelta {always[0]}; los otros dos, nada");
    }

    // Mata a un enemigo quieto, apunta el oro que deja y lo quita
    private static IEnumerator KillForGold(bool givesRewards, float chance, List<int> dropped)
    {
        GameObject obj = SpawnStillEnemy("Squishy");

        if (obj == null)
            yield break;

        yield return new WaitForSeconds(0.3f);
        EnemyCombat enemy = obj.GetComponent<EnemyCombat>();
        EnemyStats stats = obj.GetComponent<EnemyStats>();
        enemy.givesRewards = givesRewards;
        stats.currentHealth = 1f;
        stats.goldDropChance = chance;
        PlayerAttack.HitWithWeapon(player, enemy, AttackType.Ranged);

        foreach (GoldPickup pickup in Object.FindObjectsByType<GoldPickup>(FindObjectsSortMode.None))
        {
            dropped.Add(pickup.Amount);
            Object.Destroy(pickup.gameObject);
        }

        yield return null;
    }

    private static IEnumerator TestRunStats()
    {
        RunManager run = RunManager.Instance;
        GameObject obj = SpawnStillEnemy("Bruiser");

        if (obj == null)
            yield break;

        yield return new WaitForSeconds(0.3f);
        EnemyStats stats = obj.GetComponent<EnemyStats>();
        stats.baseHealth = 10000f;
        stats.currentHealth = stats.baseHealth;

        float damageBefore = run.DamageDealt;
        PlayerAttack.HitWithWeapon(player, obj.GetComponent<EnemyCombat>(), AttackType.Ranged);
        float counted = run.DamageDealt - damageBefore;
        float lost = stats.baseHealth - stats.currentHealth;

        // Se deshace al terminar, para no regalar conocimiento a tu archivo
        int gold = player.gold;
        int earned = player.goldEarned;
        player.goldEarned = 0;
        player.GainGold(250);
        player.gold -= 200;
        int knowledge = run.Knowledge;
        player.gold = gold;
        player.goldEarned = earned;

        if (lost <= 0f || Mathf.Abs(counted - lost) > 0.1f)
            Fail($"Estadísticas: el enemigo pierde {lost:F1} de vida y se cuentan {counted:F1} de daño");
        else if (knowledge != 2)
            Fail($"Estadísticas: 250 de oro conseguido y 200 gastado dan {knowledge} de conocimiento, y deberían ser 2");
        else
            PassCase(CaseRunStats, $"daño {counted:F1}; 250 de oro, aunque se gaste, dan {knowledge} de conocimiento");
    }

    /*
     * Usa el archivo 0, que el juego no ofrece. Lo borra al terminar.
     */
    private static IEnumerator TestSaveFile()
    {
        const int slot = 0;
        string path = SaveSystem.GetPath(slot);
        File.Delete(path);
        yield return null;

        bool empty = SaveSystem.TryRead(slot, out SaveData none) && none.playTime == 0f && none.knowledge == 0;

        // Dos veces: la primera crea el archivo y la segunda lo sustituye
        SaveSystem.Write(slot, new SaveData { playTime = 10f, knowledge = 1 });
        SaveSystem.Write(slot, new SaveData { playTime = 3725.5f, knowledge = 42 });
        bool same = SaveSystem.TryRead(slot, out SaveData read) && read.playTime == 3725.5f && read.knowledge == 42;

        File.WriteAllText(path, "{ \"playTime\": 12");
        bool damaged = !SaveSystem.TryRead(slot, out _);
        File.Delete(path);

        if (!empty)
            Fail("Guardado: un archivo que no existe debería dar datos a cero");
        else if (!same)
            Fail("Guardado: lo que se lee no es lo que se guardó");
        else if (!damaged)
            Fail("Guardado: un archivo dañado se acepta como bueno");
        else
            PassCase(CaseSaveFile, "vacío a cero, lectura idéntica y archivo dañado rechazado");
    }

    /*
     * Usa la activa de verdad: una carga de parry, 3 s de bloqueo y dos golpes. El
     * primero lleva el bonus en los 3 enemigos; el segundo ya no.
     */
    private static IEnumerator TestCaela()
    {
        List<DamageContext> first = new();
        List<DamageContext> second = new();
        SpawnMeleeTargets(new Vector2(2f, -0.6f), new Vector2(2f, 0f), new Vector2(2f, 0.6f));
        yield return new WaitForSeconds(0.5f);

        // Sin críticos, para poder comparar el daño
        object noCrit = new();
        player.critChance.SetFixed(noCrit, 0f);

        // Sin controles: si el jugador se mueve, los golpes salen desde otro sitio
        SetPlayerControls(false);
        CombatEvents.OnParrySuccess?.Invoke(player);
        player.TryActivate();
        yield return new WaitForSeconds(3.3f);
        yield return Slash(first);
        yield return Slash(second);
        player.critChance.RemoveModifiers(noCrit);
        SetPlayerControls(true);

        if (!HitsAllOnce(first) || !HitsAllOnce(second))
        {
            Fail($"Caela: {first.Count} y {second.Count} golpes, y deberían ser 3 y 3");
            yield break;
        }

        bool same = first.TrueForAll(hit => Mathf.Abs(hit.damage - first[0].damage) < 0.01f);
        string detail = $"{string.Join(" / ", first.ConvertAll(hit => hit.damage.ToString("F1")))} y sin bonus {second[0].damage:F1}";

        if (!same)
            Fail($"Caela: el bonus no llega a todos: {detail}");
        else if (first[0].damage <= second[0].damage + 0.01f)
            Fail($"Caela: el bonus no se aplica o no se gasta: {detail}");
        else
            PassCase(CaseCaela, detail);
    }

    /*
     * Deja que un Necromancer invoque, quita al Necromancer y mata a un invocado.
     * CheckFocusGained comprueba el focus.
     */
    private static IEnumerator TestSummon()
    {
        GameObject necromancer = SpawnEnemy("Necromancer");

        if (necromancer == null)
            yield break;

        necromancer.GetComponent<EnemyNecromancerAI>().summonTime = 0.5f;
        EnemyCombat summoned = null;
        float end = Time.time + 5f;

        while (summoned == null && Time.time < end)
        {
            yield return null;

            foreach (EnemyCombat enemy in EnemyCombat.Alive)
                if (enemy.name.EndsWith("(Clone)"))
                    summoned = enemy;
        }

        if (summoned == null)
        {
            Fail("Invocados: el Necromancer no invoca en 5 s");
            yield break;
        }

        Object.Destroy(necromancer);
        StopActing(summoned.gameObject);
        player.currentFocus = 0f;

        while (summoned != null && !summoned.health.isDead)
        {
            PlayerAttack.HitWithWeapon(player, summoned, AttackType.Ranged);
            yield return new WaitForSeconds(0.1f);
        }
    }

    private static void NextClass()
    {
        if (classes.Count == 0)
            return;

        int next = (classes.IndexOf(player.pClass) + 1) % classes.Count;
        player.LoadClass(classes[next]);
        Info($"Clase {player.pClass.name}");
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private static void BuildTestMenu(Transform parent)
    {
        currentTest = null;

        RectTransform canvas = CreateRect("TestMenu", parent);
        AddCanvas(canvas.gameObject, TestMenuOrder);
        canvas.gameObject.AddComponent<GraphicRaycaster>();

        RectTransform textRect = CreateRect("CurrentTest", canvas);
        Place(textRect, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(1400f, 140f));
        testText = AddText(textRect, 30f, TextAlignmentOptions.Top);
        ClearTestText();

        RectTransform screen = CreateRect("Menu", canvas);
        Stretch(screen);
        AddImage(screen, new Color(0.05f, 0.05f, 0.07f, 0.92f)).raycastTarget = true;
        testMenu = screen.gameObject;

        AddTitle(screen, "Apartados", GetColumn(0));
        AddTitle(screen, "Pruebas", TestsX);
        AddTitle(screen, "Acciones", GetColumn(3));

        float row = FirstRow;

        foreach (TestGroup group in testGroups)
        {
            BuildTestGroup(screen, group, row);
            row -= TestRowHeight;
        }

        row -= 20f;
        AddMenuButton(screen, "Siguiente prueba pendiente (F2)", GetColumn(0), row, StartNextTest);
        AddMenuButton(screen, "Repetir todas", GetColumn(0), row - TestRowHeight, ResetTests);

        float y = FirstRow;

        foreach (string enemyName in enemyNames)
        {
            AddAction(screen, "Crear " + enemyName, ref y, () =>
            {
                // Un enemigo de más falsearía las comprobaciones de las oleadas
                StopRoom();
                SpawnEnemy(enemyName);
                CloseTestMenu();
            });
        }

        y -= 20f;
        AddAction(screen, "Quitar enemigos", ref y, RemoveEnemies);
        AddAction(screen, "Rellenar vida, stamina, focus, munición y pociones", ref y, RefillPlayer);
        AddAction(screen, "Dar 100 de oro", ref y, () => player.gold += 100);
        AddAction(screen, "Crear un maletín", ref y, () =>
        {
            CreateTestCase();
            CloseTestMenu();
        });
        AddAction(screen, "Soltar los 6 objetos siguientes", ref y, () =>
        {
            DropNextItems();
            CloseTestMenu();
        });
        AddAction(screen, "Vaciar los objetos", ref y, () => player.Items.Clear());
        AddAction(screen, "Subir un nivel", ref y, () => player.GainXp(player.XpToNextLevel - player.xP));
        AddAction(screen, "Cambiar de clase (F6)", ref y, NextClass);
        AddAction(screen, "Siguiente arma melee (F3)", ref y, () => NextWeapon(WeaponCategory.Melee));
        AddAction(screen, "Siguiente arma a distancia (F4)", ref y, () => NextWeapon(WeaponCategory.Ranged));
        AddAction(screen, "Empezar la sala de nuevo", ref y, () =>
        {
            RemoveEnemies();
            RestartRoom();
            CloseTestMenu();
        });
        AddAction(screen, "Parar la sala", ref y, StopRoom);
        AddAction(screen, "Crear 3 cajas", ref y, () =>
        {
            // Las esquinas pueden estar ocupadas
            RoomCombat.ClearBlocks();
            RunManager.Instance.Combat.SpawnBlocks(3);
            CloseTestMenu();
        });
        AddAction(screen, "Completar la sala y abrir las puertas", ref y, () =>
        {
            CompleteRoom();
            CloseTestMenu();
        });
        AddAction(screen, "Cerrar (F1)", ref y, CloseTestMenu);

        testMenu.SetActive(false);
    }

    // El botón del apartado, a la izquierda, y sus pruebas, una debajo de otra
    private static void BuildTestGroup(RectTransform screen, TestGroup group, float row)
    {
        Button groupButton = AddMenuButton(screen, group.name, GetColumn(0), row, () =>
        {
            openGroup = group;
            RefreshTestMenu();
        });
        group.label = groupButton.GetComponentInChildren<TextMeshProUGUI>();

        group.panel = CreateRect(group.name, screen);
        Stretch(group.panel);
        float y = FirstRow;

        foreach (MenuTest test in group.tests)
        {
            Button button = AddMenuButton(group.panel, test.name, TestsX, y, () => StartTest(test));
            ((RectTransform)button.transform).sizeDelta = new Vector2(TestWidth, ButtonHeight + 6f);
            test.label = button.GetComponentInChildren<TextMeshProUGUI>();
            test.label.fontSize = 24f;
            y -= TestRowHeight;
        }
    }

    // Cuatro columnas: apartados, dos para las pruebas y acciones
    private static float TestsX => (GetColumn(1) + GetColumn(2)) / 2f;
    private const float TestWidth = ColumnSpacing + ColumnWidth;
    private static float GetColumn(int column) => ColumnSpacing * (column - 1.5f);

    private static void AddTitle(RectTransform screen, string text, float x)
    {
        RectTransform rect = CreateRect("Title", screen);
        Place(rect, MenuCenter, new Vector2(x, 400f), new Vector2(ColumnWidth, 80f));
        AddText(rect, 52f, TextAlignmentOptions.Center).text = text;
    }

    private static void AddAction(RectTransform screen, string text, ref float y, UnityEngine.Events.UnityAction onClick)
    {
        AddMenuButton(screen, text, GetColumn(3), y, onClick);
        y -= RowHeight;
    }

    private static Button AddMenuButton(RectTransform screen, string text, float x, float y, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = CreateRect("Button", screen);
        Place(rect, MenuCenter, new Vector2(x, y), new Vector2(ColumnWidth, ButtonHeight));
        return AddButton(rect, text, 20f, MenuButtonColor, onClick);
    }
}
#endif
