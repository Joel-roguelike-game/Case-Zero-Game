using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * XenoActive (Implacable)
 *
 * - Gasta toda la coraza y cura una cantidad fija más una parte de ella.
 * - Más alcance cuerpo a cuerpo y más daño mientras dura.
 * - Los primeros segundos son gratis. Después se paga con vida, hasta quedarse en el mínimo o
 *   hasta volver a pulsar la habilidad. Esa pérdida no puede matar, y una parte da coraza.
 * - El cooldown completo empieza al terminar.
 */
[CreateAssetMenu(menuName = "Classes/Actives/XenoActive")]
public class XenoActive : SOClassActive
{
    // Los iconos del HUD no muestran tiempo mientras no se sabe cuándo acaba
    private const float Endless = 99999f;

    [Header("Al usarla")]
    public float heal = 20f;
    [Tooltip("Parte de la coraza gastada que también cura.")]
    public float healPerArmor = 0.3f;

    [Header("Mientras dura (1 es un 100 % más)")]
    public float meleeRangeBonus = 1f;
    public float meleeDamageBonus = 0.3f;
    public float rangedDamageBonus = 0.4f;

    [Header("Precio")]
    [Tooltip("Segundos sin perder vida. Hasta entonces tampoco se puede terminar a mano.")]
    public float freeTime = 5f;
    [Tooltip("Parte de la vida máxima que pierde por segundo.")]
    public float drainPerSecond = 0.04f;
    [Tooltip("Parte de esa vida perdida que se convierte en coraza.")]
    public float armorPerDrain = 0.3f;
    [Tooltip("Parte de la vida máxima en la que se detiene.")]
    public float minHealth = 0.25f;

    [Header("Pistas clave, en orden")]
    [Tooltip("1: sustituye a drainPerSecond.")]
    public float upgradedDrain = 0.025f;
    [Tooltip("2: sustituye a cooldown.")]
    public float upgradedCooldown = 15f;
    [Tooltip("2: sustituye a meleeDamageBonus.")]
    public float upgradedMeleeBonus = 0.5f;
    [Tooltip("2: sustituye a rangedDamageBonus.")]
    public float upgradedRangedBonus = 0.6f;
    [Tooltip("3: sustituye a focusCost.")]
    public float upgradedCost = 500f;
    [Tooltip("4: sustituye a armorPerDrain.")]
    public float upgradedArmorPerDrain = 0.5f;

    // Jugadores que la tienen en marcha
    private readonly HashSet<PlayerStats> running = new();

    public bool IsRunning(PlayerStats stats) => running.Contains(stats);

    public override bool CanStop(PlayerStats stats) => IsRunning(stats) && stats.IsActiveReady(this);

    public override string GetDetails(SOPlayerClass c)
    {
        return $"Gasta toda la coraza y te cura {heal:0.#} de vida más un {healPerArmor * 100f:0.#} % de la coraza. Mientras dura, los golpes recibidos no otorgan coraza.\n" +
               $"Obtienes {meleeRangeBonus * 100f:0.#} % de alcance cuerpo a cuerpo, {meleeDamageBonus * 100f:0.#} % de daño cuerpo a cuerpo y {rangedDamageBonus * 100f:0.#} % de daño a distancia.\n" +
               $"A los {freeTime:0.#} s empiezas a perder un {drainPerSecond * 100f:0.#} % de la vida máxima por segundo. Esa pérdida no puede matarte, y un {armorPerDrain * 100f:0.#} % se convierte en coraza.\n" +
               $"Termina al quedarte con un {minHealth * 100f:0.#} % de la vida, o al pulsar otra vez la habilidad, sin coste. El cooldown empieza entonces.";
    }

