using TMPro;
using UnityEngine;
using UnityEngine.Events;
using static UIBuilder;

/*
 * ClassDetails
 *
 * Ficha de un personaje antes de confirmarlo. GameMenu la abre y la cierra. Una casilla
 * elige entre dos versiones, y se recuerda (GameSettings):
 * - Completa: todas las estadísticas, las dos armas y los números de cada habilidad, que
 *   escriben GetDetails de la pasiva y de la activa.
 * - Resumida: lo principal y una descripción corta.
 */
public class ClassDetails : MonoBehaviour
{
    private const string TitleColor = "#FFD27F";
    private const string ActiveColor = "#9FD3FF";
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // A 1920 x 1080. En 4:3 se ven unos 830 a cada lado del centro
    private static readonly Rect ShortStatsArea = new Rect(-500f, 10f, 500f, 620f);
    private static readonly Rect ShortTextArea = new Rect(265f, 10f, 930f, 620f);
    private static readonly Rect StatsArea = new Rect(-640f, 10f, 370f, 620f);
    private static readonly Rect WeaponsArea = new Rect(-230f, 10f, 370f, 620f);
    private static readonly Rect TextArea = new Rect(395f, 10f, 810f, 620f);
    private const float ShortFontSize = 30f;
    private const float StatsFontSize = 23f;

    private TextMeshProUGUI title;
    private TextMeshProUGUI statNames;
    private TextMeshProUGUI statValues;
    private TextMeshProUGUI weaponNames;
    private TextMeshProUGUI weaponValues;
    private TextMeshProUGUI abilities;
    private GameObject checkMark;
    private SOPlayerClass shown;

    // screen ya tiene el fondo y el título
    public static ClassDetails Create(RectTransform screen, Color buttonColor, UnityAction onConfirm, UnityAction onBack)
    {
        ClassDetails details = screen.gameObject.AddComponent<ClassDetails>();
        details.Build(screen, buttonColor, onConfirm, onBack);
        return details;
    }

    public void Open(SOPlayerClass c)
    {
        shown = c;
        title.text = c.DisplayName;
        Refresh();
    }

    private void ToggleSummary()
    {
        GameSettings.ToggleClassSummary();
        Refresh();
    }

    private void Refresh()
    {
        bool summary = GameSettings.ClassSummary;
        checkMark.SetActive(summary);
        weaponNames.gameObject.SetActive(!summary);
        weaponValues.gameObject.SetActive(!summary);

        SetArea(statNames, summary ? ShortStatsArea : StatsArea, summary ? ShortFontSize : StatsFontSize);
        SetArea(statValues, summary ? ShortStatsArea : StatsArea, summary ? ShortFontSize : StatsFontSize);
        SetArea(abilities, summary ? ShortTextArea : TextArea, abilities.fontSize);
        abilities.text = GetAbilities(shown, summary);

        if (summary)
        {
            ShowSummaryStats(shown);
            return;
        }

        ShowStats(shown);
        ShowWeapons(shown);
    }

    // =========================
    // TEXTOS
    // =========================

    private static string GetAbilities(SOPlayerClass c, bool summary)
    {
        string passive = summary ? c.passive.description : c.passive.GetDetails(c);
        string active = summary ? c.active.description : c.active.GetDetails(c);

        return $"{c.description}\n\n" +
               $"<size=125%><color={TitleColor}>Pasiva: {c.passive.abilityName}</color></size>\n{passive}\n\n" +
               $"<size=125%><color={ActiveColor}>Activa: {c.active.abilityName}</color></size>\n" +
               $"<color={ActiveColor}>{c.active.focusCost:0.#} de focus, {c.active.cooldown:0.#} s de cooldown</color>\n{active}";
    }

    // Dos textos con las mismas líneas: nombres a la izquierda y valores a la derecha
    private void ShowSummaryStats(SOPlayerClass c)
    {
        Clear(statNames, statValues);
        AddStat("Arma melee", c.weaponMelee.weaponName);
        AddStat("Arma a distancia", c.weaponRanged.weaponName);
        AddStat("", "");
        AddStat("Vida", $"{c.maxHP:0.#}");
        AddStat("Energía", $"{c.maxStamina:0.#}");
        AddStat("Daño cuerpo a cuerpo", $"{c.caCDmg:0.#}");
        AddStat("Daño a distancia", $"{c.distDmg:0.#}");
        AddStat("Velocidad", $"{c.moveSpeed:0.#}");
        AddStat("Munición", $"{c.actualAmmo} / {c.weaponRanged.maxAmmo}");
    }

