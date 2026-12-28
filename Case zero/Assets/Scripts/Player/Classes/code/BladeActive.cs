using UnityEngine;
using System.Collections;

/*
 * BladeActive
 *
 * Activa: Cambio de alma
 * - Teleport al eco más cercano a caducar, con 0,5 s de invulnerabilidad
 * - Explosión
 * - +30% MS durante 1s
 */
[CreateAssetMenu(menuName = "Classes/Actives/BladeActive")]
public class BladeActive : SOClassActive
{
    public float moveSpeedBonus = 0.30f;
    public float moveSpeedDuration = 1f;
    public float invulnerableDuration = 0.5f;

    [Header("Pistas clave, en orden (la 1 no tiene números)")]
    [Tooltip("2: focus por romper la estabilidad de alguien al explotar el eco.")]
    public float focusOnBreak = 40f;
    [Tooltip("3: sustituye a moveSpeedDuration.")]
    public float upgradedSpeedDuration = 2f;
    [Tooltip("3: sustituye al daño de la explosión. 2.25 es un 225 % de cada daño.")]
    public float upgradedExplosion = 2.25f;
    [Tooltip("4: focus máximo.")]
    public float upgradedMaxFocus = 300f;

    public override string GetDetails(SOPlayerClass c)
    {
        BladeEcho echo = ((BladePassive)c.passive).echoPrefab;
        SOWeapon melee = c.weaponMelee;
        SOWeapon ranged = c.weaponRanged;
        float percent = melee.damagePercent + ranged.damagePercent;
        float damage = melee.flatDamage + ranged.flatDamage + ((c.caCDmg + c.distDmg) * echo.explosionDamage * percent / 100f);
        float stability = echo.GetExplosionStability(melee, ranged);

        return "Te teletransportas a tu eco. Sin eco no se puede usar.\n" +
               $"El eco explota y daña a los enemigos a {echo.explosionRadius:0.#} m o menos.\n" +
               $"La explosión hace un {echo.explosionDamage * 100f:0.#} % del daño cuerpo a cuerpo y otro tanto del daño a distancia, por el % de las dos armas juntas ({percent:0.#} %), más un {(echo.echoDamageMultiplier - 1f) * 100f:0.#} %. A nivel 1: {damage * echo.echoDamageMultiplier:0}.\n" +
               $"También quita {stability:0.#} de estabilidad: la que quitan tus dos armas juntas en {echo.explosionStability:0.#} s, sin contar tus aumentos de velocidad de ataque.\n" +
               $"Al llegar eres invulnerable durante {invulnerableDuration:0.#} s y vas un {moveSpeedBonus * 100f:0.#} % más rápido durante {moveSpeedDuration:0.#} s.";
    }

    public override string[] GetUpgrades() => new[]
    {
        "Al teletransportarte dejas otro eco donde estabas, con el tiempo que le quedaba al que explota.",
        $"Si la explosión rompe la estabilidad de algún enemigo, recuperas {focusOnBreak:0.#} de focus, una vez por uso.",
        $"Vas más rápido durante {upgradedSpeedDuration:0.#} s, en vez de {moveSpeedDuration:0.#} s, y la explosión hace un {upgradedExplosion * 100f:0.#} % de cada uno de tus dos daños.",
        $"Tu focus máximo es {upgradedMaxFocus:0.#}: puedes guardar hasta {upgradedMaxFocus / focusCost:0} usos."
    };

    public override void OnUpgraded(PlayerStats stats)
    {
        if (stats.ActiveUpgrades >= 4)
            stats.maxFocus.SetFlat(this, upgradedMaxFocus - stats.maxFocus.Base);
    }

    public override void Activar(PlayerStats stats)
    {
        Debug.Log($"[BladeActive] Try activate | Focus:{stats.currentFocus}");

        if (!stats.IsActiveReady(this))
        {
            Debug.Log("[BladeActive] ❌ En cooldown interno");
            return;
        }

        BladePassive passive =
            stats.classPassive as BladePassive;

        if (!passive)
            return;

        BladeEcho echo =
            passive.GetEchoClosestToExpire(stats);

        if (!echo)
        {
            Debug.Log("[BladeActive] ❌ Sin ecos");
            return;
        }

        if (!stats.ConsumeFocus(focusCost))
        {
            Debug.Log("[BladeActive] ❌ Focus insuficiente");
            return;
        }

        stats.StartCoroutine(Run(stats, passive, echo));
    }

    private IEnumerator Run(
        PlayerStats stats,
        BladePassive passive,
        BladeEcho echo
    )
    {
        //  bloqueamos inmediatamente
        stats.SetActiveCooldown(this, cooldown);
        Debug.Log("[BladeActive] TELEPORT");

        Vector3 previousPosition = stats.transform.position;
        float timeLeft = echo.RemainingTime;
        stats.transform.position = echo.transform.position;
        stats.GetComponent<PlayerHealth>().StartSkillInvulnerability(invulnerableDuration);

        passive.RemoveEcho(stats, echo);

        if (stats.ActiveUpgrades >= 3)
            echo.explosionDamage = upgradedExplosion;

        if (echo.Explode() && stats.ActiveUpgrades >= 2)
            stats.RestoreFocus(focusOnBreak);

        if (stats.ActiveUpgrades >= 1)
            passive.CreateEcho(stats, previousPosition, timeLeft);

        float speedTime = stats.ActiveUpgrades >= 3 ? upgradedSpeedDuration : moveSpeedDuration;
        float bonus = stats.moveSpeed.Base * moveSpeedBonus;
        object source = new object();
        stats.moveSpeed.SetFlat(source, bonus);
        stats.Effects.Add(source, StatType.MoveSpeed, speedTime);

        yield return new WaitForSeconds(speedTime);

        stats.moveSpeed.RemoveModifiers(source);

        Debug.Log("[BladeActive] READY");
    }
}