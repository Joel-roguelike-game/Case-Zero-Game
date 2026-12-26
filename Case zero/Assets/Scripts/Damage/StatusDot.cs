using UnityEngine;

public enum DotType
{
    Burn,
    Bleed,
    Seed
}

/*
 * StatusDot
 *
 * Quemadura, sangrado o semillas de Zhex: daño fijo una vez por segundo, con números de su color. No es
 * crítico, no rompe la estabilidad y no cuenta como golpe: así no gasta el bonus de
 * Caela ni la marca del parry.
 */
public class StatusDot : BaseDotInstance
{
    private const float TickInterval = 1f;

    public readonly DotType type;
    public int Stacks { get; private set; }
    private PlayerStats owner;
    private float damagePerTick;

    public StatusDot(DotType type)
    {
        this.type = type;
    }

    // Al repetirlo se renueva, sin adelantar ni retrasar el siguiente daño
    public void Refresh(PlayerStats player, float damage, float duration, int stacks, int maxStacks)
    {
        Stacks = Mathf.Min(Stacks + stacks, maxStacks);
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

        DamageContext ctx = DamageCalculator.CreatePureDamage(owner, damagePerTick * Stacks, false);
        ctx.triggersOnHit = false;
        ctx.textColor = GetColor(type);
        enemy.ReceiveHit(ctx, 0f, 1f);
    }

    public float RemainingDamage => damagePerTick * Stacks * Mathf.Ceil(remainingDuration);

    // Devuelve el daño que quedaba por hacer
    public override float Explode()
    {
        float total = RemainingDamage;
        remainingDuration = 0f;
        return total;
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
