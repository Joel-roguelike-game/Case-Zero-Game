using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIBuilder;

/*
 * KeyClueScreen
 *
 * Panel de las pistas clave: las 4 de la pasiva a la izquierda y las 4 de la activa a la
 * derecha. Se ven todas, para planear la run, pero solo se puede elegir la siguiente de cada
 * lado. Los textos los escribe cada habilidad (GetUpgrades). GameMenu la abre y la cierra.
 *
 * Como en ClueScreen, los botones no responden al aparecer: el jugador puede venir disparando.
 * Al abrirse no hay ninguno seleccionado, para que no parezca que uno ya está elegido.
 */
public class KeyClueScreen : MonoBehaviour
{
    private class Row
    {
        public Button button;
        public TextMeshProUGUI text;
    }

    private const float ReadyDelay = 0.5f;

    // Elecciones de una run: al terminar los pisos 1, 3, 5 y 7
    private const int ChoicesPerRun = 4;

    // A 1920 x 1080. En 4:3 se ven unos 830 a cada lado del centro
    private const float ColumnX = 410f;
    private const float FirstRowY = 235f;
    private const float RowSpacing = 158f;
    private static readonly Vector2 RowSize = new Vector2(790f, 145f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private const string PassiveColor = "#FFD27F";
    private const string ActiveColor = "#9FD3FF";
    private const string ObtainedColor = "#8FE39A";
    private const string LockedColor = "#A0A0A8";
    private static readonly Color ObtainedBackground = new Color(0.1f, 0.26f, 0.14f);
    private static readonly Color AvailableBackground = new Color(0.27f, 0.25f, 0.44f);

    private readonly Row[] passiveRows = new Row[PlayerStats.KeyCluesPerAbility];
    private readonly Row[] activeRows = new Row[PlayerStats.KeyCluesPerAbility];

    // Los que se pueden pulsar esta vez
    private readonly List<Button> available = new();

    private TextMeshProUGUI title;
    private TextMeshProUGUI passiveHeader;
    private TextMeshProUGUI activeHeader;
    private TextMeshProUGUI info;
    private Color lockedBackground;
    private Action<bool> onChosen;
    private float readyAt;
    private bool ready;

    // screen ya tiene el fondo y el título. onChosen recibe true si se elige la activa
    public static KeyClueScreen Create(RectTransform screen, Color buttonColor, Action<bool> onChosen)
    {
        KeyClueScreen keyClueScreen = screen.gameObject.AddComponent<KeyClueScreen>();
        keyClueScreen.onChosen = onChosen;
        keyClueScreen.Build(screen, buttonColor);
        return keyClueScreen;
    }

    public void Open(PlayerStats player)
    {
        title.text = $"Pistas clave: {player.pClass.DisplayName}";
        passiveHeader.text = $"<color={PassiveColor}>Pasiva: {player.classPassive.abilityName}</color>";
        activeHeader.text = $"<color={ActiveColor}>Activa: {player.classActive.abilityName}</color>";
        info.text = $"Elige la siguiente mejora de una de las dos   ({player.PassiveUpgrades + player.ActiveUpgrades + 1} de {ChoicesPerRun})";

        available.Clear();
        Fill(passiveRows, player.classPassive.GetUpgrades(), player.PassiveUpgrades);
        Fill(activeRows, player.classActive.GetUpgrades(), player.ActiveUpgrades);

        ready = false;
        readyAt = Time.unscaledTime + ReadyDelay;
    }

    // El juego está en pausa: solo avanza el tiempo sin escalar
    private void Update()
    {
        if (ready || Time.unscaledTime < readyAt)
            return;

        ready = true;

        foreach (Button button in available)
            button.interactable = true;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // Para poder elegir también con el teclado: la primera tecla de dirección selecciona una
    // mejora, y desde ahí se mueve la interfaz. Va en LateUpdate para que esa misma pulsación
    // no mueva también la selección
    private void LateUpdate()
    {
        if (!ready || available.Count == 0 || EventSystem.current == null)
            return;

        if (EventSystem.current.currentSelectedGameObject == null && IsDirectionPressed())
            EventSystem.current.SetSelectedGameObject(available[0].gameObject);
    }

    private static bool IsDirectionPressed()
    {
        Keyboard keyboard = Keyboard.current;

        return keyboard != null &&
            (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame ||
            keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
            keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame ||
            keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame);
    }

    // obtained: cuántas tiene ya. La siguiente es la única que se puede elegir
    private void Fill(Row[] rows, string[] upgrades, int obtained)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            string effect = upgrades[i] ?? "Por diseñar.";
            rows[i].button.interactable = false;

            if (i < obtained)
                SetRow(rows[i], $"<color={ObtainedColor}>{i + 1}   Conseguida</color>", effect, ObtainedBackground);
            else if (i == obtained && upgrades[i] != null)
            {
                SetRow(rows[i], $"<color=white>{i + 1}   Disponible</color>", effect, AvailableBackground);
                available.Add(rows[i].button);
            }
            else
                SetRow(rows[i], $"{i + 1}   Bloqueada", effect, lockedBackground);
        }
    }

