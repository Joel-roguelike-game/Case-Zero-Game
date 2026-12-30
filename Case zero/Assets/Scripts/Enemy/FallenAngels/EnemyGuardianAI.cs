using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * EnemyGuardianAI
 *
 * Fallen Guardian: anda despacio hacia el jugador y, si hay otro enemigo cerca, se lanza a ponerse
 * delante de él y lo cubre con una barrera. Avisa de que va a hacerlo, pero no de a quién cubrirá. Mientras protege se queda quieto, y nada que venga de
 * frente le hace daño, ni a él ni a quien tenga detrás. Si se le ataca, responde con una estocada
 * que cruza la sala. Sin nadie a quien proteger, da estocadas cortas.
 *
 * La barrera es un arco alrededor de él, con el frente fijo. Se calcula sin la física: PlayerAttack y
 * Projectile no saben que existe, y son EnemyCombat (TryBlockHit) y Projectile (TryBlockShot) quienes
 * preguntan si algo la cruza. Por detrás o por los lados sí se le puede dañar.
 */
public class EnemyGuardianAI : FallenAI
{
    // Los que tienen la barrera levantada
    private static readonly List<EnemyGuardianAI> Shields = new();

    // Lo que ocupa el borde dibujado: de esta parte del radio hacia fuera
    private const float ShieldInner = 0.88f;
    private static readonly Color ShieldColor = new Color(0.55f, 0.8f, 1f);
    private static readonly Color ThrustColor = new Color(1f, 0.15f, 0.1f);

    [Header("Proteger")]
    [Tooltip("Hasta dónde busca a quien proteger.")]
    public float protectRange = 10f;
    public float protectWarning = 0.5f;
    [Tooltip("Velocidad a la que va hasta el protegido.")]
    public float protectSpeed = 35f;
    public float protectTime = 2f;
    public float protectCooldown = 5f;
    [Tooltip("Hueco entre él y el protegido.")]
    public float protectGap = 0.5f;
    public float shieldRadius = 2.5f;
    [Range(10f, 180f)] public float shieldAngle = 140f;

    [Header("Estocada de respuesta")]
    public float counterDelay = 0.17f;
    public float counterWidth = 5f;

    [Header("Estocada corta")]
    public float thrustGap = 1.5f;
    public float thrustReach = 5f;
    public float thrustWidth = 3f;
    public float thrustWarning = 0.33f;
    public float thrustCooldown = 1.5f;
    [Tooltip("Separación con el jugador a la que deja de acercarse.")]
    public float stopGap = 0.6f;

    public bool IsProtecting { get; private set; }

    // Avisa de una estocada, y al terminar golpea
    public bool IsThrusting { get; private set; }
    public float ThrustSide { get; private set; }
    public event System.Action Struck;

    // Hacia dónde mira la barrera
    public float ShieldSide => facing.x;

    // A quién cubre o va a cubrir
    public EnemyCombat Ally { get; private set; }

    private bool busy;
    private bool attacked;
    private Vector2 facing;
    private float nextProtect;
    private float nextThrust;
    private SpriteRenderer shield;
    private SpriteRenderer strip;

    protected override void Awake()
    {
        base.Awake();
        DangerInfo.Quicken(ref protectWarning);
        DangerInfo.Quicken(ref protectCooldown);
        DangerInfo.Quicken(ref counterDelay);
        DangerInfo.Quicken(ref thrustWarning);
        DangerInfo.Quicken(ref thrustCooldown);
    }

    private void Update()
    {
        if (busy)
            return;

        if (Time.time >= nextProtect && FindAlly() is { } ally)
            StartCoroutine(ProtectRoutine(ally));
        else if (GetGap() <= thrustGap && SeesPlayer && combat.CanAttack && Time.time >= nextThrust)
            StartCoroutine(ShortThrustRoutine());
        else if (GetGap() > stopGap || !SeesPlayer)
            WalkTo(player.position);
    }

    // =========================
    // PROTEGER
    // =========================

