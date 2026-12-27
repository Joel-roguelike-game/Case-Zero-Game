using UnityEngine;
using System.Collections;

/*
 * EnemyNecromancerAI
 * 
 * Enemigo invocador que mantiene la distancia del jugador.
 * Si el jugador está lejos, invoca enemigos aliados.
 * Si el jugador se acerca demasiado, deja de invocar y ataca cuerpo a cuerpo.
 */
public class EnemyNecromancerAI : MonoBehaviour, IEnemyBehaviour
{
    public float summonTime = 10f;
    public GameObject bruiserPrefab;

    private EnemyMeleeAttack melee;
    private EnemyStats stats;
    private bool summoning;

    /*
     * Inicializa referencias básicas:
     * - Golpe cuerpo a cuerpo, que ataca por su cuenta cuando el jugador está cerca.
     * - Estadísticas propias del enemigo.
     */
    private void Awake()
    {
        melee = GetComponent<EnemyMeleeAttack>();
        stats = GetComponent<EnemyStats>();
    }

    /*
     * Decide el comportamiento según la distancia al jugador:
     * - Si está lejos, intenta invocar enemigos.
     * - Si está cerca, cancela invocaciones y deja actuar a EnemyMeleeAttack.
     */
    private void Update()
    {
        if (melee.PlayerInRange || melee.IsAttacking)
        {
            StopAllCoroutines();
            summoning = false;
        }
        else if (!summoning)
            StartCoroutine(SummonRoutine());
    }

    // Al morir o quedar paralizado
    private void OnDisable()
    {
        summoning = false;
    }

    /*
     * Rutina de invocación:
     * - Espera un tiempo de canalización.
     * - Invoca varios enemigos aliados alrededor del necromancer.
     * - Aplica el nivel del necromancer a los enemigos invocados.
     * - No dan focus: si lo dieran, convendría dejar vivo al necromancer.
     */
    private IEnumerator SummonRoutine()
    {
        summoning = true;
        yield return new WaitForSeconds(summonTime);

        for (int i = 0; i < 2; i++)
        {
            GameObject b = Instantiate(bruiserPrefab, transform.position + Random.insideUnitSphere, Quaternion.identity);

            b.GetComponent<EnemyCombat>().givesRewards = false;

            EnemyStats es = b.GetComponent<EnemyStats>();
            if (es != null)
            {
                es.InitializeFromLevel(stats.level);
            }
        }

        summoning = false;
    }
}
