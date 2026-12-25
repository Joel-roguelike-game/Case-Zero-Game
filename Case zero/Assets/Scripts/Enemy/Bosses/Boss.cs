using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/*
 * Boss
 *
 * Lo común a todos los jefes. Cada uno hereda de esta clase y añade sus ataques.
 * - Umbrales: al llegar al 80, 60, 40 y 20 % de vida pierde el ataque que preparaba, y
 *   queda quieto y sin recibir daño un momento. Ningún golpe se salta un umbral.
 *   80 %: esbirros. 60 %: mejoran sus ataques. 40 %: más rápido. 20 %: más daño y esbirros.
 * - Ritmo: un ataque cada attackInterval y, tras attacksInARow, un descanso largo.
 * - Movimiento: se acerca al jugador mientras no ataca.
 *
 * EnemyCombat le pregunta por cada golpe que recibe. Stun apaga este script y lo vuelve a
 * encender: OnDisable deja todo como si no estuviera atacando.
 */
public abstract class Boss : MonoBehaviour, IEnemyBehaviour
{
    public static readonly float[] Gates = { 0.8f, 0.6f, 0.4f, 0.2f };

    protected class Attack
    {
        public string name;

        // Si se puede usar, según la distancia al jugador y el ataque anterior
        public Func<float, string, bool> canUse;
        public Func<IEnumerator> run;
    }

    [Header("Jefe")]
    public string bossName = "Jefe";
    [Tooltip("Distancia al jugador, entre centros, a la que deja de acercarse.")]
    public float stopDistance = 3f;

    [Header("Ritmo de ataques")]
    [Tooltip("Segundos entre el comienzo de un ataque y el del siguiente.")]
    public float attackInterval = 1.5f;
    public int attacksInARow = 3;
    public float minRest = 3f;
    public float maxRest = 5f;

    [Header("Umbrales")]
    [Tooltip("Segundos quieto y sin recibir daño al llegar a un umbral.")]
    public float gateTime = 2.5f;
    [Tooltip("Desde el 40 %: movimiento, proyectiles y cargas.")]
    public float fasterMultiplier = 1.25f;
    [Tooltip("Desde el 20 %. 1.5 es un 50 % más.")]
    public float damageMultiplier = 1.5f;
    [Tooltip("Los que invoca al 80 % y al 20 %.")]
    public List<GameObject> minions = new();
    public Color invulnerableColor = new Color(0.6f, 0.95f, 1f);

    // Las pruebas lo desactivan para lanzar los ataques de uno en uno
    [HideInInspector] public bool autoAttack = true;

