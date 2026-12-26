using System.Collections.Generic;
using UnityEngine;

/*
 * ItemAbyss (El abismo)
 *
 * Remata a los enemigos con poca vida. A los jefes, en su lugar, les da un solo golpe: justo
 * en ese momento son invulnerables, porque es uno de sus umbrales, así que espera.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Abyss")]
public class ItemAbyss : SOItem
{
    [Header("Pasiva")]
    public float healthPercent = 20f;
    [Tooltip("A los jefes, sobre el mayor de los dos daños.")]
    public float bossDamagePercent = 500f;

    private readonly HashSet<EnemyCombat> bossesHit = new();
    private EnemyCombat waitingBoss;

    public override string PassiveText =>
        $"Los enemigos que bajan del {healthPercent:0.#} % de su vida mueren al instante. " +
        $"A los jefes les hace, una sola vez, un {bossDamagePercent:0.#} % de tu daño más alto.";

    public override void OnDamage(DamageContext ctx)
    {
        EnemyCombat enemy = ctx.target;

        // Margen por los decimales: el umbral del jefe lo deja justo en el 20 %
        if (enemy.health.isDead || enemy.HealthPart > (healthPercent / 100f) + 0.0001f)
            return;

        if (!enemy.IsBoss)
            PlayerAttack.HitDirect(owner, enemy, enemy.CurrentHealth, true);
        else if (bossesHit.Add(enemy))
            waitingBoss = enemy;
    }

    public override void Tick()
    {
        if (waitingBoss == null || waitingBoss.IsInvulnerable)
            return;

        EnemyCombat boss = waitingBoss;
        waitingBoss = null;
        PlayerAttack.HitDirect(owner, boss, HighestDamage * bossDamagePercent / 100f);
    }
}
