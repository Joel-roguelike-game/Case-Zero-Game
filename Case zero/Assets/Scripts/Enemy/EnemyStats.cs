using System.Collections.Generic;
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

    [Tooltip("Por cuántos enemigos cuenta al repartir los de una sala.")]
    public int roomCost = 1;
    [Tooltip("Si hay sitio, aparece fuera de lo que ve la cámara. Para los que atacan de lejos.")]
    public bool spawnsHidden;

    [Header("Reward")]
    [Tooltip("Focus al matarlo. Solo los jefes: el de los demás sale del que reparte la sala.")]
    public float focusOnKill;
    [Tooltip("Experiencia al matarlo: una parte fija y otra por cada nivel suyo.")]
    public float xpBase = 11f;
    public float xpPerLevel = 5f;
    [Tooltip("Probabilidad de soltar oro al morir. 0: nunca. 1: siempre.")]
    [Range(0f, 1f)] public float goldDropChance = 0.3f;
    public int minGold = 5;
    public int maxGold = 15;
    [Tooltip("Probabilidad de soltar munición al morir. La cantidad es la de las cajas.")]
    [Range(0f, 1f)] public float ammoDropChance = 0.1f;

    [Header("Runtime")]
    public float currentHealth;
    public float currentStability;

    // Parte de la velocidad que quita cada origen, de 0 a 1. moveSpeed no cambia, ni aquí ni con el Peligro
    private readonly Dictionary<object, float> slows = new();

    // Las que se quitan solas, con su hora
    private readonly Dictionary<object, float> slowEnds = new();
    public float SpeedMultiplier { get; private set; } = 1f;
    public float CurrentSpeed => moveSpeed * SpeedMultiplier;

    [Header("Stability State")]
    public bool stabilityBroken;

    // Los jefes dan lo suyo. Lo de los demás se ajusta en SOProgression al número de salas de la run
    private bool IsBoss => GetComponent<Boss>() != null;

    public float XpReward => (xpBase + (xpPerLevel * level)) * (IsBoss ? 1f : SOProgression.Current.normalEnemyXp);

    // Con enteros, Random.Range no incluye el máximo
    public int RollGold() => Mathf.RoundToInt(Random.Range(minGold, maxGold + 1) * (IsBoss ? 1f : SOProgression.Current.normalEnemyGold));

    // Las del prefab. Se escala siempre desde ellas: cambiar de nivel dos veces no acumula
    private float firstHealth;
    private float firstDamage;
    private float firstStability;

    /*
     * Aplica el escalado inicial por nivel
     * y configura los valores runtime.
     */
    private void Awake()
    {
        firstHealth = baseHealth;
        firstDamage = baseDamage;
        firstStability = baseStability;
        InitializeFromLevel(level);
        UpdateSpeed();
    }

    /*
     * Ralentiza al enemigo hasta llamar a RemoveSlow. Cada origen tiene la suya, y se
     * multiplican entre sí: con un 30 % y un 40 % queda al 42 %.
     */
    public void SetSlow(object source, float part)
    {
        slows[source] = part;
        slowEnds.Remove(source);
        UpdateSpeed();
    }

    /*
     * La quita dentro de unos segundos. Si antes se vuelve a llamar a SetSlow con el mismo
     * origen, ya no se quita sola.
     */
    public void RemoveSlowAfter(object source, float seconds)
    {
        if (slows.ContainsKey(source))
            slowEnds[source] = Time.time + seconds;
    }

    private void Update()
    {
        if (slowEnds.Count == 0)
            return;

        // Copia: RemoveSlow cambia el diccionario
        foreach (KeyValuePair<object, float> slow in new List<KeyValuePair<object, float>>(slowEnds))
            if (Time.time >= slow.Value)
                RemoveSlow(slow.Key);
    }

    public void RemoveSlow(object source)
    {
        slows.Remove(source);
        slowEnds.Remove(source);
        UpdateSpeed();
    }

    // Se parte de lo que añade el Peligro
    private void UpdateSpeed()
    {
        SpeedMultiplier = 1f + DangerInfo.Current.speed;

        foreach (float slow in slows.Values)
            SpeedMultiplier *= 1f - slow;
    }

    /*
     * Escala las estadísticas base según el nivel del enemigo y el Peligro de la run. Los números
     * están en SOProgression y en DangerInfo.
     */
    private void ApplyLevelScaling()
    {
        SOProgression progression = SOProgression.Current;
        DangerInfo.Level danger = DangerInfo.Current;
        baseHealth = Mathf.Round(firstHealth * progression.GetHealthMultiplier(level) * (1f + danger.health));
        baseDamage = firstDamage * (1f + ((level - 1) * progression.enemyDamagePerLevel)) * (1f + danger.damage);
        baseStability = firstStability * (1f + ((level - 1) * progression.enemyStabilityPerLevel));
    }
    
    /*
     * Le pone un nivel y lo deja con la vida llena. La llaman RoomCombat, con el nivel de
     * la sala, y quien invoca, con el suyo.
     */
    public void InitializeFromLevel(int lvl)
    {
        level = lvl;
        ApplyLevelScaling();
        currentHealth = baseHealth;
        currentStability = baseStability;
    }
}