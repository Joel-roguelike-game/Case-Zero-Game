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
    // El golpe que deja a un enemigo sin estabilidad, después de hacer su daño
    public static Action<PlayerStats, EnemyCombat> OnStabilityBroken;
    // Al lanzar la habilidad activa, con el focus que ha costado
    public static Action<PlayerStats, float> OnActiveUsed;
    // Al perder vida por un ataque y seguir vivo, con el daño recibido
    public static Action<PlayerStats, float> OnPlayerDamaged;
    // Al empezar cualquier sala, también las que no tienen enemigos
    public static Action OnRoomStarted;
    public static Action<PlayerStats> OnPlayerDeath;
    public static Action<PlayerStats, AttackContext> OnPlayerAttack; // clave para ecos
}