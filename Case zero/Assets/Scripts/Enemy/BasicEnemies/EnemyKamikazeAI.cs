using UnityEngine;

/*
 * EnemyKamikazeAI
 *
 * Kamikaze: se acerca, se para, huye despacio mientras parpadea y al final corre hacia el jugador,
 * ya rojo, para explotar a su lado. La explosión (EnemyExplosion) daña también a los enemigos.
 *
 * Solo hace daño al explotar: tocarlo no daña. Si muere antes de ponerse rojo no pasa nada, y si
 * muere rojo explota donde esté.
 *
 * Mide el tiempo sumando los frames, sin corrutinas: aturdido no corre, y después sigue donde estaba.
 */
public class EnemyKamikazeAI : MonoBehaviour, IEnemyBehaviour
{
    public enum Phase { Walk, Wait, Flee, Run, Lit }

    // Lo que dura cada color del parpadeo
    private const float BlinkTime = 0.15f;
    private static readonly Color HotColor = Color.red;

    [Header("Preparación")]
    [Tooltip("Distancia a la que deja de acercarse.")]
    public float stopDistance = 8f;
    public float waitTime = 1f;
    public float fleeTime = 2f;
    public float fleeSpeed = 2f;

    [Header("Carrera")]
    public float runSpeed = 14f;
    [Tooltip("Si en este tiempo no alcanza al jugador, explota donde esté.")]
    public float maxRunTime = 4f;
    [Tooltip("Hueco entre los dos cuerpos con el que enciende la mecha.")]
    public float explodeDistance = 1f;

    [Header("Explosión")]
    public float fuseTime = 0.2f;
    public float explosionRadius = 4f;
    [Tooltip("Daño a otros enemigos a nivel 1. Sube con la curva de vida, no con la de daño.")]
    public float enemyDamage = 250f;

    public Phase Current { get; private set; }

    private EnemyStats stats;
    private EnemyCombat combat;
    private SpriteRenderer sr;
    private Color baseColor;
    private Transform player;
    private Vector2 playerSize;

    // En la fase actual
    private float elapsed;

    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
        combat = GetComponent<EnemyCombat>();
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerSize = player.GetComponent<Collider2D>().bounds.size;
        combat.dealsContactDamage = false;

        // OnDisable no serviría: si muere aturdido, este script ya estaba apagado
        GetComponent<EnemyHealth>().Died += OnDied;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        switch (Current)
        {
            case Phase.Walk:
                Walk();
                break;
            case Phase.Wait:
                if (elapsed >= waitTime)
                    Enter(Phase.Flee);
                break;
            case Phase.Flee:
                Flee();
                break;
            case Phase.Run:
                Run();
                break;
        }
    }

    private void Enter(Phase phase)
    {
        Current = phase;
        elapsed = 0f;
    }

    // Detrás de un muro sigue acercándose, aunque ya esté a la distancia
    private void Walk()
    {
        if (Vector2.Distance(transform.position, player.position) <= stopDistance && SeesPlayer)
            Enter(Phase.Wait);
        else
            RoomMap.Current.Walk(transform, player.position, stats.CurrentSpeed * Time.deltaTime);
    }

    private void Flee()
    {
        Vector2 away = ((Vector2)(transform.position - player.position)).normalized;
        Vector2 target = (Vector2)transform.position + (away * (fleeSpeed * stats.SpeedMultiplier * Time.deltaTime));
        float half = RoomMap.GetHalf(transform);

        // Contra una pared o un muro se desliza por él
        target = RunManager.Instance.Combat.ClampInside(target, half);
        target = RoomMap.Current.PushOut(target, half);
        transform.position = new Vector3(target.x, target.y, transform.position.z);

        bool isHot = Mathf.FloorToInt(elapsed / BlinkTime) % 2 == 0;
        sr.color = isHot ? HotColor : baseColor;

        if (elapsed < fleeTime)
            return;

        sr.color = HotColor;
        Enter(Phase.Run);
    }

    private void Run()
    {
        if (elapsed >= maxRunTime || (GetGap() <= explodeDistance && SeesPlayer))
            Light();
        else
            RoomMap.Current.Walk(transform, player.position, runSpeed * stats.SpeedMultiplier * Time.deltaTime);
    }

    private bool SeesPlayer => RoomMap.Current.CanReach(transform.position, new Bounds(player.position, playerSize));

    // Lo que separa los bordes de los dos cuerpos
    private float GetGap()
    {
        Vector2 offset = transform.position - player.position;
        float half = RoomMap.GetHalf(transform);
        float x = Mathf.Max(0f, Mathf.Abs(offset.x) - half - (playerSize.x / 2f));
        float y = Mathf.Max(0f, Mathf.Abs(offset.y) - half - (playerSize.y / 2f));
        return new Vector2(x, y).magnitude;
    }

    /*
     * Enciende la mecha. Desde aquí manda EnemyExplosion: ya no se puede evitar matándolo.
     */
    private void Light()
    {
        Enter(Phase.Lit);
        EnemyExplosion.Create(combat, explosionRadius, fuseTime, stats.baseDamage, enemyDamage * SOProgression.Current.GetHealthMultiplier(stats.level));
    }

    // Si lo mata la sala, como al acabar una supervivencia, no explota
    private void OnDied()
    {
        if (Current == Phase.Run && !combat.health.KilledByRoom)
            Light();
    }
}
