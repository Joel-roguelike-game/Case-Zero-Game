using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * ZhexActive (Ritual)
 *
 * El jugador se queda quieto un momento y después aparece una zona donde esté el cursor.
 * ZhexRitualZone hiere, ralentiza y da Hambre.
 */
[CreateAssetMenu(menuName = "Classes/Actives/ZhexActive")]
public class ZhexActive : SOClassActive
{
    [Tooltip("Segundos quieto antes de que aparezca la zona.")]
    public float castTime = 0.75f;
    public float duration = 3f;
    public float radius = 4f;
    [Tooltip("Herida al tocar la zona, sobre la suma del daño a distancia y cuerpo a cuerpo.")]
    public float woundPercent = 400f;

    [Header("Hambre")]
    public float hungerPerEnemy = 10f;
    public float maxHunger = 40f;

    [Header("Ralentización (de 0 a 1)")]
    public float slow = 0.4f;
    public float bossSlow = 0.2f;

    [Header("Pistas clave, en orden (la 4 no tiene números)")]
    [Tooltip("1: sustituye a focusCost.")]
    public float upgradedCost = 200f;
    [Tooltip("2: sustituye a woundPercent.")]
    public float upgradedWound = 500f;
    [Tooltip("3: segundos que sigue la ralentización al salir de la zona.")]
    public float slowAfterLeaving = 3f;
    [Tooltip("3: sustituye a castTime.")]
    public float upgradedCastTime = 0.25f;

    public override string GetDetails(SOPlayerClass c)
    {
        return $"Te quedas quieto {castTime:0.##} s y después aparece en el cursor una zona de {radius:0.#} m de radio que dura {duration:0.#} s.\n" +
               $"Cada enemigo que la toca recibe, una sola vez, una herida del {woundPercent:0.#} % de la suma de tus dos daños ({(c.caCDmg + c.distDmg) * woundPercent / 100f:0.#} a nivel 1) y te da {hungerPerEnemy:0.#} de Hambre, hasta {maxHunger:0.#} por ritual.\n" +
               $"Dentro, los enemigos se mueven un {slow * 100f:0.#} % más lento, un {bossSlow * 100f:0.#} % los jefes, y sus heridas no se pausan.";
    }

    public override string[] GetUpgrades() => new[]
    {
        $"Cuesta {upgradedCost:0.#} de focus, en vez de {focusCost:0.#}.",
        $"La herida del ritual es de un {upgradedWound:0.#} % de la suma de tus dos daños, en vez de un {woundPercent:0.#} %.",
        $"Los enemigos siguen ralentizados {slowAfterLeaving:0.#} s después de salir de la zona, y solo te quedas quieto {upgradedCastTime:0.##} s al lanzarlo.",
        "Al terminar el ritual, todos los enemigos que lo tocaron reciben un Mordisco, sin gastar tu Hambre."
    };

    public override float GetFocusCost(PlayerStats stats) => stats.ActiveUpgrades >= 1 ? upgradedCost : focusCost;

    public override void Activar(PlayerStats stats)
    {
        if (!stats.IsActiveReady(this) || !stats.ConsumeFocus(GetFocusCost(stats)))
            return;

        stats.SetActiveCooldown(this, cooldown);
        stats.StartCoroutine(Run(stats));
    }

    private IEnumerator Run(PlayerStats stats)
    {
        float time = stats.ActiveUpgrades >= 3 ? upgradedCastTime : castTime;
        stats.moveSpeed.SetFixed(this, 0f);
        stats.Effects.Add(this, StatType.MoveSpeed, time, false);
        yield return new WaitForSeconds(time);
        stats.moveSpeed.RemoveModifiers(this);
        Cast(stats, Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
    }

    public void Cast(PlayerStats stats, Vector2 position)
    {
        ZhexRitualZone.Create(stats, this, position);
    }

    public override void Deactivate(PlayerStats stats)
    {
        stats.moveSpeed.RemoveModifiers(this);
        ZhexRitualZone.Clear();
    }
}
