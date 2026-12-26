using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static UIBuilder;

/*
 * SmithScreen
 *
 * Pantalla del herrero: una carta por cada evolución posible, con lo que cambia respecto al
 * arma actual y su pasiva. GameMenu la abre y la cierra; quien cambia el arma es Blacksmith.
 *
 * Los botones no responden al aparecer: la elección no se puede deshacer.
 */
public class SmithScreen : MonoBehaviour
{
    // Las dos evoluciones de cada una de las dos armas
    private const int MaxOptions = 4;
    private const float ReadyDelay = 0.5f;
    private const float CardSpacing = 412f;
    private const string TitleColor = "#FFD27F";
    private const string PassiveColor = "#9FD3FF";
    private static readonly Vector2 CardSize = new Vector2(396f, 580f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private readonly List<Button> cards = new();
    private readonly List<TextMeshProUGUI> texts = new();
    private Button leaveButton;

    private Blacksmith smith;
    private List<SOWeapon> options = new();
    private UnityAction onClose;
    private float readyAt;
    private bool ready;

    // screen ya tiene el fondo y el título
    public static SmithScreen Create(RectTransform screen, Color buttonColor, UnityAction onClose)
    {
        SmithScreen smithScreen = screen.gameObject.AddComponent<SmithScreen>();
        smithScreen.onClose = onClose;
        smithScreen.Build(screen, buttonColor);
        return smithScreen;
    }

    public void Open(Blacksmith opened)
    {
        smith = opened;
        options = Blacksmith.GetOptions(smith.Customer);
        ready = false;
        readyAt = Time.unscaledTime + ReadyDelay;
        leaveButton.interactable = false;

        for (int i = 0; i < cards.Count; i++)
        {
            bool used = i < options.Count;
            cards[i].gameObject.SetActive(used);
            cards[i].interactable = false;

            if (!used)
                continue;

            // Centradas, haya dos o cuatro
            float x = CardSpacing * (i - ((options.Count - 1) / 2f));
            ((RectTransform)cards[i].transform).anchoredPosition = new Vector2(x, 10f);
            texts[i].text = GetText(smith.Customer, options[i]);
        }
    }

    // El juego está en pausa: solo avanza el tiempo sin escalar
    private void Update()
    {
        if (ready || Time.unscaledTime < readyAt)
            return;

        ready = true;
        leaveButton.interactable = true;

        foreach (Button card in cards)
            card.interactable = true;

        // Para poder elegir también con el teclado
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(cards[0].gameObject);
    }

    private void Choose(int index)
    {
        smith.Evolve(options[index]);
        onClose();
    }

    // =========================
    // TEXTOS
    // =========================

    /*
     * Con las estadísticas actuales del jugador, objetos y pistas incluidos.
     */
    private static string GetText(PlayerStats player, SOWeapon next)
    {
        bool isMelee = next.category == WeaponCategory.Melee;
        SOWeapon now = isMelee ? player.weaponMelee : player.weaponRanged;
        float damage = isMelee ? player.caCDmg.Current : player.distDmg.Current;
        float speed = isMelee ? player.atkSpeedCaC.Current : player.atkSpeedDist.Current;
        string passive = next.evolutionPassivePrefab.GetComponent<WeaponPassive>().Details;

        string text = $"<align=center><size=150%><color={TitleColor}>{next.weaponName}</color></size>\nEvoluciona: {now.weaponName}</align>\n\n" +
            $"Daño: {GetDamage(now, damage)} -> {GetDamage(next, damage)}\n" +
            $"Ataques por segundo: {now.attackSpeed * speed:0.##} -> {next.attackSpeed * speed:0.##}\n";

        if (!isMelee)
            text += $"Munición máxima: {now.maxAmmo} -> {next.maxAmmo}\n";

        return text + $"\n<color={PassiveColor}>{passive}</color>";
    }

    private static string GetDamage(SOWeapon weapon, float classDamage)
    {
        float damage = weapon.flatDamage + (classDamage * weapon.damagePercent / 100f);
        return weapon.pellets > 1 ? $"{damage:0.#} x{weapon.pellets}" : $"{damage:0.#}";
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color buttonColor)
    {
        RectTransform title = (RectTransform)screen.Find("Title");
        title.anchoredPosition = new Vector2(0f, 410f);
        title.sizeDelta = new Vector2(1600f, 90f);
        title.GetComponent<TextMeshProUGUI>().fontSize = 60f;

        for (int i = 0; i < MaxOptions; i++)
            BuildCard(screen, i, buttonColor);

        RectTransform leave = CreateRect("Leave", screen);
        Place(leave, Center, new Vector2(0f, -360f), new Vector2(560f, 70f));
        leaveButton = AddButton(leave, "Ahora no", 30f, buttonColor, onClose);
    }

    private void BuildCard(RectTransform screen, int index, Color buttonColor)
    {
        RectTransform rect = CreateRect("Card" + (index + 1), screen);
        Place(rect, Center, Vector2.zero, CardSize);
        Button card = AddButton(rect, "", 25f, buttonColor, () => Choose(index));
        cards.Add(card);

        // Si el texto es largo, la letra encoge hasta que cabe
        TextMeshProUGUI text = card.GetComponentInChildren<TextMeshProUGUI>();
        text.rectTransform.offsetMin = Vector2.one * 20f;
        text.rectTransform.offsetMax = Vector2.one * -20f;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.enableAutoSizing = true;
        text.fontSizeMin = 15f;
        text.fontSizeMax = 25f;
        texts.Add(text);
    }
}