    /*
     * El enemigo más cercano al que pueda cubrir. Nunca a otro Guardian, a un Kamikaze, que tiene que
     * explotar, a uno dormido ni a uno que ya cubre otro.
     */
    private EnemyCombat FindAlly()
    {
        EnemyCombat nearest = null;
        float nearestDistance = protectRange;

        foreach (EnemyCombat enemy in EnemyCombat.Alive)
        {
            float distance = Vector2.Distance(transform.position, enemy.transform.position);

            if (enemy == combat || enemy.IsBoss || enemy.IsAsleep || distance > nearestDistance)
                continue;

            if (enemy.GetComponent<EnemyGuardianAI>() != null || enemy.GetComponent<EnemyKamikazeAI>() != null || IsTaken(enemy) || !TryGetSpot(enemy, out _))
                continue;

            nearest = enemy;
            nearestDistance = distance;
        }

        return nearest;
    }

    private static bool IsTaken(EnemyCombat enemy)
    {
        foreach (EnemyCombat other in EnemyCombat.Alive)
            if (other.TryGetComponent(out EnemyGuardianAI guardian) && guardian.Ally == enemy)
                return true;

        return false;
    }

    // El sitio entre ese enemigo y el jugador. false si no cabe o se echaría encima del jugador
    private bool TryGetSpot(EnemyCombat enemy, out Vector2 spot)
    {
        Vector2 from = enemy.transform.position;
        Vector2 offset = (Vector2)player.position - from;
        float distance = RoomMap.GetHalf(enemy.transform) + Half + protectGap;
        spot = from + (offset.normalized * distance);
        return offset.magnitude > distance + shieldRadius + playerCollider.bounds.extents.x &&
               RoomMap.Current.IsFree(spot, Half) && !RoomMap.Current.Blocks(from, spot);
    }

    private IEnumerator ProtectRoutine(EnemyCombat ally)
    {
        busy = true;
        Ally = ally;
        flash.Play(protectWarning);
        float goesAt = Time.time + protectWarning;
        Vector2 spot;

        // Primero avisa quieto y después va hacia él. El sitio se mira en cada frame: el protegido se mueve
        do
        {
            yield return null;

            if (ally == null || ally.health.isDead || !TryGetSpot(ally, out spot))
            {
                StopAttack();
                yield break;
            }

            if (Time.time >= goesAt)
                RoomMap.Current.Walk(transform, spot, protectSpeed * stats.SpeedMultiplier * Time.deltaTime);
        }
        while (Time.time < goesAt || Vector2.Distance(transform.position, spot) > 0.05f);

        FadingVisual.CreateCircle(spot, Half * 1.5f, ShieldColor);
        facing = DirectionToPlayer;
        attacked = false;
        IsProtecting = true;
        Shields.Add(this);

        if (shield == null)
            shield = AttackVisuals.CreateSector(transform, shieldAngle, ShieldInner);

        bool countered = false;
        float end = Time.time + protectTime;

        while (Time.time < end)
        {
            // EnemySeparation lo apartaría
            MoveTo(spot);
            DrawShield();

            // Una sola respuesta por protección
            if (attacked && !countered)
            {
                countered = true;
                yield return ThrustRoutine(facing, float.PositiveInfinity, counterWidth, counterDelay);
            }

            yield return null;
        }

        StopAttack();
    }

    private void MoveTo(Vector2 point)
    {
        transform.position = new Vector3(point.x, point.y, transform.position.z);
    }

    // Más brillante si ya la han golpeado: la estocada está en camino
    private void DrawShield()
    {
        AttackVisuals.Place(shield, transform.position, Vector2.one * (shieldRadius * 2f), GetAngle(facing));
        shield.color = ShieldColor;
        AttackVisuals.SetAlpha(shield, attacked ? 1f : 0.7f);
        shield.enabled = true;
    }

    // =========================
    // BARRERA
    // =========================

    /*
     * Un golpe del jugador, venga del arma que venga. Se mira desde dónde está el jugador: los ecos
     * de Blade y los rebotes cuentan como si golpeara él. Solo provocan la estocada los golpes y las
     * balas, no el sangrado ni el daño repartido.
     */
    public static bool TryBlockHit(EnemyCombat target, DamageContext ctx)
    {
        if (Shields.Count == 0 || ctx.source == null)
            return false;

        Vector2 from = ctx.source.transform.position;
        Vector2 path = (Vector2)target.transform.position - from;

        foreach (EnemyGuardianAI guardian in Shields)
        {
            bool blocked = target == guardian.combat ? guardian.IsInFront(from) : guardian.Crosses(from, path.normalized, path.magnitude, out _);

            if (!blocked)
                continue;

            guardian.attacked |= ctx.triggersOnHit;
            return true;
        }

        return false;
    }

