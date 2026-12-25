using System.Collections;
using UnityEngine;

/*
 * NhoiAI
 *
 * Ángel Caído: Nhoi. Encapuchado con una guja. Sus cinco ataques:
 * - Tirón (a 6 o menos): golpe en línea recta que atrae al jugador.
 * - Jaula (tras el tirón, o a 10 o más): cuchillas alrededor del jugador que se cierran.
 * - Cruz (tras el tirón, o a 4 o más): se lanza hacia el jugador, y dos cuchillas se
 *   cruzan en el mismo punto.
 * - Caída (a más de 8): se lanza a donde estaba el jugador y queda aturdido.
 * - Arco (a más de 8): cuchillas en todas direcciones.
 * Desde el 60 % de vida la jaula tiene 8 cuchillas y el arco se repite 3 veces.
 *
 * Su cuerpo daña por contacto (EnemyCombat), también al lanzarse. Las distancias son
 * entre centros. El resto lo hace Boss.
 */
public class NhoiAI : Boss
{
    public const string Pull = "Tirón";
    public const string Cage = "Jaula";
    public const string Cross = "Cruz";
    public const string Fall = "Caída";
    public const string Arc = "Arco";

    // Por debajo de los enemigos (80)
    private const int MarkOrder = 79;

    [Header("Cuchillas")]
    [Tooltip("Respecto al daño del cuerpo: 25 x 1,2 = 30.")]
    public float bladeDamageRatio = 1.2f;
    public Vector2 bladeSize = new Vector2(1.6f, 0.3f);
    public Color markColor = new Color(1f, 0.15f, 0.1f);

    [Header("Tirón")]
    public float pullDistance = 6f;
    public float pullRange = 8f;
    public float pullWidth = 2f;
    public float pullCharge = 0.6f;
    [Tooltip("Último tramo de la carga en el que ya no gira: es cuando se esquiva.")]
    public float pullLockTime = 0.2f;
    [Tooltip("Separación entre los bordes de los dos al terminar.")]
    public float pullGap = 1f;
    public float pullTime = 0.2f;

    [Header("Jaula")]
    public float cageDistance = 10f;
    [Tooltip("De cada punta al centro del jugador.")]
    public float cageRadius = 5f;
    public float cageCharge = 0.75f;
    public float cageSpeed = 22f;
    public int cageBlades = 6;
    public int cageBladesUpgraded = 8;

    [Header("Cruz")]
    public float crossDistance = 4f;
    public float crossCharge = 0.5f;
    public float crossSpeed = 28f;
    [Tooltip("Distancia de cada cuchilla al centro del jefe.")]
    public float crossSide = 3.5f;
    public Vector2 crossBladeSize = new Vector2(3f, 0.5f);

    [Header("Caída")]
    public float fallDistance = 8f;
    public float fallCharge = 0.75f;
    public float fallSpeed = 32f;
    public float fallStun = 2f;

    [Header("Arco")]
    public float arcDistance = 8f;
    public float arcCharge = 0.5f;
    public float arcSpeed = 28f;
    public int arcBlades = 8;
    public int arcsUpgraded = 3;
    [Tooltip("Del centro del jefe al centro de cada cuchilla.")]
    public float arcRadius = 2.8f;

    private float BladeDamage => Stats.baseDamage * bladeDamageRatio;

    private BossVolley volley;
    private SpriteRenderer mark;

    protected override void Awake()
    {
        base.Awake();

        AddAttack(Pull, (distance, last) => distance <= pullDistance, PullRoutine);
        AddAttack(Cage, (distance, last) => last == Pull || distance >= cageDistance, CageRoutine);
        AddAttack(Cross, (distance, last) => last == Pull || distance >= crossDistance, CrossRoutine);
        AddAttack(Fall, (distance, last) => distance > fallDistance, FallRoutine);
        AddAttack(Arc, (distance, last) => distance > arcDistance, ArcRoutine);
    }

    protected override void ClearAttack()
    {
        if (mark != null)
            mark.enabled = false;

        // Las que ya se han lanzado siguen su camino
        if (volley != null && !volley.Launched)
            Destroy(volley.gameObject);
    }

    // =========================
    // TIRÓN
    // =========================

    private IEnumerator PullRoutine()
    {
        float charge = pullCharge / Haste;
        float lockAt = charge - (pullLockTime / Haste);
        Vector2 direction = DirectionToPlayer;

        for (float elapsed = 0f; elapsed < charge; elapsed += Time.deltaTime)
        {
            if (elapsed < lockAt)
                direction = DirectionToPlayer;

            ShowPullMark(direction, Mathf.Lerp(0.15f, 0.45f, elapsed / charge));
            yield return null;
        }

        ShowPullMark(direction, 0.9f);
        StrikePull(direction);
        yield return new WaitForSeconds(0.15f);
    }

    private void ShowPullMark(Vector2 direction, float alpha)
    {
        Vector2 center = (Vector2)transform.position + (direction * (pullRange / 2f));
        ShowMark(center, new Vector2(pullRange, pullWidth), GetAngle(direction), alpha);
    }

