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

    [Header("Pistas clave, en orden")]
    [Tooltip("1: segundos que se quitan a lo que dura el eco y a la espera.")]
    public float timeCut = 1f;
    [Tooltip("2: sustituye al multiplicador de daño del eco. 1.35 es un 35 % más.")]
    public float upgradedEchoDamage = 1.35f;
    [Tooltip("3: unidades que se suman al alcance cuerpo a cuerpo del eco.")]
    public float extraReach = 1f;
    [Tooltip("3: sustituye a la cadencia extra del eco. 0.425 es un 42,5 % más.")]
    public float upgradedFireRate = 0.425f;
    [Tooltip("4: parte de la munición máxima por cada enemigo que mata el eco.")]
    public float killAmmoPart = 0.05f;
    [Tooltip("4: parte de la energía máxima.")]
    public float killStaminaPart = 0.2f;

    private readonly Dictionary<PlayerStats, List<BladeEcho>> echoes = new();

    // Cuándo podrá dejar otro
    private readonly Dictionary<PlayerStats, float> nextEchoTime = new();

    public override string GetDetails(SOPlayerClass c)
    {
        return $"Al esquivar dejas un eco que dura {echoPrefab.lifetime:0.#} s. Solo puedes dejar uno cada {echoCooldown:0.#} s.\n" +
               $"El eco imita tus ataques con un {(echoPrefab.echoDamageMultiplier - 1f) * 100f:0.#} % más de daño, sin gastar energía ni munición.\n" +
               "Cuerpo a cuerpo, el eco golpea a su alrededor, en 360 grados.\n" +
               $"A distancia, dispara un {echoPrefab.fireRateBonus * 100f:0.#} % más rápido que tú.";
    }

    public override string[] GetUpgrades() => new[]
    {
        $"El eco y la espera para dejar otro duran {echoCooldown - timeCut:0.#} s, en vez de {echoCooldown:0.#} s.",
        $"El eco hace un {(upgradedEchoDamage - 1f) * 100f:0.#} % más de daño, en vez de un {(echoPrefab.echoDamageMultiplier - 1f) * 100f:0.#} %.",
        $"El eco llega {extraReach:0.#} m más lejos cuerpo a cuerpo y dispara un {upgradedFireRate * 100f:0.#} % más rápido que tú, en vez de un {echoPrefab.fireRateBonus * 100f:0.#} %.",
        $"Cada enemigo que mata tu eco te da un {killAmmoPart * 100f:0.#} % de tu munición máxima y un {killStaminaPart * 100f:0.#} % de tu energía máxima."
    };

    private float GetEchoCooldown(PlayerStats stats) => stats.PassiveUpgrades >= 1 ? echoCooldown - timeCut : echoCooldown;

    /*
     * Se vacía con el tiempo hasta el siguiente eco, que es lo mismo que dura el actual. Si la
     * activa lo hace explotar antes, sigue contando: todavía no se puede dejar otro.
     */
    public override ClassMeter? GetMeter(PlayerStats stats)
    {
        if (!nextEchoTime.TryGetValue(stats, out float next))
            return null;

        float left = Mathf.Max(0f, next - Time.time);
        return new ClassMeter("Eco", left, GetEchoCooldown(stats), Color.black) { seconds = left, textColor = Color.white };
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

        nextEchoTime[stats] = Time.time + GetEchoCooldown(stats);
        CreateEcho(stats, stats.transform.position, stats.PassiveUpgrades >= 1 ? echoPrefab.lifetime - timeCut : echoPrefab.lifetime);
    }

    /*
     * También lo usa la activa. No cambia la espera para dejar otro con el dash.
     */
    public void CreateEcho(PlayerStats stats, Vector3 position, float lifetime)
    {
        if (!echoes.TryGetValue(stats, out var list)) return;

        while (list.Count >= maxEchos)
        {
            BladeEcho old = list[0];
            list.RemoveAt(0);
            if (old) Object.Destroy(old.gameObject);
        }

        BladeEcho echo = Object.Instantiate(
            echoPrefab,
            position,
            Quaternion.identity
        );

        echo.lifetime = lifetime;

        if (stats.PassiveUpgrades >= 2)
            echo.echoDamageMultiplier = upgradedEchoDamage;

        if (stats.PassiveUpgrades >= 3)
        {
            echo.extraReach = extraReach;
            echo.fireRateBonus = upgradedFireRate;
        }

        echo.Init(stats);
        list.Add(echo);
    }

    /*
     * Lo llama cada golpe, bala o explosión de un eco justo después de dañar. Es estático
     * porque la bala puede llegar cuando el eco ya no está.
     */
    public static void OnEchoHit(PlayerStats stats, EnemyCombat enemy)
    {
        if (!enemy.health.isDead || stats.PassiveUpgrades < 4 || stats.classPassive is not BladePassive passive)
            return;

        stats.GainAmmo(Mathf.RoundToInt(stats.weaponRanged.maxAmmo * passive.killAmmoPart));
        stats.currentStamina = Mathf.Min(stats.currentStamina + (stats.maxStamina.Current * passive.killStaminaPart), stats.maxStamina.Current);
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