    // La primera barrera que cruza una bala en ese tramo, y a qué distancia
    public static bool TryBlockShot(Vector2 from, Vector2 direction, float distance, out EnemyGuardianAI guardian, out float at)
    {
        guardian = null;
        at = distance;

        foreach (EnemyGuardianAI other in Shields)
            if (other.Crosses(from, direction, at, out float entry))
            {
                guardian = other;
                at = entry;
            }

        return guardian != null;
    }

    public void OnShotBlocked()
    {
        attacked = true;
    }

    private bool IsInFront(Vector2 point) => Vector2.Angle(facing, point - (Vector2)transform.position) <= shieldAngle / 2f;

    /*
     * Dónde entra una línea en el círculo de la barrera, si lo hace por el arco del frente. Desde
     * dentro no la cruza. Es la ecuación de una recta y un círculo.
     */
    private bool Crosses(Vector2 from, Vector2 direction, float distance, out float at)
    {
        at = 0f;
        Vector2 offset = from - (Vector2)transform.position;
        float outside = offset.sqrMagnitude - (shieldRadius * shieldRadius);

        if (outside <= 0f)
            return false;

        float along = Vector2.Dot(offset, direction);
        float root = (along * along) - outside;

        if (root < 0f)
            return false;

        at = -along - Mathf.Sqrt(root);
        return at >= 0f && at <= distance && IsInFront(from + (direction * at));
    }

    // =========================
    // ESTOCADAS
    // =========================

    private IEnumerator ShortThrustRoutine()
    {
        busy = true;
        flash.Play(thrustWarning);
        yield return ThrustRoutine(DirectionToPlayer, thrustReach, thrustWidth, thrustWarning);
        nextThrust = Time.time + thrustCooldown;
        busy = false;
    }

    // Avisa con su zona dibujada y golpea. La paran los muros y el borde de la sala
    private IEnumerator ThrustRoutine(Vector2 direction, float reach, float width, float warning)
    {
        Vector2 origin = transform.position;
        reach = Mathf.Min(reach, RoomMap.Current.GetRoomDistance(origin, direction, 0f));
        reach = RoomMap.Current.GetFreeDistance(origin, direction, reach, 0f);
        Vector2 center = origin + (direction * (reach / 2f));
        Vector2 size = new Vector2(reach, width);
        float angle = GetAngle(direction);
        float start = Time.time;
        ThrustSide = direction.x;
        IsThrusting = true;

        while (Time.time - start < warning)
        {
            strip = Show(strip, center, size, angle, ThrustColor, Mathf.Lerp(0.12f, 0.4f, (Time.time - start) / warning));
            yield return null;
        }

        strip = Show(strip, center, size, angle, ThrustColor, 0.75f);
        IsThrusting = false;
        Struck?.Invoke();

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, angle))
            if (hit == playerCollider && SeesPlayer)
            {
                HitPlayer();
                break;
            }

        // Un parry lo aturde, y puede activar habilidades que lo maten
        if (!enabled)
            yield break;

        yield return new WaitForSeconds(0.1f);
        strip.enabled = false;
    }

    private SpriteRenderer Show(SpriteRenderer visual, Vector2 center, Vector2 size, float angle, Color color, float alpha)
    {
        if (visual == null)
            visual = AttackVisuals.CreateBox(transform);

        AttackVisuals.Place(visual, center, size, angle);
        visual.color = color;
        AttackVisuals.SetAlpha(visual, alpha);
        visual.enabled = true;
        return visual;
    }

    private void StopAttack()
    {
        busy = false;
        attacked = false;
        IsProtecting = false;
        IsThrusting = false;
        Ally = null;
        Shields.Remove(this);
        nextProtect = Time.time + protectCooldown;
        flash.Stop();

        foreach (SpriteRenderer visual in new[] { shield, strip })
            if (visual != null)
                visual.enabled = false;
    }

    // Al morir o quedar aturdido
    private void OnDisable()
    {
        StopAttack();
    }
}
