using UnityEngine;
using System.Collections;

/*
 * EnemySquishyAI
 * 
 * Enemigo frágil que persigue al jugador y ejecuta
 * un dash rectilíneo hacia la última posición conocida del jugador.
 * El dash termina al golpear al jugador o al chocar con el mapa o con un muro.
 */
public class EnemySquishyAI : MonoBehaviour, IEnemyBehaviour
{
    public float engageDistance = 4f;
    public float chargeTime = 0.3f;
    public float dashSpeedMultiplier = 3f;
    public float attackCooldown = 2f;

    private Transform player;
    private EnemyStats stats;
    private EnemyCombat source;
    private Collider2D playerCollider;
    private AttackFlash flash;

    private Rigidbody2D rb;

    private bool attacking;
    private bool isDashing;
    private Vector2 dashDirection;

    // Una hora y no una corrutina: si un parry lo aturde, el cooldown sigue contando
    private float nextAttackTime;

    /*
     * Inicializa referencias.
     */
    private void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        playerCollider = player != null ? player.GetComponent<Collider2D>() : null;
        stats = GetComponent<EnemyStats>();
        source = GetComponent<EnemyCombat>();
        rb = GetComponent<Rigidbody2D>();
        flash = AttackFlash.Get(gameObject);
    }

    /*
     * Lógica general:
     * - Persigue al jugador si está lejos o si la embestida chocaría antes con un muro
     * - Si entra en rango, inicia el ataque de dash
     */
    private void Update()
    {
        if (player == null || attacking || Time.time < nextAttackTime)
            return;

        float dist = Vector2.Distance(transform.position, player.position);

        if (dist > engageDistance || !RoomMap.Current.CanDash(transform.position, playerCollider.bounds, RoomMap.GetHalf(transform)))
        {
            MoveTowardsPlayer();
        }
        else if (source.CanAttack)
        {
            StartCoroutine(DashAttack());
        }
    }

    /*
     * Movimiento básico hacia el jugador.
     */
    private void MoveTowardsPlayer()
    {
        RoomMap.Current.Walk(transform, player.position, stats.CurrentSpeed * Time.deltaTime);
    }

    /*
     * Movimiento físico del dash.
     */
    private void FixedUpdate()
    {
        if (isDashing)
        {
            float speed = stats.CurrentSpeed * dashSpeedMultiplier;
            rb.linearVelocity = dashDirection * speed;
            float step = speed * Time.fixedDeltaTime;
            float free = RoomMap.Current.GetFreeDistance(transform.position, dashDirection, step, RoomMap.GetHalf(transform));

            if (free < step)
            {
                transform.position += (Vector3)(dashDirection * free);
                EndDash();
            }
        }
    }

    /*
     * Ataque de dash:
     * - Carga, con el destello que avisa
     * - Calcula dirección fija
     * - Activa el dash
     */
    private IEnumerator DashAttack()
    {
        attacking = true;
        flash.Play(chargeTime);

        yield return new WaitForSeconds(chargeTime);

        // Puede haber hecho daño por contacto mientras cargaba
        if (player == null || !source.CanAttack)
        {
            attacking = false;
            yield break;
        }

        dashDirection = (player.position - transform.position).normalized;
        isDashing = true;
    }

    /*
     * Gestión de colisiones durante el dash.
     */
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isDashing)
            return;

        if (other.CompareTag("Player"))
        {
            other.GetComponent<PlayerHealth>()
                ?.TakeDamage(stats.baseDamage, source);

            EndDash();
        }

        if (other.CompareTag("MapBoundary"))
        {
            EndDash();
        }
    }

    /*
     * Finaliza el dash y entra en cooldown.
     */
    private void EndDash()
    {
        isDashing = false;
        attacking = false;
        nextAttackTime = Time.time + attackCooldown;
        rb.linearVelocity = Vector2.zero;
    }

    // Al morir o quedar paralizado
    private void OnDisable()
    {
        isDashing = false;
        attacking = false;
        flash.Stop();
    }
}
