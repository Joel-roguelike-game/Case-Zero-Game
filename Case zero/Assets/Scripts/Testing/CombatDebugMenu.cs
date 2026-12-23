#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
 * - F1: abre o cierra el menú, con la partida en pausa.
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

    // Por debajo del menú del juego (100) y por encima del HUD
    private const int TestMenuOrder = 90;
    private const float SpawnDistance = 7f;
    private const float RowHeight = 30f;
    private const float ButtonHeight = 28f;
    private const float FirstRow = 310f;
    private const int TestsPerColumn = 23;
    private const float ColumnWidth = 540f;
    private const float ColumnSpacing = 560f;
    private const string EnemyFolder = "Assets/Prefabs/Enemy/BaseTypes/";

    private static readonly Vector2 MenuCenter = new Vector2(0.5f, 0.5f);
    private static readonly Color MenuButtonColor = new Color(0.2f, 0.2f, 0.26f);
    private static readonly string[] enemyNames =
        { "Bruiser", "Trapper", "Necromancer", "Squishy", "Shooter", "Abomination" };

    private static readonly List<MenuTest> menuTests = new()
    {
        new MenuTest { name = CaseChangeClass, prepare = PrepareLobby,
            help = "Acércate al cubo morado, pulsa Espacio y elige otro personaje." },
        new MenuTest { name = CaseBeginRun, prepare = PrepareLobby,
            help = "Ve a la puerta Comenzar run y pulsa Espacio. La moneda pasa de gris a dorada." },
        new MenuTest { name = CaseDoorTouch, prepare = PrepareDoorTouch,
            help = "Automática: te pone en una puerta. No pulses nada durante un segundo." },
        new MenuTest { name = CaseVendor, prepare = () => PrepareVendor(120),
            help = "Tienes 120 de oro. Acércate al vendedor y pulsa Espacio: quedan 70." },
        new MenuTest { name = CaseVendorPoor, prepare = () => PrepareVendor(30),
            help = "Tienes 30 de oro. Pulsa Espacio junto al vendedor: no debe quitarte nada." },
        new MenuTest { name = CaseSprites, prepare = PrepareSprites,
            help = "Automática. Abajo debe verse, de izquierda a derecha: caja, bala, moneda y cuadrado morado." },
        new MenuTest { name = CaseGold, prepare = PrepareGold,
            help = "Automática: mata a 3 enemigos. Solo el que debe soltar oro lo deja en el suelo." },
        new MenuTest { name = CaseBlockContent, prepare = PrepareBlockContent,
            help = "Automática: sortea 1000 cajas y cuenta lo que llevan." },
        new MenuTest { name = CaseRunStats, prepare = PrepareRunStats,
            help = "Automática: golpea a un enemigo, gana oro y gasta una parte." },
        new MenuTest { name = CaseGoldPicked, prepare = () => PrepareBlocks(BlockContent.Gold),
            help = "Rompe una caja y pasa por encima del oro. Míralo arriba a la izquierda." },
        new MenuTest { name = CaseSaveFile, prepare = PrepareSaveFile,
            help = "Automática: usa un archivo de prueba aparte, no los tuyos." },
        new MenuTest { name = CaseRunSaved, prepare = PrepareRoom,
            help = "Pulsa Escape y Terminar run, o F11 para morir. Mira las estadísticas y tu archivo." },
        new MenuTest { name = CaseMaxAmmo, prepare = PrepareMaxAmmo,
            help = "Automática: compara el máximo de las 5 armas a distancia." },
        new MenuTest { name = CaseParryWindow, prepare = PrepareParryWindow,
            help = "Automática: hace un parry y mide cuánto protege. Espera unos segundos." },
        new MenuTest { name = CaseBladeInvul, prepare = PrepareBladeInvul,
            help = "Automática: Blade vuelve a un eco y recibe 3 golpes. Espera unos segundos." },
        new MenuTest { name = CaseNoReward, prepare = PrepareNoReward,
            help = "Automática: Levee marca a un enemigo y lo mata el final de la sala." },
        new MenuTest { name = CaseMeleeAll, prepare = PrepareMeleeAll,
            help = "Automática: un golpe melee contra 3 enemigos quietos." },
        new MenuTest { name = CaseCaela, prepare = PrepareCaela,
            help = "Automática: activa de Caela y golpe a 3 enemigos. Espera 5 segundos sin atacar." },
        new MenuTest { name = CaseFocusSummon, prepare = PrepareSummon,
            help = "Automática: un Necromancer invoca y se mata a un invocado. Espera unos segundos." },
        new MenuTest { name = CaseBlocks, prepare = PrepareRandomBlocks,
            help = "Mira las esquinas: debe haber de 1 a 3 cajas, y el HUD no debe taparlas." },
        new MenuTest { name = CaseBlockShot, prepare = () => PrepareBlocks(BlockContent.Both),
            help = "Rompe una caja de un disparo: suelta munición y oro." },
        new MenuTest { name = CaseBlockMelee, prepare = () => PrepareBlocks(BlockContent.Both),
            help = "Rompe una caja de un golpe melee: suelta munición y oro." },
        new MenuTest { name = CaseAmmoPicked, prepare = () => PrepareBlocks(BlockContent.Ammo),
            help = "Rompe una caja y pasa por encima de la munición." },
        new MenuTest { name = CaseBullets, prepare = PrepareBullets,
            help = "Automática: 20 balas contra un Squishy quieto. Espera unos segundos." },
        new MenuTest { name = CaseWall, prepare = PrepareWall,
            help = "Automática: 4 disparos enemigos hacia las paredes. No te muevas." },
        new MenuTest { name = CaseXeno, prepare = PrepareXeno,
            help = "Automática: activa a Xeno sin focus y después con focus." },
        new MenuTest { name = CaseLevee, prepare = PrepareLevee,
            help = "Pon el cursor sobre el enemigo, o un poco al lado, y pulsa E." },
        new MenuTest { name = CaseFocusHit, prepare = () => PrepareFocus("Bruiser"),
            help = "Empiezas sin focus. Dispara al enemigo quieto: +1 por cada cuarto de vida." },
        new MenuTest { name = CaseFocusKill, prepare = () => PrepareFocus("Abomination"),
            help = "Empiezas sin focus. Mata a la Abomination quieta: +10, más 1 por cada cuarto." },
        new MenuTest { name = CaseSpread, prepare = PrepareShooting,
            help = "Mantén el clic izquierdo hasta que salga BIEN (5 o 6 segundos)." },
        new MenuTest { name = CaseSpreadBack, prepare = PrepareShooting,
            help = "Dispara 6 segundos seguidos, para 2 y dispara otra vez." },
        new MenuTest { name = CaseEnemyGap, prepare = () => PrepareEnemy("Bruiser"),
            help = "Quédate quieto: debe pararse cerca, sin tocarte." },
        new MenuTest { name = CaseWindup, prepare = () => PrepareEnemy("Bruiser"),
            help = "Muévete a su alrededor mientras prepara el golpe: el ángulo rojo debe seguirte." },
        new MenuTest { name = CaseStrikeHit, prepare = () => PrepareEnemy("Bruiser"),
            help = "Quédate quieto y recibe el golpe." },
        new MenuTest { name = CaseStrikeMiss, prepare = () => PrepareEnemy("Bruiser"),
            help = "Cuando salga la estrella, corre en dirección contraria." },
        new MenuTest { name = CaseStrikeParry, prepare = () => PrepareEnemy("Bruiser"),
            help = "Pulsa Ctrl justo antes de que caiga el golpe." },
        new MenuTest { name = CaseAttackPause, prepare = () => PrepareEnemy("Bruiser"),
            help = "Recibe un golpe y espera cerca hasta que prepare el siguiente." },
        new MenuTest { name = CaseWaveFirst, prepare = PrepareWaves,
            help = "Espera: salen marcas moradas y después los enemigos." },
        new MenuTest { name = CaseWaveNext, prepare = PrepareWaves,
            help = "Elimina a toda la primera oleada." },
        new MenuTest { name = CaseWavesDone, prepare = PrepareWaves,
            help = "Supera las 3 oleadas. F1 permite quitar enemigos o rellenar la vida." },
        new MenuTest { name = CaseSurvivalGroups, prepare = PrepareSurvival,
            help = "Aguanta hasta el tercer grupo. F1 permite rellenar la vida." },
        new MenuTest { name = CaseSurvivalEnd, prepare = PrepareSurvival,
            help = "Aguanta hasta que el contador llegue a 0: todos deben morir de golpe." },
        new MenuTest { name = CaseDoors, prepare = PrepareDoors,
            help = "Mira la pared superior: las puertas deben decir Combate, Supervivencia o Descanso." },
        new MenuTest { name = CaseNextRoom, prepare = PrepareDoors,
            help = "Acércate a una de las puertas y pulsa Espacio." },
        new MenuTest { name = CaseRunInfo, prepare = PrepareWaves,
            help = "Elimina al menos a un enemigo y pulsa Escape." }
    };

    private static GameObject testMenu;
    private static GameObject spriteSamples;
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
        testText.text = $"Prueba {number}/{menuTests.Count}: {currentTest.name}\n{message}\n<size=75%>F1: menú de pruebas   F2: siguiente</size>";
    }

    private static void ClearTestText()
    {
        testText.text = "<size=75%>F1: menú de pruebas   F2: siguiente prueba</size>";
    }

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

    private static void PrepareMeleeAll()
    {
        PrepareRoom();
        runner.StartCoroutine(TestMeleeAll());
    }

    private static void PrepareNoReward()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        SpawnStillEnemy("Bruiser");
        runner.StartCoroutine(TestNoReward());
    }

    private static void PrepareSprites()
    {
        PrepareRoom();
        runner.StartCoroutine(TestSprites());
    }

    private static void PrepareGold()
    {
        PrepareRoom();
        runner.StartCoroutine(TestGold());
    }

    private static void PrepareBlockContent()
    {
        PrepareRoom();
        runner.StartCoroutine(TestBlockContent());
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

    private static void PrepareMaxAmmo()
    {
        PrepareRoom();
        runner.StartCoroutine(TestMaxAmmo());
    }

    private static void PrepareParryWindow()
    {
        PrepareRoom();
        UseClass("Class_Blade");
        runner.StartCoroutine(TestParryWindow());
    }

    private static void PrepareBladeInvul()
    {
        PrepareRoom();
        UseClass("Class_Blade");
        runner.StartCoroutine(TestBladeInvul());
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

    // No todas las salas tienen bloques: se empieza hasta que salga una con ellos
    private static void PrepareRandomBlocks()
    {
        PrepareRoom();
        blocksSpawned = false;

        for (int i = 0; i < 50 && !blocksSpawned; i++)
            StartRoom("Room_Basic");

        if (!blocksSpawned)
            Fail("Bloques: 50 salas seguidas sin ninguno");
    }

    private static void PrepareBullets()
    {
        PrepareRoom();
        runner.StartCoroutine(TestBullets(SpawnStillEnemy("Squishy")));
    }

    private static void PrepareWall()
    {
        PrepareRoom();
        runner.StartCoroutine(TestWall());
    }

    private static void PrepareXeno()
    {
        PrepareRoom();
        UseClass("Class_Xeno");
        runner.StartCoroutine(TestXeno());
    }

    private static void PrepareSurvival()
    {
        PrepareRoom();
        StartRoom("Room_Survival");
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

    private static void PrepareVendor(int gold)
    {
        PrepareRoom();
        player.gold = gold;
        StartRoom("Room_Rest");
    }

    private static void PrepareDoorTouch()
    {
        PrepareRoom();
        CompleteRoom();
        runner.StartCoroutine(TestDoorTouch());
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
        Object.Destroy(spriteSamples);

        // Desde el lobby la run empieza aquí, sin pasar por la puerta
        if (!InRun)
        {
            RunManager.Instance.BeginRun();
            roomsCounted = 1;
        }

        RunManager.Instance.Combat.room = Resources.Load<SORoom>("Rooms/Room_Basic");
        StopRoom();
        RoomCombat.ClearInteractables();
        RemoveEnemies();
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

    private static void RefillPlayer()
    {
        player.currentHp = player.maxHP.Current;
        player.currentStamina = player.maxStamina.Current;
        player.currentFocus = player.maxFocus.Current;
        player.currentAmmo = player.pClass.actualAmmo;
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
     * Tres enemigos quietos dentro del alcance del melee, a la derecha del jugador. No
     * mueren ni se les rompe la estabilidad, que cambiaría el daño.
     */
    private static void SpawnMeleeTargets()
    {
        for (int i = -1; i <= 1; i++)
        {
            GameObject enemy = SpawnStillEnemy("Squishy");

            if (enemy == null)
                return;

            enemy.transform.position = player.transform.position + new Vector3(2f, i * 0.6f, 0f);
            EnemyStats stats = enemy.GetComponent<EnemyStats>();
            stats.baseHealth = 100000f;
            stats.currentHealth = stats.baseHealth;
            stats.baseStability = 100000f;
            stats.currentStability = stats.baseStability;
        }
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

        MeleeSlash slash = Object.Instantiate(player.weaponMelee.weaponPrefab, player.transform.position, Quaternion.identity).GetComponent<MeleeSlash>();
        slash.owner = player;
        slash.direction = Vector2.right;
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

    private static IEnumerator TestMeleeAll()
    {
        List<DamageContext> hits = new();
        SpawnMeleeTargets();

        // La física tarda un paso en conocer a los enemigos nuevos
        yield return new WaitForSeconds(0.5f);
        yield return Slash(hits);

        if (HitsAllOnce(hits))
            PassCase(CaseMeleeAll, "los 3 enemigos reciben 1 golpe");
        else
            Fail($"Melee: {hits.Count} golpes y debería ser 1 a cada uno de los 3 enemigos");
    }

    /*
     * Peor caso: con la activa de Levee en marcha, que recompensa la muerte de su marca.
     */
    private static IEnumerator TestNoReward()
    {
        yield return new WaitForSeconds(0.3f);

        // La activa busca cerca del cursor: aquí vale en cualquier sitio. El valor es de
        // un asset, así que se restaura en el mismo frame
        LeveeActive active = (LeveeActive)player.classActive;
        float radius = active.cursorRadius;
        active.cursorRadius = 1000f;
        player.TryActivate();
        active.cursorRadius = radius;

        if (!active.IsRunning(player))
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
     * Deja al jugador en una puerta. Debe ofrecerle usarla, pero no abrirse sola.
     */
    private static IEnumerator TestDoorTouch()
    {
        // Las puertas de antes desaparecen al final del frame
        yield return null;

        RoomDoor door = Object.FindFirstObjectByType<RoomDoor>();
        float top = RunManager.Instance.Combat.area.bounds.max.y;
        player.transform.position = new Vector3(door.transform.position.x, top - 1f, player.transform.position.z);

        yield return new WaitForSeconds(1f);

        if (door == null || RunManager.Instance.IsChangingRoom)
            Fail("Puerta: se abre sin pulsar Espacio");
        else if (!door.GetComponentInChildren<TextMeshPro>().text.Contains("[Espacio]"))
            Fail("Puerta: con el jugador al lado no sale [Espacio]");
        else
            PassCase(CaseDoorTouch, "1 s en la puerta y sigue cerrada");
    }

    /*
     * Dibuja los cuatro juntos, hace una captura y compara el color de varios puntos de
     * cada uno. Mirar qué sprite tiene asignado no basta: el fallo estaba al dibujarlo.
     */
    private static IEnumerator TestSprites()
    {
        spriteSamples = new GameObject("SpriteSamples");
        spriteSamples.transform.position = player.transform.position + (Vector3.down * 4f);
        SpriteRenderer mark = AttackVisuals.CreateBox(spriteSamples.transform);
        mark.color = RunManager.Instance.Combat.markColor;

        SpriteRenderer[] visuals =
        {
            AmmoVisuals.CreateBlock(spriteSamples.transform), AmmoVisuals.CreateBullet(spriteSamples.transform),
            AmmoVisuals.CreateCoin(spriteSamples.transform), mark
        };

        for (int i = 0; i < visuals.Length; i++)
        {
            visuals[i].transform.localPosition = new Vector3((i * 3f) - 4.5f, 0f, 0f);
            visuals[i].transform.localScale = Vector3.one * 1.6f;
        }

        // La cámara tiene que llegar al jugador, y la captura necesita el frame terminado
        yield return new WaitForSeconds(0.5f);
        yield return new WaitForEndOfFrame();
        Texture2D screen = ScreenCapture.CaptureScreenshotAsTexture();
        List<Color[]> colors = new();

        foreach (SpriteRenderer visual in visuals)
            colors.Add(ReadColors(screen, visual.transform));

        Object.Destroy(screen);
        string[] names = { "la caja", "la bala", "la moneda", "el aviso" };
        string error = null;

        for (int i = 0; i < colors.Count; i++)
            for (int j = i + 1; j < colors.Count; j++)
                if (GetDifference(colors[i], colors[j]) < 0.1f)
                    error = $"{names[i]} y {names[j]} se ven iguales";

        // El aviso es de un solo color: con la textura de otro tendría varios
        Color[] markColors = colors[3];

        foreach (Color color in markColors)
            if (GetDifference(new[] { color }, new[] { markColors[0] }) > 0.05f)
                error = "el aviso no es un cuadrado liso";

        if (error != null)
            Fail($"Dibujos: {error}");
        else
            PassCase(CaseSprites, "caja, bala, moneda y aviso se ven diferentes");

        // Un rato en pantalla, para poder mirarlos
        yield return new WaitForSeconds(6f);
        Object.Destroy(spriteSamples);
    }

    // Puntos del dibujo, desde el centro hasta la esquina
    private static Color[] ReadColors(Texture2D screen, Transform visual)
    {
        Vector2[] points = { new(0f, -0.1f), new(0.2f, 0f), new(0.4f, 0.35f), new(0.46f, 0.46f) };
        Color[] colors = new Color[points.Length];

        for (int i = 0; i < points.Length; i++)
        {
            Vector3 position = Camera.main.WorldToViewportPoint(visual.TransformPoint(points[i]));
            colors[i] = screen.GetPixel((int)(position.x * screen.width), (int)(position.y * screen.height));
        }

        return colors;
    }

    // La mayor diferencia de color entre los mismos puntos de dos dibujos
    private static float GetDifference(Color[] a, Color[] b)
    {
        float difference = 0f;

        for (int i = 0; i < a.Length; i++)
            difference = Mathf.Max(difference, Mathf.Abs(a[i].r - b[i].r), Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b));

        return difference;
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

    private static IEnumerator TestBlockContent()
    {
        yield return null;
        Dictionary<BlockContent, int> counts = new();

        foreach (BlockContent content in Enum.GetValues(typeof(BlockContent)))
            counts[content] = 0;

        for (int i = 0; i < 1000; i++)
            counts[BreakableBlock.RollContent()]++;

        string detail = $"vacías {counts[BlockContent.Empty]}, munición {counts[BlockContent.Ammo]}, oro {counts[BlockContent.Gold]}, las dos {counts[BlockContent.Both]}";

        // Lo esperado es 250, 300, 300 y 150. Con 1000 cajas, el azar no llega a 80 de diferencia
        if (Mathf.Abs(counts[BlockContent.Empty] - 250) > 80 || Mathf.Abs(counts[BlockContent.Ammo] - 300) > 80 ||
            Mathf.Abs(counts[BlockContent.Gold] - 300) > 80 || Mathf.Abs(counts[BlockContent.Both] - 150) > 80)
            Fail($"Cajas: {detail}");
        else
            PassCase(CaseBlockContent, detail);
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

    private static IEnumerator TestMaxAmmo()
    {
        // PassCase muestra el texto de la prueba, que StartTest escribe en este frame
        yield return null;

        (string weapon, int max)[] expected =
            { ("Shotgun", 80), ("Pistol", 200), ("Crossbow", 50), ("SMG", 400), ("Rifle", 100) };
        List<string> wrong = new();

        foreach ((string weapon, int max) in expected)
        {
            SOWeapon asset = UnityEditor.AssetDatabase.LoadAssetAtPath<SOWeapon>($"Assets/Scripts/Weapons/Weapons/Weapons_{weapon}.asset");

            if (asset == null)
                wrong.Add($"{weapon} no se encuentra");
            else if (asset.maxAmmo != max)
                wrong.Add($"{weapon} tiene {asset.maxAmmo} y debería tener {max}");
        }

        if (wrong.Count > 0)
            Fail("Máximos de munición: " + string.Join(", ", wrong));
        else
            PassCase(CaseMaxAmmo, "las 5 armas coinciden");
    }

    /*
     * Hace un parry de verdad y mide cuánto tiempo sigue activo.
     */
    private static IEnumerator TestParryWindow()
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        float limit = Time.time + 6f;

        // Puede quedar cooldown de un parry anterior. OnParry es privado: SendMessage lo
        // llama igual que la tecla
        while (!health.IsParrying && Time.time < limit)
        {
            yield return null;
            movement.SendMessage("OnParry");
        }

        if (!health.IsParrying)
        {
            Fail("Parry: no se activa en 6 s");
            yield break;
        }

        float start = Time.time;
        float lastActive = 0f;

        while (health.IsParrying)
        {
            lastActive = Time.time - start;
            yield return null;
        }

        // Termina entre estos dos frames: así un tirón del editor no falsea la medida
        float firstInactive = Time.time - start;
        string detail = $"termina entre {lastActive:F2} y {firstInactive:F2} s";

        if (lastActive > ExpectedParryWindow + 0.01f || firstInactive < ExpectedParryWindow - 0.01f)
            Fail($"Parry: {detail} y debería ser a los {ExpectedParryWindow:F2}");
        else
            PassCase(CaseParryWindow, detail);
    }

    /*
     * Vuelve a un eco con la activa y recibe un golpe a los 0,1 s, otro a los 0,4 s y
     * otro a los 0,6 s. Solo el último debe quitar vida, y ninguno cuenta como parry.
     */
    private static IEnumerator TestBladeInvul()
    {
        GameObject enemy = SpawnStillEnemy("Squishy");

        if (enemy == null)
            yield break;

        // Que no quede invulnerabilidad de un golpe o un parry anterior
        yield return new WaitForSeconds(1.2f);
        SetPlayerControls(false);

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        EnemyCombat source = enemy.GetComponent<EnemyCombat>();
        Vector3 echoPosition = player.transform.position;
        int parries = 0;
        int dashes = 0;

        // El aviso del dash basta para que la pasiva deje un eco
        CombatEvents.OnDash?.Invoke(player);
        player.transform.position += Vector3.left * 5f;
        yield return new WaitForSeconds(0.1f);

        void OnParrySuccess(PlayerStats owner) => parries++;
        void OnDash(PlayerStats owner) => dashes++;
        CombatEvents.OnParrySuccess += OnParrySuccess;
        CombatEvents.OnDash += OnDash;

        float hp = player.currentHp;
        player.TryActivate();
        bool returned = Vector2.Distance(player.transform.position, echoPosition) < 0.1f;

        yield return new WaitForSeconds(0.1f);
        health.TakeDamage(1f, source);
        yield return new WaitForSeconds(0.3f);
        health.TakeDamage(1f, source);
        float protectedHp = player.currentHp;
        yield return new WaitForSeconds(0.2f);
        health.TakeDamage(1f, source);
        float finalHp = player.currentHp;

        CombatEvents.OnParrySuccess -= OnParrySuccess;
        CombatEvents.OnDash -= OnDash;
        SetPlayerControls(true);

        if (!returned)
            Fail("Blade: la activa no vuelve al eco");
        else if (protectedHp != hp)
            Fail($"Blade: pierde vida durante los 0,5 s ({hp:F1} -> {protectedHp:F1})");
        else if (finalHp >= protectedHp)
            Fail("Blade: sigue invulnerable a los 0,6 s");
        else if (parries > 0 || dashes > 0)
            Fail($"Blade: cuenta como {parries} parry y {dashes} dash");
        else
            PassCase(CaseBladeInvul, "2 golpes ignorados, el tercero quita vida, sin parry ni dash");
    }

    /*
     * Usa la activa de verdad: una carga de parry, 3 s de bloqueo y dos golpes. El
     * primero lleva el bonus en los 3 enemigos; el segundo ya no.
     */
    private static IEnumerator TestCaela()
    {
        List<DamageContext> first = new();
        List<DamageContext> second = new();
        SpawnMeleeTargets();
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

    /*
     * Dispara desde distancias distintas: una bala que avanza a saltos fallaría solo
     * en algunas de ellas.
     */
    private static IEnumerator TestBullets(GameObject target)
    {
        const int shots = 20;

        if (target == null)
            yield break;

        EnemyStats stats = target.GetComponent<EnemyStats>();
        stats.baseHealth = 100000f;
        stats.currentHealth = stats.baseHealth;
        int hits = 0;

        // La física tarda un paso en conocer al enemigo nuevo
        yield return new WaitForSeconds(0.5f);

        for (int i = 0; i < shots; i++)
        {
            if (target == null || player == null)
                yield break;

            float health = stats.currentHealth;
            Vector3 start = target.transform.position + (Vector3.left * (2f + (i * 0.37f)));
            Projectile bullet = Object.Instantiate(player.weaponRanged.weaponPrefab, start, Quaternion.identity).GetComponent<Projectile>();
            bullet.owner = player;
            bullet.direction = Vector2.right;

            // Como bala de eco no lanza OnPlayerAttack, que crearía más ecos con Blade
            bullet.isEchoProjectile = true;

            while (bullet != null)
                yield return null;

            if (stats.currentHealth < health)
                hits++;
        }

        if (hits < shots)
            Fail($"Balas: {shots - hits} de {shots} atraviesan al Squishy");
        else
            PassCase(CaseBullets, $"{hits} de {shots} aciertan");
    }

    /*
     * Un disparo hacia cada pared. Salen separados del jugador para no darle.
     */
    private static IEnumerator TestWall()
    {
        GameObject shooter = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}Shooter.prefab");
        GameObject prefab = shooter.GetComponent<EnemyShooterAI>().projectilePrefab;
        Bounds bounds = RunManager.Instance.Combat.area.bounds;
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        List<EnemyProjectile> flying = new();
        float outside = 0f;
        float start = Time.time;

        foreach (Vector2 direction in directions)
        {
            Vector2 position = (Vector2)bounds.center + (direction * 4f);
            EnemyProjectile projectile = Object.Instantiate(prefab, position, Quaternion.identity).GetComponent<EnemyProjectile>();
            projectile.Init(direction, 0f, null);
            flying.Add(projectile);
        }

        // Duran 4 s como mucho y tardan menos de 2 en llegar a la pared
        while (flying.Count > 0 && Time.time - start < 3f)
        {
            foreach (EnemyProjectile projectile in flying)
            {
                Vector2 position = projectile.transform.position;
                outside = Mathf.Max(outside, Vector2.Distance(position, bounds.ClosestPoint(position)));
            }

            yield return null;
            flying.RemoveAll(p => p == null);
        }

        if (flying.Count > 0 || outside > 1f)
            Fail($"Paredes: {flying.Count} disparos siguen volando y se alejan {outside:F1} de la sala");
        else
            PassCase(CaseWall, $"los 4 desaparecen en {Time.time - start:F1} s");
    }

    private static IEnumerator TestXeno()
    {
        // El cambio de clase termina en este frame
        yield return null;

        SOClassActive active = player.classActive;
        player.currentFocus = 0f;
        player.TryActivate();
        bool blocked = !player.IsActiveReady(active);

        player.currentFocus = player.maxFocus.Current;
        player.TryActivate();
        bool activated = !player.IsActiveReady(active) && player.currentFocus < player.maxFocus.Current;

        if (blocked)
            Fail("Xeno: pulsar E sin focus bloquea la activa");
        else if (!activated)
            Fail("Xeno: con el focus lleno no se activa");
        else
            PassCase(CaseXeno, "sin focus no pasa nada; con focus se activa");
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

        AddTitle(screen, "Pruebas", -ColumnSpacing);
        AddTitle(screen, "Acciones", ColumnSpacing);

        for (int i = 0; i < menuTests.Count; i++)
        {
            MenuTest test = menuTests[i];
            float x = ColumnSpacing * (i / TestsPerColumn - 1);
            Button button = AddMenuButton(screen, test.name, x, FirstRow - (i % TestsPerColumn * RowHeight), () => StartTest(test));
            test.label = button.GetComponentInChildren<TextMeshProUGUI>();
        }

        float lastRow = FirstRow - (TestsPerColumn * RowHeight) - 20f;
        AddMenuButton(screen, "Siguiente prueba pendiente (F2)", -ColumnSpacing, lastRow, StartNextTest);
        AddMenuButton(screen, "Repetir todas", 0f, lastRow, ResetTests);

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
        AddAction(screen, "Rellenar vida, stamina, focus y munición", ref y, RefillPlayer);
        AddAction(screen, "Cambiar de clase (F6)", ref y, NextClass);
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

    private static void AddTitle(RectTransform screen, string text, float x)
    {
        RectTransform rect = CreateRect("Title", screen);
        Place(rect, MenuCenter, new Vector2(x, 400f), new Vector2(ColumnWidth, 80f));
        AddText(rect, 52f, TextAlignmentOptions.Center).text = text;
    }

    private static void AddAction(RectTransform screen, string text, ref float y, UnityEngine.Events.UnityAction onClick)
    {
        AddMenuButton(screen, text, ColumnSpacing, y, onClick);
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
