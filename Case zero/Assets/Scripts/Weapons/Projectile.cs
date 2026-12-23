using UnityEngine;

/*
 * Projectile
 *
 * Proyectil del jugador y de sus ecos.
 * Va tan rápido que entre dos frames puede saltarse a un enemigo pequeño. Por eso no
 * espera a un contacto de la física: revisa todo el tramo que recorre en cada frame.
 */
public class Projectile : MonoBehaviour
{
    public float speed = 100f;
    public Vector2 direction;
    public float lifeTime = 3f;

    public PlayerStats owner;
    public bool isEchoProjectile = false;

    // Lo comparten los perdigones de un mismo disparo
    public SharedDamage sharedDamage;

    // Grosor de la bala: la mitad de su lado
    private const float HitRadius = 0.15f;

    private float timer;

    private void Start()
    {
        // Solo el jugador dispara evento
        if (!isEchoProjectile && owner != null)
        {
            AttackContext ctx = new AttackContext(direction, AttackType.Ranged, owner, AttackSource.Player);
            CombatEvents.OnPlayerAttack?.Invoke(owner, ctx);
        }
    }

    private void Update()
    {
        float distance = speed * Time.deltaTime;

        if (HitFirstInPath(distance))
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)direction * distance;
        timer += Time.deltaTime;
        if (timer >= lifeTime)
            Destroy(gameObject);
    }

    /*
     * Golpea al primer enemigo vivo o bloque del tramo que va a recorrer la bala.
     * CircleCastAll arrastra un círculo por ese tramo y devuelve todo lo que toca, de
     * más cerca a más lejos. Devuelve true si ha golpeado algo.
     */
    private bool HitFirstInPath(float distance)
    {
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(transform.position, HitRadius, direction, distance))
        {
            if (hit.collider.TryGetComponent(out BreakableBlock block) && !block.IsBroken)
            {
                block.Break(owner, AttackType.Ranged);
                return true;
            }

            EnemyCombat enemy = hit.collider.GetComponentInParent<EnemyCombat>();

            if (enemy != null && !enemy.health.isDead)
            {
                HitEnemy(enemy);
                return true;
            }
        }

        return false;
    }

    protected virtual void HitEnemy(EnemyCombat enemy)
    {
        PlayerAttack.HitWithWeapon(owner, enemy, AttackType.Ranged, isEchoProjectile ? 1.25f : 1f, sharedDamage);
    }
}