    // Umbrales superados, de 0 a 4
    public int Phase { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public bool IsDead => combat.health.isDead;
    public EnemyStats Stats { get; private set; }

    protected EnemyCombat combat;
    protected Transform player;
    protected float Haste => Phase >= 3 ? fasterMultiplier : 1f;
    protected bool IsUpgraded => Phase >= 2;

    private readonly List<Attack> attacks = new();
    private Collider2D playerCollider;
    private SpriteRenderer sr;
    private Color baseColor;

    private bool attacking;
    private string lastAttack = "";
    private int attacksDone;
    private float invulnerableUntil = -1f;

    // Lo que falta para poder atacar. No baja mientras está aturdido
    private float wait;

    protected virtual void Awake()
    {
        Stats = GetComponent<EnemyStats>();
        combat = GetComponent<EnemyCombat>();
        sr = GetComponent<SpriteRenderer>();
        baseColor = sr.color;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerCollider = player.GetComponent<Collider2D>();
        wait = attackInterval;
    }

    private void Start()
    {
        BossBar.Create(this);
    }

    // Al crearse y al terminar cada aturdimiento
    private void OnEnable()
    {
        sr.color = baseColor;
    }

    private void OnDisable()
    {
        if (attacking)
            FinishAttack();

        // Las cuchillas ya lanzadas no deben dañar después de su muerte
        if (IsDead)
            BossVolley.Clear();
    }

    private void Update()
    {
        wait -= Time.deltaTime;

        // El collider del jugador se desactiva al morir
        if (attacking || !playerCollider.enabled)
            return;

        if (autoAttack && wait <= 0f && TryChooseAttack(out Attack attack))
        {
            StartCoroutine(AttackRoutine(attack));
            return;
        }

        float remaining = DistanceToPlayer - stopDistance;

        if (autoAttack && remaining > 0f)
        {
            float step = Mathf.Min(Stats.CurrentSpeed * Haste * Time.deltaTime, remaining);
            transform.position += (Vector3)(DirectionToPlayer * step);
        }
    }

    // =========================
    // ATAQUES
    // =========================

    protected void AddAttack(string attackName, Func<float, string, bool> canUse, Func<IEnumerator> run)
    {
        attacks.Add(new Attack { name = attackName, canUse = canUse, run = run });
    }

    /*
     * Uno al azar entre los que se pueden usar. Solo repite el anterior si no hay otro.
     */
    private bool TryChooseAttack(out Attack chosen)
    {
        List<Attack> options = attacks.FindAll(attack => attack.canUse(DistanceToPlayer, lastAttack));

        if (options.Count > 1)
            options.RemoveAll(attack => attack.name == lastAttack);

        chosen = options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
        return chosen != null;
    }

    // Para las pruebas
    public void UseAttack(string attackName)
    {
        StartCoroutine(AttackRoutine(attacks.Find(attack => attack.name == attackName)));
    }

    private IEnumerator AttackRoutine(Attack attack)
    {
        attacking = true;
        lastAttack = attack.name;
        attacksDone++;
        wait = attackInterval;
        CombatDebug.BossAttacked(this);

        yield return attack.run();
        FinishAttack();
    }

    private void FinishAttack()
    {
        attacking = false;
        ClearAttack();

        if (attacksDone < attacksInARow)
            return;

        attacksDone = 0;
        wait = Random.Range(minRest, maxRest);
    }

    // Quita lo que quede en pantalla de un ataque terminado o interrumpido
    protected abstract void ClearAttack();

    // =========================
    // AYUDAS PARA LOS ATAQUES
    // =========================

    protected float DistanceToPlayer => Vector2.Distance(transform.position, player.position);

    protected Vector2 DirectionToPlayer
    {
        get
        {
            // Justo encima del jugador no hay dirección: vale cualquiera
            Vector2 offset = player.position - transform.position;
            return offset == Vector2.zero ? Vector2.down : offset.normalized;
        }
    }

    protected IEnumerator DashTo(Vector2 target, float speed)
    {
        while ((Vector2)transform.position != target)
        {
            transform.position = Vector2.MoveTowards(transform.position, target, speed * Haste * Time.deltaTime);
            yield return null;
        }
    }

    // =========================
    // UMBRALES
    // =========================

    private float NextGateHealth => Gates[Phase] * Stats.baseHealth;

    /*
     * Un golpe no puede bajar del siguiente umbral: el daño que sobra se pierde.
     */
    public float LimitDamage(float damage)
    {
        return Phase < Gates.Length ? Mathf.Clamp(damage, 0f, Mathf.Max(0f, Stats.currentHealth - NextGateHealth)) : damage;
    }

    // EnemyCombat la llama después de cada golpe. El margen es por los decimales
    public void OnDamaged()
    {
        if (!IsDead && Phase < Gates.Length && Stats.currentHealth <= NextGateHealth + 0.01f)
            PassGate();
    }

    private void PassGate()
    {
        Phase++;
        invulnerableUntil = Time.time + gateTime;
        combat.Stun(gateTime);
        sr.color = invulnerableColor;

        if (Phase == 4)
            Stats.baseDamage *= damageMultiplier;

        if (Phase == 1 || Phase == 4)
        {
            RoomCombat room = RunManager.Instance.Combat;
            room.StartCoroutine(room.SpawnGroup(minions, Stats.level));
        }
    }
}