    public override string[] GetUpgrades() => new[]
    {
        $"Pierdes un {upgradedDrain * 100f:0.#} % de la vida máxima por segundo, en vez de un {drainPerSecond * 100f:0.#} %. También ganas menos coraza con esa pérdida.",
        $"El cooldown baja de {cooldown:0.#} a {upgradedCooldown:0.#} s. Tu daño cuerpo a cuerpo aumenta un {upgradedMeleeBonus * 100f:0.#} % y tu daño a distancia un {upgradedRangedBonus * 100f:0.#} %, en vez de un {meleeDamageBonus * 100f:0.#} % y un {rangedDamageBonus * 100f:0.#} %.",
        $"Cuesta {upgradedCost:0.#} de focus, en vez de {focusCost:0.#}.",
        $"Se convierte en coraza un {upgradedArmorPerDrain * 100f:0.#} % de la vida que pierdes, en vez de un {armorPerDrain * 100f:0.#} %."
    };

    public override float GetFocusCost(PlayerStats stats) => stats.ActiveUpgrades >= 3 ? upgradedCost : focusCost;

    private float GetCooldown(PlayerStats stats) => stats.ActiveUpgrades >= 2 ? upgradedCooldown : cooldown;

    public override void Activar(PlayerStats stats)
    {
        if (!stats.IsActiveReady(this))
            return;

        // Pulsarla otra vez la termina
        if (IsRunning(stats))
        {
            // Run termina en el siguiente frame, y vuelve a poner este cooldown
            running.Remove(stats);
            stats.SetActiveCooldown(this, GetCooldown(stats));
        }
        else if (stats.ConsumeFocus(GetFocusCost(stats)))
            stats.StartCoroutine(Run(stats));
    }

    /*
     * PlayerStats detiene la corrutina justo después. Lo que quita End hay que quitarlo aquí.
     */
    public override void Deactivate(PlayerStats stats)
    {
        running.Remove(stats);
        RemoveBonuses(stats);
    }

    private IEnumerator Run(PlayerStats stats)
    {
        running.Add(stats);

        // Este primer cooldown es lo que tarda en poder terminarse a mano
        stats.SetActiveCooldown(this, freeTime);

        XenoPassive passive = (XenoPassive)stats.classPassive;
        float armor = passive.Consume(stats);
        stats.GetComponent<PlayerHealth>().Heal(heal + (armor * healPerArmor));

        stats.caCRange.SetPercent(this, meleeRangeBonus);
        stats.caCDmg.SetPercent(this, stats.ActiveUpgrades >= 2 ? upgradedMeleeBonus : meleeDamageBonus);
        stats.distDmg.SetPercent(this, stats.ActiveUpgrades >= 2 ? upgradedRangedBonus : rangedDamageBonus);
        ShowEffects(stats, freeTime);

        yield return new WaitForSeconds(freeTime);

        ShowEffects(stats, Endless);
        stats.Effects.Add(this, StatType.MaxHealth, Endless, false);

        float drain = stats.ActiveUpgrades >= 1 ? upgradedDrain : drainPerSecond;
        float armorPart = stats.ActiveUpgrades >= 4 ? upgradedArmorPerDrain : armorPerDrain;

        while (IsRunning(stats) && stats.currentHp > stats.maxHP.Current * minHealth)
        {
            // En el último frame solo se pierde lo que falta hasta el mínimo
            float lost = Mathf.Min(stats.maxHP.Current * drain * Time.deltaTime, stats.currentHp - (stats.maxHP.Current * minHealth));
            stats.currentHp -= lost;
            passive.GainArmor(stats, lost * armorPart);
            yield return null;
        }

        running.Remove(stats);
        RemoveBonuses(stats);
        stats.Effects.Remove(this);
        passive.Unblock(stats);
        stats.SetActiveCooldown(this, GetCooldown(stats));
    }

    private void ShowEffects(PlayerStats stats, float duration)
    {
        stats.Effects.Add(this, StatType.MeleeDamage, duration);
        stats.Effects.Add(this, StatType.RangedDamage, duration);
    }

    private void RemoveBonuses(PlayerStats stats)
    {
        stats.caCRange.RemoveModifiers(this);
        stats.caCDmg.RemoveModifiers(this);
        stats.distDmg.RemoveModifiers(this);
    }
}
