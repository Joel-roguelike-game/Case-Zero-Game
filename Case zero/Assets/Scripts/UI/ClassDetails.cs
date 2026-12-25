using TMPro;
using UnityEngine;
using UnityEngine.Events;
using static UIBuilder;

/*
 * ClassDetails
 *
 * Ficha de un personaje antes de confirmarlo: descripción, pasiva, activa y estadísticas
 * base. GameMenu la abre y la cierra. Todo sale de los assets de la clase y de sus
 * habilidades.
 */
public class ClassDetails : MonoBehaviour
{
    private const string PassiveColor = "#FFD27F";
    private const string ActiveColor = "#9FD3FF";
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // A 1920 x 1080. En 4:3 se ven unos 830 a cada lado del centro
    private static readonly Rect StatsArea = new Rect(-500f, 10f, 500f, 620f);
    private static readonly Rect TextArea = new Rect(265f, 10f, 930f, 620f);

    private TextMeshProUGUI title;
    private TextMeshProUGUI statNames;
    private TextMeshProUGUI statValues;
    private TextMeshProUGUI abilities;

    // screen ya tiene el fondo y el título
    public static ClassDetails Create(RectTransform screen, Color buttonColor, UnityAction onConfirm, UnityAction onBack)
    {
        ClassDetails details = screen.gameObject.AddComponent<ClassDetails>();
        details.Build(screen, buttonColor, onConfirm, onBack);
        return details;
    }

    public void Open(SOPlayerClass c)
    {
        title.text = c.DisplayName;

        // Dos textos con las mismas líneas: nombres a la izquierda y valores a la derecha
        statNames.text = "Arma melee\nArma a distancia\n\nVida\nEnergía\nDaño cuerpo a cuerpo\nDaño a distancia\n" +
                         "Probabilidad de crítico\nDaño crítico\nVelocidad\nMunición\nFocus máximo";
        statValues.text = $"{c.weaponMelee.weaponName}\n{c.weaponRanged.weaponName}\n\n{c.maxHP:0.#}\n{c.maxStamina:0.#}\n" +
                          $"{c.caCDmg:0.#}\n{c.distDmg:0.#}\n{c.critChance:0.#} %\n{c.critDamage:0.#} %\n{c.moveSpeed:0.#}\n" +
                          $"{c.actualAmmo} / {c.weaponRanged.maxAmmo}\n{c.maxFocus:0.#}";

        abilities.text =
            $"{c.description}\n\n" +
            $"<size=125%><color={PassiveColor}>Pasiva: {c.passive.abilityName}</color></size>\n{c.passive.description}\n\n" +
            $"<size=125%><color={ActiveColor}>Activa: {c.active.abilityName}</color></size>\n" +
            $"<color={ActiveColor}>{c.active.focusCost:0.#} de focus, {c.active.cooldown:0.#} s de cooldown</color>\n{c.active.description}";
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color buttonColor, UnityAction onConfirm, UnityAction onBack)
    {
        title = screen.Find("Title").GetComponent<TextMeshProUGUI>();
        title.rectTransform.anchoredPosition = new Vector2(0f, 420f);

        statNames = AddArea(screen, "StatNames", StatsArea, 30f, TextAlignmentOptions.TopLeft);
        statValues = AddArea(screen, "StatValues", StatsArea, 30f, TextAlignmentOptions.TopRight);

        // Si una descripción es larga, la letra encoge hasta que cabe
        abilities = AddArea(screen, "Abilities", TextArea, 28f, TextAlignmentOptions.TopLeft);
        abilities.enableAutoSizing = true;
        abilities.fontSizeMin = 18f;
        abilities.fontSizeMax = 28f;

        // Confirmar, el primero: es el que queda seleccionado para el teclado
        CreateButton(screen, "Confirm", "Confirmar", -260f, buttonColor, onConfirm);
        CreateButton(screen, "Back", "Volver", 260f, buttonColor, onBack);
    }

    private static TextMeshProUGUI AddArea(RectTransform screen, string areaName, Rect area, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(areaName, screen);
        Place(rect, Center, area.position, area.size);
        return AddText(rect, fontSize, alignment);
    }

    private static void CreateButton(RectTransform screen, string buttonName, string text, float x, Color color, UnityAction onClick)
    {
        RectTransform rect = CreateRect(buttonName, screen);
        Place(rect, Center, new Vector2(x, -410f), new Vector2(460f, 75f));
        AddButton(rect, text, 32f, color, onClick);
    }
}
