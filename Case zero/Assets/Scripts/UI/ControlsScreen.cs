using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ControlsScreen
 *
 * Pantalla para cambiar las teclas. Al pulsar una acción espera la tecla nueva y se la da a
 * ControlBindings, que la guarda. GameMenu la abre y la cierra.
 */
public class ControlsScreen : MonoBehaviour
{
    private const int Rows = 6;
    private const float RowSpacing = 85f;
    private const float FirstRowY = 260f;
    private const float ColumnX = 410f;
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 LabelSize = new Vector2(370f, 65f);
    private static readonly Vector2 KeySize = new Vector2(340f, 65f);

    // Mientras espera una tecla. GameMenu no hace caso a Escape durante ese tiempo
    public bool IsListening { get; private set; }

    private readonly TextMeshProUGUI[] keyTexts = new TextMeshProUGUI[Rows * 2];
    private RectTransform listenPanel;
    private TextMeshProUGUI listenText;
    private GameObject pressedButton;
    private GameControl control;
    private int startFrame;
    private bool finished;

    // screen ya tiene el fondo y el título
    public static ControlsScreen Create(RectTransform screen, Color buttonColor, UnityAction onBack)
    {
        ControlsScreen controls = screen.gameObject.AddComponent<ControlsScreen>();
        controls.Build(screen, buttonColor, onBack);
        return controls;
    }

    private void OnEnable()
    {
        // Al crearla, los textos aún no existen
        if (listenPanel != null)
            Refresh();
    }

    private void OnDisable()
    {
        if (IsListening)
            StopListening();
    }

    private void Update()
    {
        // El clic o la tecla que ha pulsado el botón no cuenta como respuesta
        if (!IsListening || Time.frameCount == startFrame)
            return;

        // El aviso se quita un frame más tarde: así tapa los botones y se queda la pulsación
        if (finished)
        {
            StopListening();
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            finished = true;
            return;
        }

        string path = ControlBindings.ReadPressedPath();

        if (path == null)
            return;

        ControlBindings.Set(control, path);
        Refresh();
        finished = true;
    }

    private void Listen(GameControl changed, GameObject button)
    {
        control = changed;
        pressedButton = button;
        startFrame = Time.frameCount;
        finished = false;
        IsListening = true;
        listenText.text = $"Pulsa la tecla o el botón para\n<size=150%>{ControlBindings.GetLabel(changed)}</size>\n\n<size=70%>Escape para cancelar</size>";
        listenPanel.gameObject.SetActive(true);

        // Con un botón seleccionado, Enter o Espacio lo volverían a pulsar
        EventSystem.current.SetSelectedGameObject(null);
    }

    private void StopListening()
    {
        IsListening = false;
        listenPanel.gameObject.SetActive(false);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(pressedButton);
    }

    private void Refresh()
    {
        for (int i = 0; i < keyTexts.Length; i++)
            keyTexts[i].text = ControlBindings.GetKeyName((GameControl)i);
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color buttonColor, UnityAction onBack)
    {
        ((RectTransform)screen.Find("Title")).anchoredPosition = new Vector2(0f, 420f);

        for (int i = 0; i < keyTexts.Length; i++)
        {
            GameControl rowControl = (GameControl)i;
            float x = i < Rows ? -ColumnX : ColumnX;
            float y = FirstRowY - (RowSpacing * (i % Rows));

            RectTransform label = CreateRect(rowControl + "Label", screen);
            Place(label, Center, new Vector2(x - 180f, y), LabelSize);
            AddText(label, 30f, TextAlignmentOptions.Left).text = ControlBindings.GetLabel(rowControl);

            RectTransform key = CreateRect(rowControl + "Key", screen);
            Place(key, Center, new Vector2(x + 190f, y), KeySize);
            Button button = AddButton(key, "", 30f, buttonColor, () => Listen(rowControl, key.gameObject));
            keyTexts[i] = button.GetComponentInChildren<TextMeshProUGUI>();
        }

        RectTransform help = CreateRect("Help", screen);
        Place(help, Center, new Vector2(0f, -265f), new Vector2(1500f, 90f));
        AddText(help, 26f, TextAlignmentOptions.Center).text =
            "Pulsa una tecla de la lista para cambiarla. Si la nueva ya se usa en otra acción, se intercambian.\nEscape siempre abre y cierra el menú.";

        RectTransform back = CreateRect("Back", screen);
        Place(back, Center, new Vector2(-260f, -410f), new Vector2(460f, 75f));
        AddButton(back, "Volver", 32f, buttonColor, onBack);

        RectTransform reset = CreateRect("Reset", screen);
        Place(reset, Center, new Vector2(260f, -410f), new Vector2(460f, 75f));
        AddButton(reset, "Restablecer", 32f, buttonColor, () =>
        {
            ControlBindings.Reset();
            Refresh();
        });

        // El último: tapa todo lo demás y recibe los clics
        listenPanel = CreateRect("Listen", screen);
        Stretch(listenPanel);
        AddImage(listenPanel, new Color(0f, 0f, 0f, 0.9f)).raycastTarget = true;
        RectTransform message = CreateRect("Text", listenPanel);
        Stretch(message);
        listenText = AddText(message, 44f, TextAlignmentOptions.Center);
        listenPanel.gameObject.SetActive(false);
    }
}
