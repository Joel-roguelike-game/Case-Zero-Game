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
 * del juego. Un apartado nuevo es una línea más en sections.
 */
public class TutorialScreen : MonoBehaviour
{
    private const string TitleColor = "#FFD27F";
    private const string KeyColor = "#9FD3FF";
    private const float ButtonSpacing = 80f;
    private const float FirstButtonY = 280f;
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 ButtonSize = new Vector2(430f, 66f);

    // A 1920 x 1080. En 4:3 se ven unos 830 a cada lado del centro
    private static readonly Rect TextArea = new Rect(260f, 5f, 1120f, 620f);
    private static readonly Color ChosenColor = new Color(1f, 0.82f, 0.5f);

    private static readonly (string title, Func<string> getText)[] sections =
    {
        ("Controles", GetControls),
        ("Combate", GetCombat),
        ("Defensa", GetDefense),
        ("Habilidades y focus", GetSkills),
        ("Pociones y munición", GetSupplies),
        ("La run y las salas", GetRun),
        ("Niveles y pistas", GetProgress),
        ("Objetos y maletines", GetItems)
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
        text.text = sections[index].getText();

        for (int i = 0; i < buttonTexts.Length; i++)
            buttonTexts[i].color = i == index ? ChosenColor : Color.white;
    }

    // =========================
    // TEXTOS
    // =========================

    private static string Title(string title) => $"<size=120%><color={TitleColor}>{title}</color></size>\n";

    private static string Key(GameControl control) => $"<color={KeyColor}>{ControlBindings.GetKeyName(control)}</color>";

    private static PlayerStats Player => FindFirstObjectByType<PlayerStats>();

    private static string GetControls()
    {
        string line = Title("Controles");
        line += $"Moverse: {Key(GameControl.Up)}, {Key(GameControl.Left)}, {Key(GameControl.Down)}, {Key(GameControl.Right)}\n";
        line += "Apuntar: el ratón\n";

        for (GameControl control = GameControl.Melee; control <= GameControl.Stats; control++)
            line += $"{ControlBindings.GetLabel(control)}: {Key(control)}\n";

        return line + $"Pausa: <color={KeyColor}>Escape</color>\n\nLas teclas se cambian en Configuración, Controles.";
    }

    private static string GetCombat() =>
        Title("Atacar") +
        $"- {Key(GameControl.Ranged)}: dispara hacia el ratón. Gasta munición. Al disparar seguido se pierde precisión, y se recupera al parar.\n" +
        $"- {Key(GameControl.Melee)}: golpea cuerpo a cuerpo hacia el ratón. Gasta energía, y alcanza a todos los enemigos de la zona.\n" +
        "- Puedes mantener pulsado el botón para seguir atacando.\n" +
        "- La energía es la segunda barra. Se recupera sola mientras no atacas, esquivas ni bloqueas.\n\n" +
        Title("Estabilidad") +
        $"Es la barra que hay bajo la vida del enemigo. Cada golpe la baja según el arma. Al vaciarse se rompe durante 5 s, y en ese tiempo recibe x{Player.stabilityMultiplier.Current:0.##} de daño. " +
        "Además pierde el ataque que preparaba y no se mueve ni ataca durante 2 s. Los jefes aguantan sin pararse.\n\n" +
        Title("Críticos") +
        "Algunos golpes hacen más daño al azar. La probabilidad y el daño se ven en el panel de estadísticas " +
        $"({Key(GameControl.Stats)}).";

