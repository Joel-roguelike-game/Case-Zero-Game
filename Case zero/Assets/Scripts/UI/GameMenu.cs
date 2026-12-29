using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UIBuilder;

/*
 * GameMenu
 *
 * Pantallas del juego y paso de una a otra:
 * - Menú principal: jugar, abrir la configuración o cerrar el juego.
 * - Elección del archivo de guardado, la primera vez o al querer cambiarlo.
 * - Elección de personaje, antes de entrar en el lobby y dentro de él. Al pulsar uno se ve
 *   su ficha, donde se confirma o se vuelve atrás.
 * - Elección de la primera facción, en la puerta del lobby, y de seguir o cambiar tras cada jefe.
 * - Tienda del vendedor y evoluciones del herrero.
 * - Configuración, y desde ella los controles.
 * - Cómo jugar.
 * - Elección de pistas, al completar una sala en la que se ha subido de nivel o al comprar
 *   una al vendedor.
 * - Cambio de un objeto por otro, al coger uno con los huecos llenos.
 * - Pausa (Escape): continuar, cómo jugar, configuración o terminar la run. Muestra sus datos
 *   y los objetos.
 * - Final de la run, por muerte, desde la pausa o por completarla: estadísticas, volver al lobby o al
 *   menú principal. Las dos usan la misma pantalla con otro título.
 *
 * Se muestran sobre la escena de juego, en pausa, y la tapan entera. MenuLayout les da el
 * mismo aspecto a todas. El menú se crea solo al abrir el
 * juego y se conserva al recargar la escena, que es como se reinicia la run.
 */
public class GameMenu : MonoBehaviour
{
    public enum MenuScreen { None, Main, SaveSelect, ClassSelect, Settings, Pause, Death, RunEnd, ClueSelect, ClassDetails, Shop, Controls, Tutorial, ItemReplace, Smith, KeyClue, FactionSelect, FactionChange }

    public static GameMenu Instance { get; private set; }

    public MenuScreen Current { get; private set; }

    // Personajes que se pueden elegir y el último elegido
    public List<SOPlayerClass> Classes { get; private set; }
    public SOPlayerClass ChosenClass { get; private set; }

    // false si la pantalla de personajes se cierra sin elegir
    public bool ClassWasChosen { get; private set; }

    // La pantalla de muerte solo responde cuando ha terminado de aparecer
    public bool DeathReady { get; private set; }

    [Header("Death")]
    public float deathFadeTime = 1.2f;

    [Header("Colors")]
    public Color menuBackground = new Color(0.05f, 0.05f, 0.07f, 1f);
    public Color deathBackground = new Color(0.1f, 0.02f, 0.03f, 1f);
    public Color buttonColor = new Color(0.2f, 0.2f, 0.26f);

    private const int SortingOrder = 100;
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 SaveCardSize = new Vector2(520f, 320f);
    private const float SaveCardSpacing = 540f;

    // Caben 5 personajes, también en ventanas de 4:3
    private static readonly Vector2 ClassCardSize = new Vector2(308f, 460f);
    private const float ClassCardSpacing = 322f;
    private const float CardY = 60f;

    // Carpeta dentro de Resources
    private const string ClassFolder = "Classes";

    private RectTransform mainScreen;
    private RectTransform saveScreen;
    private RectTransform classScreen;
    private RectTransform settingsScreen;
    private RectTransform pauseScreen;
    private RectTransform deathScreen;
    private RectTransform clueScreen;
    private ClueScreen clueCards;

    // Quien ha vendido la pista que se está eligiendo. null si viene de subir de nivel
    private Vendor clueVendor;
    private RectTransform detailsScreen;
    private ClassDetails classDetails;
    private RectTransform shopScreen;
    private ShopScreen shop;
    private RectTransform controlsScreen;
    private ControlsScreen controls;
    private RectTransform tutorialScreen;
    private TutorialScreen tutorial;
    private RectTransform replaceScreen;
    private ReplaceScreen replace;
    private RectTransform smithScreen;
    private SmithScreen smith;
    private RectTransform keyClueScreen;
    private KeyClueScreen keyClues;
    private RectTransform factionScreen;
    private RectTransform changeScreen;
    private FactionChangeScreen factionChange;
    private TextMeshProUGUI obsessionInfo;
    private PauseItems pauseItems;
    private TextMeshProUGUI runInfo;
    private TextMeshProUGUI saveInfo;
    private TextMeshProUGUI deathTitle;
    private TextMeshProUGUI deathSubtitle;
    private TextMeshProUGUI deathInfo;
    private readonly Button[] saveButtons = new Button[SaveSystem.SlotCount];
    private CanvasGroup deathGroup;

