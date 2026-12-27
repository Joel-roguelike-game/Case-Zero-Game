using UnityEngine;

/*
 * WoundDot
 *
 * Herida de Zhex: un daño acumulado que sale poco a poco. Cada segundo hace una parte de lo
 * que queda y la resta. Sin recibir disparos se pausa, pero no se pierde.
 *
 * No vuelve a multiplicarse por nada: lo guardado ya es daño final. Los números están en
 * ZhexPassive.
 */
public class WoundDot : BaseDotInstance
{
    private const float TickInterval = 1f;

    private readonly PlayerStats owner;
    private readonly ZhexPassive rules;
    private float activeUntil;

    public float Amount { get; private set; }

    public override bool IsPaused => Time.time >= activeUntil;
    public override bool IsFinished => Amount <= 0f;

    // De 0 a 1: con 1, cada segundo ya hace el máximo posible
    public float Intensity => Mathf.Clamp01(Amount * rules.tickPercent / 100f / rules.GetMaxTick(owner));

    public WoundDot(PlayerStats owner, ZhexPassive rules)
    {
        this.owner = owner;
        this.rules = rules;
    }

    public void Add(float amount)
    {
        Amount += amount;
        KeepActive(rules.pauseTime);
    }

    // De 0 a 1. Con 1 no queda nada
    public void Remove(float part)
    {
        Amount *= 1f - part;
    }

    // Nunca acorta el tiempo que ya le quedaba
    public void KeepActive(float seconds)
    {
        activeUntil = Mathf.Max(activeUntil, Time.time + seconds);
    }

    public override void Tick(EnemyCombat enemy)
    {
        // El frame en el que se pausa aún cuenta: si no, el daño del segundo exacto saldría o
        // no según los FPS
        bool paused = Time.time - Time.deltaTime >= activeUntil;

        // Un jefe invulnerable no recibiría el daño, y la herida se gastaría para nada
        if (paused || enemy.IsInvulnerable)
            return;

        tickTimer += Time.deltaTime;

        if (tickTimer < TickInterval)
            return;

        tickTimer -= TickInterval;
        float damage = Mathf.Min(Amount * rules.tickPercent / 100f, rules.GetMaxTick(owner));

        // Una parte de lo que queda nunca llega a cero: el final sale de una vez
        if (damage < rules.minTick)
            damage = Amount;

        // Se resta antes de hacer daño: si lo mata, la plaga pasa justo lo que queda
        Amount -= damage;
        PlayerAttack.HitExact(owner, enemy, damage, StatusDot.GetColor(DotType.Wound));
    }
}
