// CombatEvents.cs
using System;

public static class CombatEvents
{
    // Golpe ya aplicado: ctx lleva el daño final y el enemigo (ctx.target)
    public static Action<PlayerStats, DamageContext> OnPlayerHit;
    // Todo el daño del jugador, también el de pasivas que no lanzan OnPlayerHit
    public static Action<PlayerStats, DamageContext> OnDamageDealt;
    // Cada enemigo alcanzado por un golpe melee, después de recibir su daño
    public static Action<PlayerStats, EnemyCombat> OnMeleeHit;
    // Una vez por disparo, antes de crear sus proyectiles: quien escucha puede cambiarlo
    public static Action<PlayerStats, Shot> OnPlayerShot;
    public static Action<PlayerStats> OnParrySuccess;
    public static Action<PlayerStats> OnDash;
    public static Action<PlayerStats> OnParry;
    // Al empezar a beber
    public static Action<PlayerStats> OnPotion;
    public static Action<PlayerStats> OnDashEvade;
    public static Action<PlayerStats, EnemyCombat> OnEnemyKilled;
    public static Action<PlayerStats> OnPlayerDeath;
    public static Action<PlayerStats, AttackContext> OnPlayerAttack; // clave para ecos
}