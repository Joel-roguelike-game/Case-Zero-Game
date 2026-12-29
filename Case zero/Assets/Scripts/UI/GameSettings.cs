using UnityEngine;

/*
 * GameSettings
 *
 * Configuración básica. Se guarda en PlayerPrefs y se recupera al abrir el juego.
 */
public static class GameSettings
{
    private const string FullscreenKey = "Settings.Fullscreen";
    private const string VSyncKey = "Settings.VSync";
    private const string FrameLimitKey = "Settings.FrameLimit";
    private const string ClassSummaryKey = "Settings.ClassSummary";
    private const string LanguageKey = "Settings.Language";

    // -1: sin límite
    private static readonly int[] frameLimits = { -1, 60, 120, 144 };

    public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
    public static bool VSync => PlayerPrefs.GetInt(VSyncKey, QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
    public static int FrameLimit => PlayerPrefs.GetInt(FrameLimitKey, -1);

    public static Language Language => (Language)PlayerPrefs.GetInt(LanguageKey, (int)Language.Spanish);

    // Versión corta de la ficha de personaje. Se cambia en la propia ficha
    public static bool ClassSummary => PlayerPrefs.GetInt(ClassSummaryKey, 0) == 1;

    /*
     * Recupera la configuración guardada al abrir el juego.
     * Unity ya recuerda por su cuenta la pantalla completa.
     */
    public static void Load()
    {
#if UNITY_EDITOR
        // En el editor, el cambio de VSync podría quedarse en los ajustes del proyecto
        int projectVSync = QualitySettings.vSyncCount;

        void Restore()
        {
            QualitySettings.vSyncCount = projectVSync;
            Application.quitting -= Restore;
        }

        Application.quitting += Restore;
#endif

        Apply();
    }

    private static void Apply()
    {
        QualitySettings.vSyncCount = VSync ? 1 : 0;

        // Unity ignora este límite mientras VSync está activo
        Application.targetFrameRate = FrameLimit;
    }

    public static void ToggleFullscreen()
    {
        bool fullscreen = !Fullscreen;
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        PlayerPrefs.Save();

        if (fullscreen)
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        else
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
    }

    public static void ToggleVSync()
    {
        PlayerPrefs.SetInt(VSyncKey, VSync ? 0 : 1);
        PlayerPrefs.Save();
        Apply();
    }

    // Pasa al siguiente y hace que todos los textos se vuelvan a leer
    public static void NextLanguage()
    {
        int count = System.Enum.GetValues(typeof(Language)).Length;
        PlayerPrefs.SetInt(LanguageKey, ((int)Language + 1) % count);
        PlayerPrefs.Save();
        Texts.Reload();
    }

    public static void ToggleClassSummary()
    {
        PlayerPrefs.SetInt(ClassSummaryKey, ClassSummary ? 0 : 1);
        PlayerPrefs.Save();
    }

    public static void NextFrameLimit()
    {
        int next = (System.Array.IndexOf(frameLimits, FrameLimit) + 1) % frameLimits.Length;
        PlayerPrefs.SetInt(FrameLimitKey, frameLimits[next]);
        PlayerPrefs.Save();
        Apply();
    }
}
