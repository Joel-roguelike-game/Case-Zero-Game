using UnityEngine;
using System.Collections.Generic;

/*
 * PlayerHealth
 * 
 * Gestiona la vida del jugador y el daño recibido.
 * Controla:
 * - Invulnerabilidad tras recibir daño
 * - Parpadeo visual
 * - Invulnerabilidad especial durante parry, dash y algunas habilidades
 * - Interacción con el sistema de parry de los enemigos
 * - Muerte del jugador
 */
public class PlayerHealth : MonoBehaviour
{
    private PlayerStats stats;
    private SpriteRenderer sr;

    public bool IsDead { get; private set; }

    private float hpRegenTimer;
    private float timeSinceLastHit;
    
    [Header("Invulnerability")]
    public float invulDuration = 0.5f;
    public float blinkInterval = 0.1f;

    [Tooltip("Tiempo mínimo para que el mismo ataque continuo vuelva a contar como parry. Algo menor que el cooldown de contacto (1 s).")]
    public float parryRepeatInterval = 0.9f;

    // Cada invulnerabilidad termina en su propio momento y no afecta a las demás
    private float damageInvulUntil = -1f;
    private float dashInvulUntil = -1f;
    private float parryInvulUntil = -1f;
    private float skillInvulUntil = -1f;

    private float damageInvulStart;
    private bool feedbackActive;

    // Último momento en que cada ataque contó como parry
    private readonly Dictionary<Object, float> parriedAttacks = new();

    private bool IsDamageInvulnerable => Time.time < damageInvulUntil;
    private bool IsDashInvulnerable => Time.time < dashInvulUntil;
    private bool IsSkillInvulnerable => Time.time < skillInvulUntil;
    public bool IsParrying => Time.time < parryInvulUntil;
    private bool IsInvulnerable => IsDamageInvulnerable || IsDashInvulnerable || IsSkillInvulnerable || IsParrying;

    [Header("Lifesteal")]
    public float lifestealCooldown = 1f;
    private float lastLifestealTime = -999f;


