#if UNITY_EDITOR
using System;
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
    private const string EnemyFolder = "Assets/Prefabs/Enemy/BaseTypes/";

    private static readonly Vector2 MenuCenter = new Vector2(0.5f, 0.5f);
    private static readonly Color MenuButtonColor = new Color(0.2f, 0.2f, 0.26f);
    private static readonly string[] enemyNames =
        { "Bruiser", "Trapper", "Necromancer", "Squishy", "Shooter", "Abomination" };

    private static readonly List<MenuTest> menuTests = new()
    {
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
        new MenuTest { name = CaseDoors, prepare = PrepareDoors,
            help = "Mira la pared superior: debe haber varias puertas con nombres distintos." },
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
        SOPlayerClass blade = classes.Find(c => c.name == "Class_Blade");

        if (blade != null && player.pClass != blade)
            player.LoadClass(blade);
    }

    private static void PrepareEnemy(string enemyName)
    {
        PrepareRoom();
        SpawnEnemy(enemyName);
    }

    private static void PrepareWaves()
    {
        PrepareRoom();
        StartRoomWaves();
    }

    private static void PrepareDoors()
    {
        PrepareRoom();
        CompleteRoom();
    }

    // Quita a los enemigos y abre las puertas sin jugar las oleadas
    private static void CompleteRoom()
    {
        StopRoomWaves();
        RemoveEnemies();
        RunManager.Instance.Waves.Complete();
    }

    private static void StartRoomWaves()
    {
        RunManager.Instance.CloseDoors();
        RunManager.Instance.Waves.StartWaves();
    }

    private static void StopRoomWaves()
    {
        RunManager.Instance.CloseDoors();
        RunManager.Instance.Waves.StopWaves();
    }

    /*
     * Las oleadas se paran para que no metan enemigos en mitad de otra prueba.
     */
    private static void PrepareRoom()
    {
        StopRoomWaves();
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
    private static void SpawnEnemy(string enemyName)
    {
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}{enemyName}.prefab");

        if (prefab == null)
        {
            Fail($"No se encuentra el prefab de {enemyName}");
            return;
        }

        BoxCollider2D room = player.GetComponent<PlayerMovement>().roomCollider;
        bool playerOnRight = room != null && player.transform.position.x > room.bounds.center.x;
        Vector3 offset = (playerOnRight ? Vector3.left : Vector3.right) * SpawnDistance;

        GameObject enemy = Object.Instantiate(prefab, player.transform.position + offset, Quaternion.identity);
        enemy.name = enemyName;
        KnowAllEnemies();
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

        AddTitle(screen, "Pruebas", -420f);
        AddTitle(screen, "Acciones", 420f);

        float y = 310f;

        foreach (MenuTest test in menuTests)
        {
            Button button = AddMenuButton(screen, test.name, -420f, y, () => StartTest(test));
            test.label = button.GetComponentInChildren<TextMeshProUGUI>();
            y -= RowHeight;
        }

        AddMenuButton(screen, "Siguiente prueba pendiente (F2)", -420f, y - 20f, StartNextTest);
        AddMenuButton(screen, "Repetir todas", -420f, y - 20f - RowHeight, ResetTests);

        y = 310f;

        foreach (string enemyName in enemyNames)
        {
            AddMenuButton(screen, "Crear " + enemyName, 420f, y, () =>
            {
                // Un enemigo de más falsearía las comprobaciones de las oleadas
                StopRoomWaves();
                SpawnEnemy(enemyName);
                CloseTestMenu();
            });
            y -= RowHeight;
        }

        AddMenuButton(screen, "Quitar enemigos", 420f, y - 20f, RemoveEnemies);
        AddMenuButton(screen, "Rellenar vida, stamina, focus y munición", 420f, y - 20f - RowHeight, RefillPlayer);
        AddMenuButton(screen, "Cambiar de clase (F6)", 420f, y - 20f - (RowHeight * 2f), NextClass);
        AddMenuButton(screen, "Empezar las oleadas de nuevo", 420f, y - 20f - (RowHeight * 3f), () =>
        {
            RemoveEnemies();
            StartRoomWaves();
            CloseTestMenu();
        });
        AddMenuButton(screen, "Parar las oleadas", 420f, y - 20f - (RowHeight * 4f), StopRoomWaves);
        AddMenuButton(screen, "Completar la sala y abrir las puertas", 420f, y - 20f - (RowHeight * 5f), () =>
        {
            CompleteRoom();
            CloseTestMenu();
        });
        AddMenuButton(screen, "Cerrar (F1)", 420f, y - 20f - (RowHeight * 6f), CloseTestMenu);

        testMenu.SetActive(false);
    }

    private static void AddTitle(RectTransform screen, string text, float x)
    {
        RectTransform rect = CreateRect("Title", screen);
        Place(rect, MenuCenter, new Vector2(x, 400f), new Vector2(780f, 80f));
        AddText(rect, 52f, TextAlignmentOptions.Center).text = text;
    }

    private static Button AddMenuButton(RectTransform screen, string text, float x, float y, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = CreateRect("Button", screen);
        Place(rect, MenuCenter, new Vector2(x, y), new Vector2(780f, 46f));
        return AddButton(rect, text, 26f, MenuButtonColor, onClick);
    }
}
#endif
