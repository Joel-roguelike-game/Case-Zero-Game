// CombatEvents.cs
using System;

public static class CombatEvents
{
    // Golpe ya aplicado: ctx lleva el daño final y el enemigo (ctx.target)
    public static Action<PlayerStats, DamageContext> OnPlayerHit;
    // Todo el daño del jugador, también el de pasivas que no lanzan OnPlayerHit
    public static Action<PlayerStats, DamageContext> OnDamageDealt;
    public static Action<PlayerStats> OnParrySuccess;
    public static Action<PlayerStats> OnDash;
    public static Action<PlayerStats> OnParry;
    public static Action<PlayerStats> OnDashEvade;
    public static Action<PlayerStats, EnemyCombat> OnEnemyKilled;
    public static Action<PlayerStats> OnPlayerDeath;
    public static Action<PlayerStats, AttackContext> OnPlayerAttack; // clave para ecos
}