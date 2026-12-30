using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UIBuilder;

/*
 * TutorialScreen
 *
 * "Cómo jugar": una lista de apartados a la izquierda y el texto del elegido a la derecha.
 * GameMenu la abre desde el menú principal y desde la pausa.
 *
 * Los textos se escriben al abrirlos: así llevan las teclas que use el jugador y los valores
 * del juego. Un apartado nuevo es una línea más en sections y sus textos en Tutorial.txt.
 */
public class TutorialScreen : MonoBehaviour
{
    private const string TitleColor = "#FFD27F";
    private const string KeyColor = "#9FD3FF";
    private const float ButtonSpacing = 80f;
    private const float FirstButtonY = 272f;
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 ButtonSize = new Vector2(430f, 66f);

    private static readonly Rect TextArea = new Rect(230f, -20f, 1140f, 650f);

    private static readonly (string titleKey, Func<string> getText)[] sections =
    {
        ("tutorial.controls", GetControls),
        ("tutorial.combat", GetCombat),
        ("tutorial.defense", GetDefense),
        ("tutorial.skills", GetSkills),
        ("tutorial.supplies", GetSupplies),
        ("tutorial.run", GetRun),
        ("tutorial.progress", GetProgress),
        ("tutorial.items", GetItems)
    };

    private readonly TextMeshProUGUI[] buttonTexts = new TextMeshProUGUI[sections.Length];
    private TextMeshProUGUI text;

    // screen ya tiene el fondo y el título
    public static TutorialScreen Create(RectTransform screen, Color buttonColor, UnityAction onBack)
    {
        TutorialScreen tutorial = screen.gameObject.AddComponent<TutorialScreen>();
        tutorial.Build(screen, buttonColor, onBack);
        return tutorial;
    }

    // Siempre empieza por el primer apartado
    public void Open()
    {
        ShowSection(0);
    }

    private void ShowSection(int index)
    {
        text.text = Style(sections[index].getText());

        for (int i = 0; i < buttonTexts.Length; i++)
            buttonTexts[i].color = i == index ? MenuLayout.AccentColor : Color.white;
    }

    // =========================
    // TEXTOS
    // =========================

    private static string Key(GameControl control) => $"<k>{ControlBindings.GetKeyName(control)}</k>";

    private static PlayerStats Player => FindFirstObjectByType<PlayerStats>();

    // En los archivos de texto, <t> marca un título y <k> una tecla
    private static string Style(string text) => text
        .Replace("<t>", $"<size=120%><color={TitleColor}>").Replace("</t>", "</color></size>")
        .Replace("<k>", $"<color={KeyColor}>").Replace("</k>", "</color>");

    private static string GetControls()
    {
        string actions = "";

        for (GameControl control = GameControl.Melee; control <= GameControl.Stats; control++)
            actions += $"{ControlBindings.GetLabel(control)}: {Key(control)}\n";

        return Texts.Get("tutorial.controls.text", Key(GameControl.Up), Key(GameControl.Left), Key(GameControl.Down), Key(GameControl.Right), actions.TrimEnd());
    }

    private static string GetCombat() => Texts.Get("tutorial.combat.text",
        Key(GameControl.Ranged), Key(GameControl.Melee), Player.stabilityMultiplier.Current, Key(GameControl.Stats),
        Player.GetComponent<WeaponHandler>().attackMoveSlow * 100f);

    private static string GetDefense()
    {
        PlayerMovement movement = Player.GetComponent<PlayerMovement>();

        return Texts.Get("tutorial.defense.text", Key(GameControl.Dodge), movement.dashInvulnerability,
            Key(GameControl.Parry), movement.parryInvulnerability, movement.parryStaminaCost,
            Player.parryMultiplier.Current, PlayerAttack.ParryStabilityMultiplier, movement.dashCooldown);
    }

    private static string GetSkills() => Texts.Get("tutorial.skills.text", Key(GameControl.Ability));

    private static string GetSupplies()
    {
        PlayerPotions potions = Player.Potions;

        return Texts.Get("tutorial.supplies.text", Key(GameControl.Potion), potions.healAmount, potions.healTime,
            potions.drinkTime, potions.moveSlow * 100f, potions.maxPotions);
    }

    private static string GetRun()
    {
        SOProgression progression = SOProgression.Current;

        return Texts.Get("tutorial.run.text", progression.floorLevels.Length, Key(GameControl.Interact),
            progression.evolutionFloors[0], progression.evolutionLevels[0], progression.evolutionFloors[1], progression.evolutionLevels[1]);
    }

    private static string GetProgress()
    {
        SOProgression progression = SOProgression.Current;

        return Texts.Get("tutorial.progress.text", progression.statsPerLevel * 100f, progression.maxLevel,
            progression.damageStepFullLevel, progression.damageStepGrowth, progression.cluesOffered, progression.rerollCost, Key(GameControl.Stats));
    }

    private static string GetItems()
    {
        SOProgression progression = SOProgression.Current;
        string chances = "";

        foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
        {
            int from = progression.firstItemFloors[(int)rarity];
            float first = progression.GetItemChance(rarity, from);
            float last = progression.GetItemChance(rarity, progression.floorLevels.Length);
            chances += Texts.Get("tutorial.items.chance", RarityInfo.Paint(RarityInfo.GetItemName(rarity), rarity), first, from, last) + "\n";
        }

        return Texts.Get("tutorial.items.text", Key(GameControl.Interact), PlayerItems.MaxItems, chances);
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color buttonColor, UnityAction onBack)
    {
        for (int i = 0; i < sections.Length; i++)
        {
            int index = i;
            RectTransform rect = CreateRect("Section" + i, screen);
            Place(rect, Center, new Vector2(-585f, FirstButtonY - (ButtonSpacing * i)), ButtonSize);
            Button button = AddButton(rect, Texts.Get(sections[i].titleKey), 30f, buttonColor, () => ShowSection(index));
            buttonTexts[i] = button.GetComponentInChildren<TextMeshProUGUI>();
        }

        text = MenuLayout.AddPanelText(MenuLayout.AddPanel(screen, TextArea), 28f);
        MenuLayout.AddBottomButton(screen, "Back", Texts.Get("menu.back"), false, buttonColor, onBack);
    }
}
