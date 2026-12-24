using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/*
 * EnemyCombat
 *
 * Gestiona todo el combate del enemigo:
 * - Recepción de daño
 * - Sistema de estabilidad
 * - Daño por contacto
 * - Interacción con parry
 * - Textos de daño
 * - Focus para el jugador por herirlo y matarlo
 */
public class EnemyCombat : MonoBehaviour
{
    // Enemigos vivos en la sala. Al morir, EnemyHealth desactiva este script y salen solos
    public static readonly HashSet<EnemyCombat> Alive = new();

    private EnemyStats stats;
    public EnemyHealth health;

    private DamageText activeDamageText;
    private EnemyBars bars;
    private Dictionary<object, float> damageTakenModifiers =
        new Dictionary<object, float>();
    [Header("Stability")]
    [Tooltip("Tiempo que tarda en rellenarse por completo la estabilidad rota.")]
    public float stabilityRegenDelay = 5f;
    private const float StabilityRegenInterval = 0.1f;
    private Coroutine stabilityRoutine;

    private bool parryAffected;
    public bool IsParryAffected => parryAffected;

    [Header("Contact Damage")]
    public float contactDamageCooldown = 1f;
    private bool canDealContactDamage = true;

    [Header("Attack Pause")]
    [Tooltip("Tiempo sin lanzar ataques después de hacer daño al jugador.")]
    public float attackPauseAfterDamage = 1.5f;
    private float attackPausedUntil = -1f;

    // Lo consultan las IA antes de lanzar un ataque
    public bool CanAttack => Time.time >= attackPausedUntil;

    // Cada cuarto de la vida máxima perdido da focus, una sola vez
    private const int HealthQuarters = 4;
    private const float FocusPerQuarter = 1f;
    private int quartersLost;

