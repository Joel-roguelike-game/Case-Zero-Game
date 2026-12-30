using UnityEngine;

/*
 * EnemyTrapperAI
 *
 * Enemigo que persigue al jugador dejando charcos dañinos
 * de forma periódica. De cerca golpea con EnemyMeleeAttack.
 */
public class EnemyTrapperAI : MonoBehaviour, IEnemyBehaviour
{
    public GameObject puddlePrefab;
    public float puddleInterval = 1f;

    private EnemyStats stats;
    private EnemyMeleeAttack melee;
    private float nextPuddleTime;

    /*
     * Inicializa referencias al golpe y a las estadísticas del enemigo.
     */
    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
        melee = GetComponent<EnemyMeleeAttack>();
        DangerInfo.Quicken(ref puddleInterval);
    }

    /*
     * Persigue constantemente al jugador y genera charcos
     * de daño en intervalos regulares.
     */
    private void Update()
    {
        melee.Chase(Time.deltaTime);

        if (Time.time >= nextPuddleTime)
        {
            GameObject p = Instantiate(puddlePrefab, transform.position, Quaternion.identity);

            ToxicPuddle tp = p.GetComponent<ToxicPuddle>();
            if (tp != null)
            {
                tp.tickDamage = stats.baseDamage;
                tp.Init(GetComponent<EnemyCombat>());
            }
            
            nextPuddleTime = Time.time + puddleInterval;
        }
    }
}