using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * LeveePassive (Deductor)
 *
 * - Más probabilidad y daño de crítico. La velocidad por encima de la base también se
 *   convierte en probabilidad de crítico.
 * - Los críticos dan acumulaciones de deducción, una por segundo como mucho. Cada una da
 *   velocidad. Tras un rato sin ganar ninguna, se pierden de una en una.
 * - Con todas, la barra se pone roja y ya no se pierden. Tras un momento, el siguiente disparo es
 *   el definitivo: hace mucho más daño y, si es crítico, daña también a los que estén cerca.
 * - Cuando la barra llena se gasta, o se vacía sin gastarse, no se puede llenar durante un
 *   tiempo. Perder las cargas poco a poco no tiene espera.
 *
 * LeveeActive usa Fill y SkipWait.
 */
[CreateAssetMenu(menuName = "Classes/Passives/LeveePassive")]
public class LeveePassive : SOClassPassive
{
    private static readonly Color MeterColor = new Color(0.68f, 0.3f, 0.85f);
    private static readonly Color FullColor = new Color(0.95f, 0.15f, 0.15f);

    [Header("Críticos")]
    public float critChanceBonus = 10f;
    public float critDamageBonus = 50f;
    [Tooltip("Puntos de probabilidad de crítico por cada punto de velocidad por encima de la base: 5 es un 500 %.")]
    public float critPerExtraSpeed = 5f;

    [Header("Deducción")]
    public int maxStacks = 6;
    public float speedPerStack = 0.03f;
    [Tooltip("Segundos sin ganar ninguna antes de perder la primera.")]
    public float lossDelay = 10f;
    [Tooltip("Segundos entre una pérdida y la siguiente.")]
    public float lossInterval = 5f;
    [Tooltip("Tiempo mínimo entre una acumulación y la siguiente.")]
    public float stackInterval = 1f;
    [Tooltip("Segundos sin poder llenar la barra después de gastarla o de no gastarla a tiempo.")]
    public float emptyWait = 12f;

    [Header("Disparo definitivo")]
    [Tooltip("Desde que la barra se llena hasta que se puede usar.")]
    public float finisherDelay = 1f;
    [Tooltip("Lo que aguanta la barra llena sin gastarse.")]
    public float fullDuration = 6f;
    [Tooltip("Sobre el daño normal de ese disparo.")]
    public float finisherPercent = 250f;
    [Tooltip("Parte de ese daño que reciben los demás si es crítico.")]
    public float sharedDamagePart = 0.25f;
    [Tooltip("A qué distancia del golpeado llega, hasta el borde del otro enemigo.")]
    public float sharedRange = 4f;

    [Header("Pistas clave, en orden")]
    [Tooltip("1: parte de la munición máxima que da lanzar el disparo definitivo.")]
    public float finisherAmmoPart = 0.05f;
    [Tooltip("2: sustituye a finisherPercent.")]
    public float upgradedFinisherPercent = 350f;
    [Tooltip("3: sustituye a sharedDamagePart.")]
    public float upgradedSharedPart = 0.4f;

    private class State
    {
        public int stacks;
        public float nextStackTime;

        // Estas dos, en segundos de combate (CombatClock)
        public float nextLossTime;
        public float fullSince;

        public bool full;
        public float lockedUntil;
        public bool skipNextWait;

        // El golpe del disparo definitivo, mientras se aplica
        public bool finishing;
        public DamageContext finisherHit;
    }

    private readonly Dictionary<PlayerStats, State> states = new();

    public override string GetDetails(SOPlayerClass c)
    {
        return Texts.Get("LeveePassive.details", critChanceBonus, critDamageBonus, critPerExtraSpeed, stackInterval, speedPerStack * 100f, lossDelay, lossInterval, maxStacks, finisherDelay, finisherPercent, sharedDamagePart * 100f, fullDuration, emptyWait, sharedRange);
    }

    public override string[] GetUpgrades() => new[]
    {
        Texts.Get("LeveePassive.upgrade1", finisherAmmoPart * 100f),
        Texts.Get("LeveePassive.upgrade2", upgradedFinisherPercent, finisherPercent),
        Texts.Get("LeveePassive.upgrade3", upgradedSharedPart * 100f, sharedDamagePart * 100f),
        Texts.Get("LeveePassive.upgrade4")
    };

    public override ClassMeter? GetMeter(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return null;

        float wait = state.lockedUntil - Time.time;
        ClassMeter meter = new ClassMeter(Texts.Get("LeveePassive.bar"), state.stacks, maxStacks, state.full ? FullColor : MeterColor);

        if (wait > 0f)
            meter.seconds = wait;

        return meter;
    }

    public override void Activate(PlayerStats stats)
    {
        State state = states[stats] = new State();
        stats.critDamage.SetFlat(this, critDamageBonus);
        CombatEvents.OnPlayerHit += OnHit;
        CombatEvents.OnPlayerShot += OnShot;
        stats.StartCoroutine(Tick(stats, state));
    }

    public override void Deactivate(PlayerStats stats)
    {
        CombatEvents.OnPlayerHit -= OnHit;
        CombatEvents.OnPlayerShot -= OnShot;
        stats.critChance.RemoveModifiers(this);
        stats.critDamage.RemoveModifiers(this);
        stats.moveSpeed.RemoveModifiers(this);
        states.Remove(stats);
    }

