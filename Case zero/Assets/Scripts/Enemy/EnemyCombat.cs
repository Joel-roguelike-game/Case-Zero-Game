using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using Random = UnityEngine.Random;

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
 * - Parálisis y aturdimiento
 */
public class EnemyCombat : MonoBehaviour
{
    // Enemigos vivos en la sala. Al morir, EnemyHealth desactiva este script y salen solos
    public static readonly HashSet<EnemyCombat> Alive = new();

    private EnemyStats stats;
    public EnemyHealth health;

    private DamageText activeDamageText;
    private EnemyBars bars;

    // null en los enemigos normales
    private Boss boss;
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

    // Un jefe lo desactiva en los ataques en los que su cuerpo golpea de otra forma
    [HideInInspector] public bool dealsContactDamage = true;

    [Header("Attack Pause")]
    [Tooltip("Tiempo sin lanzar ataques después de hacer daño al jugador.")]
    public float attackPauseAfterDamage = 1.5f;
    private float attackPausedUntil = -1f;

    // Lo consultan las IA antes de lanzar un ataque
    public bool CanAttack => Time.time >= attackPausedUntil;

    [Header("Aturdimiento (los jefes no)")]
    [Tooltip("Segundos sin moverse ni atacar cuando se rompe su estabilidad.")]
    public float breakStunTime = 2f;
    [Tooltip("Los mismos, cuando el jugador bloquea uno de sus ataques con un parry.")]
    public float parryStunTime = 1f;

    private float paralyzedUntil = -1f;
    public bool IsParalyzed => Time.time < paralyzedUntil;

    public bool IsBoss => boss != null;

    // Los jefes, un momento al llegar a cada umbral
    public bool IsInvulnerable => boss != null && boss.IsInvulnerable;
    public float CurrentHealth => stats.currentHealth;

    // De 0 a 1
    public float HealthPart => stats.currentHealth / stats.baseHealth;

    // Los que ha apagado la parálisis, para encender solo esos
    private readonly List<MonoBehaviour> pausedBehaviours = new();

    // Cada parte de la vida máxima perdida da focus, una sola vez: un cuarto en los enemigos
    // normales y un 1 % en los jefes
    private const int HealthQuarters = 4;

    // De todo lo que da un enemigo normal, la parte que se consigue hiriéndolo. El resto, al matarlo
    private const float FocusFromHealth = 0.5f;
    private const int BossHealthParts = 100;
    private const int MinBossFocus = 2;
    private const int MaxBossFocus = 8;
    private int partsLost;

    // Todo el focus que da, entre herirlo y matarlo. Se lo pone RoomCombat al repartir el de la sala.
    // Los jefes no lo usan
    public float FocusReward { get; set; }

    // Sus scripts de moverse y atacar
    private IEnemyBehaviour[] behaviours;

    // Todavía no ha visto al jugador. Lo cambia EnemySleep
    public bool IsAsleep { get; set; }

    // false si está aturdido o dormido
    public bool IsActing => Array.Exists(behaviours, behaviour => ((MonoBehaviour)behaviour).enabled);