    /*
     * Obtiene referencias a las estadísticas del jugador
     * y al SpriteRenderer para efectos visuales.
     */
    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        sr = GetComponentInChildren<SpriteRenderer>();
    }
    
    /*
     * Actualiza el feedback de invulnerabilidad y la regeneración de vida.
     */
    private void Update()
    {
        if (IsDead)
            return;

        UpdateInvulnerabilityFeedback();

        timeSinceLastHit += Time.deltaTime;

        if (timeSinceLastHit < 1f || IsInvulnerable)
            return;

        hpRegenTimer += Time.deltaTime;

        if (hpRegenTimer >= 1f)
        {
            stats.currentHp += stats.hpRegen.Current;
            stats.currentHp = Mathf.Min(
                stats.currentHp,
                stats.maxHP.Current
            );

            hpRegenTimer = 0f;
        }
    }

    /*
     * Recibe un ataque enemigo:
     * - Con parry activo, lo bloquea y cuenta el parry.
     * - Con otra invulnerabilidad activa, lo ignora.
     * - En otro caso, aplica el daño.
     *
     * attack identifica ataques sueltos, como un proyectil. Sin él, el ataque
     * se identifica por el enemigo. Devuelve si ha quitado vida.
     */
    public bool TakeDamage(float dmg, EnemyCombat source = null, Object attack = null)
    {
        if (IsDead)
            return false;

        Object attackKey = attack != null ? attack : source;

        if (IsParrying)
            TryCountParry(source, attackKey);
        else if (!IsInvulnerable)
        {
            ApplyDamage(dmg);

            if (source != null)
                source.OnPlayerDamaged();

            return true;
        }

        return false;
    }

    private void ApplyDamage(float dmg)
    {
        stats.currentHp = Mathf.Max(stats.currentHp - dmg, 0f);
        timeSinceLastHit = 0f;

        damageInvulStart = Time.time;
        damageInvulUntil = Time.time + invulDuration;

        if (stats.currentHp <= 0f && !stats.Items.TryPreventDeath())
            Die();
        else
            CombatEvents.OnPlayerDamaged?.Invoke(stats, dmg);
    }

    /*
     * Muerte del jugador: deja de moverse, atacar y usar habilidades, y los enemigos
     * ya no lo golpean. GameMenu escucha OnPlayerDeath y muestra la pantalla de muerte.
     */
    private void Die()
    {
        IsDead = true;

        stats.DeactivateClass();
        GetComponent<PlayerInputController>().SetInputActive(false);

        // Desactivar un script no detiene sus corrutinas (dash y parry)
        PlayerMovement movement = GetComponent<PlayerMovement>();
        movement.StopAllCoroutines();
        movement.enabled = false;
        GetComponent<WeaponHandler>().enabled = false;

        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        GetComponent<Collider2D>().enabled = false;

        // Si queda cámara lenta de un parry, terminaría durante la pausa y la quitaría
        if (SlowMotionController.Instance != null)
            SlowMotionController.Instance.Cancel();

        sr.enabled = true;
        sr.color = Color.gray;

        CombatEvents.OnPlayerDeath?.Invoke(stats);
    }

    /*
     * Cuenta el parry una sola vez por ataque. Un ataque continuo, como un charco,
     * solo vuelve a contar tras parryRepeatInterval.
     */
    private void TryCountParry(EnemyCombat source, Object attackKey)
    {
        if (source == null)
            return;

        if (parriedAttacks.TryGetValue(attackKey, out float lastTime) &&
            Time.time - lastTime < parryRepeatInterval)
            return;

        parriedAttacks[attackKey] = Time.time;

        source.SetParryAffected();
        CombatEvents.OnParrySuccess?.Invoke(stats, source);
        SlowMotionController.Instance.TriggerParrySlow();
        GetComponent<PlayerMovement>().GrantFreeDash();
    }

    /*
     * Rojo durante el parry, amarillo durante el dash, celeste con una habilidad y
     * parpadeo tras recibir daño.
     */
    private void UpdateInvulnerabilityFeedback()
    {
        if (!IsInvulnerable)
        {
            if (feedbackActive)
            {
                sr.enabled = true;
                sr.color = Color.white;
                feedbackActive = false;
            }

            return;
        }

        feedbackActive = true;

        if (IsParrying)
        {
            sr.enabled = true;
            sr.color = Color.red;
        }
        else if (IsDashInvulnerable)
        {
            sr.enabled = true;
            sr.color = Color.yellow;
        }
        else if (IsSkillInvulnerable)
        {
            sr.enabled = true;
            sr.color = Color.cyan;
        }
        else
        {
            float interval = Mathf.Max(blinkInterval, 0.01f);
            int blink = Mathf.FloorToInt((Time.time - damageInvulStart) / interval);
            sr.enabled = blink % 2 != 0;
            sr.color = Color.white;
        }
    }

    /*
     * Activa la invulnerabilidad del parry. Si ya hay una más larga
     * (Represalia de Caela), no la acorta.
     */
    public void StartParryInvulnerability(float duration)
    {
        // Un parry nuevo puede volver a contar cualquier ataque
        if (!IsParrying)
            parriedAttacks.Clear();

        parryInvulUntil = Mathf.Max(parryInvulUntil, Time.time + duration);
    }

    // La corta antes de tiempo. Las otras invulnerabilidades siguen
    public void EndParryInvulnerability()
    {
        parryInvulUntil = -1f;
    }

    /*
     * Activa la invulnerabilidad del dash.
     */
    public void StartDashInvulnerability(float duration)
    {
        dashInvulUntil = Mathf.Max(dashInvulUntil, Time.time + duration);
    }

    /*
     * Invulnerabilidad de una habilidad: ignora los ataques, sin contar como parry ni
     * como dash.
     */
    public void StartSkillInvulnerability(float duration)
    {
        skillInvulUntil = Mathf.Max(skillInvulUntil, Time.time + duration);
    }

    /*
     * Aplica curación por lifesteal al jugador si el cooldown lo permite.
     * Un golpe sin robo de vida no gasta el cooldown.
     */
    public void TryApplyLifesteal()
    {
        if (Time.time < lastLifestealTime + lifestealCooldown)
            return;

        float percentHeal = stats.maxHP.Current * (stats.lifestealPercent.Current / 100f);

        float flatHeal = stats.lifestealFlat.Current;

        float totalHeal = percentHeal + flatHeal;

        if (totalHeal <= 0f)
            return;

        lastLifestealTime = Time.time;

        Heal(totalHeal);
    }

    
    /*
     * Cura al jugador sin superar la vida máxima.
     */
    public void Heal(float amount)
    {
        // Un proyectil lanzado antes de morir aún puede acertar
        if (IsDead)
            return;

        stats.currentHp =
            Mathf.Min(stats.currentHp + amount, stats.maxHP.Current);
    }
    public void HealPercent(float percent)
    {
        if (percent <= 0f)
            return;

        float amount = stats.maxHP.Current * percent;
        Heal(amount);
    }
}
