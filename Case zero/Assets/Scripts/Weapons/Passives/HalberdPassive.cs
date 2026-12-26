using UnityEngine;

/*
 * HalberdPassive (Alabarda)
 *
 * Más alcance, y más daño a los enemigos que toca con el borde exterior.
 */
public class HalberdPassive : WeaponPassive
{
    public float reachMultiplier = 1.5f;
    [Tooltip("Parte del alcance donde empieza el borde: 0,75 es el último cuarto.")]
    [Range(0f, 1f)] public float outerStart = 0.75f;
    public float outerDamagePercent = 325f;

    public override string Details =>
        $"Tiene un {(reachMultiplier - 1f) * 100f:0.#} % más de alcance, y con la punta hace un {outerDamagePercent:0.#} % de daño.";

    public override void PrepareHit(MeleeHit hit)
    {
        hit.reach *= reachMultiplier;
        hit.outerStart = outerStart;
        hit.outerDamagePercent = outerDamagePercent;
    }
}