    private static string GetDefense()
    {
        PlayerMovement movement = Player.GetComponent<PlayerMovement>();

        return Title("Esquivar") +
            $"- {Key(GameControl.Dodge)} mientras te mueves: un impulso rápido en esa dirección.\n" +
            $"- Cuesta 20 de energía. Eres invulnerable durante {movement.dashInvulnerability:0.##} s.\n\n" +
            Title("Parry") +
            $"- {Key(GameControl.Parry)} justo antes de que te golpeen: bloquea los ataques durante {movement.parryInvulnerability:0.##} s.\n" +
            $"- Cuesta {movement.parryStaminaCost:0.#} de energía.\n" +
            $"- Si bloqueas un ataque, tu siguiente golpe a ese enemigo hace x{Player.parryMultiplier.Current:0.##} de daño y quita x{PlayerAttack.ParryStabilityMultiplier:0.##} de estabilidad, y él se queda 1 s sin moverse ni atacar. Los jefes no se paran.\n" +
            "- Mientras dura la cámara lenta de un parry con éxito puedes esquivar una vez sin espera. Gasta energía, como siempre, y termina con la cámara lenta.\n\n" +
            Title("Ten en cuenta") +
            $"- Esquivar y hacer parry comparten la espera: usar uno bloquea los dos durante unos {movement.dashCooldown:0.##} s.\n" +
            "- Tocar a un enemigo hace daño.\n" +
            "- Un destello amarillo sobre un enemigo avisa de que va a golpear, embestir o disparar.\n" +
            "- El daño de un parry y el de la estabilidad rota no se suman: cuenta el mayor.";
    }

    private static string GetSkills() =>
        Title("Pasiva y activa") +
        "- Cada personaje tiene una pasiva, que funciona sola, y una activa. Se leen en su ficha al elegirlo.\n" +
        $"- {Key(GameControl.Ability)}: usa la activa. Cuesta focus y después hay que esperar unos segundos.\n\n" +
        Title("Focus") +
        "- Es el círculo de abajo a la derecha. La activa está lista cuando se llena.\n" +
        "- Se gana al herir y al matar enemigos. Los más peligrosos dan más.\n" +
        "- Los jefes dan focus por cada 1 % de vida que les quitas.\n" +
        "- Cuantos más enemigos hay en la sala, menos da cada uno.\n" +
        "- Los enemigos invocados por otros no dan nada.";

    private static string GetSupplies()
    {
        PlayerPotions potions = Player.Potions;

        return Title("Pociones") +
            $"- {Key(GameControl.Potion)}: bebe una. Cura {potions.healAmount:0.#} de vida en {potions.healTime:0.#} s, después de beberla.\n" +
            $"- Beber tarda {potions.drinkTime:0.#} s. Mientras tanto vas un {potions.moveSlow * 100f:0.#} % más lento y no puedes atacar, hacer parry ni usar la activa. Sí puedes esquivar.\n" +
            $"- Tienes {potions.maxPotions}. El doctor de las salas de descanso las rellena gratis.\n\n" +
            Title("Munición") +
            "- No se recarga sola. Sin munición solo puedes golpear cuerpo a cuerpo.\n" +
            "- Sale de las cajas, que se rompen con un ataque, y a veces de los enemigos.\n" +
            "- El vendedor de las salas de descanso también la vende. Sube de precio con cada compra.\n\n" +
            Title("Oro") +
            "- Sale de las cajas y de algunos enemigos. Sirve para comprar munición, pistas y objetos al vendedor, y para cambiar las cartas de una pista.\n" +
            "- Se pierde al terminar la run. Una parte se convierte en conocimiento, que es permanente.";
    }

    private static string GetRun() =>
        Title("La run") +
        $"- Baja {SOProgression.Current.floorLevels.Length} pisos. Si mueres, empiezas otra desde el principio.\n" +
        $"- Al limpiar una sala se abren puertas. Acércate a una y pulsa {Key(GameControl.Interact)}. Cada puerta dice qué sala hay detrás.\n" +
        "- Los enemigos son más fuertes en cada piso.\n\n" +
        Title("Salas") +
        "- Combate: elimina todas las oleadas. Una marca en el suelo avisa de dónde va a aparecer cada enemigo.\n" +
        "- Supervivencia: aguanta hasta que se acabe el tiempo. Si matas a todos, los siguientes llegan antes y queda menos.\n" +
        "- Descanso: sin enemigos, con un doctor y un vendedor. Hay una al principio y otra a mitad de cada piso; el primero solo tiene la segunda.\n" +
        $"- Herrero: aparece en los descansos cuando puedes evolucionar un arma. {GetEvolutions()}\n" +
        "- Final de piso: una supervivencia más dura en los impares y un jefe en los pares.\n\n" +
        Title("Jefes") +
        "Cambian al bajar del 80, 60, 40 y 20 % de vida: llaman a ayudantes, mejoran sus ataques o van más rápido.";