    // =========================
    // BARRA
    // =========================

    /*
     * La velocidad puede cambiar por cualquier otra cosa, así que el crítico que sale de ella
     * se recalcula en cada frame.
     */
    private IEnumerator Tick(PlayerStats stats, State state)
    {
        while (true)
        {
            if (state.full && CombatClock.Now >= state.fullSince + fullDuration)
                Empty(stats, state);
            else if (!state.full && state.stacks > 0 && CombatClock.Now >= state.nextLossTime)
            {
                state.stacks--;
                state.nextLossTime = CombatClock.Now + lossInterval;
                ApplySpeed(stats, state);
            }

            ApplyCritChance(stats);
            yield return null;
        }
    }

    private void OnHit(PlayerStats stats, DamageContext ctx)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        if (state.finishing)
            state.finisherHit = ctx;

        if (!ctx.isCrit || state.full || Time.time < state.lockedUntil || Time.time < state.nextStackTime)
            return;

        state.nextStackTime = Time.time + stackInterval;
        state.nextLossTime = CombatClock.Now + lossDelay;
        state.stacks++;

        if (state.stacks >= maxStacks)
            SetFull(state);

        ApplySpeed(stats, state);
    }

    /*
     * La activa llena la barra de golpe, aunque estuviera en espera.
     */
    public void Fill(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        state.stacks = maxStacks;
        state.lockedUntil = 0f;
        state.skipNextWait = false;
        SetFull(state);
        ApplySpeed(stats, state);
    }

    // Quita la espera en marcha o, si la barra aún está llena, la que vendrá al vaciarse
    public void SkipWait(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        if (state.full)
            state.skipNextWait = true;
        else
            state.lockedUntil = 0f;
    }

    private static void SetFull(State state)
    {
        state.full = true;
        state.fullSince = CombatClock.Now;
    }

    // Solo para la barra llena: es lo que empieza la espera
    private void Empty(PlayerStats stats, State state)
    {
        state.stacks = 0;
        state.full = false;
        state.lockedUntil = state.skipNextWait ? 0f : Time.time + emptyWait;
        state.skipNextWait = false;
        ApplySpeed(stats, state);
    }

    private void ApplySpeed(PlayerStats stats, State state)
    {
        stats.moveSpeed.SetPercent(this, speedPerStack * state.stacks);
        ApplyCritChance(stats);
    }

    // Ir más lento de lo normal no quita probabilidad de crítico
    private void ApplyCritChance(PlayerStats stats)
    {
        float extraSpeed = Mathf.Max(0f, stats.moveSpeed.Current - stats.moveSpeed.Base);
        stats.critChance.SetFlat(this, critChanceBonus + (extraSpeed * critPerExtraSpeed));
    }

    // =========================
    // DISPARO DEFINITIVO
    // =========================

    /*
     * La barra se gasta al disparar, acierte o no.
     */
    private void OnShot(PlayerStats stats, Shot shot)
    {
        if (!states.TryGetValue(stats, out State state) || !state.full || CombatClock.Now < state.fullSince + finisherDelay)
            return;

        // Se guarda ahora: al vaciar la barra se pierde velocidad y, con ella, crítico
        float critChance = stats.critChance.Current;
        shot.color = FullColor;
        shot.firstImpact = enemy => Finish(stats, state, shot, enemy, critChance);

        if (stats.PassiveUpgrades >= 1)
            stats.GainAmmo(Mathf.RoundToInt(stats.weaponRanged.maxAmmo * finisherAmmoPart));

        Empty(stats, state);
    }

    /*
     * Sustituye al primer impacto del disparo: el mismo golpe, con más daño. Así crece con
     * cualquier arma y con lo que le haya cambiado su evolución.
     */
    private void Finish(PlayerStats stats, State state, Shot shot, EnemyCombat enemy, float critChance)
    {
        float percent = stats.PassiveUpgrades >= 2 ? upgradedFinisherPercent : finisherPercent;
        float sharedPart = stats.PassiveUpgrades >= 3 ? upgradedSharedPart : sharedDamagePart;
        bool alwaysCrit = stats.PassiveUpgrades >= 4;

        // OnHit guarda el golpe ya resuelto: hace falta saber si es crítico y cuánto ha hecho
        state.finisherHit = null;
        state.finishing = true;
        PlayerAttack.HitWithWeapon(stats, enemy, AttackType.Ranged, percent / 100f, shot.damage, shot.damagePercent,
            shot.forceCrit || alwaysCrit, shot.extraCritDamage + (alwaysCrit ? critChance : 0f));
        state.finishing = false;

        if (state.finisherHit == null || !state.finisherHit.isCrit)
            return;

        // Copia: los que mueren salen de Alive. A los dormidos no les llega. isFinal: ese daño ya llevaba los aumentos
        foreach (EnemyCombat other in new List<EnemyCombat>(EnemyCombat.Alive))
            if (other != enemy && !other.IsAsleep && PlayerAttack.IsInRadius(other, enemy.transform.position, sharedRange))
                PlayerAttack.HitDirect(stats, other, state.finisherHit.damage * sharedPart, true);
    }
}