    // El Necromancer lo desactiva en los enemigos que invoca
    [HideInInspector] public bool givesRewards = true;

    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
        health = GetComponent<EnemyHealth>();
    }

    private void OnEnable()
    {
        Alive.Add(this);
    }

    private void OnDisable()
    {
        Alive.Remove(this);
    }

    public void AddDamageTakenModifier(object source, float percent)
    {
        damageTakenModifiers[source] = percent;
    }
    
    public void RemoveDamageTakenModifier(object source)
    {
        damageTakenModifiers.Remove(source);
    }
    
    private float GetDamageTakenMultiplier()
    {
        if (damageTakenModifiers.Count == 0)
            return 1f;

        float m = 1f;
        foreach (float p in damageTakenModifiers.Values)
            m *= (1f + p);

        return m;
    }
    /*
     * Recibe un golpe del jugador.
     * Cuando el daño ya está aplicado lanza OnDamageDealt, OnPlayerHit y, si muere, OnEnemyKilled.
     */
    public void ReceiveHit(
        DamageContext ctx,
        float stabilityBreak,
        float playerStabilityMultiplier
    )
    {
        if (health == null || health.isDead)
            return;

        HandleStability(stabilityBreak);

        float damageMultiplier = GetDamageTakenMultiplier();
        float finalDamage = ctx.damage * damageMultiplier;

        // Copia con el daño final: el contexto original no se modifica
        DamageContext finalCtx = ctx.ResolveFor(this, finalDamage);

        float healthBefore = stats.currentHealth;
        health.TakeDamage(finalCtx);

        // Se guarda antes de los eventos: un listener podría volver a golpear a este enemigo
        bool killed = health.isDead;

        // A un lado, para no tapar el número de los golpes
        if (ctx.textColor.HasValue)
            DamageTextSpawner.Instance.Spawn(transform.position + new Vector3(0.8f, 0.3f), Mathf.FloorToInt(finalDamage), ctx.textColor.Value);
        else
            SpawnDamageText(finalDamage, ctx.isCrit);

        ShowBars();

        if (killed)
            CombatDebug.EnemyKilled(this);

        Debug.Log(
            $"[EnemyCombat] Damage received: {ctx.damage} → {finalDamage} " +
            $"(x{damageMultiplier:F2})"
        );

        if (finalCtx.source == null)
            return;

        GiveFocus(finalCtx.source, killed, healthBefore);

        CombatEvents.OnDamageDealt?.Invoke(finalCtx.source, finalCtx);

        if (finalCtx.triggersOnHit)
            CombatEvents.OnPlayerHit?.Invoke(finalCtx.source, finalCtx);

        if (killed)
            CombatEvents.OnEnemyKilled?.Invoke(finalCtx.source, this);
    }

    /*
     * Un golpe fuerte puede quitar varios cuartos de una vez, y los da todos. El último
     * se da al morir, junto al focus propio de cada enemigo.
     */
    private void GiveFocus(PlayerStats player, bool killed, float healthBefore)
    {
        float lost = 1f - (stats.currentHealth / stats.baseHealth);

        // Margen: 0,25 exacto puede quedar en 0,2499999
        int quarters = Mathf.Clamp(Mathf.FloorToInt((lost * HealthQuarters) + 0.0001f), 0, HealthQuarters);
        float amount = Mathf.Max(0, quarters - quartersLost) * FocusPerQuarter;
        quartersLost = Mathf.Max(quartersLost, quarters);

        if (killed)
            amount += stats.focusOnKill;

        if (!givesRewards)
            amount = 0f;

        float focusBefore = player.currentFocus;
        player.GainFocus(amount);
        CombatDebug.FocusGained(this, player, killed, healthBefore, focusBefore);
    }

    /*
     * Manejo de estabilidad
     */
    private void HandleStability(float stabilityBreak)
    {
        if (stats.stabilityBroken)
            return;

        stats.currentStability -= stabilityBreak;

        if (stats.currentStability <= 0f)
        {
            stats.currentStability = 0f;
            stats.stabilityBroken = true;

            if (stabilityRoutine != null)
                StopCoroutine(stabilityRoutine);

            stabilityRoutine = StartCoroutine(RegenerateStability());
        }
    }

    /*
     * Rellena la estabilidad rota cada 0,1 s hasta su máximo.
     * Cada paso es una fracción del máximo del enemigo: todos tardan stabilityRegenDelay,
     * sea cual sea su tipo o nivel. Sigue rota hasta completarse.
     */
    private IEnumerator RegenerateStability()
    {
        float start = Time.time;

        while (Time.time - start < stabilityRegenDelay)
        {
            // Pasos según el tiempo real: los FPS no cambian la duración total
            int steps = Mathf.FloorToInt((Time.time - start) / StabilityRegenInterval);
            float progress = Mathf.Clamp01(steps * StabilityRegenInterval / stabilityRegenDelay);

            stats.currentStability = stats.baseStability * progress;
            yield return null;
        }

        stats.currentStability = stats.baseStability;
        stats.stabilityBroken = false;
    }

    /*
     * Daño por contacto. No depende de CanAttack: tocar al enemigo siempre daña
     */
    private void OnTriggerStay2D(Collider2D other)
    {
        if (!canDealContactDamage)
            return;

        if (!other.CompareTag("Player"))
            return;

        PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
        if (playerHealth == null)
            return;

        playerHealth.TakeDamage(stats.baseDamage, this);
        StartCoroutine(ContactDamageCooldown());
    }

    /*
     * PlayerHealth avisa cuando un ataque o un contacto de este enemigo ha hecho daño.
     */
    public void OnPlayerDamaged()
    {
        attackPausedUntil = Time.time + attackPauseAfterDamage;
        CombatDebug.PlayerDamaged(this);
    }

    private IEnumerator ContactDamageCooldown()
    {
        canDealContactDamage = false;
        yield return new WaitForSeconds(contactDamageCooldown);
        canDealContactDamage = true;
    }

    /*
     * Parry. Muestra las barras: su reborde indica que el enemigo está marcado
     */
    public void SetParryAffected()
    {
        parryAffected = true;

        if (health.isDead)
            return;

        ShowBars();
    }

    public bool ConsumeParryAffected()
    {
        if (!parryAffected)
            return false;

        parryAffected = false;
        return true;
    }

    /*
     * Textos de daño
     */
    private void SpawnDamageText(float damage, bool isCrit)
    {
        int dmgInt = Mathf.FloorToInt(damage);
        Vector3 pos = transform.position + Vector3.up * 0.5f;

        if (activeDamageText == null)
        {
            activeDamageText = DamageTextSpawner.Instance.Spawn(
                pos,
                dmgInt,
                isCrit
            );
        }
        else
        {
            activeDamageText.SetWorldPosition(pos);
            activeDamageText.AddDamage(
                dmgInt,
                isCrit,
                DamageTextSpawner.Instance.config
            );
        }
    }

    /*
     * Barras de vida y estabilidad. Se crean con el primer golpe o parry
     */
    private void ShowBars()
    {
        if (bars == null)
            bars = EnemyBars.Create(stats);

        bars.Show();
    }

    private void OnDestroy()
    {
        if (activeDamageText != null)
            Destroy(activeDamageText.gameObject);
    }
}
