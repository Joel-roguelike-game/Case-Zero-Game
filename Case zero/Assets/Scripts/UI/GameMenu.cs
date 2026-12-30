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
 *   su ficha, donde se juega con él, se vuelve atrás o se pasa al siguiente.
 * - Confirmación antes de cerrar el juego.
 * - Elección de la primera facción, en la puerta del lobby, y de seguir o cambiar tras cada jefe.
 * - Elección del Peligro, en el tablón de la sala inicial.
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
    public enum MenuScreen { None, Main, SaveSelect, ClassSelect, Settings, Pause, Death, RunEnd, ClueSelect, ClassDetails, Shop, Controls, Tutorial, ItemReplace, Smith, KeyClue, FactionSelect, FactionChange, QuitConfirm, DangerSelect }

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

    private const float CardY = 60f;

    // PROVISIONAL: arte generado con IA, hasta tener el definitivo
    private const string DeskBackground = "Backgrounds/ResearchDesk";
    private const float DimLight = 0.5f;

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
    private RectTransform quitScreen;
    private FactionChangeScreen factionChange;
    private RectTransform dangerScreen;
    private DangerScreen dangers;

    // En el orden de Classes
    private List<Image> classMedals;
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
    private Button languageButton;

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

    // Menú principal o elección de personaje: a cuál vuelven los archivos y la confirmación de salir
    private MenuScreen returnScreen = MenuScreen.Main;

    // El de la ficha abierta, sin confirmar
    private SOPlayerClass viewedClass;

    // Quién elige pistas y qué hacer al terminar
    private PlayerStats cluePlayer;
    private Action cluesFinished;
    private Action keyClueFinished;

    // Qué hacer con la facción elegida
    private Action<Faction?> factionChosen;

    // Qué hacer con el Peligro elegido
    private Action<int> dangerChosen;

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
        AddCanvas(gameObject, SortingOrder);
        gameObject.AddComponent<GraphicRaycaster>();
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
            case MenuScreen.DangerSelect:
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
            case MenuScreen.QuitConfirm:
                Show(returnScreen);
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

        if (SaveSystem.HasSlot)
            Show(MenuScreen.ClassSelect);
        else
            ShowFrom(MenuScreen.Main, MenuScreen.SaveSelect);
    }

    private void ShowFrom(MenuScreen from, MenuScreen screen)
    {
        returnScreen = from;
        Show(screen);
    }

    private void ChooseSave(int slot)
    {
        if (!SaveSystem.Select(slot))
            return;

        // Si se cambia desde la elección de personaje, vuelve a ella. Abierta desde el lobby, lo recuerda
        if (returnScreen == MenuScreen.ClassSelect)
            Show(MenuScreen.ClassSelect);
        else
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
        classDetails.Open(playerClass, Medals.Get(playerClass));
        Show(MenuScreen.ClassDetails);
    }

    // -1, el anterior; 1, el siguiente. Después del último vuelve al primero, y al revés
    private void StepClass(int step)
    {
        int index = Classes.IndexOf(viewedClass) + step;
        ViewClass(Classes[(index + Classes.Count) % Classes.Count]);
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

    // La abre el tablón. Cerrarla sin elegir deja el Peligro como estaba
    public void OpenDanger(PlayerStats player, Action<int> onChosen)
    {
        dangerChosen = onChosen;
        StopGame();
        dangers.Open(player.pClass, RunManager.Instance.Danger);
        Show(MenuScreen.DangerSelect);
    }

    private void ChooseDanger(int danger)
    {
        Resume();
        dangerChosen(danger);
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
            clueCards.SetClues(Clue.Roll(cluePlayer.level), cluePlayer, Texts.Get("clues.bought"));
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
        string more = left == 0 ? "" : "   " + (left == 1 ? Texts.Get("clues.oneLeft") : Texts.Get("clues.left", left));
        clueCards.SetClues(Clue.Roll(level), cluePlayer, Texts.Get("clues.level", level + 1) + more);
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
        quitScreen.gameObject.SetActive(screen == MenuScreen.QuitConfirm);
        dangerScreen.gameObject.SetActive(screen == MenuScreen.DangerSelect);

        if (screen is MenuScreen.Main or MenuScreen.Pause)
            homeScreen = screen;

        if (screen == MenuScreen.Main)
        {
            saveInfo.text = SaveSystem.HasSlot
                ? $"{Highlight(Texts.Get("saves.slot", SaveSystem.CurrentSlot))}     {GetSaveText(SaveSystem.Current, "     ")}"
                : $"{Highlight(Texts.Get("main.noSave"))}     {Texts.Get("main.noSaveText")}";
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

            for (int i = 0; i < classMedals.Count; i++)
                Medals.Show(classMedals[i], Medals.Get(Classes[i]));

            SelectFirstButton(classScreen);
        }
        else if (screen == MenuScreen.ClassDetails)
            SelectFirstButton(detailsScreen);
        else if (screen == MenuScreen.Shop)
            SelectFirstButton(shopScreen);
        else if (screen == MenuScreen.QuitConfirm)
            SelectFirstButton(quitScreen);
        else if (screen == MenuScreen.FactionSelect)
            SelectFirstButton(factionScreen);
        else if (screen == MenuScreen.DangerSelect)
            SelectFirstButton(dangerScreen);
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
            SetButtonText(finishButton, InRun ? Texts.Get("menu.finishRun") : Texts.Get("menu.mainMenu"));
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
            return (Texts.Get("end.death"), Texts.Get("end.deathSubtitle"));

        bool complete = RunManager.Instance != null && RunManager.Instance.IsRunComplete;
        return complete ? (Texts.Get("end.complete"), Texts.Get("end.completeSubtitle")) : (Texts.Get("end.finished"), Texts.Get("end.finishedSubtitle"));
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
            string text = Texts.Get("saves.empty");

            if (!readable)
                text = Texts.Get("saves.damaged");
            else if (SaveSystem.Exists(slot))
                text = GetSaveText(data, "\n");

            // Uno dañado no se puede elegir: al guardar se perdería lo que tenga
            saveButtons[i].interactable = readable;
            SetButtonText(saveButtons[i], $"<size=48>{Texts.Get("saves.slot", slot)}</size>\n\n{text}");
        }
    }

    private static string GetSaveText(SaveData data, string separator)
    {
        return $"{Texts.Get("saves.time", RunManager.FormatTime(data.playTime))}{separator}{Texts.Get("run.knowledge", data.knowledge)}";
    }

    // =========================
    // CONFIGURACIÓN
    // =========================

    private void RefreshSettings()
    {
        string yes = Texts.Get("settings.yes");
        string no = Texts.Get("settings.no");
        SetButtonText(fullscreenButton, Texts.Get("settings.fullscreen", GameSettings.Fullscreen ? yes : no));
        SetButtonText(vSyncButton, Texts.Get("settings.vSync", GameSettings.VSync ? yes : no));
        SetButtonText(languageButton, Texts.Get("settings.language", Texts.LanguageName));

        // Con VSync los FPS los marca el monitor
        string limit = GameSettings.FrameLimit < 0 ? no : GameSettings.FrameLimit.ToString();
        SetButtonText(frameLimitButton, Texts.Get("settings.frameLimit", GameSettings.VSync ? "VSync" : limit));
        frameLimitButton.interactable = !GameSettings.VSync;
    }

    /*
     * Los textos fijos de las pantallas se escriben al construirlas. En vez de recorrerlos uno a
     * uno, se tiran todas y se hacen de nuevo en el otro idioma. Lo que el menú recuerda, como a
     * qué pantalla vuelve, está en sus campos y no se pierde.
     */
    private void ChangeLanguage()
    {
        GameSettings.NextLanguage();

        // Destroy espera al final del frame: apagadas, no se ven ni reciben clics
        foreach (Transform screen in transform)
        {
            screen.gameObject.SetActive(false);
            Destroy(screen.gameObject);
        }

        Build();
        Show(MenuScreen.Settings);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(languageButton.gameObject);
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build()
    {
        mainScreen = CreateScreen("Main", Texts.Get("main.title"), Texts.Get("main.subtitle"));
        CreateButton(mainScreen, "Start", Texts.Get("main.play"), 0, Play);
        CreateButton(mainScreen, "Saves", Texts.Get("main.saves"), 1, () => ShowFrom(MenuScreen.Main, MenuScreen.SaveSelect));
        CreateButton(mainScreen, "Tutorial", Texts.Get("menu.tutorial"), 2, () => Show(MenuScreen.Tutorial));
        CreateButton(mainScreen, "Settings", Texts.Get("menu.settings"), 3, () => Show(MenuScreen.Settings));
        CreateBottomButton(mainScreen, "Quit", Texts.Get("main.quit"), () => ShowFrom(MenuScreen.Main, MenuScreen.QuitConfirm));
        MenuLayout.AddBackground(mainScreen, DeskBackground);

        // Una franja junto a Salir, y no el panel de los demás menús: taparía la mesa
        const float infoWidth = 1060f;
        RectTransform info = MenuLayout.AddPanel(mainScreen, new Rect(MenuLayout.HalfWidth - (infoWidth / 2f), MenuLayout.BottomButtonY, infoWidth, MenuLayout.ButtonSize.y));
        RectTransform infoText = CreateRect("SaveInfo", info);
        Stretch(infoText);
        infoText.offsetMin = new Vector2(24f, 0f);
        infoText.offsetMax = new Vector2(-24f, 0f);
        saveInfo = AddText(infoText, 30f, TextAlignmentOptions.Center);
        FitInOneLine(saveInfo, 30f);

        BuildSaveScreen();
        BuildClassScreen();
        BuildSettingsScreen();

        // Cancelar, el primero: pulsar Intro sin querer no cierra el juego
        quitScreen = CreateScreen("QuitConfirm", Texts.Get("quit.title"), "");
        Button cancel = CreateBottomButton(quitScreen, "Cancel", Texts.Get("sheet.cancel"), () => Show(returnScreen));
        AddKey(cancel.transform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), Texts.Get("key.escape"));
        MenuLayout.AddBottomButton(quitScreen, "Quit", Texts.Get("quit.confirm"), true, buttonColor, QuitGame);
        RectTransform question = CreateRect("Question", quitScreen);
        Place(question, Center, Vector2.zero, new Vector2(1400f, 120f));
        AddText(question, 52f, TextAlignmentOptions.Center).text = Texts.Get("quit.text");

        pauseScreen = CreateScreen("Pause", Texts.Get("pause.title"), Texts.Get("pause.subtitle"));
        CreateButton(pauseScreen, "Resume", Texts.Get("pause.resume"), 0, Resume);
        CreateButton(pauseScreen, "Tutorial", Texts.Get("menu.tutorial"), 1, () => Show(MenuScreen.Tutorial));
        CreateButton(pauseScreen, "Settings", Texts.Get("menu.settings"), 2, () => Show(MenuScreen.Settings));
        finishButton = CreateBottomButton(pauseScreen, "Finish", Texts.Get("menu.finishRun"), FinishRun);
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
        CreateButton(deathScreen, "Lobby", Texts.Get("end.lobby"), 0, ReturnToLobby);
        CreateButton(deathScreen, "MainMenu", Texts.Get("menu.mainMenu"), 1, ReturnToMainMenu);
        deathInfo = CreateSideText(deathScreen, 42f);

        clueScreen = CreateScreen("ClueSelect", Texts.Get("clues.title"), Texts.Get("clues.subtitle"));
        clueCards = ClueScreen.Create(clueScreen, buttonColor, ChooseClue, RerollClues);

        detailsScreen = CreateScreen("ClassDetails", "", "");
        MenuLayout.AddBackground(detailsScreen, DeskBackground, DimLight);
        classDetails = ClassDetails.Create(detailsScreen, buttonColor, () => ChooseClass(viewedClass), () => Show(MenuScreen.ClassSelect), StepClass);

        shopScreen = CreateScreen("Shop", Texts.Get("shop.title"), Texts.Get("shop.subtitle"));
        shop = ShopScreen.Create(shopScreen, buttonColor, Resume);

        controlsScreen = CreateScreen("Controls", Texts.Get("menu.controls"), Texts.Get("controls.subtitle"));
        controls = ControlsScreen.Create(controlsScreen, buttonColor, () => Show(MenuScreen.Settings));

        tutorialScreen = CreateScreen("Tutorial", Texts.Get("menu.tutorial"), Texts.Get("tutorial.subtitle"));
        tutorial = TutorialScreen.Create(tutorialScreen, buttonColor, () => Show(homeScreen));

        replaceScreen = CreateScreen("ItemReplace", Texts.Get("replace.title"), Texts.Get("replace.subtitle"));
        replace = ReplaceScreen.Create(replaceScreen, buttonColor);

        smithScreen = CreateScreen("Smith", Texts.Get("smith.title"), Texts.Get("smith.subtitle"));
        smith = SmithScreen.Create(smithScreen, buttonColor, Resume);

        keyClueScreen = CreateScreen("KeyClue", "", Texts.Get("keyClues.subtitle"));
        keyClues = KeyClueScreen.Create(keyClueScreen, buttonColor, ChooseKeyClue);

        factionScreen = CreateScreen("FactionSelect", Texts.Get("faction.title"), Texts.Get("faction.subtitle"));
        FactionScreen.Build(factionScreen, buttonColor, ChooseFaction, Resume);

        changeScreen = CreateScreen("FactionChange", Texts.Get("obsessionChoice.title"), Texts.Get("obsessionChoice.subtitle"));
        factionChange = FactionChangeScreen.Create(changeScreen, buttonColor, DecideFaction, Resume);

        dangerScreen = CreateScreen("DangerSelect", Texts.Get("danger.screen"), Texts.Get("danger.subtitle"));
        dangers = DangerScreen.Create(dangerScreen, buttonColor, ChooseDanger, Resume);
    }

    private void BuildSettingsScreen()
    {
        settingsScreen = CreateScreen("SettingsScreen", Texts.Get("menu.settings"), Texts.Get("settings.subtitle"));
        MenuLayout.AddBackground(settingsScreen, DeskBackground, DimLight);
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
        languageButton = CreateButton(settingsScreen, "Language", "", 3, ChangeLanguage);
        CreateButton(settingsScreen, "Controls", Texts.Get("menu.controls"), 4, () => Show(MenuScreen.Controls));
        CreateBottomButton(settingsScreen, "Back", Texts.Get("menu.back"), () => Show(homeScreen));

        CreateSideText(settingsScreen, 30f).text =
            string.Join("\n\n", Help("fullscreen"), Help("vSync"), Help("frameLimit"), Help("language"), Help("controls"));

        static string Help(string option) => $"{Highlight(Texts.Get($"settings.{option}.title"))}\n{Texts.Get($"settings.{option}.help")}";
    }

    private void BuildSaveScreen()
    {
        saveScreen = CreateScreen("SaveSelect", Texts.Get("saves.title"), Texts.Get("saves.subtitle"));

        for (int i = 0; i < saveButtons.Length; i++)
        {
            int slot = i + 1;
            float x = SaveCardSpacing * (i - ((saveButtons.Length - 1) / 2f));
            RectTransform card = CreateRect("Save" + slot, saveScreen);
            Place(card, Center, new Vector2(x, CardY), SaveCardSize);

            // El texto lo pone RefreshSaves cada vez que se abre la pantalla
            saveButtons[i] = AddButton(card, "", 30f, buttonColor, () => ChooseSave(slot));
        }

        CreateBottomButton(saveScreen, "Back", Texts.Get("menu.back"), () => Show(returnScreen));
    }

    /*
     * Las clases de Resources/Classes. Para añadir un personaje basta con dejar su asset en esa
     * carpeta: ocupa el primer hueco desconocido. El orden lo da menuOrder.
     */
    private void BuildClassScreen()
    {
        classScreen = CreateScreen("ClassSelect", Texts.Get("classes.title"), Texts.Get("classes.subtitle"));
        MenuLayout.AddBackground(classScreen, DeskBackground, DimLight);
        Classes = new List<SOPlayerClass>(Resources.LoadAll<SOPlayerClass>(ClassFolder));
        Classes.Sort((a, b) => a.menuOrder != b.menuOrder ? a.menuOrder.CompareTo(b.menuOrder) : string.CompareOrdinal(a.name, b.name));

        classMedals = ClassSelectScreen.Build(classScreen, Classes, buttonColor, ViewClass, CloseClassScreen,
            () => ShowFrom(MenuScreen.ClassSelect, MenuScreen.SaveSelect), () => ShowFrom(MenuScreen.ClassSelect, MenuScreen.QuitConfirm));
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
