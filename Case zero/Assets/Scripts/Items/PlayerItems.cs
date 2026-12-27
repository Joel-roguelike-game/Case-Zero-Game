using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * PlayerItems
 *
 * Los objetos que lleva el jugador, seis como mucho. Escucha el combate y se lo cuenta a
 * cada objeto: así las pasivas no tienen que suscribirse a nada ni acordarse de quitarse.
 *
 * Lo crea PlayerStats, que lo vacía al cargar una clase.
 */
public class PlayerItems : MonoBehaviour
{
    public const int MaxItems = 6;

    private readonly List<SOItem> items = new();
    private PlayerStats stats;
    private PlayerHealth health;

    public IReadOnlyList<SOItem> Items => items;
    public bool IsFull => items.Count >= MaxItems;

    // Cambia con cada objeto que entra o sale: la interfaz solo se vuelve a dibujar entonces
    public int Version { get; private set; }

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        health = GetComponent<PlayerHealth>();
    }

    private void OnEnable()
    {
        CombatEvents.OnDamageDealt += OnDamageDealt;
        CombatEvents.OnPlayerHit += OnPlayerHit;
        CombatEvents.OnEnemyKilled += OnEnemyKilled;
        CombatEvents.OnStabilityBroken += OnStabilityBroken;
        CombatEvents.OnDash += OnDash;
        CombatEvents.OnParry += OnParry;
        CombatEvents.OnParrySuccess += OnParrySuccess;
        CombatEvents.OnActiveUsed += OnActiveUsed;
        CombatEvents.OnPlayerDamaged += OnPlayerDamaged;
        CombatEvents.OnRoomStarted += OnRoomStarted;
    }

    // CombatEvents es estático: sin esto seguiría llamando a este jugador tras recargar
    private void OnDisable()
    {
        CombatEvents.OnDamageDealt -= OnDamageDealt;
        CombatEvents.OnPlayerHit -= OnPlayerHit;
        CombatEvents.OnEnemyKilled -= OnEnemyKilled;
        CombatEvents.OnStabilityBroken -= OnStabilityBroken;
        CombatEvents.OnDash -= OnDash;
        CombatEvents.OnParry -= OnParry;
        CombatEvents.OnParrySuccess -= OnParrySuccess;
        CombatEvents.OnActiveUsed -= OnActiveUsed;
        CombatEvents.OnPlayerDamaged -= OnPlayerDamaged;
        CombatEvents.OnRoomStarted -= OnRoomStarted;
    }

    // =========================
    // INVENTARIO
    // =========================

    // Dos iguales no se pueden llevar: sus pasivas no están pensadas para sumarse
    public bool Has(SOItem item) => items.Exists(owned => owned.name == item.name);

    /*
     * Lo guarda en el primer hueco libre. Devuelve false si no cabe o ya lo lleva.
     */
    public bool TryAdd(SOItem item)
    {
        if (IsFull || Has(item))
            return false;

        items.Add(item);
        ChangeStats(() => item.Equip(stats));
        return true;
    }

    /*
     * Cambia el de ese hueco y devuelve el que había.
     */
    public SOItem Replace(int slot, SOItem item)
    {
        SOItem old = items[slot];
        items[slot] = item;

        ChangeStats(() =>
        {
            old.Unequip();
            item.Equip(stats);
        });

        return old;
    }

    public void Clear()
    {
        foreach (SOItem item in items)
            item.Unequip();

        items.Clear();
        Version++;
    }

    /*
     * Vida y energía conservan su proporción: media vida sigue siendo media vida. Si
     * llegaran llenas, soltar y coger el mismo objeto curaría gratis.
     */
    private void ChangeStats(Action change)
    {
        float healthPart = stats.currentHp / stats.maxHP.Current;
        float staminaPart = stats.currentStamina / stats.maxStamina.Current;
        change();
        stats.currentHp = healthPart * stats.maxHP.Current;
        stats.currentStamina = staminaPart * stats.maxStamina.Current;
        Version++;
    }

    // =========================
    // AVISOS A LOS OBJETOS
    // =========================

    private bool IsMine(PlayerStats source) => source == stats && !health.IsDead;

    private void Update()
    {
        if (!health.IsDead)
            items.ForEach(item => item.Tick());
    }

    private void OnDamageDealt(PlayerStats source, DamageContext ctx)
    {
        if (IsMine(source))
            items.ForEach(item => item.OnDamage(ctx));
    }

    private void OnPlayerHit(PlayerStats source, DamageContext ctx)
    {
        if (!IsMine(source))
            return;

        // Se mira antes: el primer objeto podría ponerle un sangrado y cambiar la respuesta
        bool hadDot = EnemyDotController.HasAny(ctx.target);
        items.ForEach(item => item.OnHit(ctx, hadDot));
    }

    private void OnEnemyKilled(PlayerStats source, EnemyCombat enemy)
    {
        if (IsMine(source))
            items.ForEach(item => item.OnKill(enemy));
    }

    private void OnStabilityBroken(PlayerStats source, EnemyCombat enemy)
    {
        if (IsMine(source))
            items.ForEach(item => item.OnStabilityBroken(enemy));
    }

    private void OnDash(PlayerStats source)
    {
        if (IsMine(source))
            items.ForEach(item => item.OnDash());
    }

    private void OnParry(PlayerStats source)
    {
        if (IsMine(source))
            items.ForEach(item => item.OnParry());
    }

    private void OnParrySuccess(PlayerStats source, EnemyCombat enemy)
    {
        if (IsMine(source))
            items.ForEach(item => item.OnParrySuccess());
    }

    private void OnActiveUsed(PlayerStats source, float focus)
    {
        if (IsMine(source))
            items.ForEach(item => item.OnActiveUsed(focus));
    }

    private void OnPlayerDamaged(PlayerStats source, float damage)
    {
        if (IsMine(source))
            items.ForEach(item => item.OnDamaged());
    }

    private void OnRoomStarted()
    {
        if (!health.IsDead)
            items.ForEach(item => item.OnRoomStarted());
    }

    // =========================
    // LO QUE PREGUNTA EL COMBATE
    // =========================

    // PlayerHealth pregunta antes de morir. Basta con que uno lo evite
    public bool TryPreventDeath() => items.Exists(item => item.PreventDeath());

    // Se suman entre ellos: dos objetos de +20 % dan un 40 %
    public float GetDamageMultiplier(EnemyCombat enemy, DamageContext ctx)
    {
        float percent = 0f;

        foreach (SOItem item in items)
            percent += item.GetDamageBonus(enemy, ctx);

        return stats.allDamage.Current + (percent / 100f);
    }

    public float ExtraBrokenTime
    {
        get
        {
            float seconds = 0f;

            foreach (SOItem item in items)
                seconds += item.ExtraBrokenTime;

            return seconds;
        }
    }
}
