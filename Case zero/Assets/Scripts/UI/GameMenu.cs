using System.Collections;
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
 * - Menú principal: empezar la run, abrir la configuración o cerrar el juego.
 * - Configuración.
 * - Pausa (Escape): continuar o salir al menú principal.
 * - Muerte: reiniciar o volver al menú principal.
 *
 * Se muestran sobre la escena de juego, en pausa. El menú se crea solo al abrir el
 * juego y se conserva al recargar la escena, que es como se reinicia la run.
 */
public class GameMenu : MonoBehaviour
{
    public enum MenuScreen { None, Main, Settings, Pause, Death }

    public static GameMenu Instance { get; private set; }

    public MenuScreen Current { get; private set; }

    // La pantalla de muerte solo responde cuando ha terminado de aparecer
    public bool DeathReady { get; private set; }

    [Header("Death")]
    public float deathFadeTime = 1.2f;

    [Header("Colors")]
    public Color menuBackground = new Color(0.05f, 0.05f, 0.07f, 1f);
    public Color pauseBackground = new Color(0.05f, 0.05f, 0.07f, 0.8f);
    public Color deathBackground = new Color(0.08f, 0f, 0f, 0.85f);
    public Color buttonColor = new Color(0.2f, 0.2f, 0.26f);

    private const int SortingOrder = 100;
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 ButtonSize = new Vector2(480f, 70f);

    private RectTransform mainScreen;
    private RectTransform settingsScreen;
    private RectTransform pauseScreen;
    private RectTransform deathScreen;
    private CanvasGroup deathGroup;

    private Button fullscreenButton;
    private Button vSyncButton;
    private Button frameLimitButton;

    // Jugador de la escena actual: cambia en cada recarga
    private PlayerInputController playerInput;

    // Evita una segunda recarga si se pulsa otro botón mientras tanto
    private bool reloading;

    // Qué hacer cuando termine de recargarse la escena
    private bool openMenuAfterLoad;
    private SOPlayerClass classAfterLoad;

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
        if (reloading)
            return;

