using UnityEngine;

/*
 * EnemyMovement
 *
 * Comportamiento básico de movimiento para enemigos tipo Bruiser.
 * Persigue al jugador. EnemyMeleeAttack decide a qué distancia se para y cuándo golpea.
 */
public class EnemyMovement : MonoBehaviour, IEnemyBehaviour
{
    private EnemyMeleeAttack melee;

    private void Awake()
    {
        melee = GetComponent<EnemyMeleeAttack>();
    }

    /*
     * Movimiento continuo hacia el jugador.
     * Se ejecuta en FixedUpdate para mantener coherencia con la física.
     */
    private void FixedUpdate()
    {
        melee.Chase(Time.fixedDeltaTime);
    }
}