    private static string GetEvolutions()
    {
        SOProgression progression = SOProgression.Current;
        return $"La primera, desde el piso {progression.evolutionFloors[0]} y el nivel {progression.evolutionLevels[0]}; la segunda, desde el piso {progression.evolutionFloors[1]} y el nivel {progression.evolutionLevels[1]}.";
    }

    private static string GetProgress()
    {
        SOProgression progression = SOProgression.Current;

        return Title("Niveles") +
            "- Matar enemigos da experiencia. El nivel se ve junto a tus barras.\n" +
            $"- Cada nivel suma un {progression.statsPerLevel * 100f:0.#} % de tu vida y tu daño iniciales. El máximo es el {progression.maxLevel}.\n" +
            $"- El daño que suma cada nivel va creciendo: desde el {progression.damageStepFullLevel}, x{progression.damageStepGrowth:0.#}.\n" +
            "- Los niveles duran lo que dura la run.\n\n" +
            Title("Pistas") +
            $"- Al limpiar la sala eliges una mejora entre {progression.cluesOffered} por cada nivel que hayas subido.\n" +
            "- Hay cinco rarezas: común, rara, única, legendaria y reliquia. Cuanto más nivel tienes, mejores salen.\n" +
            $"- Si no te gustan, puedes cambiarlas por oro. Cuesta {progression.rerollCost} la primera vez y sube cada vez que las cambias. Al elegir una, vuelve al principio.\n" +
            "- El vendedor también las vende. Cada una sube el precio de la siguiente hasta que sales de la sala.\n\n" +
            Title("Estadísticas") +
            $"{Key(GameControl.Stats)} abre un panel con tus valores actuales, con todas las mejoras.";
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
            chances += $"- {RarityInfo.Paint(RarityInfo.GetItemName(rarity), rarity)}: {first:0.#} % en el piso {from} y {last:0.#} % en el último.\n";
        }

        return Title("Maletines") +
            $"- Dan oro y un objeto. Se abren con {Key(GameControl.Interact)}.\n" +
            "- Hay uno en cada sala de descanso, uno al derrotar a cada jefe y otros repartidos por el piso.\n" +
            "- Los despachos son salas sin enemigos, con cajas y un maletín.\n\n" +
            Title("Objetos") +
            "- El vendedor ofrece tres. Cuestan más cuanto mejor es su rareza.\n" +
            $"- Puedes llevar {PlayerItems.MaxItems}. Duran lo que dura la run, y no salen repetidos.\n" +
            $"- Se recogen con {Key(GameControl.Interact)}. Si no te queda hueco, eliges cuál cambias y ese se queda en el suelo. Al salir de la sala se pierde.\n" +
            "- Pon el ratón encima, sin atacar, para ver qué hace. En el suelo sale al momento; si ya lo llevas, tras 1 s.\n\n" +
            Title("Rarezas") + chances;
    }

    // =========================
    // CONSTRUCCIÓN
    // =========================

    private void Build(RectTransform screen, Color buttonColor, UnityAction onBack)
    {
        ((RectTransform)screen.Find("Title")).anchoredPosition = new Vector2(0f, 420f);

        for (int i = 0; i < sections.Length; i++)
        {
            int index = i;
            RectTransform rect = CreateRect("Section" + i, screen);
            Place(rect, Center, new Vector2(-585f, FirstButtonY - (ButtonSpacing * i)), ButtonSize);
            Button button = AddButton(rect, sections[i].title, 30f, buttonColor, () => ShowSection(index));
            buttonTexts[i] = button.GetComponentInChildren<TextMeshProUGUI>();
        }

        // Si un texto es largo, la letra encoge hasta que cabe
        RectTransform area = CreateRect("Section", screen);
        Place(area, Center, TextArea.position, TextArea.size);
        text = AddText(area, 28f, TextAlignmentOptions.TopLeft);
        text.enableAutoSizing = true;
        text.fontSizeMin = 18f;
        text.fontSizeMax = 28f;

        RectTransform back = CreateRect("Back", screen);
        Place(back, Center, new Vector2(0f, -410f), new Vector2(460f, 75f));
        AddButton(back, "Volver", 32f, buttonColor, onBack);
    }
}
