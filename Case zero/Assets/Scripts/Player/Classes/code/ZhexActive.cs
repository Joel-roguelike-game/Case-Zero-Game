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

    public override void Activar(PlayerStats stats)
    {
        // Un ritual a la vez
        if (!stats.IsActiveReady(this) || !stats.ConsumeFocus(focusCost))
            return;

        stats.SetActiveCooldown(this, duration);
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
