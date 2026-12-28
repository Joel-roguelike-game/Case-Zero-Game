using System.Collections;
using UnityEngine;

/*
 * EnemyShooterAI
 * 
 * Enemigo a distancia básico.
 * Se acerca al jugador hasta una distancia mínima y sin muros en medio
 * y dispara proyectiles de forma periódica usando cooldown. Un destello avisa de cada disparo.
 */
public class EnemyShooterAI : MonoBehaviour, IEnemyBehaviour
{
    public float stopDistance = 5f;
    public float shootCooldown = 1f;
    [Tooltip("Segundos que dura el destello que avisa de cada disparo.")]
    public float warningTime = 0.4f;
    public GameObject projectilePrefab;

    private Transform player;
    private EnemyStats stats;
    private float nextShootTime;
    private EnemyCombat source;
    private AttackFlash flash;
    private bool aiming;

    /*
     * Inicializa referencias al jugador y a las estadísticas del enemigo.
     */
    private void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        stats = GetComponent<EnemyStats>();
        source = GetComponent<EnemyCombat>();
        flash = AttackFlash.Get(gameObject);
    }

    /*
     * Decide el comportamiento según la distancia al jugador:
     * - Si está lejos o lo tapa un muro, se mueve hacia él.
     * - Si está a rango, intenta disparar. Mientras apunta no se mueve.
     */
    private void Update()
    {
        if (player == null || stats == null || aiming) return;

        float dist = Vector2.Distance(transform.position, player.position);

        if (dist > stopDistance || RoomMap.Current.Blocks(transform.position, player.position))
            MoveTowardsPlayer();
        else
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
        flash.Play(warningTime);
        yield return new WaitForSeconds(warningTime);
        aiming = false;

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
        ep.Init(dir, stats.baseDamage, source);

        nextShootTime = Time.time + shootCooldown;
    }

    // Al morir o quedar aturdido
    private void OnDisable()
    {
        aiming = false;
        flash.Stop();
    }
}