    private static void SetRow(Row row, string state, string effect, Color background)
    {
        bool isLocked = state.EndsWith("Bloqueada");
        row.text.text = isLocked ? $"<color={LockedColor}>{state}\n{effect}</color>" : $"{state}\n{effect}";

        // Apagado se ve igual que encendido: el color ya dice cuál se puede elegir
        ColorBlock colors = row.button.colors;
        colors.normalColor = background;
        colors.disabledColor = background;
        colors.highlightedColor = background * 1.6f;
        colors.selectedColor = background * 1.6f;
        colors.pressedColor = background * 0.7f;
        row.button.colors = colors;
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color buttonColor)
    {
        lockedBackground = buttonColor * 0.5f;
        lockedBackground.a = 1f;

        title = screen.Find("Title").GetComponent<TextMeshProUGUI>();
        Place(title.rectTransform, Center, new Vector2(0f, 440f), new Vector2(1600f, 100f));
        title.fontSize = 68f;

        passiveHeader = AddLine(screen, "PassiveHeader", new Vector2(-ColumnX, 340f), RowSize.x, 34f);
        activeHeader = AddLine(screen, "ActiveHeader", new Vector2(ColumnX, 340f), RowSize.x, 34f);
        info = AddLine(screen, "Info", new Vector2(0f, -390f), 1600f, 32f);

        for (int i = 0; i < PlayerStats.KeyCluesPerAbility; i++)
        {
            passiveRows[i] = BuildRow(screen, "Passive" + (i + 1), new Vector2(-ColumnX, FirstRowY - (RowSpacing * i)), buttonColor, false);
            activeRows[i] = BuildRow(screen, "Active" + (i + 1), new Vector2(ColumnX, FirstRowY - (RowSpacing * i)), buttonColor, true);
        }
    }

    private Row BuildRow(RectTransform screen, string rowName, Vector2 position, Color buttonColor, bool active)
    {
        RectTransform rect = CreateRect(rowName, screen);
        Place(rect, Center, position, RowSize);

        Row row = new Row { button = AddButton(rect, "", 26f, buttonColor, () => onChosen(active)) };
        row.text = row.button.GetComponentInChildren<TextMeshProUGUI>();
        row.text.alignment = TextAlignmentOptions.Left;
        row.text.rectTransform.offsetMin = new Vector2(20f, 8f);
        row.text.rectTransform.offsetMax = new Vector2(-20f, -8f);

        // Si un texto es largo, la letra encoge hasta que cabe
        row.text.enableAutoSizing = true;
        row.text.fontSizeMin = 16f;
        row.text.fontSizeMax = 26f;
        return row;
    }

    private static TextMeshProUGUI AddLine(RectTransform screen, string lineName, Vector2 position, float width, float fontSize)
    {
        RectTransform rect = CreateRect(lineName, screen);
        Place(rect, Center, position, new Vector2(width, 50f));
        return AddText(rect, fontSize, TextAlignmentOptions.Center);
    }
}
