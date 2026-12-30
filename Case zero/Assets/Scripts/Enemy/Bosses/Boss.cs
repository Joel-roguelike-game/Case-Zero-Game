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

    // La clave es el nombre de su script: "boss.NhoiAI"
    public string DisplayName => Texts.Get("boss." + GetType().Name);

    [Header("Jefe")]
    [Tooltip("Distancia al jugador, entre centros, a la que deja de acercarse.")]
    public float stopDistance = 3f;

    [Header("Ritmo de ataques")]
    [Tooltip("Segundos entre el comienzo de un ataque y el del siguiente.")]
    public float attackInterval = 1.5f;
    public int attacksInARow = 3;
    public float minRest = 3f;
    public float maxRest = 5f;
    [Tooltip("Segundos quieto después de cada ataque, como mínimo (X) y como máximo (Y). Con 0 sigue acercándose al jugador.")]
    public Vector2 pauseAfterAttack;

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
    [Tooltip("Cajas con munición que aparecen en cada umbral, si al jugador le queda poca.")]
    public int gateAmmoBoxes = 2;
    [Tooltip("Parte de la munición máxima que llevan entre todas, como mínimo (X) y como máximo (Y).")]
    public Vector2 gateAmmo = new Vector2(0.2f, 0.4f);

    // Las pruebas lo desactivan para lanzar los ataques de uno en uno
    [HideInInspector] public bool autoAttack = true;

    // Umbrales superados, de 0 a 4
    public int Phase { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil || hidden;
    public bool IsDead => combat.health.isDead;
    public EnemyStats Stats { get; private set; }

    protected EnemyCombat combat;
    protected Transform player;
    protected float Haste => Phase >= 3 ? fasterMultiplier : 1f;
    protected bool IsUpgraded => Phase >= 2;

    public bool IsAttacking => attacking;

    // null si no está atacando
    public string CurrentAttack => attacking ? lastAttack : null;

    /*
     * En qué parte de su ataque está, para dibujarlo. Lo cambia cada ataque: empieza cargando, y
     * Channel es lo que dura después de cargar, como un rayo.
     */
    public enum AttackStep { None, Windup, Dash, Channel }
    public AttackStep Step { get; protected set; }

    // Cada golpe o lanzamiento. LastAttack dice de qué ataque es
    public event Action Struck;

    // Por debajo de los enemigos (80)
    protected const int MarkOrder = 79;

    protected enum StrikeResult { None, Damaged, Parried }

    // Cuántos lleva desde el último descanso
    protected int AttacksDone => attacksDone;

    // Para las pruebas
    public string LastAttack => lastAttack;

    private readonly List<Attack> attacks = new();
    private Collider2D playerCollider;
    private Collider2D body;
    private SpriteRenderer sr;
    private Color baseColor;

    private bool attacking;
    private bool hidden;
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
        body = GetComponent<Collider2D>();
        baseColor = sr.color;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerCollider = player.GetComponent<Collider2D>();
        DangerInfo.Quicken(ref attackInterval);
        DangerInfo.Quicken(ref minRest);
        DangerInfo.Quicken(ref maxRest);
        DangerInfo.Quicken(ref pauseAfterAttack);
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

        // Lo que ya ha lanzado no debe dañar después de su muerte
        if (IsDead)
            ClearLeftovers();
    }

    // Cuchillas, fuego, cadenas, agujas, orbes, astas, círculos y ondas. También al empezar otra sala
    public static void ClearLeftovers()
    {
        BossVolley.Clear();
        BossFireRing.Clear();
        BossChains.Clear();
        BossNeedles.Clear();
        BossOrbs.Clear();
        BossAntlers.Clear();
        BossBlasts.Clear();
        BossWaves.Clear();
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

        if (autoAttack && !IsResting)
            FollowPlayer();
    }

    // Quieto mientras espera. Sin pausa entre ataques sigue andando
    protected virtual bool IsResting => pauseAfterAttack.y > 0f && wait > 0f;

    // Hasta stopDistance, rodeando los muros. Con uno en medio sigue andando aunque esté cerca
    protected void FollowPlayer()
    {
        bool blocked = RoomMap.Current.Blocks(transform.position, player.position);
        float remaining = blocked ? float.PositiveInfinity : DistanceToPlayer - stopDistance;

        if (remaining > 0f)
            RoomMap.Current.Walk(transform, player.position, Mathf.Min(Stats.CurrentSpeed * Haste * Time.deltaTime, remaining));
    }

    // =========================
    // ATAQUES
    // =========================

    protected void AddAttack(string attackName, Func<float, string, bool> canUse, Func<IEnumerator> run)
    {
        attacks.Add(new Attack { name = attackName, canUse = canUse, run = run });
    }

    // Lo que corre un jefe al embestir no sale de moveSpeed: cada uno se lo aplica al suyo en Awake
    protected static float GetDashSpeed(float speed) => speed * (1f + DangerInfo.Current.speed);

    /*
     * Uno al azar entre los que se pueden usar. Solo repite el anterior si no hay otro. El
     * preferido del jefe, si se puede usar, pasa delante.
     */
    private bool TryChooseAttack(out Attack chosen)
    {
        List<Attack> options = attacks.FindAll(attack => attack.canUse(DistanceToPlayer, lastAttack));

        if (options.Count > 1)
            options.RemoveAll(attack => attack.name == lastAttack);

        chosen = options.Find(attack => attack.name == PreferredAttack);

        if (chosen == null && options.Count > 0)
            chosen = options[Random.Range(0, options.Count)];

        return chosen != null;
    }

    // El que elige siempre que puede. null si no tiene ninguno
    protected virtual string PreferredAttack => null;

    // Para las pruebas
    public void UseAttack(string attackName)
    {
        StartCoroutine(AttackRoutine(attacks.Find(attack => attack.name == attackName)));
    }

    // Para las pruebas
    public bool CanUse(string attackName)
    {
        return attacks.Find(attack => attack.name == attackName).canUse(DistanceToPlayer, lastAttack);
    }

    private IEnumerator AttackRoutine(Attack attack)
    {
        attacking = true;
        lastAttack = attack.name;
        Step = AttackStep.Windup;
        attacksDone++;
        wait = attackInterval;
        CombatDebug.BossAttacked(this);

        yield return attack.run();
        FinishAttack();
    }

    private void FinishAttack()
    {
        attacking = false;
        Step = AttackStep.None;
        ClearAttack();
        wait = Mathf.Max(wait, RollPause());

        if (attacksDone < attacksInARow)
            return;

        attacksDone = 0;
        wait = Random.Range(minRest, maxRest);
    }

    // El instante en que un ataque golpea o lanza algo
    protected void MarkStrike()
    {
        Step = AttackStep.None;
        Struck?.Invoke();
    }

    // Lo que espera después de un ataque, si no le toca descansar
    protected virtual float RollPause() => Random.Range(pauseAfterAttack.x, pauseAfterAttack.y);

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

    /*
     * Distancia entre los centros para que entre los bordes quede gap. Dos cuadrados se tocan
     * cuando su separación en un eje es la suma de sus mitades. En diagonal eso ocurre con los
     * centros más lejos: por eso se divide.
     */
    protected float GetDistanceForGap(Vector2 direction, float gap)
    {
        float halves = (transform.localScale.x / 2f) + playerCollider.bounds.extents.x;
        return (halves / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y))) + gap;
    }

    protected Bounds PlayerBody => playerCollider.bounds;

    // Si desde ahí se ve alguna parte del jugador
    protected bool CanReachPlayer(Vector2 from) => playerCollider.enabled && RoomMap.Current.CanReach(from, PlayerBody);

    // Para los ataques que ya han comprobado por su cuenta que lo alcanzan
    protected StrikeResult StrikePlayer(float damage) => Strike(new[] { playerCollider }, damage);

    // Golpea al jugador si está entre los colliders que toca un ataque
    protected StrikeResult Strike(Collider2D[] hits, float damage)
    {
        foreach (Collider2D hit in hits)
        {
            if (!hit.CompareTag("Player"))
                continue;

            PlayerHealth health = hit.GetComponent<PlayerHealth>();
            bool parried = health.IsParrying;

            if (health.TakeDamage(damage, combat))
                return StrikeResult.Damaged;

            return parried ? StrikeResult.Parried : StrikeResult.None;
        }

        return StrikeResult.None;
    }

    // Ni se ve ni se le puede golpear, y tampoco daña por contacto
    protected void SetHidden(bool value)
    {
        hidden = value;
        sr.enabled = !value;
        body.enabled = !value;
    }

    protected static float GetAngle(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    protected static Vector2 GetDirection(float angle)
    {
        return new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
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
    // DIBUJOS DE LOS ATAQUES
    // =========================

    // De su centro a la pared en esa dirección: la primera a la que llegaría, en X o en Y
    protected float GetWallDistance(float angle)
    {
        Bounds room = RunManager.Instance.Combat.area.bounds;
        Vector2 position = transform.position;
        Vector2 direction = GetDirection(angle);
        float x = Mathf.Abs(direction.x) < 0.0001f ? float.PositiveInfinity : ((direction.x > 0f ? room.max.x : room.min.x) - position.x) / direction.x;
        float y = Mathf.Abs(direction.y) < 0.0001f ? float.PositiveInfinity : ((direction.y > 0f ? room.max.y : room.min.y) - position.y) / direction.y;
        return Mathf.Max(0f, Mathf.Min(x, y));
    }

    protected static SpriteRenderer CreateMark(SpriteRenderer mark, Color color)
    {
        mark.sortingOrder = MarkOrder;
        mark.color = color;
        mark.enabled = false;
        return mark;
    }

    protected static void Show(SpriteRenderer mark, Vector2 center, Vector2 size, float angle, float alpha)
    {
        AttackVisuals.Place(mark, center, size, angle);
        AttackVisuals.SetAlpha(mark, alpha);
        mark.enabled = true;
    }

    protected static void Hide(SpriteRenderer mark)
    {
        if (mark != null)
            mark.enabled = false;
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

    /*
     * EnemyCombat la llama al romperse su estabilidad. Al aturdirlo pierde el ataque que tuviera a
     * medias, que cuenta como usado: por eso cada ataque pone su espera al empezar, no al acabar.
     */
    public virtual void OnStabilityBroken()
    {
        combat.Stun(combat.breakStunTime);
    }

    private void PassGate()
    {
        Phase++;
        invulnerableUntil = Time.time + gateTime;
        combat.Stun(gateTime);
        sr.color = invulnerableColor;

        if (Phase == 4)
            Stats.baseDamage *= damageMultiplier;

        RoomCombat room = RunManager.Instance.Combat;

        if (room.PlayerNeedsAmmo)
            room.AddAmmoBlocks(gateAmmoBoxes, Random.Range(gateAmmo.x, gateAmmo.y));

        if (Phase == 1 || Phase == 4)
        {
            room.StartCoroutine(room.SpawnGroup(minions, Stats.level));
        }

        OnGatePassed();
    }

    // Lo que hace un jefe concreto en cada umbral, además de lo común
    protected virtual void OnGatePassed() { }
}
