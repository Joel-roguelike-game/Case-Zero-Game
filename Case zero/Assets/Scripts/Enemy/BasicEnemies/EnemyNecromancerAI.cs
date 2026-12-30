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
    private EnemyHealth health;
    private bool summoning;
    private float summonsAt;

    // Lo que falta para que aparezcan. Infinito si no está invocando
    public float SummonLeft => summoning ? summonsAt - Time.time : float.PositiveInfinity;

    /*
     * Inicializa referencias básicas:
     * - Golpe cuerpo a cuerpo, que ataca por su cuenta cuando el jugador está cerca.
     * - Estadísticas propias del enemigo.
     */
    private void Awake()
    {
        melee = GetComponent<EnemyMeleeAttack>();
        stats = GetComponent<EnemyStats>();
        health = GetComponent<EnemyHealth>();
        DangerInfo.Quicken(ref summonTime);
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
     * - Invoca varios enemigos aliados alrededor del necromancer, nunca encima de un muro ni al
     *   otro lado.
     * - Aplica el nivel del necromancer a los enemigos invocados.
     * - No dan focus: si lo dieran, convendría dejar vivo al necromancer.
     * - Mueren con él (EnemyHealth).
     */
    private IEnumerator SummonRoutine()
    {
        summoning = true;
        summonsAt = Time.time + summonTime;
        yield return new WaitForSeconds(summonTime);

        for (int i = 0; i < 2; i++)
        {
            Vector2 position = RoomMap.Current.FindFreePoint(transform.position, 1f, RoomMap.GetHalf(bruiserPrefab.transform));
            GameObject b = Instantiate(bruiserPrefab, position, Quaternion.identity);

            b.GetComponent<EnemyCombat>().givesRewards = false;
            health.AddSummon(b.GetComponent<EnemyHealth>());

            EnemyStats es = b.GetComponent<EnemyStats>();
            if (es != null)
            {
                es.InitializeFromLevel(stats.level);
            }
        }

        summoning = false;
    }
}
