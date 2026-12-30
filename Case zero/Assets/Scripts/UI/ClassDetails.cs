using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIBuilder;

/*
 * ClassDetails
 *
 * Ficha de un personaje antes de jugar con él, según el boceto de Joel. GameMenu la abre y la
 * cierra. A la izquierda, la pasiva y la activa, cada una con sus 4 pistas clave. A la derecha,
 * las marcas, que dicen al señalarlas de qué son, y las estadísticas. Las flechas de los lados, las del teclado y A y D pasan al
 * personaje anterior o al siguiente.
 * Un botón elige entre dos versiones, y se recuerda (GameSettings):
 * - Extendida: todas las estadísticas, las dos armas y los números de cada habilidad, que
 *   escriben GetDetails de la pasiva y de la activa.
 * - Resumida: lo principal y una descripción corta.
 */
public class ClassDetails : MonoBehaviour
{
    private const string TitleColor = "#FFD27F";
    private static readonly Color PassiveColor = new Color32(255, 210, 127, 255);
    private static readonly Color ActiveColor = new Color32(159, 211, 255, 255);
    private static readonly Color SlotColor = new Color(0.05f, 0.05f, 0.07f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

    // Medidas de los recuadros desde el centro. Más estrecho que los demás menús: las flechas
    // van a los lados, y en 4:3 solo se ven unos 830
    private const float HalfWidth = 750f;
    private const float Bottom = -362f;
    private const float Gap = 14f;
    private const float LeftWidth = 802f;
    private const float RightWidth = (HalfWidth * 2f) - LeftWidth - Gap;
    private const float AbilityHeight = (MenuLayout.Top - Bottom - Gap) / 2f;
    private const float MarksHeight = 142f;
    private const float StatsHeight = MenuLayout.Top - Bottom - Gap - MarksHeight;
    private const float Padding = 18f;

    private const float ArrowX = 790f;
    private const float ToggleWidth = 306f;
    private const float ShortFontSize = 30f;
    private const float StatsFontSize = 20f;

    // Las estadísticas ocupan el ancho entero en la versión resumida. En la otra, dejan sitio a
    // las armas
    private const float InnerWidth = RightWidth - (Padding * 2f);
    private const float StatsWidth = 336f;
    private const float WeaponsWidth = InnerWidth - StatsWidth - 20f;

    private TextMeshProUGUI title;
    private TextMeshProUGUI description;
    private AbilityBox passiveBox;
    private AbilityBox activeBox;
    private MarkSlot[] marks;
    private Tooltip tooltip;
    private TextMeshProUGUI statNames;
    private TextMeshProUGUI statValues;
    private TextMeshProUGUI weaponNames;
    private TextMeshProUGUI weaponValues;
    private TextMeshProUGUI toggleText;
    private Button play;
    private UnityAction<int> onStep;
    private SOPlayerClass shown;

    // screen ya tiene el fondo y el título. onStep recibe -1 para el anterior y 1 para el siguiente
    public static ClassDetails Create(RectTransform screen, Color buttonColor, UnityAction onPlay, UnityAction onCancel, UnityAction<int> onStep)
    {
        ClassDetails details = screen.gameObject.AddComponent<ClassDetails>();
        details.onStep = onStep;
        details.Build(screen, buttonColor, onPlay, onCancel);
        return details;
    }

    public void Open(SOPlayerClass c, Medal medal)
    {
        shown = c;
        title.text = c.DisplayName;
        description.text = c.Description;

        // Por ahora solo la del descenso completo. Las de las facciones se ven vacías
        for (int i = 0; i < marks.Length; i++)
            marks[i].Show(i == 0 ? medal : null);

        Refresh();
    }

    // Solo corre con la pantalla abierta
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
                onStep(-1);
            else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
                onStep(1);
        }

        if (Mouse.current == null)
            return;

        Vector2 mouse = Mouse.current.position.ReadValue();
        passiveBox.PointAt(mouse);
        activeBox.PointAt(mouse);

