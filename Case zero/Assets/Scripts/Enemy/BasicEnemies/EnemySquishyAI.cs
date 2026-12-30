using UnityEngine;
using System.Collections;

/*
 * EnemySquishyAI
 * 
 * Enemigo frágil que guarda la distancia y embiste en línea recta hacia donde estaba el jugador:
 * - Lejos, se acerca. Demasiado cerca, se aleja. En medio, embiste.
 * - Acorralado, o si lleva un rato alejándose, embiste también de cerca.
 * - La embestida termina al tocar al jugador, al chocar o al recorrer dashDistance.
 * - Si falla se queda quieto: es el momento de castigarlo. Si acierta, se detiene un instante
 *   y se aleja.
 */
public class EnemySquishyAI : MonoBehaviour, IEnemyBehaviour
{
    [Tooltip("Más cerca que esto, se aleja antes de embestir.")]
    public float minDashDistance = 7f;
    [Tooltip("Más lejos que esto, se acerca.")]
    public float maxDashDistance = 11f;
    [Tooltip("Lo que recorre la embestida como mucho.")]
    public float dashDistance = 13f;
    [Tooltip("Segundos alejándose, en total, tras los que embiste aunque siga cerca.")]
    public float maxFleeTime = 1f;
    [Tooltip("Segundos parado antes de lanzarse, con el destello.")]
    public float chargeTime = 0.5f;
    public float dashSpeedMultiplier = 3f;
    [Tooltip("Segundos quieto después de fallar.")]
    public float missRestTime = 2f;
    [Tooltip("Segundos quieto después de acertar.")]
    public float hitRestTime = 0.5f;

    // Lo que está haciendo, para dibujarlo
    public bool IsCharging => attacking && !isDashing;
    public bool IsDashing => isDashing;
    public bool IsDown => hasMissed && Time.time < restUntil;

    private Transform player;
    private EnemyStats stats;
    private EnemyCombat source;
    private Collider2D playerCollider;
    private AttackFlash flash;

    private Rigidbody2D rb;

    private bool attacking;
    private bool isDashing;
    private Vector2 dashDirection;
    private float dashLeft;

    // Lo que lleva alejándose desde la última embestida
    private float fleeTime;

    // Una hora y no una corrutina: si un parry lo aturde, el descanso sigue contando
    private float restUntil;
    private bool hasMissed;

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
        DangerInfo.Quicken(ref chargeTime);
        DangerInfo.Quicken(ref missRestTime);
        DangerInfo.Quicken(ref hitRestTime);
    }

    /*
     * Se acerca si está lejos o si la embestida chocaría antes con un muro, se aleja si está
     * demasiado cerca, y si no embiste.
     */
    private void Update()
    {
        if (player == null || attacking || Time.time < restUntil)
            return;

        float dist = Vector2.Distance(transform.position, player.position);

        if (dist > maxDashDistance || !RoomMap.Current.CanDash(transform.position, playerCollider.bounds, RoomMap.GetHalf(transform)))
        {
            MoveTowardsPlayer();
        }
        else if (dist < minDashDistance && Flee())
        {
            fleeTime += Time.deltaTime;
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
     * Se aleja del jugador. Devuelve false si ya no debe seguir: está acorralado, o lleva
     * demasiado y puede embestir.
     */
    private bool Flee()
    {
        if (fleeTime >= maxFleeTime && source.CanAttack)
            return false;

        return RoomMap.Current.Flee(transform, player.position, stats.CurrentSpeed * Time.deltaTime);
    }

    /*
     * Movimiento físico del dash.
     */
    private void FixedUpdate()
    {
        if (isDashing && dashLeft <= 0f)
        {
            EndDash();
        }
        else if (isDashing)
        {
            float speed = stats.CurrentSpeed * dashSpeedMultiplier;
            rb.linearVelocity = dashDirection * speed;
            float step = speed * Time.fixedDeltaTime;
            dashLeft -= step;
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
        fleeTime = 0f;
        flash.Play(chargeTime);

        yield return new WaitForSeconds(chargeTime);

        // Puede haber hecho daño por contacto mientras cargaba
        if (player == null || !source.CanAttack)
        {
            attacking = false;
            yield break;
        }

        dashDirection = (player.position - transform.position).normalized;
        dashLeft = dashDistance;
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
            HitPlayer(other);
        else if (other.CompareTag("MapBoundary"))
            EndDash();
    }

    // Embiste también de cerca: si ya lo tocaba al empezar, Unity no avisa con OnTriggerEnter2D
    private void OnTriggerStay2D(Collider2D other)
    {
        if (isDashing && other.CompareTag("Player"))
            HitPlayer(other);
    }

    private void HitPlayer(Collider2D other)
    {
        other.GetComponent<PlayerHealth>()?.TakeDamage(stats.baseDamage, source);

        // Un parry puede haberlo aturdido
        if (isDashing)
            EndDash();
    }

    /*
     * Finaliza el dash. Embistió porque podía atacar: si ya no puede, es que ha hecho daño, con la
     * embestida o por contacto, y descansa menos.
     */
    private void EndDash()
    {
        isDashing = false;
        attacking = false;

        hasMissed = source.CanAttack;
        restUntil = Time.time + (hasMissed ? missRestTime : hitRestTime);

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