    // El Necromancer lo desactiva en los enemigos que invoca
    [HideInInspector] public bool givesRewards = true;

    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
        health = GetComponent<EnemyHealth>();
        boss = GetComponent<Boss>();
        behaviours = GetComponents<IEnemyBehaviour>();
        FocusReward = stats.roomCost * RoomCombat.DefaultFocusPerUnit;
    }

    private void OnEnable()
    {
        Alive.Add(this);
        CombatClock.Resume();
    }

    private void OnDisable()
    {
        Alive.Remove(this);
    }

    // Los vivos, sin contar a los dormidos
    public static int AwakeCount
    {
        get
        {
            int count = 0;

            foreach (EnemyCombat enemy in Alive)
                if (!enemy.IsAsleep)
                    count++;

            return count;
        }
    }

    /*
     * Enemigo vivo más cercano a un punto, o null si no hay ninguno dentro del alcance. Lo usa el
     * daño que salta de un enemigo a otro, que no alcanza a los dormidos.
     */
    public static EnemyCombat FindNearest(Vector2 position, float range, HashSet<EnemyCombat> ignored = null)
    {
        EnemyCombat nearest = null;
        float nearestDistance = range;

        foreach (EnemyCombat enemy in Alive)
        {
            float distance = Vector2.Distance(position, enemy.transform.position);

            if (enemy.IsAsleep || distance > nearestDistance || (ignored != null && ignored.Contains(enemy)))
                continue;

            nearest = enemy;
            nearestDistance = distance;
        }

        return nearest;
    }

    /*
     * Parálisis que provoca el jugador al romper la estabilidad o con un parry. A los
     * jefes no les afecta.
     */
    public void Paralyze(float seconds)
    {
        if (boss == null)
            Stun(seconds);
    }

    /*
     * No se mueve ni ataca, tampoco por contacto. Si estaba atacando, pierde ese ataque.
     * Repetirlo lo alarga. Los jefes lo usan consigo mismos.
     */
    public void Stun(float seconds)
    {
        if (health.isDead)
            return;

        bool alreadyParalyzed = IsParalyzed;
        paralyzedUntil = Mathf.Max(paralyzedUntil, Time.time + seconds);

        if (alreadyParalyzed)
            return;

        foreach (IEnemyBehaviour behaviour in behaviours)
        {
            MonoBehaviour script = (MonoBehaviour)behaviour;

            if (!script.enabled)
                continue;

            // Desactivar un script no detiene sus corrutinas
            script.StopAllCoroutines();
            script.enabled = false;
            pausedBehaviours.Add(script);
        }

        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        StartCoroutine(EndParalysis());
    }

    // Si muere antes, EnemyHealth detiene esta corrutina y sus scripts siguen apagados
    private IEnumerator EndParalysis()
    {
        while (IsParalyzed)
            yield return null;

        foreach (MonoBehaviour script in pausedBehaviours)
            script.enabled = true;

        pausedBehaviours.Clear();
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
     * Cuando el daño ya está aplicado lanza OnDamageDealt, OnPlayerHit y, según el caso,
     * OnEnemyKilled y OnStabilityBroken.
     */
    public void ReceiveHit(
        DamageContext ctx,
        float stabilityBreak,
        float playerStabilityMultiplier
    )
    {
        if (health == null || health.isDead || IsInvulnerable)
            return;

        // La barrera de un Guardian, suya o de otro
        if (EnemyGuardianAI.TryBlockHit(this, ctx))
            return;

        bool broken = HandleStability(stabilityBreak, ctx.source);
        float damageMultiplier = ctx.isExact ? 1f : GetDamageTakenMultiplier();

        // Los aumentos de daño de los objetos
        if (ctx.source != null && !ctx.isFinal && !ctx.isExact)
            damageMultiplier *= ctx.source.Items.GetDamageMultiplier(this, ctx);

        float finalDamage = ctx.damage * damageMultiplier;

        if (boss != null)
            finalDamage = boss.LimitDamage(finalDamage);

        // Copia con el daño final: el contexto original no se modifica
        DamageContext finalCtx = ctx.ResolveFor(this, finalDamage);

        float healthBefore = stats.currentHealth;
        health.TakeDamage(finalCtx);

        if (boss != null)
            boss.OnDamaged();

        // Se guarda antes de los eventos: un listener podría volver a golpear a este enemigo
        bool killed = health.isDead;

        // Pierde el ataque que tuviera a medias. Si ha muerto, no hace nada
        if (broken)
            Paralyze(breakStunTime);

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

        if (broken)
            CombatEvents.OnStabilityBroken?.Invoke(finalCtx.source, this);
    }

    /*
     * Un golpe fuerte puede quitar varias partes de una vez, y las da todas. Un enemigo normal
     * reparte su FocusReward: la mitad por cuartos de vida y la otra mitad al morir. Un jefe
     * sortea cada parte y al morir da su focusOnKill.
     */
    private void GiveFocus(PlayerStats player, bool killed, float healthBefore)
    {
        float lost = 1f - (stats.currentHealth / stats.baseHealth);
        int parts = boss != null ? BossHealthParts : HealthQuarters;

        // Margen: 0,25 exacto puede quedar en 0,2499999
        int nowLost = Mathf.Clamp(Mathf.FloorToInt((lost * parts) + 0.0001f), 0, parts);
        float amount = 0f;

        // Un jefe sortea cada 1 % por separado. Con enteros, Random.Range no incluye el máximo
        for (; partsLost < nowLost; partsLost++)
            amount += boss != null ? Random.Range(MinBossFocus, MaxBossFocus + 1) : FocusReward * FocusFromHealth / HealthQuarters;

        if (killed)
            amount += boss != null ? stats.focusOnKill : FocusReward * (1f - FocusFromHealth);

        if (!givesRewards)
            amount = 0f;

        float focusBefore = player.currentFocus;
        player.GainFocus(amount);
        CombatDebug.FocusGained(this, player, killed, healthBefore, focusBefore);
    }

    /*
     * Manejo de estabilidad. Devuelve true si este golpe la rompe.
     */
    private bool HandleStability(float stabilityBreak, PlayerStats source)
    {
        if (stats.stabilityBroken)
            return false;

        stats.currentStability -= stabilityBreak;

        if (stats.currentStability > 0f)
            return false;

        stats.currentStability = 0f;
        stats.stabilityBroken = true;

        if (stabilityRoutine != null)
            StopCoroutine(stabilityRoutine);

        float extraTime = source != null ? source.Items.ExtraBrokenTime : 0f;
        stabilityRoutine = StartCoroutine(RegenerateStability(stabilityRegenDelay + extraTime));

        if (boss != null)
            boss.OnStabilityBroken();

        return true;
    }

    // Pierde estabilidad sin recibir un golpe, como un jefe con un parry
    public void LoseStability(float amount, PlayerStats source)
    {
        if (health.isDead || IsInvulnerable)
            return;

        if (HandleStability(amount, source))
            CombatEvents.OnStabilityBroken?.Invoke(source, this);
    }

    /*
     * Rellena la estabilidad rota cada 0,1 s hasta su máximo.
     * Cada paso es una fracción del máximo del enemigo: todos tardan lo mismo, sea cual sea
     * su tipo o nivel. Sigue rota hasta completarse.
     */
    private IEnumerator RegenerateStability(float duration)
    {
        float start = Time.time;

        while (Time.time - start < duration)
        {
            // Pasos según el tiempo real: los FPS no cambian la duración total
            int steps = Mathf.FloorToInt((Time.time - start) / StabilityRegenInterval);
            float progress = Mathf.Clamp01(steps * StabilityRegenInterval / duration);

            stats.currentStability = stats.baseStability * progress;
            yield return null;
        }

        stats.currentStability = stats.baseStability;
        stats.stabilityBroken = false;
    }

    /*
     * Daño por contacto. No depende de CanAttack: tocar al enemigo siempre daña, salvo si
     * está paralizado
     */
    private void OnTriggerStay2D(Collider2D other)
    {
        if (!canDealContactDamage || !dealsContactDamage || IsParalyzed)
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
     * Parry: queda aturdido un momento. Muestra las barras: su reborde indica que el enemigo
     * está marcado.
     */
    public void SetParryAffected()
    {
        parryAffected = true;

        if (health.isDead)
            return;

        Paralyze(parryStunTime);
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
     * Barras de vida y estabilidad. Se crean con el primer golpe o parry. Los jefes tienen
     * la suya arriba (BossBar)
     */
    private void ShowBars()
    {
        if (boss != null)
            return;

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
