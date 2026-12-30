using System;
using UnityEngine;
using System.Collections;
using Random = UnityEngine.Random;

/*
 * EnemyAbominationAI
 * 
 * El Abomination es un enemigo pesado con dos tipos de ataque:
 * - Una embestida (dash) en dirección al jugador.
 * - Un ataque en área (AOE) que se carga y daña en un radio determinado.
 * 
 * Alterna entre ambos ataques cuando el jugador está a distancia de combate y su cuerpo cabe hasta él.
 * Ninguno de los dos atraviesa los muros.
 */
public class EnemyAbominationAI : MonoBehaviour, IEnemyBehaviour
{

    public enum Move { None, Charge, Dash, Area }

    // Lo que está haciendo, para dibujarlo. Con None anda o espera
    public Move Current { get; private set; }

    // Al terminar la carga del ataque en área
    public event Action Slammed;

    // El círculo que avisa, por debajo de los enemigos (80)
    private const int IndicatorOrder = 79;

    public float engageDistance = 6f;
    public float chargeTime = 0.5f;
    public float dashMultiplier = 2.5f;
    public float aoeRadius = 2.5f;
    public float attackCooldown = 2f;
    private Transform player;
    private Collider2D playerCollider;
    private EnemyStats stats;
    private bool attacking;
    private bool isDashing;
    private Vector2 dashDirection;

    // El mismo cooldown que espera RandomAttack. Hace falta aparte porque un parry aturde y
    // corta esa corrutina
    private float nextAttackTime;
    private Rigidbody2D rb;
    public GameObject aoeIndicatorPrefab;
    private GameObject aoeIndicator;
    private EnemyHealth health;
    EnemyCombat source;
    private SpriteRenderer sr;
    private Color baseColor;
    private AttackFlash flash;

    // Más corto que la carga: avisa de que la embestida es inminente
    private const float DashFlashTime = 0.5f;