        if (playerInput != null && playerInput.inputActions.Ui.InGameMenu.WasPressedThisFrame())
            OnMenuKey();
        else if (Current == MenuScreen.Death && DeathReady &&
                 Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            Restart();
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

            case MenuScreen.Settings:
                Show(MenuScreen.Main);
                break;
        }
    }

    // =========================
    // PASO ENTRE PANTALLAS
    // =========================

    private void OpenMainMenu()
    {
        Time.timeScale = 0f;
        SetPlayerInput(false);
        Show(MenuScreen.Main);
    }

    private void StartRun()
    {
        Time.timeScale = 1f;
        SetPlayerInput(true);
        Show(MenuScreen.None);
    }

    private void Pause()
    {
        // La cámara lenta usa tiempo real: al terminar quitaría la pausa
        if (SlowMotionController.Instance != null)
            SlowMotionController.Instance.Cancel();

        Time.timeScale = 0f;
        SetPlayerInput(false);
        Show(MenuScreen.Pause);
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
     * Nueva run con la misma clase. Recargar la escena deja todo lo demás a cero.
     */
    private void Restart()
    {
        PlayerStats player = FindFirstObjectByType<PlayerStats>();
        classAfterLoad = player != null ? player.pClass : null;
        openMenuAfterLoad = false;
        ReloadScene();
    }

    private void ReturnToMainMenu()
    {
        classAfterLoad = null;
        openMenuAfterLoad = true;
        ReloadScene();
    }

    private void ReloadScene()
    {
        if (reloading)
            return;

        reloading = true;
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

        PlayerStats player = FindFirstObjectByType<PlayerStats>();

        if (player != null && classAfterLoad != null && player.pClass != classAfterLoad)
            player.LoadClass(classAfterLoad);

        classAfterLoad = null;

        if (openMenuAfterLoad)
            OpenMainMenu();
        else
            StartRun();

        openMenuAfterLoad = false;
    }

    private void OnPlayerDeath(PlayerStats player)
    {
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
        settingsScreen.gameObject.SetActive(screen == MenuScreen.Settings);
        pauseScreen.gameObject.SetActive(screen == MenuScreen.Pause);
        deathScreen.gameObject.SetActive(screen == MenuScreen.Death);

        if (screen == MenuScreen.Main)
            SelectFirstButton(mainScreen);
        else if (screen == MenuScreen.Pause)
            SelectFirstButton(pauseScreen);
        else if (screen == MenuScreen.Settings)
        {
            RefreshSettings();
            SelectFirstButton(settingsScreen);
        }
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

        mainScreen = CreateScreen("Main", "Case Zero", menuBackground);
        CreateButton(mainScreen, "Start", "Empezar run", 20f, StartRun);
        CreateButton(mainScreen, "Settings", "Configuración", -70f, () => Show(MenuScreen.Settings));
        CreateButton(mainScreen, "Quit", "Salir del juego", -160f, QuitGame);

        settingsScreen = CreateScreen("SettingsScreen", "Configuración", menuBackground);
        fullscreenButton = CreateButton(settingsScreen, "Fullscreen", "", 80f, () =>
        {
            GameSettings.ToggleFullscreen();
            RefreshSettings();
        });
        vSyncButton = CreateButton(settingsScreen, "VSync", "", -10f, () =>
        {
            GameSettings.ToggleVSync();
            RefreshSettings();
        });
        frameLimitButton = CreateButton(settingsScreen, "FrameLimit", "", -100f, () =>
        {
            GameSettings.NextFrameLimit();
            RefreshSettings();
        });
        CreateButton(settingsScreen, "Back", "Volver", -220f, () => Show(MenuScreen.Main));

        pauseScreen = CreateScreen("Pause", "Pausa", pauseBackground);
        CreateButton(pauseScreen, "Resume", "Continuar", 20f, Resume);
        CreateButton(pauseScreen, "MainMenu", "Salir", -70f, ReturnToMainMenu);

        deathScreen = CreateScreen("Death", "Has muerto", deathBackground);
        deathGroup = deathScreen.gameObject.AddComponent<CanvasGroup>();
        CreateButton(deathScreen, "Restart", "Reiniciar (R)", 20f, Restart);
        CreateButton(deathScreen, "MainMenu", "Menú principal", -70f, ReturnToMainMenu);
    }

    /*
     * Pantalla con fondo y título. El fondo recibe los clics para que no lleguen a lo de detrás.
     */
    private RectTransform CreateScreen(string screenName, string title, Color background)
    {
        RectTransform screen = CreateRect(screenName, transform);
        Stretch(screen);
        AddImage(screen, background).raycastTarget = true;

        RectTransform label = CreateRect("Title", screen);
        Place(label, Center, new Vector2(0f, 230f), new Vector2(1000f, 130f));
        AddText(label, 96f, TextAlignmentOptions.Center).text = title;

        return screen;
    }

    private Button CreateButton(RectTransform screen, string buttonName, string text, float y, UnityAction onClick)
    {
        RectTransform rect = CreateRect(buttonName, screen);
        Place(rect, Center, new Vector2(0f, y), ButtonSize);

        // El color de la imagen se multiplica por el del estado del botón
        Image image = AddImage(rect, Color.white);
        image.raycastTarget = true;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        ColorBlock colors = button.colors;
        colors.normalColor = buttonColor;
        colors.highlightedColor = buttonColor * 1.6f;
        colors.selectedColor = buttonColor * 1.6f;
        colors.pressedColor = buttonColor * 0.7f;
        colors.disabledColor = buttonColor * 0.5f;
        button.colors = colors;

        RectTransform label = CreateRect("Text", rect);
        Stretch(label);
        AddText(label, 32f, TextAlignmentOptions.Center).text = text;

        return button;
    }

    private static void SetButtonText(Button button, string text)
    {
        button.GetComponentInChildren<TextMeshProUGUI>().text = text;
    }
}
