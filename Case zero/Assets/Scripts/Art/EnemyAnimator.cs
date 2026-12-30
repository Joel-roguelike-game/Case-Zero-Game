using UnityEngine;

/*
 * EnemyAnimator
 *
 * Lo común a todos los enemigos: respirar, andar, recibir daño, morir y el golpe de EnemyMeleeAttack.
 * Está en su prefab, con su arte. Averigua lo que hace mirándolo desde fuera, así que ningún enemigo
 * necesita saber que tiene animaciones.
 *
 * Los que hacen algo más tienen una clase hija, que lo dibuja en ChooseAction. Bruiser y Trapper
 * usan esta tal cual.
 *
 * No es un IEnemyBehaviour: aturdido o dormido no actúa, pero se le sigue viendo respirar.
 */
public class EnemyAnimator : CharacterAnimator
{
    // Las filas desde la 6 son de cada hija
    protected const int Windup = 5;

    // Por encima de los muros (88): su dibujo es más alto que su collider y le cortarían la cabeza
    private const int Order = 89;

    protected const float AttackTime = 0.3f;
    private const float HurtTime = 0.2f;
    private const float DeathTime = 0.8f;

    // Unidades por segundo. Los empujones entre enemigos no llegan
    private const float MinWalkSpeed = 1f;

    // Se mueven con la física, que va más despacio que la pantalla: hay frames sin moverse
    private const float WalkMemory = 0.1f;

    [SerializeField] private SOCharacterArt characterArt;

    protected EnemyHealth health;
    private EnemyStats stats;
    private Transform player;
    private EnemyMeleeAttack melee;

    private Vector2 lastPosition;
    private float lastHealth;
    private float walkingUntil;

    // Está dibujando un aviso. A diferencia de un golpe, se corta si el enemigo lo pierde
    private bool isPreparing;

    // IsAttacking sigue un momento después del golpe
    private bool hasStruck;

    protected override void Awake()
    {
        base.Awake();
        stats = GetComponent<EnemyStats>();
        health = GetComponent<EnemyHealth>();
        melee = GetComponent<EnemyMeleeAttack>();

        player = GameObject.FindGameObjectWithTag("Player").transform;

        SetArt(characterArt);
        sr.sortingOrder = Order;

        // En Awake y no en OnEnable: al morir se desactivan los scripts antes de avisar
        health.Died += OnDied;

        if (melee != null)
            melee.Struck += OnStruck;
    }

    private void Start()
    {
        lastPosition = transform.position;
        lastHealth = stats.currentHealth;
        Face(PlayerSide);
    }

    // Los jefes reciben tantos golpes que nunca acabarían otra animación
    protected virtual bool ShowsHurt => true;

    // Positivo si el jugador está a la derecha
    protected float PlayerSide => player.position.x - transform.position.x;

    protected override void Choose()
    {
        if (health.isDead)
            return;

        UpdateWalk();
        bool isHurt = ShowsHurt && stats.currentHealth < lastHealth;
        lastHealth = stats.currentHealth;

        // ChooseAction la vuelve a poner si sigue avisando
        bool wasPreparing = isPreparing;
        isPreparing = false;

        if (ChooseAction())
            return;

        // Un golpe o un daño terminan aunque el enemigo ya esté a otra cosa. Un aviso, no
        if (IsPlayingOnce && !wasPreparing)
            return;

        if (isHurt)
            PlayOnce(Hurt, HurtTime);
        else
            LoopIdleOrWalk(Time.time < walkingUntil);
    }

    /*
     * Dibuja lo que el enemigo esté haciendo, si es más que andar o estar quieto. Devuelve false si
     * no hace nada especial.
     */
    protected virtual bool ChooseAction()
    {
        if (melee == null)
            return false;

        if (!melee.IsAttacking)
            hasStruck = false;
        else if (!hasStruck)
            return Prepare(Windup, melee.windupTime, melee.AttackDirection.x);

        return false;
    }

    // Un aviso que dura seconds. Se pide en cada frame mientras siga, y así se corta en cuanto lo pierde
    protected bool Prepare(int row, float seconds, float side)
    {
        Face(side);

        if (!IsShowing(row))
            PlayOnce(row, seconds);

        isPreparing = true;
        return true;
    }

    // Un estado que se repite mientras dure, como una embestida
    protected bool Repeat(int row, float framesPerSecond)
    {
        Loop(row, framesPerSecond);
        return true;
    }

    // Lo que ocurre en un instante, como un golpe. Se pide una vez y termina solo
    protected void Strike(int row, float side)
    {
        isPreparing = false;
        Face(side);
        PlayOnce(row, AttackTime);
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
        if (!isPreparing && Mathf.Abs(move.x) / Time.deltaTime > MinWalkSpeed)
            Face(move.x);
    }

    private void OnStruck()
    {
        hasStruck = true;
        Strike(Attack, melee.AttackDirection.x);
    }

    // EnemyHealth acaba de desactivar todos los scripts, este también
    private void OnDied()
    {
        enabled = true;
        ShowDeath();
    }

    protected virtual void ShowDeath()
    {
        PlayOnce(Death, DeathTime);
    }
}
