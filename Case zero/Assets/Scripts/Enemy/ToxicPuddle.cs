using UnityEngine;

/*
 * ToxicPuddle
 *
 * Zona de daño persistente creada por el Trapper.
 * Aplica daño continuo al jugador y se destruye tras un tiempo o al morir su Trapper.
 */
public class ToxicPuddle : MonoBehaviour
{
    public float lifeTime = 5f;
    public float damagePerSecond = 5f;
    private float timer;
    private EnemyCombat source;

    public void Init(EnemyCombat enemySource)
    {
        source = enemySource;
    }
    
    // Destruido al cambiar de sala, o muerto
    private bool IsOwnerDead => source == null || source.health.isDead;

    /*
     * Controla la duración del charco.
     */
    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= lifeTime || IsOwnerDead)
            Destroy(gameObject);
    }

    public float tickDamage = 5f;
    public float tickInterval = 0.5f;

    /*
     * Aplica daño al jugador mientras permanece dentro del charco.
     */
    private void OnTriggerStay2D(Collider2D other)
    {
        // La física va antes que Update: sin esto podría dañar una última vez
        if (IsOwnerDead || !other.CompareTag("Player")) return;
        
        other.GetComponent<PlayerHealth>()
            ?.TakeDamage(tickDamage, source);
    }
}