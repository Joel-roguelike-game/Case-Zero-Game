using System.Collections;
using UnityEngine;

/*
 * EnemyDivinityAI
 *
 * Fallen Divinity: guarda las distancias y, quieta, invoca varias oleadas seguidas de cuchillas a su
 * alrededor. Salen despacio y al momento aceleran. Unas pocas van más o menos hacia el jugador, y las
 * demás, a cualquier parte. Si el jugador se acerca mucho, golpea en círculo.
 *
 * Las cuchillas son un BossVolley: cada oleada cuenta como un solo ataque, y siguen aunque ella muera.
 */
public class EnemyDivinityAI : FallenAI
{
    private static readonly Color StrikeColor = new Color(1f, 0.15f, 0.1f);

    [Header("Distancia")]
    [Tooltip("Por debajo de X se aleja y por encima de Y se acerca.")]
    public Vector2 keepDistance = new Vector2(7f, 9f);
    public float castDistance = 10f;

    [Header("Cuchillas")]
    public int waves = 5;
    public float waveInterval = 0.6f;
    public int blades = 8;
    [Tooltip("Cuántas van hacia el jugador, como mínimo (X) y como máximo (Y).")]
    public Vector2Int aimedBlades = new Vector2Int(3, 4);
    [Tooltip("Grados del abanico en el que caen esas.")]
    public float aimedAngle = 50f;
    public Vector2 bladeSize = new Vector2(1.2f, 0.35f);
    public float slowTime = 0.5f;
    public float slowSpeed = 1.5f;
    public float bladeSpeed = 30f;
    public float castWarning = 0.4f;
    public float castCooldown = 3f;

    [Header("Golpe cercano")]
    [Tooltip("Del centro de ella al borde del jugador.")]
    public float strikeDistance = 2.5f;
    public float strikeRadius = 3f;
    public float strikeWarning = 0.5f;
    public float strikeCooldown = 2f;

    public bool IsCasting { get; private set; }
    public bool IsStriking { get; private set; }

    // Al terminar el aviso del golpe en círculo
    public event System.Action Struck;

    private bool busy;
    private float nextCast;
    private float nextStrike;
    private SpriteRenderer circle;

    protected override void Awake()
    {
        base.Awake();
        DangerInfo.Quicken(ref waveInterval);
        DangerInfo.Quicken(ref castWarning);
        DangerInfo.Quicken(ref castCooldown);
        DangerInfo.Quicken(ref strikeWarning);
        DangerInfo.Quicken(ref strikeCooldown);
    }

    private void Update()
    {
        if (busy)
            return;

        bool sees = SeesPlayer;

        if (sees && combat.CanAttack && Time.time >= nextStrike && IsPlayerWithin(strikeDistance))
            StartCoroutine(StrikeRoutine());
        else if (sees && combat.CanAttack && Time.time >= nextCast && DistanceToPlayer <= castDistance)
            StartCoroutine(CastRoutine());
        else if (!sees || DistanceToPlayer > keepDistance.y)
            WalkTo(player.position);
        else if (DistanceToPlayer < keepDistance.x)
            RoomMap.Current.Slide(transform, -DirectionToPlayer * (stats.CurrentSpeed * Time.deltaTime));
    }

    private bool IsPlayerWithin(float distance)
    {
        Bounds body = playerCollider.bounds;
        Vector3 center = new Vector3(transform.position.x, transform.position.y, body.center.z);
        return playerCollider.enabled && Vector2.Distance(center, body.ClosestPoint(center)) <= distance;
    }

    // =========================
    // CUCHILLAS
    // =========================

    // Romperle la estabilidad o un parry corta las oleadas que falten
    private IEnumerator CastRoutine()
    {
        busy = true;
        IsCasting = true;
        flash.Play(castWarning);
        yield return new WaitForSeconds(castWarning);

        for (int i = 0; i < waves; i++)
        {
            CreateWave();
            yield return new WaitForSeconds(waveInterval);
        }

        nextCast = Time.time + castCooldown;
        IsCasting = false;
        busy = false;
    }

    private void CreateWave()
    {
        BossVolley volley = BossVolley.Create(combat, stats.baseDamage, bladeSize, bladeSpeed);
        volley.stopsAtWalls = true;

        // El máximo de Random.Range no entra
        int aimed = Mathf.Min(Random.Range(aimedBlades.x, aimedBlades.y + 1), blades);
        float toPlayer = GetAngle(DirectionToPlayer);
        AddBlades(volley, aimed, toPlayer - (aimedAngle / 2f), aimedAngle);
        AddBlades(volley, blades - aimed, toPlayer + (aimedAngle / 2f), 360f - aimedAngle);
        volley.LaunchAfter(slowTime, slowSpeed);
    }

    /*
     * Reparte unas cuantas en un arco. Lo divide en partes iguales y pone una al azar dentro de cada
     * una: parece aleatorio, pero nunca salen todas juntas.
     */
    private void AddBlades(BossVolley volley, int count, float start, float arc)
    {
        float distance = Half + (bladeSize.x / 2f) + 0.2f;

        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Rotate(Vector2.right, start + ((i + Random.value) * arc / count));

            // Pegada a un muro, la que saldría al otro lado no se crea
            if (RoomMap.Current.GetFreeDistance(transform.position, direction, distance, 0f) >= distance)
                volley.Add((Vector2)transform.position + (direction * distance), direction);
        }
    }

    // =========================
    // GOLPE CERCANO
    // =========================

    private IEnumerator StrikeRoutine()
    {
        busy = true;
        IsStriking = true;
        flash.Play(strikeWarning);

        if (circle == null)
            circle = AttackVisuals.CreateSector(transform, 360f);

        float start = Time.time;

        while (Time.time - start < strikeWarning)
        {
            ShowCircle(Mathf.Lerp(0.12f, 0.4f, (Time.time - start) / strikeWarning));
            yield return null;
        }

        ShowCircle(0.75f);
        IsStriking = false;
        Struck?.Invoke();

        if (IsPlayerWithin(strikeRadius) && SeesPlayer)
            HitPlayer();

        // Un parry la aturde, y puede activar habilidades que la maten
        if (!enabled)
            yield break;

        yield return new WaitForSeconds(0.1f);
        circle.enabled = false;
        nextStrike = Time.time + strikeCooldown;
        busy = false;
    }

    private void ShowCircle(float alpha)
    {
        AttackVisuals.Place(circle, transform.position, Vector2.one * (strikeRadius * 2f), 0f);
        circle.color = StrikeColor;
        AttackVisuals.SetAlpha(circle, alpha);
        circle.enabled = true;
    }

    // Al morir o quedar aturdida
    private void OnDisable()
    {
        if (busy)
            nextCast = Time.time + castCooldown;

        busy = false;
        IsCasting = false;
        IsStriking = false;
        flash.Stop();

        if (circle != null)
            circle.enabled = false;
    }
}
