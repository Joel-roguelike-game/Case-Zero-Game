using System.Collections.Generic;
using UnityEngine;

/*
 * EnemySleep
 *
 * Un enemigo dormido, como los de la escena del crimen: está quieto, oscurecido y sin atacar.
 * Despierta si el jugador está cerca y no lo tapa un muro, o si recibe daño, y despierta con él
 * todo su grupo. Lo añade Sleep, y se quita solo al despertar.
 */
public class EnemySleep : MonoBehaviour
{
    public const float WakeDistance = 12f;

    // Parte de su color mientras duerme
    private const float SleepShade = 0.5f;

    // Los que aparecieron con él, incluido él mismo
    private List<EnemySleep> group;

    private EnemyCombat enemy;
    private EnemyStats stats;
    private SpriteRenderer sr;
    private Color awakeColor;
    private Collider2D player;
    private readonly List<MonoBehaviour> pausedBehaviours = new();

    // Duerme a un grupo recién creado
    public static void Sleep(List<EnemyCombat> enemies)
    {
        List<EnemySleep> group = new();

        foreach (EnemyCombat enemy in enemies)
        {
            EnemySleep sleep = enemy.gameObject.AddComponent<EnemySleep>();
            sleep.group = group;
            group.Add(sleep);
        }
    }

    private void Awake()
    {
        enemy = GetComponent<EnemyCombat>();
        stats = GetComponent<EnemyStats>();
        sr = GetComponent<SpriteRenderer>();
        player = GameObject.FindGameObjectWithTag("Player").GetComponent<Collider2D>();
        enemy.IsAsleep = true;

        foreach (IEnemyBehaviour behaviour in GetComponents<IEnemyBehaviour>())
        {
            MonoBehaviour script = (MonoBehaviour)behaviour;

            if (!script.enabled)
                continue;

            script.enabled = false;
            pausedBehaviours.Add(script);
        }

        // Después de apagarlos: el Abomination recupera su color al apagarse
        awakeColor = sr.color;
        sr.color = new Color(awakeColor.r * SleepShade, awakeColor.g * SleepShade, awakeColor.b * SleepShade, awakeColor.a);
    }

    private void Update()
    {
        if (enemy.IsAsleep && (SeesPlayer || IsHurt))
            WakeGroup();

        // Un golpe que lo despierta también puede aturdirlo: se mueve cuando se le pase
        if (!enemy.IsAsleep && !enemy.IsParalyzed)
            GetUp();
    }

    private bool SeesPlayer => Vector2.Distance(transform.position, player.transform.position) <= WakeDistance &&
                               RoomMap.Current.CanReach(transform.position, player.bounds);

    private bool IsHurt => stats.currentHealth < stats.baseHealth || stats.currentStability < stats.baseStability;

    private void WakeGroup()
    {
        foreach (EnemySleep other in group)
            if (other != null && other.enemy.IsAsleep)
            {
                other.enemy.IsAsleep = false;
                other.sr.color = other.awakeColor;
            }
    }

    private void GetUp()
    {
        foreach (MonoBehaviour script in pausedBehaviours)
            script.enabled = true;

        Destroy(this);
    }

    // Morir de un solo golpe también avisa a los demás. EnemyHealth apaga sus scripts al morir
    private void OnDisable()
    {
        if (enemy.health.isDead)
            WakeGroup();
    }
}
