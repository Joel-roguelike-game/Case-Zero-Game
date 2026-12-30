using System.Collections;
using UnityEngine;

/*
 * EnemyShooterAI
 * 
 * Enemigo a distancia básico.
 * Se acerca al jugador hasta una distancia mínima y sin muros en medio
 * y dispara proyectiles de forma periódica usando cooldown. Un destello avisa de cada disparo.
 * Si el jugador se le echa encima, EnemyMeleeAttack da un golpe flojo y después se aleja.
 */
public class EnemyShooterAI : MonoBehaviour, IEnemyBehaviour
{
    public float stopDistance = 10f;
    public float shootCooldown = 3f;
    [Tooltip("La de sus balas. Sustituye a la del prefab del proyectil, que también usan otros.")]
    public float projectileSpeed = 22f;
    [Tooltip("Segundos que dura el destello que avisa de cada disparo.")]
    public float warningTime = 0.4f;
    public GameObject projectilePrefab;
    [Tooltip("Segundos que se aleja después de un golpe cuerpo a cuerpo.")]
    public float retreatTime = 1f;

    public bool IsAiming => aiming;

    // Al soltar cada disparo
    public event System.Action Shot;

    private Transform player;
    private EnemyStats stats;
    private float nextShootTime;
    private EnemyCombat source;
    private AttackFlash flash;
    private bool aiming;
    private EnemyMeleeAttack melee;
    private bool wasStriking;
    private float retreatUntil = -1f;

    /*
     * Inicializa referencias al jugador y a las estadísticas del enemigo.
     */
    private void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        stats = GetComponent<EnemyStats>();
        source = GetComponent<EnemyCombat>();
        flash = AttackFlash.Get(gameObject);
        melee = GetComponent<EnemyMeleeAttack>();
        DangerInfo.Quicken(ref shootCooldown);
        DangerInfo.Quicken(ref warningTime);
    }

    /*
     * Decide el comportamiento según la distancia al jugador:
     * - Si está lejos o lo tapa un muro, se mueve hacia él.
     * - Si está a rango, intenta disparar. Mientras apunta no se mueve.
     * - Si está pegado a él, golpea EnemyMeleeAttack. Mientras, ni se mueve ni dispara.
     */
    private void Update()
    {
        if (player == null || stats == null || aiming) return;

        if (melee.IsAttacking)
        {
            wasStriking = true;
            return;
        }

        if (wasStriking)
        {
            wasStriking = false;
            retreatUntil = Time.time + retreatTime;
        }

        // Acorralado, deja de alejarse y vuelve a atacar
        if (Time.time < retreatUntil && !RoomMap.Current.Flee(transform, player.position, stats.CurrentSpeed * Time.deltaTime))
            retreatUntil = -1f;

        melee.IsBlocked = Time.time < retreatUntil;

        if (melee.IsBlocked)
            return;

        float dist = Vector2.Distance(transform.position, player.position);

        if (dist > stopDistance || RoomMap.Current.Blocks(transform.position, player.position))
            MoveTowardsPlayer();
        else if (!melee.PlayerInRange)
            TryShoot();
    }

    /*
     * Movimiento básico hacia el jugador.
     */
    private void MoveTowardsPlayer()
    {
        RoomMap.Current.Walk(transform, player.position, stats.CurrentSpeed * Time.deltaTime);
    }

    /*
     * Empieza a apuntar antes de que acabe el cooldown: el destello no baja la cadencia.
     */
    private void TryShoot()
    {
        if (Time.time >= nextShootTime - warningTime && source.CanAttack)
            StartCoroutine(AimAndShoot());
    }

    private IEnumerator AimAndShoot()
    {
        aiming = true;
        melee.IsBlocked = true;
        flash.Play(warningTime);
        yield return new WaitForSeconds(warningTime);
        aiming = false;
        melee.IsBlocked = false;

        // Puede haber hecho daño por contacto mientras apuntaba
        if (player != null && source.CanAttack)
            Shoot();
    }

    // Instancia un proyectil y le asigna dirección y daño
    private void Shoot()
    {
        Vector2 dir = (player.position - transform.position).normalized;

        GameObject proj = Instantiate(
            projectilePrefab,
            transform.position,
            Quaternion.identity
        );

        EnemyProjectile ep = proj.GetComponent<EnemyProjectile>();
        ep.speed = projectileSpeed;
        ep.Init(dir, stats.baseDamage, source);
        ep.UseLightArrow();
        Shot?.Invoke();

        nextShootTime = Time.time + shootCooldown;
    }

    // Al morir o quedar aturdido
    private void OnDisable()
    {
        aiming = false;
        wasStriking = false;
        retreatUntil = -1f;
        melee.IsBlocked = false;
        flash.Stop();
    }
}
