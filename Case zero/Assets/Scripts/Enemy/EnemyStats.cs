using UnityEngine;

/*
 * EnemyStats
 *
 * Contiene todas las estadísticas del enemigo:
 * - Vida
 * - Daño
 * - Estabilidad
 * - Velocidad
 * Incluye escalado por nivel y valores runtime.
 */
public class EnemyStats : MonoBehaviour
{
    [Header("Level")]
    public int level = 1;

    [Header("Base Stats")]
    public float baseHealth = 100f;
    public float baseDamage = 10f;
    public float baseStability = 50f;
    public float moveSpeed = 2f;

    [Header("Reward")]
    [Tooltip("Focus que recibe el jugador al matarlo.")]
    public float focusOnKill = 2f;
    [Tooltip("Probabilidad de soltar oro al morir. 0: nunca. 1: siempre.")]
    [Range(0f, 1f)] public float goldDropChance = 0.3f;
    public int minGold = 5;
    public int maxGold = 15;

    [Header("Runtime")]
    public float currentHealth;
    public float currentStability;

    // Ralentizaciones. moveSpeed no cambia
    [HideInInspector] public float speedMultiplier = 1f;
    public float CurrentSpeed => moveSpeed * speedMultiplier;

    [Header("Stability State")]
    public bool stabilityBroken;

    /*
     * Aplica el escalado inicial por nivel
     * y configura los valores runtime.
     */
    private void Awake()
    {
        ApplyLevelScaling();
        currentHealth = baseHealth;
        currentStability = baseStability;
    }

    /*
     * Escala las estadísticas base según el nivel del enemigo.
     */
    private void ApplyLevelScaling()
    {
        baseHealth *= 1f + (level - 1) * 0.3f;
        baseDamage *= 1f + (level - 1) * 0.25f;
        baseStability *= 1f + (level - 1) * 0.2f;
    }
    
    /*
     * Inicializa las estadísticas del enemigo a partir de un nivel dado.
     * Usado principalmente por enemigos invocados.
     */
    public void InitializeFromLevel(int lvl)
    {
        level = lvl;
        ApplyLevelScaling();
        currentHealth = baseHealth;
        currentStability = baseStability;
    }
}