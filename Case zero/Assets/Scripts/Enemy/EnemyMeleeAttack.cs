using System.Collections;
using UnityEngine;

/*
 * EnemyMeleeAttack
 *
 * Golpe cuerpo a cuerpo canalizado de los enemigos sin embestida:
 * - Persecución: se paran antes de meterse dentro del jugador (Chase).
 * - Aviso: destello de estrella, hitbox visible y enemigo ralentizado.
 * - Golpe: al terminar la canalización daña al jugador si sigue dentro del ángulo.
 * - Fallo: si no hace daño se queda quieto un rato al azar entre los dos de missRestTime.
 *
 * La hitbox sigue al jugador hasta el golpe: se evita alejándose, con dash o con parry.
 * No atraviesa los muros: solo empieza si alcanza a ver al jugador, y daña lo que no tapen.
 * El daño por contacto es aparte y lo gestiona EnemyCombat.
 */
public class EnemyMeleeAttack : MonoBehaviour, IEnemyBehaviour
{
    [Header("Distance")]
    [Tooltip("Separación con el jugador a la que deja de acercarse.")]
    public float stopGap = 0.6f;
    [Tooltip("Separación con el jugador a la que empieza a golpear.")]
    public float startGap = 1f;
    [Tooltip("Lo que sobresale el golpe por detrás del jugador cuando el enemigo está parado a stopGap.")]
    public float behindMargin = 0.5f;
    [Tooltip("Multiplica el alcance que resulta de las distancias anteriores.")]
    public float rangeMultiplier = 1.4f;

    [Header("Attack")]
    public float windupTime = 0.6f;
    [Tooltip("Fracción de la velocidad normal mientras canaliza.")]
    [Range(0f, 1f)] public float windupSpeed = 0.25f;
    [Tooltip("Espera mínima entre dos golpes, aunque falle.")]
    public float recoveryTime = 0.5f;
    [Tooltip("Segundos quieto si el golpe no hace daño: al azar entre los dos. 0 y 0 para que siga como si nada.")]
    public Vector2 missRestTime;
    [Tooltip("Parte del daño del enemigo que hace este golpe.")]
    public float damageMultiplier = 1f;
    [Tooltip("Ángulo que cubre el golpe, en grados.")]
    [Range(10f, 180f)] public float attackAngle = 90f;

    [Header("Visual")]
    public Color hitboxColor = new Color(1f, 0.15f, 0.1f);
    public float starTime = 0.3f;
    public float starSize = 1.6f;
    public float strikeFlashTime = 0.1f;

    public bool IsAttacking { get; private set; }

    // Al terminar el aviso y golpear, acierte o no. No se lanza si pierde el golpe
    public event System.Action Struck;

    // Descansa después de fallar: ni se mueve ni golpea
    public bool IsResting => Time.time < restUntil;

    // Lo usa la IA que hace más cosas, como disparar, para que no golpee a la vez
    public bool IsBlocked { get; set; }

    public bool PlayerInRange => playerCollider.enabled && GetGap() <= startGap && CanReachPlayer;
    private bool CanReachPlayer => RoomMap.Current.CanReach(transform.position, playerCollider.bounds);

    // Alcance desde el centro del enemigo
    public float Range =>
        (enemyExtents.x + stopGap + (playerExtents.x * 2f) + behindMargin) * rangeMultiplier;

    public Vector2 AttackDirection => attackDirection;

    private EnemyStats stats;
    private EnemyCombat combat;
    private Transform player;
    private Collider2D playerCollider;

    private Vector2 enemyExtents;
    private Vector2 playerExtents;

    private Vector2 attackDirection;
    private float nextAttackTime;
    private float restUntil = -1f;

