using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * EnemyGladiatorAI
 *
 * Fallen Gladiator: carga un destello y atraviesa al jugador con una estocada, hasta quedar detrás
 * de él. Después se recoloca cerca y descansa. Si el jugador está lejos, dispara tres balas en arco.
 *
 * La embestida usa la velocidad del Rigidbody, como la del Squishy: así EnemySeparation no lo aparta.
 */
public class EnemyGladiatorAI : FallenAI
{
    // Los que cargan o embisten ahora mismo
    private static readonly HashSet<EnemyGladiatorAI> Attacking = new();
    private const int SpotAttempts = 12;

    [Header("Estocada")]
    public float lungeDistance = 10f;
    public float chargeTime = 0.6f;
    [Tooltip("Parte final de la carga en la que ya no cambia de dirección.")]
    public float lockTime = 0.15f;
    public float lungeSpeed = 35f;
    [Tooltip("Hueco que deja con el jugador al quedar detrás de él.")]
    public float behindDistance = 2f;
    public int maxAttacking = 2;

    [Header("Descanso")]
    public float restTime = 1.5f;
    public Vector2 restDistance = new Vector2(3.5f, 5f);

    [Header("Disparo")]
    public GameObject projectilePrefab;
    public float shootDistance = 12f;
    public float shootCooldown = 3f;
    public float shootWarning = 0.4f;
    public int bullets = 3;
    [Tooltip("Grados entre la primera bala y la última.")]
    public float shootAngle = 40f;

    public bool IsCharging { get; private set; }
    public bool IsLunging { get; private set; }
    public bool IsAiming { get; private set; }

    // Al soltar las tres balas
    public event System.Action Shot;

    private Rigidbody2D rb;
    private bool busy;
    private bool hasHit;
    private Vector2 direction;
    private float remaining;
    private float restUntil;
    private float nextShot;
    private Vector2 restSpot;

    protected override void Awake()
    {
        base.Awake();
        rb = GetComponent<Rigidbody2D>();
        DangerInfo.Quicken(ref chargeTime);
        DangerInfo.Quicken(ref lockTime);
        DangerInfo.Quicken(ref restTime);
        DangerInfo.Quicken(ref shootCooldown);
        DangerInfo.Quicken(ref shootWarning);
    }

    private void Update()
    {
        if (busy)
            return;

        if (Time.time < restUntil)
        {
            WalkTo(restSpot);
            return;
        }

        bool canLunge = DistanceToPlayer <= lungeDistance && playerCollider.enabled && RoomMap.Current.CanDash(transform.position, playerCollider.bounds, Half);

        if (canLunge)
        {
            // Con otros dos atacando, espera su turno sin acercarse más
            if (combat.CanAttack && Attacking.Count < maxAttacking)
                StartCoroutine(ChargeRoutine());
        }
        else if (DistanceToPlayer >= shootDistance && SeesPlayer && combat.CanAttack && Time.time >= nextShot)
            StartCoroutine(ShootRoutine());
        else
            WalkTo(player.position);
    }

    // =========================
    // ESTOCADA
    // =========================

    private IEnumerator ChargeRoutine()
    {
        busy = true;
        Attacking.Add(this);
        IsCharging = true;
        flash.Play(chargeTime);
        yield return new WaitForSeconds(chargeTime - lockTime);

        direction = DirectionToPlayer;
        float halves = Half + playerCollider.bounds.extents.x;
        remaining = Mathf.Min(DistanceToPlayer + halves + behindDistance, RoomMap.Current.GetRoomDistance(transform.position, direction, Half));
        yield return new WaitForSeconds(lockTime);

        // Puede haber hecho daño por contacto mientras cargaba
        if (!combat.CanAttack)
        {
            EndLunge();
            yield break;
        }

        hasHit = false;
        IsCharging = false;
        IsLunging = true;

        // Golpea una vez al pasar, y no otra por contacto
        combat.dealsContactDamage = false;
    }

    private void FixedUpdate()
    {
        if (!IsLunging)
            return;

        float step = Mathf.Min(lungeSpeed * stats.SpeedMultiplier * Time.fixedDeltaTime, remaining);
        float free = RoomMap.Current.GetFreeDistance(transform.position, direction, step, Half);

        if (!hasHit && Touches(free))
        {
            hasHit = true;
            HitPlayer();

            // Un parry lo aturde, y puede activar habilidades que lo maten
            if (!enabled)
                return;
        }

        remaining -= free;

        if (free < step || remaining <= 0f)
        {
            transform.position += (Vector3)(direction * free);
            EndLunge();
        }
        else
            rb.linearVelocity = direction * (step / Time.fixedDeltaTime);
    }

    // Si toca al jugador en el tramo que va a recorrer. Tan rápido, un contacto podría perderse
    private bool Touches(float distance)
    {
        foreach (RaycastHit2D hit in Physics2D.BoxCastAll(transform.position, Vector2.one * (Half * 2f), 0f, direction, distance))
            if (hit.collider == playerCollider)
                return true;

        return false;
    }

    private void EndLunge()
    {
        StopAttack();
        restUntil = Time.time + restTime;
        restSpot = FindRestSpot();
    }

    // En el lado del jugador en el que ha quedado: al otro tendría que cruzar por encima de él
    private Vector2 FindRestSpot()
    {
        Vector2 side = -DirectionToPlayer;

        for (int i = 0; i < SpotAttempts; i++)
        {
            Vector2 point = (Vector2)player.position + (Rotate(side, Random.Range(-80f, 80f)) * Random.Range(restDistance.x, restDistance.y));

            if (RoomMap.Current.IsFree(point, Half) && !RoomMap.Current.Blocks(player.position, point))
                return point;
        }

        return transform.position;
    }

    // =========================
    // DISPARO
    // =========================

    private IEnumerator ShootRoutine()
    {
        busy = true;
        IsAiming = true;
        flash.Play(shootWarning);
        yield return new WaitForSeconds(shootWarning);
        busy = false;
        IsAiming = false;
        Shot?.Invoke();
        nextShot = Time.time + shootCooldown;

        for (int i = 0; i < bullets; i++)
        {
            float angle = Mathf.Lerp(-shootAngle / 2f, shootAngle / 2f, bullets > 1 ? i / (bullets - 1f) : 0.5f);
            EnemyProjectile bullet = Instantiate(projectilePrefab, transform.position, Quaternion.identity).GetComponent<EnemyProjectile>();
            bullet.Init(Rotate(DirectionToPlayer, angle), stats.baseDamage, combat);
            bullet.UseLightArrow();
        }
    }

    private void StopAttack()
    {
        busy = false;
        IsCharging = false;
        IsLunging = false;
        IsAiming = false;
        Attacking.Remove(this);
        combat.dealsContactDamage = true;
        rb.linearVelocity = Vector2.zero;
        flash.Stop();
    }

    // Al morir o quedar aturdido
    private void OnDisable()
    {
        StopAttack();
        restSpot = transform.position;
    }
}