    private Button finishButton;
    private Button fullscreenButton;
    private Button vSyncButton;
    private Button frameLimitButton;

    // Jugador de la escena actual: cambia en cada recarga
    private PlayerInputController playerInput;

    // Evita una segunda recarga si se pulsa otro botón mientras tanto
    private bool reloading;

    // Pantalla que se abre cuando termine de recargarse la escena
    private MenuScreen screenAfterLoad = MenuScreen.None;

    // La elección de personaje se ha abierto desde el lobby y no desde el menú
    private bool changingClass;

    // Menú principal o pausa: a cuál vuelven la configuración y el tutorial
    private MenuScreen homeScreen = MenuScreen.Main;

    // El de la ficha abierta, sin confirmar
    private SOPlayerClass viewedClass;

    // Quién elige pistas y qué hacer al terminar
    private PlayerStats cluePlayer;
    private Action cluesFinished;
    private Action keyClueFinished;

    // Qué hacer con la facción elegida
    private Action<Faction?> factionChosen;

    // Qué hacer tras decidir si se sigue contra la misma
    private Action<bool> factionDecided;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        // Solo en escenas con jugador
        if (FindFirstObjectByType<PlayerStats>() == null)
            return;

        GameSettings.Load();
        new GameObject("GameMenu").AddComponent<GameMenu>();
        Instance.OpenMainMenu();
    }

    private void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);
        playerInput = FindFirstObjectByType<PlayerInputController>();
        Build();

        CombatEvents.OnPlayerDeath += OnPlayerDeath;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        CombatEvents.OnPlayerDeath -= OnPlayerDeath;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        // Mientras se cambia una tecla, Escape solo cancela el cambio
        if (reloading || controls.IsListening)
            return;

        if (playerInput != null && playerInput.inputActions.Ui.InGameMenu.WasPressedThisFrame())
            OnMenuKey();
        else if ((Current == MenuScreen.RunEnd || (Current == MenuScreen.Death && DeathReady)) &&
                 Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            ReturnToLobby();
    }

    /*
     * Escape pausa la partida, la reanuda o vuelve atrás, según la pantalla abierta.
     */
    private void OnMenuKey()
    {
        switch (Current)
        {
            case MenuScreen.None:
                Pause();
                break;

            case MenuScreen.Pause:
                Resume();
                break;

            case MenuScreen.Shop:
            case MenuScreen.Smith:
            case MenuScreen.FactionSelect:
            case MenuScreen.FactionChange:
                Resume();
                break;

            case MenuScreen.ItemReplace:
                replace.Close();
                break;

            case MenuScreen.ClassSelect:
                CloseClassScreen();
                break;

            case MenuScreen.ClassDetails:
                Show(MenuScreen.ClassSelect);
                break;

            case MenuScreen.SaveSelect:
                Show(MenuScreen.Main);
                break;

            case MenuScreen.Settings:
            case MenuScreen.Tutorial:
                Show(homeScreen);
                break;

            case MenuScreen.Controls:
                Show(MenuScreen.Settings);
                break;
        }
    }

    // Lo que se está viendo en la pausa, para el comprobador
    public string RunInfoText => runInfo.text;
    public string RunEndText => deathInfo.text;
    public string RunEndTitle => deathTitle.text;

    // =========================
    // PASO ENTRE PANTALLAS
    // =========================

    private void OpenMainMenu()
    {
        StopGame();
        Show(MenuScreen.Main);
    }

    /*
     * El archivo se elige una vez por sesión: después se pasa directamente al personaje.
     */
    private void Play()
    {
        changingClass = false;
        Show(SaveSystem.HasSlot ? MenuScreen.ClassSelect : MenuScreen.SaveSelect);
    }

    private void ChooseSave(int slot)
    {
        if (SaveSystem.Select(slot))
            Play();
    }

    /*
     * Abre la elección de personaje desde el lobby. Cerrarla sin elegir vuelve a él.
     */
    public void OpenClassChange()
    {
        changingClass = true;
        StopGame();
        Show(MenuScreen.ClassSelect);
    }

    private void CloseClassScreen()
    {
        if (changingClass)
            Resume();
        else
            Show(MenuScreen.Main);
    }

    private void ViewClass(SOPlayerClass playerClass)
    {
        viewedClass = playerClass;
        classDetails.Open(playerClass);
        Show(MenuScreen.ClassDetails);
    }

    /*
     * Entra en el lobby con ese personaje. Carga la clase aunque sea la que ya tiene la
     * escena: así todo empieza de cero.
     */
    private void ChooseClass(SOPlayerClass playerClass)
    {
        PlayerStats player = FindFirstObjectByType<PlayerStats>();

        if (player == null)
            return;

        ChosenClass = playerClass;
        ClassWasChosen = true;
        player.LoadClass(playerClass);
        Resume();
    }

    // Lo abre el vendedor. Al cerrar, la partida sigue
    public void OpenShop(Vendor vendor)
    {
        StopGame();
        shop.Open(vendor);
        Show(MenuScreen.Shop);
    }

    // Lo abre el herrero. Cerrarla sin elegir deja el arma como está
    public void OpenSmith(Blacksmith blacksmith)
    {
        StopGame();
        smith.Open(blacksmith);
        Show(MenuScreen.Smith);
    }

    /*
     * La abre la puerta del lobby. onChosen recibe null con "Aleatoria". Cerrarla sin elegir
     * vuelve al lobby.
     */
    public void OpenFactions(Action<Faction?> onChosen)
    {
        factionChosen = onChosen;
        StopGame();
        Show(MenuScreen.FactionSelect);
    }

    private void ChooseFaction(Faction? choice)
    {
        Resume();
        factionChosen(choice);
    }

    /*
     * La abre la puerta que baja de piso tras un jefe. onDecided recibe true si se sigue contra la
     * misma. Cerrarla sin elegir deja al jugador en la sala.
     */
    public void OpenFactionChange(Action<bool> onDecided)
    {
        factionDecided = onDecided;
        StopGame();
        factionChange.Open(RunManager.Instance);
        Show(MenuScreen.FactionChange);
    }

    private void DecideFaction(bool stays)
    {
        Resume();
        factionDecided(stays);
    }

    // Al coger un objeto sin huecos libres. Cerrarla sin elegir lo deja en el suelo
    public void OpenReplace(ItemPickup pickup, PlayerStats player)
    {
        StopGame();
        replace.Open(pickup.Item, player, pickup.SwapWith, Resume);
        Show(MenuScreen.ItemReplace);
    }

    // Al comprar un objeto sin huecos libres. Se paga al elegir, y siempre se vuelve a la tienda
    public void OpenBoughtItem(Vendor vendor, Vendor.Offer offer)
    {
        StopGame();
        replace.Open(offer.item, vendor.Customer, slot => vendor.SwapItem(offer, slot), () => OpenShop(vendor));
        Show(MenuScreen.ItemReplace);
    }

    // =========================
    // PISTAS
    // =========================

    /*
     * Una elección por cada nivel subido, seguidas. Al terminar llama a onFinished.
     */
    public void OpenClues(PlayerStats player, Action onFinished)
    {
        cluePlayer = player;
        cluesFinished = onFinished;
        clueVendor = null;
        StopGame();
        ShowNextClue();
    }

    /*
     * Una sola elección, ya pagada. No pasa por PendingClues, que es de los niveles, y al
     * terminar vuelve a la tienda.
     */
    public void OpenBoughtClue(Vendor vendor)
    {
        cluePlayer = vendor.Customer;
        clueVendor = vendor;
        StopGame();
        ShowNextClue();
    }

    private void ShowNextClue()
    {
        if (clueVendor != null)
        {
            clueCards.SetClues(Clue.Roll(cluePlayer.level), cluePlayer, "Pista comprada");
            Show(MenuScreen.ClueSelect);
            return;
        }

        if (cluePlayer.PendingClues.Count == 0)
        {
            Resume();
            cluesFinished();
            return;
        }

        // Las rarezas dependen del nivel que tenía al subir, no del actual
        int level = cluePlayer.PendingClues.Peek();
        int left = cluePlayer.PendingClues.Count - 1;
        string more = left == 0 ? "" : left == 1 ? "   Queda 1 más" : $"   Quedan {left} más";
        clueCards.SetClues(Clue.Roll(level), cluePlayer, $"Nivel {level + 1}{more}");
        Show(MenuScreen.ClueSelect);
    }

    private void ChooseClue(Clue clue)
    {
        cluePlayer.ApplyClue(clue);

        if (clueVendor != null)
        {
            OpenShop(clueVendor);
            return;
        }

        cluePlayer.PendingClues.Dequeue();
        ShowNextClue();
    }

    // Cambia las 3 cartas de esta elección, con las mismas probabilidades
    private void RerollClues()
    {
        if (cluePlayer.PayReroll())
            ShowNextClue();
    }

    /*
     * Una sola elección, al terminar un piso impar. No se puede cerrar sin elegir.
     */
    public void OpenKeyClue(PlayerStats player, Action onFinished)
    {
        cluePlayer = player;
        keyClueFinished = onFinished;
        StopGame();
        keyClues.Open(player);
        Show(MenuScreen.KeyClue);
    }

    private void ChooseKeyClue(bool active)
    {
        cluePlayer.ApplyKeyClue(active);
        Resume();
        keyClueFinished();
    }

    private void Pause()
    {
        StopGame();
        Show(MenuScreen.Pause);
    }

    private void StopGame()
    {
        // La cámara lenta usa tiempo real: al terminar quitaría la pausa
        if (SlowMotionController.Instance != null)
            SlowMotionController.Instance.Cancel();

        Time.timeScale = 0f;
        SetPlayerInput(false);
    }

    /*
     * No recarga nada: la partida sigue donde estaba.
     */
    private void Resume()
    {
        Time.timeScale = 1f;
        SetPlayerInput(true);
        Show(MenuScreen.None);
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        // Application.Quit no hace nada en el editor
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /*
     * Recargar la escena deja todo a cero: siempre empieza en el lobby.
     */
    private void ReturnToLobby()
    {
        ReloadScene(MenuScreen.ClassSelect);
    }

    private void ReturnToMainMenu()
    {
        ReloadScene(MenuScreen.Main);
    }

    /*
     * Termina la run desde la pausa. El juego ya está parado: aparece sin fundido. En el
     * lobby no hay run que terminar: sale directamente al menú principal.
     */
    private void FinishRun()
    {
        if (!InRun)
        {
            ReturnToMainMenu();
            return;
        }

        ShowRunEnd();
    }

    // La llama la puerta que aparece tras el último jefe
    public void CompleteRun()
    {
        StopGame();
        ShowRunEnd();
    }

    private void ShowRunEnd()
    {
        EndRun();
        deathGroup.alpha = 1f;
        deathGroup.interactable = true;
        Show(MenuScreen.RunEnd);
        SelectFirstButton(deathScreen);
    }

    private static bool InRun => RunManager.Instance != null && RunManager.Instance.RunStarted;

    private static void EndRun()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.EndRun();
    }

    private void ReloadScene(MenuScreen screen)
    {
        if (reloading)
            return;

        reloading = true;
        screenAfterLoad = screen;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /*
     * Se ejecuta después de Awake y antes de Start de los objetos de la escena.
     */
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Fundido de muerte a medias
        StopAllCoroutines();
        DeathReady = false;
        reloading = false;
        playerInput = FindFirstObjectByType<PlayerInputController>();

        // Una recarga que no ha pedido el menú, como la de F5, entra en el lobby
        if (screenAfterLoad == MenuScreen.None)
            Resume();
        else
        {
            OpenMainMenu();

            if (screenAfterLoad == MenuScreen.ClassSelect)
                Play();
        }

        screenAfterLoad = MenuScreen.None;
    }

    private void OnPlayerDeath(PlayerStats player)
    {
        EndRun();
        StartCoroutine(DeathRoutine());
    }

    /*
     * La pantalla aparece poco a poco con el juego en marcha y, al terminar, lo pausa.
     */
    private IEnumerator DeathRoutine()
    {
        DeathReady = false;
        deathGroup.alpha = 0f;
        deathGroup.interactable = false;
        Show(MenuScreen.Death);

        float elapsed = 0f;

        while (elapsed < deathFadeTime)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            deathGroup.alpha = Mathf.Clamp01(elapsed / deathFadeTime);
        }

        Time.timeScale = 0f;
        deathGroup.interactable = true;
        DeathReady = true;
        SelectFirstButton(deathScreen);
    }

    private void Show(MenuScreen screen)
    {
        Current = screen;
        mainScreen.gameObject.SetActive(screen == MenuScreen.Main);
        saveScreen.gameObject.SetActive(screen == MenuScreen.SaveSelect);
        classScreen.gameObject.SetActive(screen == MenuScreen.ClassSelect);
        settingsScreen.gameObject.SetActive(screen == MenuScreen.Settings);
        pauseScreen.gameObject.SetActive(screen == MenuScreen.Pause);
        deathScreen.gameObject.SetActive(screen is MenuScreen.Death or MenuScreen.RunEnd);
        clueScreen.gameObject.SetActive(screen == MenuScreen.ClueSelect);
        detailsScreen.gameObject.SetActive(screen == MenuScreen.ClassDetails);
        shopScreen.gameObject.SetActive(screen == MenuScreen.Shop);
        controlsScreen.gameObject.SetActive(screen == MenuScreen.Controls);
        tutorialScreen.gameObject.SetActive(screen == MenuScreen.Tutorial);
        replaceScreen.gameObject.SetActive(screen == MenuScreen.ItemReplace);
        smithScreen.gameObject.SetActive(screen == MenuScreen.Smith);
        keyClueScreen.gameObject.SetActive(screen == MenuScreen.KeyClue);
        factionScreen.gameObject.SetActive(screen == MenuScreen.FactionSelect);
        changeScreen.gameObject.SetActive(screen == MenuScreen.FactionChange);

        if (screen is MenuScreen.Main or MenuScreen.Pause)
            homeScreen = screen;

        if (screen == MenuScreen.Main)
        {
            saveInfo.text = SaveSystem.HasSlot
                ? $"{Highlight("Archivo " + SaveSystem.CurrentSlot)}\n{GetSaveText(SaveSystem.Current, "\n")}"
                : $"{Highlight("Sin archivo")}\nAl jugar eliges en cuál se guarda tu progreso.";
            SelectFirstButton(mainScreen);
        }
        else if (screen == MenuScreen.SaveSelect)
        {
            RefreshSaves();
            SelectFirstButton(saveScreen);
        }
        else if (screen is MenuScreen.Death or MenuScreen.RunEnd)
        {
            (deathTitle.text, deathSubtitle.text) = GetEndTitle(screen);
            deathInfo.text = RunManager.Instance != null ? RunManager.Instance.GetStatistics() : "";
        }
        else if (screen == MenuScreen.ClassSelect)
        {
            ClassWasChosen = false;
            SelectFirstButton(classScreen);
        }
        else if (screen == MenuScreen.ClassDetails)
            SelectFirstButton(detailsScreen);
        else if (screen == MenuScreen.Shop)
            SelectFirstButton(shopScreen);
        else if (screen == MenuScreen.FactionSelect)
            SelectFirstButton(factionScreen);
        // Sin ninguna marcada: parecería ya elegida, y esta decisión no se deshace
        else if (screen == MenuScreen.FactionChange)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }
        else if (screen == MenuScreen.Controls)
            SelectFirstButton(controlsScreen);
        else if (screen == MenuScreen.Tutorial)
        {
            tutorial.Open();
            SelectFirstButton(tutorialScreen);
        }
        else if (screen == MenuScreen.Pause)
        {
            // En pausa los datos no cambian: basta con leerlos al abrirla
            runInfo.text = RunManager.Instance != null ? RunManager.Instance.GetSummary() : "";
            obsessionInfo.text = RunManager.Instance != null ? ObsessionInfo.GetSummary(RunManager.Instance.Obsession) : "";
            pauseItems.Open(FindFirstObjectByType<PlayerStats>());
            SetButtonText(finishButton, InRun ? "Terminar run" : "Menú principal");
            SelectFirstButton(pauseScreen);
        }
        else if (screen == MenuScreen.Settings)
        {
            RefreshSettings();
            SelectFirstButton(settingsScreen);
        }
    }

    private static (string title, string subtitle) GetEndTitle(MenuScreen screen)
    {
        if (screen == MenuScreen.Death)
            return ("Has muerto", "Tu investigación termina aquí");

        bool complete = RunManager.Instance != null && RunManager.Instance.IsRunComplete;
        return complete ? ("Run completada", "Has llegado al final de las ruinas") : ("Fin de la run", "Has dejado la investigación a medias");
    }

    private static string Highlight(string text)
    {
        return $"<size=130%><color=#{ColorUtility.ToHtmlStringRGB(MenuLayout.AccentColor)}>{text}</color></size>";
    }

    // Permite usar los menús también con el teclado
    private static void SelectFirstButton(RectTransform screen)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(screen.GetComponentInChildren<Button>().gameObject);
    }

    private void SetPlayerInput(bool active)
    {
        if (playerInput != null)
            playerInput.SetInputActive(active);
    }

    // =========================
    // ARCHIVOS DE GUARDADO
    // =========================

    private void RefreshSaves()
    {
        for (int i = 0; i < saveButtons.Length; i++)
        {
            int slot = i + 1;
            bool readable = SaveSystem.TryRead(slot, out SaveData data);
            string text = "Vacío";

            if (!readable)
                text = "Dañado";
            else if (SaveSystem.Exists(slot))
                text = GetSaveText(data, "\n");

            // Uno dañado no se puede elegir: al guardar se perdería lo que tenga
            saveButtons[i].interactable = readable;
            SetButtonText(saveButtons[i], $"<size=48>Archivo {slot}</size>\n\n{text}");
        }
    }

    private static string GetSaveText(SaveData data, string separator)
    {
        return $"Tiempo: {RunManager.FormatTime(data.playTime)}{separator}{SaveSystem.KnowledgeName}: {data.knowledge}";
    }

    // =========================
    // CONFIGURACIÓN
    // =========================

    private void RefreshSettings()
    {
        SetButtonText(fullscreenButton, "Pantalla completa: " + (GameSettings.Fullscreen ? "sí" : "no"));
        SetButtonText(vSyncButton, "VSync: " + (GameSettings.VSync ? "sí" : "no"));

        // Con VSync los FPS los marca el monitor
        string limit = GameSettings.FrameLimit < 0 ? "no" : GameSettings.FrameLimit.ToString();
        SetButtonText(frameLimitButton, "Límite de FPS: " + (GameSettings.VSync ? "VSync" : limit));
        frameLimitButton.interactable = !GameSettings.VSync;
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build()
    {
        AddCanvas(gameObject, SortingOrder);
        gameObject.AddComponent<GraphicRaycaster>();

        mainScreen = CreateScreen("Main", "Case Zero", "Desciende por las ruinas de Ephidra");
        CreateButton(mainScreen, "Start", "Jugar", 0, Play);
        CreateButton(mainScreen, "Saves", "Archivos de guardado", 1, () => Show(MenuScreen.SaveSelect));
        CreateButton(mainScreen, "Tutorial", "Cómo jugar", 2, () => Show(MenuScreen.Tutorial));
        CreateButton(mainScreen, "Settings", "Configuración", 3, () => Show(MenuScreen.Settings));
        CreateBottomButton(mainScreen, "Quit", "Salir del juego", QuitGame);
        saveInfo = CreateSideText(mainScreen, 38f);

        BuildSaveScreen();
        BuildClassScreen();
        BuildSettingsScreen();

        pauseScreen = CreateScreen("Pause", "Pausa", "La partida te espera");
        CreateButton(pauseScreen, "Resume", "Continuar", 0, Resume);
        CreateButton(pauseScreen, "Tutorial", "Cómo jugar", 1, () => Show(MenuScreen.Tutorial));
        CreateButton(pauseScreen, "Settings", "Configuración", 2, () => Show(MenuScreen.Settings));
        finishButton = CreateBottomButton(pauseScreen, "Finish", "Terminar run", FinishRun);
        runInfo = CreateSideText(pauseScreen, 38f);

        // Deja sitio debajo para los objetos, y a la derecha para la Obsesión
        float half = MenuLayout.SidePanel.width / 2f;
        runInfo.rectTransform.offsetMin = new Vector2(36f, 220f);
        runInfo.rectTransform.offsetMax = new Vector2(-half - 20f, -36f);
        obsessionInfo = MenuLayout.AddPanelText((RectTransform)runInfo.transform.parent, 25f);
        obsessionInfo.rectTransform.offsetMin = new Vector2(half + 20f, 220f);
        pauseItems = PauseItems.Create(pauseScreen);

        deathScreen = MenuLayout.CreateScreen(transform, "Death", "", "", deathBackground);
        deathGroup = deathScreen.gameObject.AddComponent<CanvasGroup>();
        deathTitle = deathScreen.Find("Title").GetComponent<TextMeshProUGUI>();
        deathSubtitle = deathScreen.Find("Subtitle").GetComponent<TextMeshProUGUI>();
        CreateButton(deathScreen, "Lobby", "Volver al lobby (R)", 0, ReturnToLobby);
        CreateButton(deathScreen, "MainMenu", "Menú principal", 1, ReturnToMainMenu);
        deathInfo = CreateSideText(deathScreen, 42f);

        clueScreen = CreateScreen("ClueSelect", "Elige una pista", "Mejora una estadística hasta el final de la run");
        clueCards = ClueScreen.Create(clueScreen, buttonColor, ChooseClue, RerollClues);

        detailsScreen = CreateScreen("ClassDetails", "", "Ficha del personaje");
        classDetails = ClassDetails.Create(detailsScreen, buttonColor, () => ChooseClass(viewedClass), () => Show(MenuScreen.ClassSelect));

        shopScreen = CreateScreen("Shop", "Vendedor", "Gasta oro para comprar objetos, munición o pistas");
        shop = ShopScreen.Create(shopScreen, buttonColor, Resume);

        controlsScreen = CreateScreen("Controls", "Controles", "Elige qué tecla usa cada acción");
        controls = ControlsScreen.Create(controlsScreen, buttonColor, () => Show(MenuScreen.Settings));

        tutorialScreen = CreateScreen("Tutorial", "Cómo jugar", "Elige un apartado para leerlo");
        tutorial = TutorialScreen.Create(tutorialScreen, buttonColor, () => Show(homeScreen));

        replaceScreen = CreateScreen("ItemReplace", "¿Qué objeto quieres cambiar?", "Tienes los huecos llenos");
        replace = ReplaceScreen.Create(replaceScreen, buttonColor);

        smithScreen = CreateScreen("Smith", "Elige una evolución", "El arma cambia hasta el final de la run");
        smith = SmithScreen.Create(smithScreen, buttonColor, Resume);

        keyClueScreen = CreateScreen("KeyClue", "", "Cambian cómo funcionan tus habilidades");
        keyClues = KeyClueScreen.Create(keyClueScreen, buttonColor, ChooseKeyClue);

        factionScreen = CreateScreen("FactionSelect", "Elige facción", "Su primer jefe te espera al final del piso 2");
        FactionScreen.Build(factionScreen, buttonColor, ChooseFaction, Resume);

        changeScreen = CreateScreen("FactionChange", "¿Sigues contra ellos?", "Seguir contra la misma facción da Obsesión");
        factionChange = FactionChangeScreen.Create(changeScreen, buttonColor, DecideFaction, Resume);
    }

    private void BuildSettingsScreen()
    {
        settingsScreen = CreateScreen("SettingsScreen", "Configuración", "Se guarda para todas las partidas");
        fullscreenButton = CreateButton(settingsScreen, "Fullscreen", "", 0, () =>
        {
            GameSettings.ToggleFullscreen();
            RefreshSettings();
        });
        vSyncButton = CreateButton(settingsScreen, "VSync", "", 1, () =>
        {
            GameSettings.ToggleVSync();
            RefreshSettings();
        });
        frameLimitButton = CreateButton(settingsScreen, "FrameLimit", "", 2, () =>
        {
            GameSettings.NextFrameLimit();
            RefreshSettings();
        });
        CreateButton(settingsScreen, "Controls", "Controles", 3, () => Show(MenuScreen.Controls));
        CreateBottomButton(settingsScreen, "Back", "Volver", () => Show(homeScreen));

        CreateSideText(settingsScreen, 30f).text =
            $"{Highlight("Pantalla completa")}\nEl juego ocupa todo el monitor.\n\n" +
            $"{Highlight("VSync")}\nEvita que la imagen se parta al moverte. El monitor decide los FPS.\n\n" +
            $"{Highlight("Límite de FPS")}\nReduce el calor y el ruido del ordenador. Solo se puede cambiar sin VSync.\n\n" +
            $"{Highlight("Controles")}\nCambia las teclas de cada acción.";
    }

    private void BuildSaveScreen()
    {
        saveScreen = CreateScreen("SaveSelect", "Elige archivo", "Cada uno guarda su propio progreso");

        for (int i = 0; i < saveButtons.Length; i++)
        {
            int slot = i + 1;
            float x = SaveCardSpacing * (i - ((saveButtons.Length - 1) / 2f));
            RectTransform card = CreateRect("Save" + slot, saveScreen);
            Place(card, Center, new Vector2(x, CardY), SaveCardSize);

            // El texto lo pone RefreshSaves cada vez que se abre la pantalla
            saveButtons[i] = AddButton(card, "", 30f, buttonColor, () => ChooseSave(slot));
        }

        CreateBottomButton(saveScreen, "Back", "Volver", () => Show(MenuScreen.Main));
    }

    /*
     * Una tarjeta por cada clase de Resources/Classes. Para añadir un personaje basta
     * con dejar su asset en esa carpeta.
     */
    private void BuildClassScreen()
    {
        classScreen = CreateScreen("ClassSelect", "Elige personaje", "Pulsa uno para ver su ficha");
        Classes = new List<SOPlayerClass>(Resources.LoadAll<SOPlayerClass>(ClassFolder));
        Classes.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        // Centradas, haya las que haya
        float firstX = -ClassCardSpacing * (Classes.Count - 1) / 2f;

        for (int i = 0; i < Classes.Count; i++)
        {
            SOPlayerClass playerClass = Classes[i];
            RectTransform card = CreateRect(playerClass.name, classScreen);
            Place(card, Center, new Vector2(firstX + (ClassCardSpacing * i), CardY), ClassCardSize);
            AddButton(card, GetClassText(playerClass), 27f, buttonColor, () => ViewClass(playerClass));
        }

        CreateBottomButton(classScreen, "Back", "Volver", CloseClassScreen);
    }

    // Los datos salen del asset: si cambian, la tarjeta también
    private static string GetClassText(SOPlayerClass c)
    {
        return $"<size=48>{c.DisplayName}</size>\n\n" +
               $"{c.weaponMelee.weaponName} y {c.weaponRanged.weaponName.ToLower()}\n\n" +
               $"Vida: {c.maxHP}\n" +
               $"Stamina: {c.maxStamina}\n" +
               $"Velocidad: {c.moveSpeed}\n" +
               $"Munición: {c.actualAmmo} / {c.weaponRanged.maxAmmo}\n" +
               $"Focus: {c.active.focusCost} / {c.maxFocus}";
    }

    private RectTransform CreateScreen(string screenName, string title, string subtitle)
    {
        return MenuLayout.CreateScreen(transform, screenName, title, subtitle, menuBackground);
    }

    private Button CreateButton(RectTransform screen, string buttonName, string text, int index, UnityAction onClick)
    {
        return MenuLayout.AddColumnButton(screen, buttonName, text, index, buttonColor, onClick);
    }

    private Button CreateBottomButton(RectTransform screen, string buttonName, string text, UnityAction onClick)
    {
        return MenuLayout.AddBottomButton(screen, buttonName, text, false, buttonColor, onClick);
    }

    // Texto del panel que hay a la derecha de los botones
    private static TextMeshProUGUI CreateSideText(RectTransform screen, float fontSize)
    {
        return MenuLayout.AddPanelText(MenuLayout.AddPanel(screen, MenuLayout.SidePanel), fontSize);
    }

    private static void SetButtonText(Button button, string text)
    {
        button.GetComponentInChildren<TextMeshProUGUI>().text = text;
    }
}
