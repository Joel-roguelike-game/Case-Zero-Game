using System.Collections;
using UnityEngine;

/*
 * EnemyTurretAI
 *
 * Enemigo que no se mueve: los árboles que invoca Phel. Dispara al jugador cada cierto tiempo si
 * ningún muro lo tapa. Un destello avisa de cada disparo. Tocarlo no hace daño.
 */
public class EnemyTurretAI : MonoBehaviour, IEnemyBehaviour
{
    public GameObject projectilePrefab;
    [Tooltip("Segundos entre dos disparos.")]
    public float shootInterval = 1f;
    public float projectileSpeed = 25f;
    [Tooltip("Segundos que dura el destello que avisa de cada disparo.")]
    public float warningTime = 0.3f;

    private Transform player;
    private Collider2D playerCollider;
    private EnemyStats stats;
    private EnemyCombat combat;
    private AttackFlash flash;
    private float nextShootTime;
    private bool aiming;

    private void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerCollider = player.GetComponent<Collider2D>();
        stats = GetComponent<EnemyStats>();
        combat = GetComponent<EnemyCombat>();
        flash = AttackFlash.Get(gameObject);
        combat.dealsContactDamage = false;
        DangerInfo.Quicken(ref shootInterval);
        DangerInfo.Quicken(ref warningTime);
        nextShootTime = Time.time + shootInterval;
    }

    // Empieza a avisar antes de que acabe la espera: el destello no baja la cadencia
    private void Update()
    {
        // El collider del jugador se desactiva al morir
        if (aiming || !playerCollider.enabled || Time.time < nextShootTime - warningTime)
            return;

        if (!RoomMap.Current.Blocks(transform.position, player.position))
            StartCoroutine(AimAndShoot());
    }

    private IEnumerator AimAndShoot()
    {
        aiming = true;
        flash.Play(warningTime);
        yield return new WaitForSeconds(warningTime);
        aiming = false;
        nextShootTime = Time.time + shootInterval;

        EnemyProjectile bullet = Instantiate(projectilePrefab, transform.position, Quaternion.identity).GetComponent<EnemyProjectile>();
        bullet.speed = projectileSpeed;
        bullet.Init(player.position - transform.position, stats.baseDamage, combat);
    }

    // Al morir o quedar aturdido
    private void OnDisable()
    {
        aiming = false;
        flash.Stop();
    }
}