    /*
     * Inicializa referencias necesarias:
     * - Jugador
     * - Stats del enemigo
     * - Rigidbody2D
     */
    private void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerCollider = player.GetComponent<Collider2D>();
        stats = GetComponent<EnemyStats>();
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<EnemyHealth>();
        source = GetComponent<EnemyCombat>();
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color;
        flash = AttackFlash.Get(gameObject);
        DangerInfo.Quicken(ref chargeTime);
        DangerInfo.Quicken(ref attackCooldown);
    }

    /*
     * Lógica principal del enemigo.
     * 
     * Si está atacando o el jugador no existe, no hace nada.
     * Si el jugador está lejos, o la embestida chocaría antes con un muro, se mueve hacia él.
     * Si está a distancia de combate, inicia un ataque aleatorio.
     */
    private void Update()
    {
        if (attacking || player == null || Time.time < nextAttackTime) return;

        if (health != null && health.isDead)
            return;

        float dist = Vector2.Distance(transform.position, player.position);

        if (dist > engageDistance || !RoomMap.Current.CanDash(transform.position, playerCollider.bounds, RoomMap.GetHalf(transform)))
        {
            MoveTowardsPlayer();
        }
        else if (source.CanAttack)
        {
            StartCoroutine(RandomAttack());
        }
    }
    
    /*
     * Movimiento físico del dash.
     * 
     * Mientras el enemigo esté embistiendo, se le asigna una velocidad
     * constante en la dirección calculada previamente. Se detiene justo antes de un muro.
     */
    private void FixedUpdate()
    {
        if (health != null && health.isDead)
            return;

        if (!isDashing)
            return;

        float speed = stats.CurrentSpeed * dashMultiplier;
        rb.linearVelocity = dashDirection * speed;
        float step = speed * Time.fixedDeltaTime;
        float free = RoomMap.Current.GetFreeDistance(transform.position, dashDirection, step, RoomMap.GetHalf(transform));

        if (free < step)
        {
            transform.position += (Vector3)(dashDirection * free);
            EndDash();
        }
    }

    /*
     * Movimiento básico hacia el jugador cuando no está atacando.
     */
    private void MoveTowardsPlayer()
    {
        RoomMap.Current.Walk(transform, player.position, stats.CurrentSpeed * Time.deltaTime);
    }

    /*
     * Selecciona un ataque de forma aleatoria:
     * - DashAttack
     * - AoeAttack
     * 
     * Tras ejecutar el ataque, espera el cooldown antes de permitir otro.
     */
    private IEnumerator RandomAttack()
    {
        attacking = true;

        if (Random.value < 0.5f)
            yield return DashAttack();
        else
            yield return AoeAttack();

        yield return new WaitForSeconds(attackCooldown);
        attacking = false;
    }

    /*
     * Ataque de embestida.
     * 
     * Espera el tiempo de carga y luego activa el dash
     * en dirección al jugador. El destello avisa al final de la carga.
     */
    private IEnumerator DashAttack()
    {
        Current = Move.Charge;
        float flashTime = Mathf.Min(DashFlashTime, chargeTime);
        yield return new WaitForSeconds(chargeTime - flashTime);
        flash.Play(flashTime);
        yield return new WaitForSeconds(flashTime);

        dashDirection = (player.position - transform.position).normalized;
        nextAttackTime = Time.time + attackCooldown;
        isDashing = true;
        Current = Move.Dash;
    }

    /*
     * Ataque en área.
     * 
     * Muestra un indicador visual del radio del ataque mientras se carga,
     * parpadea al enemigo para dar feedback visual y, al finalizar la carga,
     * aplica daño a todos los jugadores dentro del radio.
     */
    private IEnumerator AoeAttack()
    {
        float t = 0f;
        Current = Move.Area;

        aoeIndicator = Instantiate(
            aoeIndicatorPrefab,
            transform.position,
            Quaternion.identity
        );
        //Debug.Log("AOE INDICATOR SPAWNED");
        
        SpriteRenderer aoeSR = aoeIndicator.GetComponent<SpriteRenderer>();
        if (aoeSR != null)
        {

            Vector3 originalScale = aoeIndicator.transform.localScale;
            aoeIndicator.transform.localScale = Vector3.one;

            float spriteWorldDiameter = aoeSR.bounds.size.x;

            float desiredDiameter = aoeRadius * 2f;

            float scaleFactor = desiredDiameter / spriteWorldDiameter;

            aoeIndicator.transform.localScale = Vector3.one * scaleFactor;

            aoeSR.sortingOrder = IndicatorOrder;
        }

        // Fase de carga del ataque con parpadeo visual
        while (t < chargeTime)
        {
            if (health != null && health.isDead)
                yield break;
            
            if (aoeIndicator == null)
                yield break;

            aoeIndicator.transform.position = transform.position;

            sr.color = Color.red;
            yield return new WaitForSeconds(0.1f);

            sr.color = baseColor;
            yield return new WaitForSeconds(0.1f);

            t += 0.2f;
        }


        sr.color = baseColor;
        nextAttackTime = Time.time + attackCooldown;
        Destroy(aoeIndicator);
        Current = Move.None;
        Slammed?.Invoke();

        // Aplicar daño a todos los jugadores dentro del radio
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            aoeRadius
        );

        
        
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player") && RoomMap.Current.CanReach(transform.position, hit.bounds))
            {
                hit.GetComponent<PlayerHealth>()
                    ?.TakeDamage(stats.baseDamage, source);
            }
        }
    }

    /*
     * Limpieza forzada al desactivar el enemigo.
     * - Elimina el indicador AOE si estaba activo
     * - Cancela cualquier embestida en curso
     * - Quita el rojo del parpadeo
     */
    private void OnDisable()
    {
        if (aoeIndicator != null)
        {
            Destroy(aoeIndicator);
            aoeIndicator = null;
        }

        isDashing = false;
        attacking = false;
        Current = Move.None;
        sr.color = baseColor;
        flash.Stop();
    }


    
    /*
     * Indicador visual del radio del AOE en el editor.
     * Útil para debug y balanceo. Borrable más adelante.
     */
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, aoeRadius);
    }
    
    /*
     * Detiene la embestida cuando el enemigo colisiona
     * con los límites del mapa.
     */
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("MapBoundary") && isDashing)
        {
            //Debug.Log("HA PARADO EMBESTIDA");
            EndDash();
        }
    }

    private void EndDash()
    {
        isDashing = false;
        Current = Move.None;
        rb.linearVelocity = Vector2.zero;
    }
}
