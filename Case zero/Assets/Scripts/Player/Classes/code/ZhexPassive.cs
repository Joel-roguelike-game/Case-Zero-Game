using System.Collections.Generic;
using UnityEngine;

/*
 * ZhexPassive (El quinto devorador)
 *
 * - Bala de sangre: tras 5 disparos, el siguiente planta una semilla a quien acierte.
 * - Semilla: daño por segundo. Máximo 3 por enemigo; plantar renueva la duración de todas.
 * - Plaga: si un enemigo muere con semillas, el más cercano recibe una. En el ritual no
 *   hay plaga: cuenta como devorado, y cura.
 * - Devorar: un golpe melee a un enemigo con 2 semillas o más las gasta, hace de una vez
 *   más daño del que les quedaba y cura.
 *
 * Las semillas las guarda cada enemigo en EnemyDotController. ZhexActive usa Plant y Devour.
 */
[CreateAssetMenu(menuName = "Classes/Passives/ZhexPassive")]
public class ZhexPassive : SOClassPassive
{
    private static readonly Color BloodColor = new Color(0.5f, 0f, 0.05f);

    [Header("Bala de sangre")]
    [Tooltip("Disparos normales antes de cada bala de sangre.")]
    public int shotsBeforeBlood = 5;

    [Header("Semilla")]
    [Tooltip("Daño por segundo de cada semilla, sobre el daño de un disparo.")]
    public float seedPercent = 33f;
    public float seedDuration = 8f;
    public int maxSeeds = 3;

    [Header("Plaga")]
    public float plagueRange = 5f;

    [Header("Devorar")]
    public int seedsToDevour = 2;
    [Tooltip("Sobre el daño que les quedaba a las semillas.")]
    public float devourPercent = 125f;
    [Tooltip("Vida máxima que cura, de 0 a 1.")]
    public float devourHeal = 0.02f;

    // Disparos normales desde la última bala de sangre
    private readonly Dictionary<PlayerStats, int> shotCounts = new();

    public override string GetDetails(SOPlayerClass c)
    {
        SOWeapon weapon = c.weaponRanged;
        float seed = (weapon.flatDamage + (c.distDmg * weapon.damagePercent / 100f)) * weapon.pellets * seedPercent / 100f;

        return $"Tras {shotsBeforeBlood} disparos, acierten o no, el siguiente es una bala de sangre, que planta una semilla.\n" +
               $"La semilla hace un {seedPercent:0.#} % del daño de un disparo por segundo, durante {seedDuration:0.#} s ({seed:0.#} por segundo a nivel 1). Puedes plantar hasta {maxSeeds} por enemigo, y plantar otra renueva la duración de todas.\n" +
               $"Si golpeas cuerpo a cuerpo a un enemigo con {seedsToDevour} semillas o más, las devoras. Eso hace de golpe un {devourPercent:0.#} % del daño que les quedaba, sin crítico, y te cura un {devourHeal * 100f:0.#} % de la vida máxima.\n" +
               $"Si un enemigo muere con semillas, el más cercano a {plagueRange:0.#} m o menos recibe una.";
    }

    public override void Activate(PlayerStats stats)
    {
        shotCounts[stats] = 0;
        CombatEvents.OnPlayerShot += OnShot;
        CombatEvents.OnMeleeHit += OnMeleeHit;
        CombatEvents.OnEnemyKilled += OnEnemyKilled;
    }

    public override void Deactivate(PlayerStats stats)
    {
        CombatEvents.OnPlayerShot -= OnShot;
        CombatEvents.OnMeleeHit -= OnMeleeHit;
        CombatEvents.OnEnemyKilled -= OnEnemyKilled;
        shotCounts.Remove(stats);
    }

    // Cuentan todos los disparos, acierten o no
    private void OnShot(PlayerStats stats, Shot shot)
    {
        if (!shotCounts.TryGetValue(stats, out int count))
            return;

        if (count < shotsBeforeBlood)
        {
            shotCounts[stats] = count + 1;
            return;
        }

        shotCounts[stats] = 0;
        shot.color = BloodColor;
        shot.onFirstHit = enemy => Plant(stats, enemy, 1);
    }

    private void OnMeleeHit(PlayerStats stats, EnemyCombat enemy)
    {
        if (shotCounts.ContainsKey(stats))
            Devour(stats, enemy, seedsToDevour);
    }

    // El enemigo muerto conserva sus semillas, y ya no está en la lista de vivos
    private void OnEnemyKilled(PlayerStats stats, EnemyCombat enemy)
    {
        if (!shotCounts.ContainsKey(stats) || EnemyDotController.GetStacks(enemy, DotType.Seed) == 0)
            return;

        // No se llama a Devour: ya está muerto, y sus semillas pueden estar a mitad de su
        // propio daño, así que no se pueden quitar de la lista
        if (ZhexRitualZone.HasTouched(enemy))
        {
            stats.GetComponent<PlayerHealth>().HealPercent(devourHeal);
            return;
        }

        EnemyCombat nearest = EnemyCombat.FindNearest(enemy.transform.position, plagueRange);

        if (nearest != null)
            Plant(stats, nearest, 1);
    }

    public void Plant(PlayerStats stats, EnemyCombat enemy, int seeds)
    {
        EnemyDotController.Apply(enemy, DotType.Seed, stats, GetSeedDamage(stats), seedDuration, seeds, maxSeeds);
    }

    /*
     * Un disparo de escopeta son todos sus perdigones. Usa los valores del arma, sin los
     * cambios de la pasiva de una evolución, como el disparo dorado de la Magnum.
     */
    public float GetSeedDamage(PlayerStats stats)
    {
        SOWeapon weapon = stats.weaponRanged;
        float pellet = weapon.flatDamage + (stats.distDmg.Current * weapon.damagePercent / 100f);
        return pellet * weapon.pellets * seedPercent / 100f;
    }

    /*
     * Gasta las semillas del enemigo si tiene minSeeds o más. No es crítico ni cuenta como
     * golpe, y no toca sus otros daños con el tiempo, como el sangrado de la Guadaña.
     */
    public void Devour(PlayerStats stats, EnemyCombat enemy, int minSeeds)
    {
        if (enemy.health.isDead || EnemyDotController.GetStacks(enemy, DotType.Seed) < minSeeds)
            return;

        // Se quitan antes de hacer daño: si lo mata, no hay semillas para la plaga
        float remaining = enemy.GetComponent<EnemyDotController>().Consume(DotType.Seed);

        DamageContext ctx = DamageCalculator.CreatePureDamage(stats, remaining * devourPercent / 100f, false);
        ctx.triggersOnHit = false;
        ctx.textColor = StatusDot.GetColor(DotType.Seed);
        enemy.ReceiveHit(ctx, 0f, 1f);

        stats.GetComponent<PlayerHealth>().HealPercent(devourHeal);
    }
}
