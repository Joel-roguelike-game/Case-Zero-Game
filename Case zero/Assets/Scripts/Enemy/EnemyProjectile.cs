using UnityEngine;

/*
 * EnemyProjectile
 *
 * Proyectil disparado por enemigos ranged.
 * Se mueve en una dirección fija, aplica daño al jugador
 * y se destruye al impactar, también con un muro, o al superar su tiempo de vida.
 */
public class EnemyProjectile : MonoBehaviour
{
    public float speed = 8f;
    public float lifeTime = 4f;
    
    private Vector2 direction;
    private float damage;
    private float timer;
    private EnemyCombat source;

    // Del centro a la punta
    private float halfSize;

    // Destroy espera al final del frame: Enter y Stay podrían llegar los dos
    private bool hasHit;

    private void Awake()
    {
        halfSize = GetComponent<BoxCollider2D>().size.x * transform.localScale.x / 2f;
    }

    /*
     * Inicializa la dirección y el daño del proyectil. Es alargado: lo gira para que vuele de punta.
     */
    public void Init(Vector2 dir, float dmg, EnemyCombat enemySource)
    {
        direction = dir.normalized;
        damage = dmg;
        source = enemySource;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    // Los disparos de los Ángeles Caídos
    public void UseLightArrow()
    {
        SetArt(SpriteStrip.Load("Art/LightArrow", 20)[0]);
    }

    /*
     * Cambia el rectángulo por un dibujo que mira a la derecha. Va en un hijo que deshace la escala
     * del proyectil, para no deformarlo. Lo que choca sigue siendo lo mismo.
     */
    private void SetArt(Sprite sprite)
    {
        SpriteRenderer box = GetComponent<SpriteRenderer>();
        box.enabled = false;

        SpriteRenderer visual = AttackVisuals.Create("Art", transform, sprite, box.sortingOrder);
        Vector3 scale = transform.localScale;
        visual.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f);
    }

    /*
     * Movimiento constante del proyectil y control de vida útil.
     */
    private void Update()
    {
        Vector2 step = direction * (speed * (1f + DangerInfo.Current.projectileSpeed) * Time.deltaTime);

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
     * Los muros de la sala los sabe RoomMap. Con ellos cuenta la punta, para que no asome al otro lado.
     */
    private bool HitsWall(Vector2 step)
    {
        Vector2 position = transform.position;

        if (RoomMap.Current.Blocks(position, position + step + (direction * halfSize)))
            return true;

        foreach (RaycastHit2D hit in Physics2D.LinecastAll(position, position + step))
            if (!hit.collider.isTrigger && hit.collider.CompareTag("MapBoundary"))
                return true;

        return false;
    }

    /*
     * Daña al jugador y se destruye. Es más largo que el grosor de un muro: puede tocar al jugador a través de
     * uno, y entonces no cuenta. Stay, porque después puede dejar de estar tapado.
     */
    private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    private void OnTriggerStay2D(Collider2D other) => TryHit(other);

    private void TryHit(Collider2D other)
    {
        if (!hasHit && other.CompareTag("Player") && RoomMap.Current.CanReach(transform.position, other.bounds))
        {
            hasHit = true;
            other.GetComponent<PlayerHealth>()
                ?.TakeDamage(damage, source, this);
            Destroy(gameObject);
        }
    }
}