    /*
     * Solo atrae si hace daño: el parry y el dash evitan las dos cosas.
     */
    private void StrikePull(Vector2 direction)
    {
        Vector2 center = (Vector2)transform.position + (direction * (pullRange / 2f));

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, new Vector2(pullRange, pullWidth), GetAngle(direction)))
        {
            if (!hit.CompareTag("Player"))
                continue;

            PlayerHealth health = hit.GetComponent<PlayerHealth>();

            if (health.TakeDamage(BladeDamage, combat) && !health.IsDead)
                PullPlayer(hit);

            return;
        }
    }

    /*
     * Dos cuadrados se tocan cuando su separación en un eje es la suma de sus mitades. En
     * diagonal eso ocurre con los centros más lejos: por eso se divide.
     */
    private void PullPlayer(Collider2D playerCollider)
    {
        Vector2 direction = DirectionToPlayer;
        float halves = GetComponent<Collider2D>().bounds.extents.x + playerCollider.bounds.extents.x;
        float target = (halves / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y))) + pullGap;
        float distance = DistanceToPlayer - target;

        if (distance > 0f)
            player.GetComponent<PlayerMovement>().Lunge(-direction, distance, pullTime);
    }

    // =========================
    // JAULA
    // =========================

    private IEnumerator CageRoutine()
    {
        Vector2 center = player.position;
        int count = IsUpgraded ? cageBladesUpgraded : cageBlades;
        volley = BossVolley.Create(combat, BladeDamage, bladeSize, cageSpeed * Haste);

        for (int i = 0; i < count; i++)
        {
            Vector2 outward = GetDirection(360f * i / count);

            // Recorre justo lo que separa su punta del centro
            volley.Add(center + (outward * (cageRadius + (bladeSize.x / 2f))), -outward, cageRadius);
        }

        yield return new WaitForSeconds(cageCharge / Haste);
        LaunchVolley();
    }

    // =========================
    // CRUZ
    // =========================

    /*
     * Mientras carga todo apunta al jugador. Al lanzarse, el destino ya no cambia.
     */
    private IEnumerator CrossRoutine()
    {
        float charge = crossCharge / Haste;
        volley = BossVolley.Create(combat, BladeDamage, crossBladeSize, crossSpeed * Haste);
        volley.Add(transform.position, Vector2.right);
        volley.Add(transform.position, Vector2.right);
        Vector2 target;

        for (float elapsed = 0f; ; elapsed += Time.deltaTime)
        {
            target = player.position;
            Vector2 forward = DirectionToPlayer;
            Vector2 side = new Vector2(-forward.y, forward.x) * crossSide;
            AimCrossBlade(0, side, target);
            AimCrossBlade(1, -side, target);
            ShowLanding(target, Mathf.Lerp(0.15f, 0.45f, elapsed / charge));

            if (elapsed >= charge)
                break;

            yield return null;
        }

        LaunchVolley();
        mark.enabled = false;
        yield return DashTo(target, crossSpeed);
    }

    private void AimCrossBlade(int index, Vector2 side, Vector2 target)
    {
        // Rota por el jugador: Unity la da por destruida
        if (volley == null)
            return;

        Vector2 position = (Vector2)transform.position + side;
        volley.Aim(index, position, (target - position).normalized);
    }

    // =========================
    // CAÍDA
    // =========================

    private IEnumerator FallRoutine()
    {
        Vector2 target = player.position;
        float charge = fallCharge / Haste;

        for (float elapsed = 0f; elapsed < charge; elapsed += Time.deltaTime)
        {
            ShowLanding(target, Mathf.Lerp(0.15f, 0.45f, elapsed / charge));
            yield return null;
        }

        mark.enabled = false;
        yield return DashTo(target, fallSpeed);

        // Detiene también esta corrutina: tiene que ser lo último
        combat.Stun(fallStun);
    }

    // =========================
    // ARCO
    // =========================

    private IEnumerator ArcRoutine()
    {
        int arcs = IsUpgraded ? arcsUpgraded : 1;

        for (int arc = 0; arc < arcs; arc++)
        {
            // La primera cuchilla de cada arco apunta al jugador
            float firstAngle = GetAngle(DirectionToPlayer);
            volley = BossVolley.Create(combat, BladeDamage, bladeSize, arcSpeed * Haste);

            for (int i = 0; i < arcBlades; i++)
            {
                Vector2 outward = GetDirection(firstAngle + (360f * i / arcBlades));
                volley.Add((Vector2)transform.position + (outward * arcRadius), outward);
            }

            yield return new WaitForSeconds(arcCharge / Haste);
            LaunchVolley();
        }
    }

    // =========================
    // AYUDAS
    // =========================

    // Un parry pudo romper todas las cuchillas antes de lanzarlas
    private void LaunchVolley()
    {
        if (volley != null)
            volley.Launch();
    }

    // Dónde va a caer, con su tamaño. Es hija del jefe: se oculta al lanzarse, o iría con él
    private void ShowLanding(Vector2 target, float alpha)
    {
        ShowMark(target, transform.localScale, 0f, alpha);
    }

    private void ShowMark(Vector2 center, Vector2 size, float angle, float alpha)
    {
        if (mark == null)
        {
            mark = AttackVisuals.CreateBox(transform);
            mark.sortingOrder = MarkOrder;
            mark.color = markColor;
        }

        AttackVisuals.Place(mark, center, size, angle);
        AttackVisuals.SetAlpha(mark, alpha);
        mark.enabled = true;
    }

    private static float GetAngle(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    private static Vector2 GetDirection(float angle)
    {
        return new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
    }
}
