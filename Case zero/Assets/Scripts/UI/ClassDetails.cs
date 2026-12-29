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

    private static readonly Rect ShortStatsArea = new Rect(-550f, -20f, 500f, 650f);
    private static readonly Rect ShortTextArea = new Rect(335f, -20f, 930f, 650f);
    private static readonly Rect StatsArea = new Rect(-615f, -20f, 370f, 650f);
    private static readonly Rect WeaponsArea = new Rect(-215f, -20f, 370f, 650f);
    private static readonly Rect TextArea = new Rect(410f, -20f, 780f, 650f);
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
        string passive = summary ? c.passive.Description : c.passive.GetDetails(c);
        string active = summary ? c.active.Description : c.active.GetDetails(c);

        return $"{c.Description}\n\n" +
               $"<size=125%><color={TitleColor}>{Texts.Get("sheet.passive", c.passive.DisplayName)}</color></size>\n{passive}\n\n" +
               $"<size=125%><color={ActiveColor}>{Texts.Get("sheet.active", c.active.DisplayName)}</color></size>\n" +
               $"<color={ActiveColor}>{Texts.Get("sheet.activeCost", c.active.focusCost, c.active.cooldown)}</color>\n{active}";
    }

    // Dos textos con las mismas líneas: nombres a la izquierda y valores a la derecha
    private void ShowSummaryStats(SOPlayerClass c)
    {
        Clear(statNames, statValues);
        AddStat(Texts.Get("sheet.meleeWeapon"), c.weaponMelee.DisplayName);
        AddStat(Texts.Get("sheet.rangedWeapon"), c.weaponRanged.DisplayName);
        AddStat("", "");
        AddStat(Texts.Get("sheet.health"), $"{c.maxHP:0.#}");
        AddStat(Texts.Get("sheet.stamina"), $"{c.maxStamina:0.#}");
        AddStat(Texts.Get("sheet.meleeDamage"), $"{c.caCDmg:0.#}");
        AddStat(Texts.Get("sheet.rangedDamage"), $"{c.distDmg:0.#}");
        AddStat(Texts.Get("sheet.speed"), $"{c.moveSpeed:0.#}");
        AddStat(Texts.Get("sheet.ammo"), $"{c.actualAmmo} / {c.weaponRanged.maxAmmo}");
    }

    private void ShowStats(SOPlayerClass c)
    {
        SOProgression progression = SOProgression.Current;
        float growth = progression.statsPerLevel;

        Clear(statNames, statValues);
        AddHeader(statNames, statValues, Texts.Get("sheet.levelOne"));
        AddStat(Texts.Get("sheet.health"), $"{c.maxHP:0.#}");
        AddStat(Texts.Get("sheet.healthRegen"), $"{c.hpRegen:0.#}");
        AddStat(Texts.Get("sheet.stamina"), $"{c.maxStamina:0.#}");
        AddStat(Texts.Get("sheet.staminaRegen"), $"{c.staminaRegen / PlayerStats.StaminaRegenInterval:0.#}");
        AddStat(Texts.Get("sheet.meleeDamage"), $"{c.caCDmg:0.##}");
        AddStat(Texts.Get("sheet.rangedDamage"), $"{c.distDmg:0.##}");
        AddStat(Texts.Get("sheet.critChance"), $"{c.critChance:0.#} %");
        AddStat(Texts.Get("sheet.critDamage"), $"{c.critDamage:0.#} %");
        AddStat(Texts.Get("sheet.speed"), $"{c.moveSpeed:0.#}");
        AddStat(Texts.Get("sheet.maxFocus"), $"{c.maxFocus:0.#}");
        AddStat(Texts.Get("sheet.parryDamage"), $"x{c.parryMultiplier:0.##}");
        AddStat(Texts.Get("sheet.brokenDamage"), $"x{c.stabilityMultiplier:0.##}");

        AddStat("", "");
        AddHeader(statNames, statValues, Texts.Get("sheet.perLevel"));
        AddStat(Texts.Get("sheet.health"), $"+{c.maxHP * growth:0.##}");
        AddStat(Texts.Get("sheet.meleeDamage"), GetDamageStep(c.caCDmg));
        AddStat(Texts.Get("sheet.rangedDamage"), GetDamageStep(c.distDmg));

        // Del primer nivel que sumas al que ya da el máximo
        string GetDamageStep(float damage) => Texts.Get("sheet.damageStep", damage * growth, damage * growth * progression.damageStepGrowth);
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
        AddHeader(weaponNames, weaponValues, melee.DisplayName);
        AddWeapon(Texts.Get("sheet.hitDamage"), GetDamage(melee, c.caCDmg));
        AddWeapon(Texts.Get("sheet.formula"), $"{melee.flatDamage:0.#} + {melee.damagePercent:0.#} %");
        AddWeapon(Texts.Get("sheet.hitsPerSecond"), $"{melee.attackSpeed * c.atkSpeedCaC:0.##}");
        AddWeapon(Texts.Get("sheet.hitStamina"), $"{WeaponHandler.GetMeleeStaminaCost(melee):0.#}");
        AddWeapon(Texts.Get("sheet.reach"), $"{melee.meleeReach * c.caCRange:0.##} m");
        AddWeapon(Texts.Get("sheet.shape"), melee.meleeShape == MeleeShape.Cone ? Texts.Get("sheet.cone", melee.meleeAngle) : Texts.Get("sheet.thrust", melee.meleeWidth));
        AddWeapon(Texts.Get("sheet.stabilityBreak"), $"{melee.stabilityBreak:0.#}");

        AddWeapon("", "");
        AddHeader(weaponNames, weaponValues, ranged.DisplayName);
        AddWeapon(ranged.pellets > 1 ? Texts.Get("sheet.pelletDamage") : Texts.Get("sheet.shotDamage"), GetDamage(ranged, c.distDmg));
        AddWeapon(Texts.Get("sheet.formula"), $"{ranged.flatDamage:0.#} + {ranged.damagePercent:0.#} %");

        if (ranged.pellets > 1)
            AddWeapon(Texts.Get("sheet.pellets"), $"{ranged.pellets}");

        AddWeapon(Texts.Get("sheet.shotsPerSecond"), $"{ranged.attackSpeed * c.atkSpeedDist:0.##}");
        AddWeapon(Texts.Get("sheet.spread"), Texts.Get("sheet.spreadRange", ranged.minSpread, ranged.maxSpread));
        AddWeapon(Texts.Get("sheet.stabilityBreak"), $"{ranged.stabilityBreak:0.#}");
        AddWeapon(Texts.Get("sheet.startAmmo"), $"{c.actualAmmo}");
        AddWeapon(Texts.Get("sheet.maxAmmo"), $"{ranged.maxAmmo}");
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
        MenuLayout.AddBottomButton(screen, "Confirm", Texts.Get("sheet.confirm"), true, buttonColor, onConfirm);
        MenuLayout.AddBottomButton(screen, "Back", Texts.Get("menu.back"), false, buttonColor, onBack);
        CreateCheckbox(screen, buttonColor);
    }

    // Un botón con un cuadro delante, que se rellena cuando está marcado
    private void CreateCheckbox(RectTransform screen, Color buttonColor)
    {
        RectTransform rect = CreateRect("Summary", screen);
        Place(rect, Center, new Vector2(0f, MenuLayout.BottomButtonY), new Vector2(360f, 52f));
        AddButton(rect, Texts.Get("sheet.short"), 26f, buttonColor, ToggleSummary);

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
        AddImage(mark, MenuLayout.AccentColor);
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
}