    private SpriteRenderer hitbox;
    private AttackFlash flash;

    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
        combat = GetComponent<EnemyCombat>();
        flash = AttackFlash.Get(gameObject);
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerCollider = player.GetComponent<Collider2D>();
        DangerInfo.Quicken(ref windupTime);
        DangerInfo.Quicken(ref recoveryTime);
        DangerInfo.Quicken(ref missRestTime);
    }

    // En Start: en Awake el collider del jugador aún podría no tener medidas
    private void Start()
    {
        enemyExtents = GetComponent<Collider2D>().bounds.extents;
        playerExtents = playerCollider.bounds.extents;
    }

    private void Update()
    {
        if (!IsAttacking && !IsBlocked && !IsResting && Time.time >= nextAttackTime && combat.CanAttack && PlayerInRange)
            StartCoroutine(AttackRoutine());
    }

    /*
     * Acerca al enemigo hasta stopGap, rodeando los muros. Con uno en medio sigue andando aunque
     * esté cerca. La llama la IA de cada enemigo que persigue.
     */
    public void Chase(float deltaTime)
    {
        // El collider del jugador se desactiva al morir
        if (!playerCollider.enabled || IsResting)
            return;

        float remaining = CanReachPlayer ? GetGap() - stopGap : float.PositiveInfinity;

        if (remaining <= 0f)
            return;

        float speed = stats.CurrentSpeed * (IsAttacking ? windupSpeed : 1f);
        float step = Mathf.Min(speed * deltaTime, remaining);
        RoomMap.Current.Walk(transform, player.position, step);
    }

    /*
     * Separación entre los bordes del enemigo y del jugador; 0 si se tocan.
     * Entre centros no serviría: cada enemigo tiene un tamaño distinto.
     */
    public float GetGap()
    {
        Vector2 offset = player.position - transform.position;
        float x = Mathf.Abs(offset.x) - enemyExtents.x - playerExtents.x;
        float y = Mathf.Abs(offset.y) - enemyExtents.y - playerExtents.y;
        return new Vector2(Mathf.Max(x, 0f), Mathf.Max(y, 0f)).magnitude;
    }

    private Vector2 GetPlayerDirection()
    {
        return ((Vector2)(player.position - transform.position)).normalized;
    }

    private IEnumerator AttackRoutine()
    {
        IsAttacking = true;
        attackDirection = Vector2.right;

        flash.Play(starTime, starSize);
        CombatDebug.EnemyWindup(this);

        float start = Time.time;

        while (Time.time - start < windupTime)
        {
            // Ha hecho daño por contacto mientras canalizaba: pierde el golpe
            if (!combat.CanAttack)
            {
                EndAttack();
                yield break;
            }

            float elapsed = Time.time - start;
            AimAtPlayer();
            ShowHitbox(Mathf.Lerp(0.12f, 0.4f, elapsed / windupTime));
            yield return null;
        }

        AimAtPlayer();
        Strike();

        // Un parry lo aturde, y puede activar habilidades que lo maten
        if (!enabled)
            yield break;

        ShowHitbox(0.75f);
        yield return new WaitForSeconds(strikeFlashTime);
        EndAttack();
    }

    private void AimAtPlayer()
    {
        Vector2 direction = GetPlayerDirection();

        // Justo encima del jugador no hay dirección: se conserva la última
        if (direction != Vector2.zero)
            attackDirection = direction;
    }

    private void Strike()
    {
        Struck?.Invoke();
        bool playerInside = playerCollider.enabled && IsPlayerInside();

        bool hurt = playerInside && player.GetComponent<PlayerHealth>().TakeDamage(stats.baseDamage * damageMultiplier, combat);

        // Atravesarlo con el dash también cuenta como fallo
        if (!hurt)
            restUntil = Time.time + Random.Range(missRestTime.x, missRestTime.y);

        CombatDebug.EnemyStrike(this, playerInside);
    }

    /*
     * Basta con que una parte del jugador esté dentro. Se comprueban su centro, sus
     * cuatro esquinas y su punto más cercano al enemigo.
     */
    private bool IsPlayerInside()
    {
        Vector2 center = player.position;
        Vector2 min = center - playerExtents;
        Vector2 max = center + playerExtents;
        Vector2 nearest = Vector2.Max(min, Vector2.Min(max, transform.position));

        return IsInside(center) || IsInside(nearest) ||
               IsInside(min) || IsInside(max) ||
               IsInside(new Vector2(min.x, max.y)) || IsInside(new Vector2(max.x, min.y));
    }

    /*
     * Un punto está dentro si no supera el alcance, su dirección se separa de la del golpe como
     * mucho medio ángulo y no hay un muro en medio.
     */
    private bool IsInside(Vector2 point)
    {
        Vector2 offset = point - (Vector2)transform.position;

        if (offset.magnitude > Range)
            return false;

        return Vector2.Angle(attackDirection, offset) <= attackAngle / 2f && !RoomMap.Current.Blocks(transform.position, point);
    }

    private void ShowHitbox(float alpha)
    {
        if (hitbox == null)
            hitbox = AttackVisuals.CreateSector(transform, attackAngle);

        float rotation = Mathf.Atan2(attackDirection.y, attackDirection.x) * Mathf.Rad2Deg;
        AttackVisuals.Place(hitbox, transform.position, Vector2.one * (Range * 2f), rotation);
        hitbox.color = hitboxColor;
        AttackVisuals.SetAlpha(hitbox, alpha);
        hitbox.enabled = true;
    }

    private void EndAttack()
    {
        IsAttacking = false;
        nextAttackTime = Time.time + recoveryTime;

        if (hitbox != null)
            hitbox.enabled = false;

        flash.Stop();
    }

    // Al morir, EnemyHealth detiene las corrutinas y desactiva este script
    private void OnDisable()
    {
        EndAttack();
    }
}
