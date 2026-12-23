using UnityEngine;

/*
 * EnemyProjectile
 *
 * Proyectil disparado por enemigos ranged.
 * Se mueve en una dirección fija, aplica daño al jugador
 * y se destruye al impactar o al superar su tiempo de vida.
 */
public class EnemyProjectile : MonoBehaviour
{
    public float speed = 8f;
    public float lifeTime = 4f;
    
    private Vector2 direction;
    private float damage;
    private float timer;
    private EnemyCombat source;

    /*
     * Inicializa la dirección y el daño del proyectil.
     */
    public void Init(Vector2 dir, float dmg, EnemyCombat enemySource)
    {
        direction = dir.normalized;
        damage = dmg;
        source = enemySource;
    }

    /*
     * Movimiento constante del proyectil y control de vida útil.
     */
    private void Update()
    {
        Vector2 step = direction * speed * Time.deltaTime;

        if (HitsWall(step))
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)step;

        timer += Time.deltaTime;
        if (timer >= lifeTime)
            Destroy(gameObject);
    }

    /*
     * Busca una pared en el tramo que va a recorrer. Unity no avisa del contacto porque
     * ni el proyectil ni las paredes tienen Rigidbody2D.
     * Limits tiene el mismo tag, pero es un trigger que cubre toda la sala: no cuenta.
     */
    private bool HitsWall(Vector2 step)
    {
        Vector2 position = transform.position;

        foreach (RaycastHit2D hit in Physics2D.LinecastAll(position, position + step))
            if (!hit.collider.isTrigger && hit.collider.CompareTag("MapBoundary"))
                return true;

        return false;
    }

    /*
     * Daña al jugador y se destruye.
     */
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            other.GetComponent<PlayerHealth>()
                ?.TakeDamage(damage, source, this);
            Destroy(gameObject);
        }
    }
}