using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Pasiva de Blade
/// Genera ecos al hacer dash, uno cada echoCooldown, y hace que imiten ataques del jugador
/// </summary>
[CreateAssetMenu(menuName = "Classes/Passives/BladePassive")]
public class BladePassive : SOClassPassive
{
    public BladeEcho echoPrefab;
    public int maxEchos = 2;
    [Tooltip("Segundos entre un eco y el siguiente, desde que se coloca.")]
    public float echoCooldown = 5f;

    private readonly Dictionary<PlayerStats, List<BladeEcho>> echoes = new();

    // Cuándo podrá dejar otro
    private readonly Dictionary<PlayerStats, float> nextEchoTime = new();

    public override string GetDetails(SOPlayerClass c)
    {
        return $"- Al esquivar deja un eco que dura {echoPrefab.lifetime:0.#} s. Solo puede dejar uno cada {echoCooldown:0.#} s.\n" +
               $"- Imita los ataques de Blade con un {(echoPrefab.echoDamageMultiplier - 1f) * 100f:0.#} % más de daño, sin gastar energía ni munición.\n" +
               "- Cuerpo a cuerpo golpea a su alrededor, en 360 grados.\n" +
               $"- A distancia dispara un {echoPrefab.fireRateBonus * 100f:0.#} % más rápido que Blade.";
    }

    /*
     * Se vacía con el tiempo hasta el siguiente eco, que es lo mismo que dura el actual. Si la
     * activa lo hace explotar antes, sigue contando: todavía no se puede dejar otro.
     */
    public override ClassMeter? GetMeter(PlayerStats stats)
    {
        if (!nextEchoTime.TryGetValue(stats, out float next))
            return null;

        float left = Mathf.Max(0f, next - Time.time);
        return new ClassMeter("Eco", left, echoCooldown, Color.black) { seconds = left, textColor = Color.white };
    }

    public override void Activate(PlayerStats stats)
    {
        echoes[stats] = new List<BladeEcho>();
        nextEchoTime[stats] = 0f;
        CombatEvents.OnDash += OnDash;
        CombatEvents.OnPlayerAttack += OnPlayerAttack;
    }

    public override void Deactivate(PlayerStats stats)
    {
        CombatEvents.OnDash -= OnDash;
        CombatEvents.OnPlayerAttack -= OnPlayerAttack;

        if (echoes.TryGetValue(stats, out var list))
        {
            foreach (var e in list)
                if (e) Object.Destroy(e.gameObject);
        }

        echoes.Remove(stats);
        nextEchoTime.Remove(stats);
    }

    /// <summary>
    /// Genera un eco al hacer dash, si ha pasado el tiempo desde el anterior
    /// </summary>
    private void OnDash(PlayerStats stats)
    {
        if (!echoes.TryGetValue(stats, out var list)) return;
        if (Time.time < nextEchoTime[stats]) return;

        nextEchoTime[stats] = Time.time + echoCooldown;

        while (list.Count >= maxEchos)
        {
            BladeEcho old = list[0];
            list.RemoveAt(0);
            if (old) Object.Destroy(old.gameObject);
        }

        BladeEcho echo = Object.Instantiate(
            echoPrefab,
            stats.transform.position,
            Quaternion.identity
        );

        echo.Init(stats);
        list.Add(echo);
    }

    /// <summary>
    /// Cuando el jugador ataca, los ecos imitan el ataque
    /// </summary>
    private void OnPlayerAttack(PlayerStats stats, AttackContext ctx)
    {
        if (ctx.source != AttackSource.Player) return;
        if (!echoes.TryGetValue(stats, out var list)) return;

        list.RemoveAll(e => e == null);

        foreach (var e in list)
            e.MimicAttack(ctx);
    }

    public BladeEcho GetEchoClosestToExpire(PlayerStats stats)
    {
        if (!echoes.TryGetValue(stats, out var list) || list.Count == 0)
            return null;

        BladeEcho best = null;
        float min = float.MaxValue;

        foreach (var e in list)
        {
            if (!e) continue;
            if (e.RemainingTime < min)
            {
                min = e.RemainingTime;
                best = e;
            }
        }

        return best;
    }

    public void RemoveEcho(PlayerStats stats, BladeEcho echo)
    {
        if (echoes.TryGetValue(stats, out var list))
            list.Remove(echo);
    }
}
