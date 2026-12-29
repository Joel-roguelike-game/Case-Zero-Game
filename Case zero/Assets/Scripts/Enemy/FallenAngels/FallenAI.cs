using UnityEngine;

/*
 * FallenAI
 *
 * Lo común de los enemigos propios de los Ángeles Caídos: Gladiator, Guardian y Divinity. Guarda
 * sus componentes y al jugador, y mide lo que los separa.
 *
 * Cada uno debe dejar sus variables como al principio en OnDisable: al aturdirlo pierde el ataque.
 */
public abstract class FallenAI : MonoBehaviour, IEnemyBehaviour
{
    protected EnemyStats stats;
    protected EnemyCombat combat;
    protected AttackFlash flash;
    protected Transform player;
    protected Collider2D playerCollider;

    protected virtual void Awake()
    {
        stats = GetComponent<EnemyStats>();
        combat = GetComponent<EnemyCombat>();
        flash = AttackFlash.Get(gameObject);
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerCollider = player.GetComponent<Collider2D>();
    }

    protected float Half => RoomMap.GetHalf(transform);
    protected float DistanceToPlayer => Vector2.Distance(transform.position, player.position);

    // El collider del jugador se desactiva al morir
    protected bool SeesPlayer => playerCollider.enabled && RoomMap.Current.CanReach(transform.position, playerCollider.bounds);

    // Justo encima del jugador no hay dirección: vale cualquiera
    protected Vector2 DirectionToPlayer
    {
        get
        {
            Vector2 offset = player.position - transform.position;
            return offset == Vector2.zero ? Vector2.down : offset.normalized;
        }
    }

    // Separación entre los bordes de los dos cuerpos; 0 si se tocan
    protected float GetGap()
    {
        Vector2 offset = player.position - transform.position;
        Vector2 playerHalf = playerCollider.bounds.extents;
        float x = Mathf.Max(0f, Mathf.Abs(offset.x) - Half - playerHalf.x);
        float y = Mathf.Max(0f, Mathf.Abs(offset.y) - Half - playerHalf.y);
        return new Vector2(x, y).magnitude;
    }

    protected void WalkTo(Vector2 target)
    {
        RoomMap.Current.Walk(transform, target, stats.CurrentSpeed * Time.deltaTime);
    }

    protected void HitPlayer()
    {
        player.GetComponent<PlayerHealth>().TakeDamage(stats.baseDamage, combat);
    }

    protected static Vector2 Rotate(Vector2 direction, float degrees)
    {
        return Quaternion.Euler(0f, 0f, degrees) * direction;
    }

    protected static float GetAngle(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }
}
