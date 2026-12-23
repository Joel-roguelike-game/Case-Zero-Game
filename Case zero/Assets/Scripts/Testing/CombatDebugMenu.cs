#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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
    private const float RowHeight = 52f;
    private const float FirstRow = 310f;
    private const int TestsPerColumn = 11;
    private const float ColumnWidth = 540f;
    private const float ColumnSpacing = 560f;
    private const string EnemyFolder = "Assets/Prefabs/Enemy/BaseTypes/";

    private static readonly Vector2 MenuCenter = new Vector2(0.5f, 0.5f);
    private static readonly Color MenuButtonColor = new Color(0.2f, 0.2f, 0.26f);
    private static readonly string[] enemyNames =
        { "Bruiser", "Trapper", "Necromancer", "Squishy", "Shooter", "Abomination" };

    private static readonly List<MenuTest> menuTests = new()
    {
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
            help = "Mira la pared superior: las puertas deben decir Combate o Supervivencia." },
        new MenuTest { name = CaseNextRoom, prepare = PrepareDoors,
            help = "Sube y toca una de las puertas." },
        new MenuTest { name = CaseRunInfo, prepare = PrepareWaves,
            help = "Elimina al menos a un enemigo y pulsa Escape." }
    };

    private static GameObject testMenu;
    private static TextMeshProUGUI testText;
    private static MenuTest currentTest;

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
        StartRoom("Room_Start");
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
        StopRoom();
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
            foreach (MonoBehaviour script in enemy.GetComponents<MonoBehaviour>())
                if (script is not (EnemyStats or EnemyHealth or EnemyCombat))
                    script.enabled = false;

        return enemy;
    }

    // =========================
    // PRUEBAS AUTOMÁTICAS
    // =========================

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
        Place(rect, MenuCenter, new Vector2(x, y), new Vector2(ColumnWidth, 46f));
        return AddButton(rect, text, 20f, MenuButtonColor, onClick);
    }
}
#endif