    private void ShowStats(SOPlayerClass c)
    {
        SOProgression progression = SOProgression.Current;
        float growth = progression.statsPerLevel;

        Clear(statNames, statValues);
        AddHeader(statNames, statValues, "Estadísticas a nivel 1");
        AddStat("Vida", $"{c.maxHP:0.#}");
        AddStat("Vida por segundo", $"{c.hpRegen:0.#}");
        AddStat("Energía", $"{c.maxStamina:0.#}");
        AddStat("Energía por segundo", $"{c.staminaRegen / PlayerStats.StaminaRegenInterval:0.#}");
        AddStat("Daño cuerpo a cuerpo", $"{c.caCDmg:0.##}");
        AddStat("Daño a distancia", $"{c.distDmg:0.##}");
        AddStat("Probabilidad de crítico", $"{c.critChance:0.#} %");
        AddStat("Daño crítico", $"{c.critDamage:0.#} %");
        AddStat("Velocidad", $"{c.moveSpeed:0.#}");
        AddStat("Focus máximo", $"{c.maxFocus:0.#}");
        AddStat("Daño tras un parry", $"x{c.parryMultiplier:0.##}");
        AddStat("Daño con estabilidad rota", $"x{c.stabilityMultiplier:0.##}");

        AddStat("", "");
        AddHeader(statNames, statValues, "Suma por nivel");
        AddStat("Vida", $"+{c.maxHP * growth:0.##}");
        AddStat("Daño cuerpo a cuerpo", GetDamageStep(c.caCDmg));
        AddStat("Daño a distancia", GetDamageStep(c.distDmg));

        // Del primer nivel que sumas al que ya da el máximo
        string GetDamageStep(float damage) => $"+{damage * growth:0.##} a +{damage * growth * progression.damageStepGrowth:0.##}";
    }

    /*
     * Los valores del arma en manos de este personaje: el daño y la cadencia ya cuentan sus
     * estadísticas.
     */
    private void ShowWeapons(SOPlayerClass c)
    {
        SOWeapon melee = c.weaponMelee;
        SOWeapon ranged = c.weaponRanged;

        Clear(weaponNames, weaponValues);
        AddHeader(weaponNames, weaponValues, melee.weaponName);
        AddWeapon("Daño por golpe", GetDamage(melee, c.caCDmg));
        AddWeapon("Cálculo", $"{melee.flatDamage:0.#} + {melee.damagePercent:0.#} %");
        AddWeapon("Golpes por segundo", $"{melee.attackSpeed * c.atkSpeedCaC:0.##}");
        AddWeapon("Energía por golpe", $"{WeaponHandler.GetMeleeStaminaCost(melee):0.#}");
        AddWeapon("Alcance", $"{melee.meleeReach * c.caCRange:0.##} m");
        AddWeapon("Forma", melee.meleeShape == MeleeShape.Cone ? $"Cono de {melee.meleeAngle:0.#}°" : $"Estocada de {melee.meleeWidth:0.#} m");
        AddWeapon("Rotura de estabilidad", $"{melee.stabilityBreak:0.#}");

        AddWeapon("", "");
        AddHeader(weaponNames, weaponValues, ranged.weaponName);
        AddWeapon(ranged.pellets > 1 ? "Daño por perdigón" : "Daño por disparo", GetDamage(ranged, c.distDmg));
        AddWeapon("Cálculo", $"{ranged.flatDamage:0.#} + {ranged.damagePercent:0.#} %");

        if (ranged.pellets > 1)
            AddWeapon("Perdigones", $"{ranged.pellets}");

        AddWeapon("Disparos por segundo", $"{ranged.attackSpeed * c.atkSpeedDist:0.##}");
        AddWeapon("Apertura", $"{ranged.minSpread:0.#}° a {ranged.maxSpread:0.#}°");
        AddWeapon("Rotura de estabilidad", $"{ranged.stabilityBreak:0.#}");
        AddWeapon("Munición inicial", $"{c.actualAmmo}");
        AddWeapon("Munición máxima", $"{ranged.maxAmmo}");
    }

