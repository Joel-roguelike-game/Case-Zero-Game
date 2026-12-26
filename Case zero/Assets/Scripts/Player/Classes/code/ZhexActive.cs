using UnityEngine;
using UnityEngine.InputSystem;

/*
 * ZhexActive (Ritual)
 *
 * Crea una zona donde está el cursor. ZhexRitualZone planta semillas, paraliza y, al
 * terminar, devora.
 */
[CreateAssetMenu(menuName = "Classes/Actives/ZhexActive")]
public class ZhexActive : SOClassActive
{
    public float duration = 3f;
    public float radius = 3f;
    [Tooltip("Semillas que recibe cada enemigo al tocar la zona.")]
    public int seeds = 3;

    public override string GetDetails(SOPlayerClass c)
    {
        ZhexPassive passive = (ZhexPassive)c.passive;

        return $"Creas en el cursor una zona de {radius:0.#} m de radio que dura {duration:0.#} s.\n" +
               $"Cada enemigo que toca la zona recibe {seeds} semillas y queda paralizado hasta que acaba. Los jefes no se paralizan.\n" +
               $"Al acabar, devoras las semillas de todos los que la han tocado y te curas un {passive.devourHeal * 100f:0.#} % de la vida máxima por cada uno.\n" +
               "Si alguno muere antes, te cura igual, pero sus semillas no pasan a otro enemigo.";
    }

    public override void Activar(PlayerStats stats)
    {
        if (!stats.IsActiveReady(this) || !stats.ConsumeFocus(focusCost))
            return;

        stats.SetActiveCooldown(this, cooldown);
        Cast(stats, Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
    }

    public void Cast(PlayerStats stats, Vector2 position)
    {
        ZhexRitualZone.Create(stats, (ZhexPassive)stats.classPassive, position, radius, duration, seeds);
    }

    public override void Deactivate(PlayerStats stats)
    {
        ZhexRitualZone.Clear();
    }
}
