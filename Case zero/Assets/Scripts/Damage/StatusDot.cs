using UnityEngine;

public enum DotType
{
    Burn,
    Bleed
}

/*
 * StatusDot
 *
 * Quemadura o sangrado: daño fijo una vez por segundo, con números de su color. No es
 * crítico, no rompe la estabilidad y no cuenta como golpe: así no gasta el bonus de
 * Caela ni la marca del parry.
 */
public class StatusDot : BaseDotInstance
{
    private const float TickInterval = 1f;

    public readonly DotType type;
    private PlayerStats owner;
    private float damagePerTick;

    public StatusDot(DotType type)
    {
        this.type = type;
    }

    // Al repetirlo se renueva, sin adelantar ni retrasar el siguiente daño
    public void Refresh(PlayerStats player, float damage, float duration)
    {
        owner = player;
        damagePerTick = damage;
        remainingDuration = duration;
    }

    public override void Tick(EnemyCombat enemy)
    {
        tickTimer += Time.deltaTime;

        if (tickTimer < TickInterval)
            return;

        tickTimer -= TickInterval;
        remainingDuration -= TickInterval;

        DamageContext ctx = DamageCalculator.CreatePureDamage(owner, damagePerTick, false);
        ctx.triggersOnHit = false;
        ctx.textColor = GetColor(type);
        enemy.ReceiveHit(ctx, 0f, 1f);
    }

    public override float Explode()
    {
        float total = damagePerTick * Mathf.Ceil(remainingDuration);
        remainingDuration = 0f;
        return total;
    }

    public static Color GetColor(DotType type)
    {
        return type == DotType.Burn ? new Color(1f, 0.5f, 0f) : new Color(0.6f, 0f, 0.05f);
    }
}