    private static string GetDamage(SOWeapon weapon, float classDamage) =>
        $"{weapon.flatDamage + (classDamage * weapon.damagePercent / 100f):0.#}";

    private void AddStat(string label, string value) => AddLine(statNames, statValues, label, value);

    private void AddWeapon(string label, string value) => AddLine(weaponNames, weaponValues, label, value);

    private static void AddHeader(TextMeshProUGUI names, TextMeshProUGUI values, string header) =>
        AddLine(names, values, $"<color={TitleColor}>{header}</color>", "");

    private static void AddLine(TextMeshProUGUI names, TextMeshProUGUI values, string label, string value)
    {
        names.text += label + "\n";
        values.text += value + "\n";
    }

    private static void Clear(TextMeshProUGUI names, TextMeshProUGUI values)
    {
        names.text = "";
        values.text = "";
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color buttonColor, UnityAction onConfirm, UnityAction onBack)
    {
        title = screen.Find("Title").GetComponent<TextMeshProUGUI>();
        title.rectTransform.anchoredPosition = new Vector2(0f, 420f);

        // Refresh coloca las estadísticas y las habilidades según la versión
        statNames = AddArea(screen, "StatNames", TextAlignmentOptions.TopLeft);
        statValues = AddArea(screen, "StatValues", TextAlignmentOptions.TopRight);
        weaponNames = AddArea(screen, "WeaponNames", TextAlignmentOptions.TopLeft);
        weaponValues = AddArea(screen, "WeaponValues", TextAlignmentOptions.TopRight);
        SetArea(weaponNames, WeaponsArea, StatsFontSize);
        SetArea(weaponValues, WeaponsArea, StatsFontSize);

        // Si una descripción es larga, la letra encoge hasta que cabe
        abilities = AddArea(screen, "Abilities", TextAlignmentOptions.TopLeft);
        abilities.enableAutoSizing = true;
        abilities.fontSizeMin = 16f;
        abilities.fontSizeMax = 28f;

        // Confirmar, el primero: es el que queda seleccionado para el teclado
        CreateButton(screen, "Confirm", "Confirmar", 260f, buttonColor, onConfirm);
        CreateButton(screen, "Back", "Volver", -260f, buttonColor, onBack);
        CreateCheckbox(screen, buttonColor);
    }

    // Un botón con un cuadro delante, que se rellena cuando está marcado
    private void CreateCheckbox(RectTransform screen, Color buttonColor)
    {
        RectTransform rect = CreateRect("Summary", screen);
        Place(rect, Center, new Vector2(0f, -338f), new Vector2(360f, 48f));
        AddButton(rect, "Versión resumida", 26f, buttonColor, ToggleSummary);

        // El texto, a la derecha del cuadro
        ((RectTransform)rect.Find("Text")).offsetMin = new Vector2(50f, 0f);

        Vector2 middleLeft = new Vector2(0f, 0.5f);
        RectTransform box = CreateRect("Box", rect);
        Place(box, middleLeft, new Vector2(14f, 0f), new Vector2(30f, 30f));
        AddImage(box, Color.white);

        RectTransform inside = CreateRect("Inside", box);
        Place(inside, Center, Vector2.zero, new Vector2(24f, 24f));
        AddImage(inside, new Color(0.05f, 0.05f, 0.07f));

        RectTransform mark = CreateRect("Mark", box);
        Place(mark, Center, Vector2.zero, new Vector2(16f, 16f));
        AddImage(mark, new Color(1f, 0.82f, 0.5f));
        checkMark = mark.gameObject;
    }

    private static TextMeshProUGUI AddArea(RectTransform screen, string areaName, TextAlignmentOptions alignment)
    {
        return AddText(CreateRect(areaName, screen), StatsFontSize, alignment);
    }

    private static void SetArea(TextMeshProUGUI text, Rect area, float fontSize)
    {
        Place(text.rectTransform, Center, area.position, area.size);
        text.fontSize = fontSize;
    }

    private static void CreateButton(RectTransform screen, string buttonName, string text, float x, Color color, UnityAction onClick)
    {
        RectTransform rect = CreateRect(buttonName, screen);
        Place(rect, Center, new Vector2(x, -410f), new Vector2(460f, 75f));
        AddButton(rect, text, 32f, color, onClick);
    }
}
