using UnityEngine;

/*
 * EnemyAnimator
 *
 * Anima a un enemigo de cuerpo a cuerpo. Está en su prefab, con su arte. Averigua lo que hace
 * mirándolo desde fuera, así que ningún enemigo necesita saber que tiene animaciones.
 *
 * No es un IEnemyBehaviour: aturdido o dormido no actúa, pero se le sigue viendo respirar.
 */
public class EnemyAnimator : CharacterAnimator
{
    private const int Windup = 5;

    // Por encima de los muros (88): su dibujo es más alto que su collider y le cortarían la cabeza
    private const int Order = 89;

    private const float AttackTime = 0.3f;
    private const float HurtTime = 0.2f;
    private const float DeathTime = 0.8f;

    // Unidades por segundo. Los empujones entre enemigos no llegan
    private const float MinWalkSpeed = 1f;

    // Se mueven con la física, que va más despacio que la pantalla: hay frames sin moverse
    private const float WalkMemory = 0.1f;

    [SerializeField] private SOCharacterArt characterArt;

    private EnemyStats stats;
    private EnemyHealth health;
    private EnemyMeleeAttack melee;

    private Vector2 lastPosition;
    private float lastHealth;
    private float walkingUntil;

    // Entre que empieza a avisar y golpea
    private bool isWindingUp;

    // IsAttacking sigue un momento después del golpe
    private bool hasStruck;

    protected override void Awake()
    {
        base.Awake();
        stats = GetComponent<EnemyStats>();
        health = GetComponent<EnemyHealth>();
        melee = GetComponent<EnemyMeleeAttack>();

        SetArt(characterArt);

        // El color del prefab era para distinguir los cuadrados. Aquí teñiría el dibujo
        sr.color = Color.white;
        sr.sortingOrder = Order;

        // En Awake y no en OnEnable: al morir se desactivan los scripts antes de avisar
        health.Died += OnDied;
        melee.Struck += OnStruck;
    }

    private void Start()
    {
        lastPosition = transform.position;
        lastHealth = stats.currentHealth;
        Face(GameObject.FindGameObjectWithTag("Player").transform.position.x - lastPosition.x);
    }

    protected override void Choose()
    {
        if (health.isDead)
            return;

        UpdateWalk();
        bool isHurt = stats.currentHealth < lastHealth;
        lastHealth = stats.currentHealth;

        if (IsPlayingOnce)
        {
            // El aviso se corta si lo aturden o pierde el golpe. Los demás terminan
            if (!isWindingUp || melee.IsAttacking)
                return;
        }

        if (melee.IsAttacking && !hasStruck)
        {
            Face(melee.AttackDirection.x);

            if (!isWindingUp)
                PlayOnce(Windup, melee.windupTime);

            isWindingUp = true;
            return;
        }

        isWindingUp = false;

        if (!melee.IsAttacking)
            hasStruck = false;

        if (isHurt)
            PlayOnce(Hurt, HurtTime);
        else
            LoopIdleOrWalk(Time.time < walkingUntil);
    }

    private void UpdateWalk()
    {
        Vector2 position = transform.position;
        Vector2 move = position - lastPosition;
        lastPosition = position;

        // En pausa no pasa el tiempo, y no se puede dividir entre 0
        if (Time.deltaTime <= 0f || move.magnitude / Time.deltaTime < MinWalkSpeed)
            return;

        walkingUntil = Time.time + WalkMemory;

        // Mientras avisa mira hacia donde va a golpear
        if (!isWindingUp && Mathf.Abs(move.x) / Time.deltaTime > MinWalkSpeed)
            Face(move.x);
    }

    private void OnStruck()
    {
        isWindingUp = false;
        hasStruck = true;
        Face(melee.AttackDirection.x);
        PlayOnce(Attack, AttackTime);
    }

    // EnemyHealth acaba de desactivar todos los scripts, este también
    private void OnDied()
    {
        enabled = true;
        PlayOnce(Death, DeathTime);
    }
}