        MarkSlot pointed = System.Array.Find(marks, mark => mark.Contains(mouse));
        tooltip.Show(pointed?.Rect, pointed?.Source);
    }

    // Vuelve a dejar Jugar seleccionado: Intro siempre hace lo que dice su dibujo
    private void ToggleSummary()
    {
        GameSettings.ToggleClassSummary();
        Refresh();
        play.Select();
    }

    private void Refresh()
    {
        SOPlayerClass c = shown;
        bool summary = GameSettings.ClassSummary;

        // Dice a cuál se cambia al pulsarlo
        toggleText.text = Texts.Get(summary ? "sheet.toFull" : "sheet.toShort");
        passiveBox.Show(Texts.Get("sheet.passive", c.passive.DisplayName), "",
            summary ? c.passive.Description : c.passive.GetDetails(c), c.passive.GetUpgrades());
        activeBox.Show(Texts.Get("sheet.active", c.active.DisplayName), Texts.Get("sheet.activeCost", c.active.focusCost, c.active.cooldown),
            summary ? c.active.Description : c.active.GetDetails(c), c.active.GetUpgrades());

        weaponNames.gameObject.SetActive(!summary);
        weaponValues.gameObject.SetActive(!summary);
        SetStatsSize(statNames, summary);
        SetStatsSize(statValues, summary);

        if (summary)
        {
            ShowSummaryStats(c);
            return;
        }

        ShowStats(c);
        ShowWeapons(c);
    }

    private static void SetStatsSize(TextMeshProUGUI text, bool summary)
    {
        text.fontSize = summary ? ShortFontSize : StatsFontSize;
        text.rectTransform.sizeDelta = new Vector2(summary ? InnerWidth : StatsWidth, StatsHeight - (Padding * 2f));
    }

    // =========================
    // ESTADÍSTICAS
    // =========================

    // Dos textos con las mismas líneas: nombres a la izquierda y valores a la derecha
    private void ShowSummaryStats(SOPlayerClass c)
    {
        Clear(statNames, statValues);
        AddHeader(statNames, statValues, Texts.Get("sheet.levelOne"));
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

    private void Build(RectTransform screen, Color buttonColor, UnityAction onPlay, UnityAction onCancel)
    {
        title = screen.Find("Title").GetComponent<TextMeshProUGUI>();

        // Algunas descripciones ocupan varias líneas
        description = screen.Find("Subtitle").GetComponent<TextMeshProUGUI>();
        const float width = 900f;
        description.rectTransform.sizeDelta = new Vector2(width, 90f);
        description.rectTransform.anchoredPosition = new Vector2(MenuLayout.HalfWidth - (width / 2f), description.rectTransform.anchoredPosition.y);
        SetAutoSize(description, 16f, 27f);

        const float rightX = -HalfWidth + LeftWidth + Gap;
        passiveBox = new AbilityBox(AddBox(screen, "Passive", -HalfWidth, MenuLayout.Top, LeftWidth, AbilityHeight), PassiveColor);
        activeBox = new AbilityBox(AddBox(screen, "Active", -HalfWidth, MenuLayout.Top - AbilityHeight - Gap, LeftWidth, AbilityHeight), ActiveColor);
        BuildMarks(AddBox(screen, "Marks", rightX, MenuLayout.Top, RightWidth, MarksHeight));
        BuildStats(AddBox(screen, "Stats", rightX, MenuLayout.Top - MarksHeight - Gap, RightWidth, StatsHeight));
        BuildButtons(screen, buttonColor, onPlay, onCancel);

        // El último: se dibuja encima de todo
        tooltip = new Tooltip(screen);
    }

    private void BuildMarks(RectTransform box)
    {
        AddInside(box, "Header", Padding, 8f, InnerWidth, 34f, 24f, TextAlignmentOptions.Left).text = $"<color={TitleColor}>{Texts.Get("sheet.marks")}</color>";

        // La del descenso completo y una por facción
        marks = new MarkSlot[FactionInfo.Count + 1];
        const float slotGap = 8f;
        float width = (InnerWidth - (slotGap * (marks.Length - 1))) / marks.Length;

        for (int i = 0; i < marks.Length; i++)
        {
            string source = i == 0 ? Texts.Get("sheet.runMark") : Texts.Get("sheet.factionMark", FactionInfo.GetName((Faction)(i - 1)));
            marks[i] = new MarkSlot(box, Padding + ((width + slotGap) * i), 46f, new Vector2(width, 80f), source);
        }
    }

    private void BuildStats(RectTransform box)
    {
        const float height = StatsHeight - (Padding * 2f);
        const float weaponsX = Padding + InnerWidth - WeaponsWidth;
        statNames = AddInside(box, "StatNames", Padding, Padding, StatsWidth, height, StatsFontSize, TextAlignmentOptions.TopLeft);
        statValues = AddInside(box, "StatValues", Padding, Padding, StatsWidth, height, StatsFontSize, TextAlignmentOptions.TopRight);
        weaponNames = AddInside(box, "WeaponNames", weaponsX, Padding, WeaponsWidth, height, StatsFontSize, TextAlignmentOptions.TopLeft);
        weaponValues = AddInside(box, "WeaponValues", weaponsX, Padding, WeaponsWidth, height, StatsFontSize, TextAlignmentOptions.TopRight);

        // Nombres y valores son textos distintos: si uno saltara de línea, dejarían de coincidir
        foreach (TextMeshProUGUI text in new[] { statNames, statValues, weaponNames, weaponValues })
            text.textWrappingMode = TextWrappingModes.NoWrap;
    }

    /*
     * Las teclas izquierda y derecha cambian de personaje: por eso el teclado va de un botón a
     * otro con arriba y abajo, y las flechas de los lados quedan fuera de ese recorrido.
     */
    private void BuildButtons(RectTransform screen, Color buttonColor, UnityAction onPlay, UnityAction onCancel)
    {
        const float sideWidth = HalfWidth - (ToggleWidth / 2f) - Gap;
        const float sideX = HalfWidth - (sideWidth / 2f);

        // Jugar, el primero: es el que queda seleccionado para el teclado
        play = AddBottomButton("Play", Texts.Get("sheet.play"), sideX, sideWidth, onPlay);
        Button toggle = AddBottomButton("Summary", "", 0f, ToggleWidth, ToggleSummary);
        Button cancel = AddBottomButton("Cancel", Texts.Get("sheet.cancel"), -sideX, sideWidth, onCancel);
        toggleText = toggle.GetComponentInChildren<TextMeshProUGUI>();
        toggleText.fontSize = 26f;

        Vector2 middleRight = new Vector2(1f, 0.5f);
        AddKey(play.transform, middleRight, new Vector2(-16f, 0f), "");
        AddKey(cancel.transform, middleRight, new Vector2(-16f, 0f), Texts.Get("key.escape"));

        SetNavigation(play, cancel, toggle);
        SetNavigation(toggle, play, cancel);
        SetNavigation(cancel, toggle, play);

        AddArrow("Previous", "A", -1);
        AddArrow("Next", "D", 1);

        Button AddBottomButton(string buttonName, string text, float x, float width, UnityAction onClick)
        {
            Button button = MenuLayout.AddBottomButton(screen, buttonName, text, true, buttonColor, onClick);
            Place((RectTransform)button.transform, Center, new Vector2(x, MenuLayout.BottomButtonY), new Vector2(width, MenuLayout.ButtonSize.y));
            return button;
        }

        void AddArrow(string arrowName, string key, int step)
        {
            RectTransform rect = CreateRect(arrowName, screen);
            Place(rect, Center, new Vector2(ArrowX * step, (MenuLayout.Top + Bottom) / 2f), new Vector2(50f, 150f));
            AddButton(rect, "", 20f, buttonColor, () => onStep(step)).navigation = new Navigation { mode = Navigation.Mode.None };

            // El dibujo apunta hacia arriba
            RectTransform arrow = CreateRect("Arrow", rect);
            Place(arrow, Center, new Vector2(0f, 24f), new Vector2(24f, 24f));
            arrow.localRotation = Quaternion.Euler(0f, 0f, -90f * step);
            AddImage(arrow, MenuLayout.AccentColor).sprite = GetArrowSprite();
            AddKey(rect, Center, new Vector2(0f, -36f), key);
        }
    }

    private static void SetNavigation(Button button, Button up, Button down)
    {
        button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };
    }

    // left y top son su esquina de arriba a la izquierda, desde el centro de la pantalla
    private static RectTransform AddBox(RectTransform screen, string boxName, float left, float top, float width, float height)
    {
        RectTransform box = MenuLayout.AddPanel(screen, new Rect(left + (width / 2f), top - (height / 2f), width, height));
        box.name = boxName;
        return box;
    }

    // left y top, desde la esquina de arriba a la izquierda del recuadro
    private static TextMeshProUGUI AddInside(RectTransform box, string textName, float left, float top, float width, float height, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(textName, box);
        Place(rect, TopLeft, new Vector2(left, -top), new Vector2(width, height));
        return AddText(rect, fontSize, alignment);
    }

    // Si el texto es largo, la letra encoge hasta que cabe
    private static void SetAutoSize(TextMeshProUGUI text, float min, float max)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = min;
        text.fontSizeMax = max;
    }

    /*
     * Recuadro de una habilidad: nombre, línea, texto y sus 4 pistas clave abajo a la derecha.
     * Con el ratón sobre una pista, el texto cambia por lo que hace.
     */
    private class AbilityBox
    {
        private const float Inner = LeftWidth - (Padding * 2f);
        private const float SlotSize = 36f;
        private const float SlotGap = 8f;
        private const float TextTop = 58f;
        private const float TextBottom = SlotSize + 20f;

        private readonly TextMeshProUGUI header;
        private readonly TextMeshProUGUI cost;
        private readonly TextMeshProUGUI body;
        private readonly RectTransform[] slots = new RectTransform[PlayerStats.KeyCluesPerAbility];
        private readonly Image[] borders = new Image[PlayerStats.KeyCluesPerAbility];
        private readonly Color color;
        private string text;
        private string[] upgrades;
        private int pointed = -1;

        public AbilityBox(RectTransform box, Color color)
        {
            this.color = color;
            header = AddInside(box, "Header", Padding, 8f, Inner * 0.62f, 38f, 28f, TextAlignmentOptions.Left);
            header.color = color;
            FitInOneLine(header, 28f);
            cost = AddInside(box, "Cost", Padding + (Inner * 0.64f), 8f, Inner * 0.36f, 38f, 21f, TextAlignmentOptions.Right);
            cost.color = color;
            FitInOneLine(cost, 21f);

            RectTransform line = CreateRect("Line", box);
            Place(line, TopLeft, new Vector2(Padding, -49f), new Vector2(Inner, 2f));
            AddImage(line, MenuLayout.LineColor);

            body = AddInside(box, "Body", Padding, TextTop, Inner, AbilityHeight - TextTop - TextBottom, 24f, TextAlignmentOptions.TopLeft);
            SetAutoSize(body, 13f, 24f);

            for (int i = 0; i < slots.Length; i++)
            {
                RectTransform slot = CreateRect("KeyClue" + (i + 1), box);
                float x = -Padding - ((SlotSize + SlotGap) * (slots.Length - 1 - i));
                Place(slot, new Vector2(1f, 0f), new Vector2(x, 12f), Vector2.one * SlotSize);
                SetRounded(AddImage(slot, SlotColor));
                borders[i] = AddBorder(slot);
                slots[i] = slot;

                RectTransform number = CreateRect("Number", slot);
                Stretch(number);
                AddText(number, 20f, TextAlignmentOptions.Center).text = GetRoman(i + 1);
            }
        }

        public void Show(string name, string costText, string bodyText, string[] upgradeTexts)
        {
            header.text = name;
            cost.text = costText;
            text = bodyText;
            upgrades = upgradeTexts;
            Refresh();
        }

        public void PointAt(Vector2 mouse)
        {
            int index = System.Array.FindIndex(slots, slot => RectTransformUtility.RectangleContainsScreenPoint(slot, mouse));

            if (index == pointed)
                return;

            pointed = index;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < borders.Length; i++)
                borders[i].color = i == pointed ? color : MenuLayout.LineColor;

            body.text = pointed < 0 ? text
                : $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{Texts.Get("sheet.upgrade", GetRoman(pointed + 1))}</color>\n{upgrades[pointed]}";
        }
    }

    // Del 1 al 4
    private static string GetRoman(int number) => number == 4 ? "IV" : ObsessionInfo.GetRoman(number);

    // Hueco de una marca: la medalla con el borde de su color, o vacío. Source dice quién la da
    private class MarkSlot
    {
        private readonly Image border;
        private readonly Image icon;

        public RectTransform Rect { get; }
        public string Source { get; }

        public MarkSlot(RectTransform box, float left, float top, Vector2 size, string source)
        {
            Source = source;
            RectTransform slot = CreateRect("Mark", box);
            Rect = slot;
            Place(slot, TopLeft, new Vector2(left, -top), size);
            SetRounded(AddImage(slot, SlotColor));
            border = AddBorder(slot);

            // Su tamaño exacto: 30 x 22 píxeles
            icon = Medals.AddIcon(slot, Center, Vector2.zero, new Vector2(30f, 22f) * PixelSize);
        }

        public bool Contains(Vector2 mouse) => RectTransformUtility.RectangleContainsScreenPoint(Rect, mouse);

        public void Show(Medal? medal)
        {
            icon.enabled = medal != null;
            border.color = medal != null ? Medals.GetColor(medal.Value) : MenuLayout.LineColor;

            if (medal != null)
                icon.sprite = Medals.GetSprite(medal.Value);
        }
    }

    // Cartel pequeño debajo de lo que señala el ratón, tan ancho como su texto
    private class Tooltip
    {
        private const float Height = 42f;
        private const float Margin = 16f;

        private readonly RectTransform screen;
        private readonly RectTransform rect;
        private readonly TextMeshProUGUI label;

        public Tooltip(RectTransform screen)
        {
            this.screen = screen;
            rect = CreateRect("Tooltip", screen);
            SetRounded(AddImage(rect, SlotColor));
            AddBorder(rect).color = MenuLayout.AccentColor;

            RectTransform text = CreateRect("Text", rect);
            Stretch(text);
            label = AddText(text, 21f, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            rect.gameObject.SetActive(false);
        }

        // Con target a null se esconde
        public void Show(RectTransform target, string text)
        {
            rect.gameObject.SetActive(target != null);

            if (target == null)
                return;

            label.text = text;
            float width = label.GetPreferredValues(text).x + (Margin * 2f);
            Vector2 below = screen.InverseTransformPoint(target.TransformPoint(new Vector3(target.rect.center.x, target.rect.yMin)));

            // Sin salirse por la derecha
            float x = Mathf.Min(below.x, HalfWidth - (width / 2f));
            Place(rect, Center, new Vector2(x, below.y - (Height / 2f) - 6f), new Vector2(width, Height));
        }
    }
}
