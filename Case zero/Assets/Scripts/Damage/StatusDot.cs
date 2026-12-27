using UnityEngine;

public enum DotType
{
    Burn,
    Bleed,
    Wound
}

/*
 * StatusDot
 *
 * Quemadura o sangrado: daño fijo una vez por segundo, con números de su color. No es
 * crítico, no rompe la estabilidad y no cuenta como golpe: así no gasta la marca del parry.
 * La herida de Zhex funciona de otra manera y está en WoundDot.
 */
public class StatusDot : BaseDotInstance
{
    private const float TickInterval = 1f;

    public readonly DotType type;
    private PlayerStats owner;
    private float damagePerTick;
    private float remainingDuration;

    public override bool IsFinished => remainingDuration <= 0f;
    public float RemainingDamage => damagePerTick * Mathf.Ceil(remainingDuration);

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

    public static Color GetColor(DotType type)
    {
        return type switch
        {
            DotType.Burn => new Color(1f, 0.5f, 0f),
            DotType.Bleed => new Color(0.6f, 0f, 0.05f),
            _ => Color.black
        };
    }
}
