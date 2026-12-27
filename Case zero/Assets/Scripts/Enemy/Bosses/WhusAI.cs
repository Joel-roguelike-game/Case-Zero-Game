using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/*
 * WhusAI
 *
 * Ángel Fantasmal: Whus, segundo jefe de los Ángeles Caídos. Sus cinco ataques:
 * - Regreso: abanico de cuchillas que se frenan al final y vuelven a donde salieron.
 * - Llamada: se queda quieto e invoca un Necromancer en cada esquina.
 * - Estallido: aparece junto al jugador y carga una zona que crece. Al explotar deja un
 *   anillo de fuego blanco (BossFireRing).
 * - Rayo: desde el centro de la sala, gira hacia el jugador cada vez más rápido hasta que
 *   pasa el tiempo o se rompe su estabilidad.
 * - Acecho (desde el 60 % de vida): desaparece, reaparece cerca y embiste, varias veces
 *   seguidas. Cada parry le quita estabilidad y retrasa la siguiente; si se queda sin ella,
 *   queda aturdido.
 * Antes de sacar las cuchillas o de teletransportarse para el Estallido o el Rayo avisa con
 * un destello. En el Acecho avisa antes de cada embestida.
 *
 * El daño base es el de todos sus golpes y el de su cuerpo. El rayo y el fuego hacen una
 * parte. El resto lo hace Boss.
 */
public class WhusAI : Boss
{
    public const string Blades = "Regreso";
    public const string Summon = "Llamada";
    public const string Burst = "Estallido";
    public const string Beam = "Rayo";
    public const string Hunt = "Acecho";

    // Por debajo de los enemigos (80)
    private const int MarkOrder = 79;
    private const int PositionAttempts = 30;

    [Header("Whus")]
    public Color markColor = new Color(1f, 0.15f, 0.1f);
    [Tooltip("Segundos que pasa sin verse cada vez que se teletransporta.")]
    public float vanishTime = 0.25f;
    [Tooltip("Segundos de destello antes del Regreso, el Estallido y el Rayo. No se acorta al 40 % de vida.")]
    public float warningTime = 0.5f;

    [Header("Regreso")]
    public int bladeCount = 7;
    [Tooltip("Grados entre la primera cuchilla y la última.")]
    public float bladeSpread = 120f;
    public Vector2 bladeSize = new Vector2(1.6f, 0.3f);
    public float bladeCharge = 0.5f;
    public float bladeSpeed = 28f;
    [Tooltip("Lo que recorre cada una antes de frenarse, si no llega antes a una pared.")]
    public float bladeRange = 10f;
    public float bladePause = 0.5f;
    [Tooltip("Del centro del jefe al centro de cada cuchilla.")]
    public float bladeRadius = 2.8f;

    [Header("Llamada")]
    public GameObject necromancerPrefab;
    public float summonTime = 2f;
    public float cornerMargin = 2f;
    [Tooltip("Segundos sin poder repetirlo desde que muere el último Necromancer.")]
    public float summonCooldown = 30f;

    [Header("Estallido")]
    [Tooltip("Separación entre los bordes de los dos al aparecer.")]
    public float burstGap = 1f;
    public float burstTime = 2.5f;
    public float burstRadius = 11f;
    public float burstFlashTime = 0.5f;
    public Color fireColor = Color.white;
    [Tooltip("Respecto al daño base: 17,5 x 0,6 = 10,5.")]
    public float fireDamageRatio = 0.6f;
    public float fireWidth = 1f;
    public float fireTime = 12f;

    [Header("Rayo")]
    [Tooltip("Respecto al daño base: 17,5 x 0,9 = 15,75.")]
    public float beamDamageRatio = 0.9f;
    public float beamCharge = 1f;
    public float beamTime = 5f;
    public float beamWidth = 1.2f;
    [Tooltip("Grados por segundo al empezar a disparar.")]
    public float beamMinTurnSpeed = 10f;
    [Tooltip("Los mismos al terminar. Entre medias sube poco a poco.")]
    public float beamMaxTurnSpeed = 90f;
    public Color beamColor = new Color(0.75f, 0.6f, 1f);

    [Header("Acecho")]
    public int minHunts = 4;
    public int maxHunts = 6;
    [Tooltip("Segundos sin poder repetir el ataque, desde que empieza.")]
    public float huntCooldown = 30f;
    [Tooltip("Segundos entre una embestida y la siguiente.")]
    public float huntInterval = 1f;
    [Tooltip("Los mismos después de un parry, para que vuelva a estar listo. No se acorta al 40 % de vida.")]
    public float huntParriedInterval = 1.5f;
    public float huntDistance = 8f;
    public float huntWarning = 0.5f;
    public float huntSpeed = 50f;
    [Tooltip("Lo que sigue avanzando después de atravesar al jugador.")]
    public float huntOvershoot = 4.5f;
    [Tooltip("Estabilidad que pierde con cada parry.")]
    public float huntParryBreak = 50f;
    public float huntStun = 3f;

    private readonly List<EnemyCombat> necromancers = new();
    private readonly List<SpriteRenderer> cornerMarks = new();
    private AttackFlash flash;
    private BossVolley volley;
    private SpriteRenderer line;
    private SpriteRenderer zone;

    // Hay o ha habido Necromancers, y su espera todavía no ha empezado
    private bool waitingForDeaths;
    private float nextSummon;
    private float nextHunt;
    private bool huntParried;

    private float BodySize => transform.localScale.x;

    protected override void Awake()
    {
        base.Awake();
        flash = AttackFlash.Get(gameObject);

        AddAttack(Blades, (distance, last) => true, BladesRoutine);
        AddAttack(Summon, (distance, last) => !waitingForDeaths && Time.time >= nextSummon, SummonRoutine);
        AddAttack(Burst, (distance, last) => true, BurstRoutine);
        AddAttack(Beam, (distance, last) => true, BeamRoutine);

        // Con la estabilidad ya rota no habría forma de pararlo
        AddAttack(Hunt, (distance, last) => IsUpgraded && !Stats.stabilityBroken && Time.time >= nextHunt, HuntRoutine);
    }

    // La espera de la Llamada empieza cuando muere el último
    private void LateUpdate()
    {
        if (!waitingForDeaths || HasNecromancers)
            return;

        waitingForDeaths = false;
        nextSummon = Time.time + summonCooldown;
    }

    protected override void ClearAttack()
    {
        SetHidden(false);
        combat.dealsContactDamage = true;
        flash.Stop();
        Hide(line);
        Hide(zone);

        foreach (SpriteRenderer mark in cornerMarks)
            Hide(mark);

        // Las que ya se han lanzado siguen su camino
        if (volley != null && !volley.Launched)
            Destroy(volley.gameObject);
    }

    // En el Acecho queda aturdido más tiempo
    public override void OnStabilityBroken()
    {
        if (CurrentAttack == Hunt)
            combat.Stun(huntStun);
        else
            base.OnStabilityBroken();
    }

    // =========================
    // REGRESO
    // =========================

    private IEnumerator BladesRoutine()
    {
        yield return Warn();
        Vector2 origin = transform.position;
        float firstAngle = GetAngle(DirectionToPlayer) - (bladeSpread / 2f);
        volley = BossVolley.Create(combat, Stats.baseDamage, bladeSize, bladeSpeed * Haste);
        volley.ReturnTo(origin, bladePause);

        for (int i = 0; i < bladeCount; i++)
        {
            Vector2 outward = GetDirection(firstAngle + (bladeSpread * i / (bladeCount - 1)));
            volley.Add(origin + (outward * bladeRadius), outward, bladeRange);
        }

        yield return new WaitForSeconds(bladeCharge / Haste);

        // Un parry pudo romperlas todas antes de lanzarlas
        if (volley != null)
            volley.Launch();
    }

    // =========================
    // LLAMADA
    // =========================

    // Mientras quede alguno no llama a más: cada uno invoca Bruisers sin parar
    private bool HasNecromancers => necromancers.Exists(enemy => enemy != null && !enemy.health.isDead);

    private IEnumerator SummonRoutine()
    {
        // Por si lo interrumpen. Si llega a invocarlos, LateUpdate la vuelve a poner al morir el último
        nextSummon = Time.time + summonCooldown;
        RoomCombat room = RunManager.Instance.Combat;
        List<Vector2> corners = room.GetCorners(cornerMargin);

        while (cornerMarks.Count < corners.Count)
            cornerMarks.Add(CreateMark(AttackVisuals.CreateBox(transform), room.markColor));

        float duration = summonTime / Haste;

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / duration;
            Vector2 size = necromancerPrefab.transform.localScale * Mathf.Lerp(0.2f, 1f, progress);

            for (int i = 0; i < corners.Count; i++)
                Show(cornerMarks[i], corners[i], size, 0f, Mathf.Lerp(0.2f, 0.7f, progress));

            yield return null;
        }

        necromancers.Clear();

        foreach (Vector2 corner in corners)
            necromancers.Add(room.Summon(necromancerPrefab, corner, Stats.level));

        waitingForDeaths = true;
        CombatDebug.GroupSpawned();
    }

    // =========================
    // ESTALLIDO
    // =========================

    private IEnumerator BurstRoutine()
    {
        yield return Warn();
        yield return Teleport(() => FindPoint(direction => GetDistanceForGap(direction, burstGap)));

        if (zone == null)
            zone = CreateMark(AttackVisuals.CreateSector(transform, 360f), markColor);

        float duration = burstTime / Haste;
        float flashAt = duration - (burstFlashTime / Haste);
        bool flashed = false;
        zone.color = markColor;

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / duration;

            // Desde el primer momento asoma por detrás de su cuerpo: se ve que ya está cargando
            ShowZone(Mathf.Lerp(BodySize * 0.75f, burstRadius, progress), Mathf.Lerp(0.2f, 0.45f, progress));

            if (!flashed && elapsed >= flashAt)
            {
                flashed = true;
                flash.Play(burstFlashTime / Haste);
            }

            yield return null;
        }

        zone.color = fireColor;
        ShowZone(burstRadius, 0.8f);
        Strike(Physics2D.OverlapCircleAll(transform.position, burstRadius), Stats.baseDamage);
        BossFireRing.Create(combat, transform.position, burstRadius, fireWidth, Stats.baseDamage * fireDamageRatio, fireTime, fireColor);
        yield return new WaitForSeconds(0.15f);
    }

    private void ShowZone(float radius, float alpha)
    {
        Show(zone, transform.position, Vector2.one * (radius * 2f), 0f, alpha);
    }

    // =========================
    // RAYO
    // =========================

    /*
     * Va al centro de la sala. Sale hacia donde estaba el jugador al empezar a cargar, y desde
     * ahí gira hacia él, cada vez más rápido.
     * El daño se repite en cuanto termina la invulnerabilidad del jugador.
     */
    private IEnumerator BeamRoutine()
    {
        yield return Warn();
        yield return Teleport(() => RunManager.Instance.Combat.area.bounds.center);

        // Puede aparecer encima del jugador: mientras carga le da tiempo a apartarse
        combat.dealsContactDamage = false;
        float angle = GetAngle(DirectionToPlayer);
        float charge = beamCharge / Haste;
        CreateLine();
        line.color = beamColor;

        for (float elapsed = 0f; elapsed < charge; elapsed += Time.deltaTime)
        {
            ShowLine(angle, GetWallDistance(angle), beamWidth * 0.25f, Mathf.Lerp(0.15f, 0.5f, elapsed / charge));
            yield return null;
        }

        combat.dealsContactDamage = true;

        for (float elapsed = 0f; elapsed < beamTime; elapsed += Time.deltaTime)
        {
            float turnSpeed = Mathf.Lerp(beamMinTurnSpeed, beamMaxTurnSpeed, elapsed / beamTime);
            angle = Mathf.MoveTowardsAngle(angle, GetAngle(DirectionToPlayer), turnSpeed * Haste * Time.deltaTime);
            float length = GetWallDistance(angle);
            ShowLine(angle, length, beamWidth, 0.9f);

            Vector2 center = (Vector2)transform.position + (GetDirection(angle) * (length / 2f));
            Strike(Physics2D.OverlapBoxAll(center, new Vector2(length, beamWidth), angle), Stats.baseDamage * beamDamageRatio);
            yield return null;
        }
    }

    // De su centro a la pared en esa dirección: la primera a la que llegaría, en X o en Y
    private float GetWallDistance(float angle)
    {
        Bounds room = RunManager.Instance.Combat.area.bounds;
        Vector2 position = transform.position;
        Vector2 direction = GetDirection(angle);
        float x = Mathf.Abs(direction.x) < 0.0001f ? float.PositiveInfinity : ((direction.x > 0f ? room.max.x : room.min.x) - position.x) / direction.x;
        float y = Mathf.Abs(direction.y) < 0.0001f ? float.PositiveInfinity : ((direction.y > 0f ? room.max.y : room.min.y) - position.y) / direction.y;
        return Mathf.Max(0f, Mathf.Min(x, y));
    }

    // =========================
    // ACECHO
    // =========================

    private IEnumerator HuntRoutine()
    {
        int hunts = Random.Range(minHunts, maxHunts + 1);
        nextHunt = Time.time + huntCooldown;

        // Cada embestida golpea una vez. Con el daño por contacto, un parry contaría dos
        combat.dealsContactDamage = false;
        CreateLine();

        for (int i = 0; i < hunts; i++)
        {
            float startedAt = Time.time;
            yield return Teleport(() => FindPoint(direction => huntDistance));

            float warning = huntWarning / Haste;
            flash.Play(warning);
            line.color = markColor;

            for (float elapsed = 0f; elapsed < warning; elapsed += Time.deltaTime)
            {
                ShowLine(GetAngle(DirectionToPlayer), DistanceToPlayer + huntOvershoot, BodySize, Mathf.Lerp(0.1f, 0.35f, elapsed / warning));
                yield return null;
            }

            Hide(line);
            yield return HuntDash();

            float interval = huntParried ? huntParriedInterval : huntInterval / Haste;

            while (Time.time - startedAt < interval)
                yield return null;
        }
    }

    /*
     * Va tan rápido que en un frame podría saltarse al jugador: cada paso golpea en todo el
     * tramo que ha recorrido.
     */
    private IEnumerator HuntDash()
    {
        Vector2 direction = DirectionToPlayer;
        Vector2 end = (Vector2)transform.position + (direction * (DistanceToPlayer + huntOvershoot));
        Vector2 target = RunManager.Instance.Combat.ClampInside(end, BodySize / 2f);
        bool struck = false;
        huntParried = false;

        while ((Vector2)transform.position != target)
        {
            Vector2 before = transform.position;
            Vector2 after = Vector2.MoveTowards(before, target, huntSpeed * Haste * Time.deltaTime);
            transform.position = after;

            if (!struck)
            {
                Vector2 size = new Vector2(Vector2.Distance(before, after) + BodySize, BodySize);
                StrikeResult result = Strike(Physics2D.OverlapBoxAll((before + after) / 2f, size, GetAngle(direction)), Stats.baseDamage);
                struck = result != StrikeResult.None;
                huntParried |= result == StrikeResult.Parried;

                // Si se queda sin estabilidad, OnStabilityBroken lo aturde y termina el ataque
                if (result == StrikeResult.Parried)
                    combat.LoseStability(huntParryBreak, player.GetComponent<PlayerStats>());

                if (!enabled)
                    yield break;
            }

            yield return null;
        }
    }

    // =========================
    // AYUDAS
    // =========================

    private IEnumerator Warn()
    {
        flash.Play(warningTime);
        yield return new WaitForSeconds(warningTime);
    }

    /*
     * Desaparece y vuelve en otro sitio, que se elige al reaparecer.
     */
    private IEnumerator Teleport(Func<Vector2> getPoint)
    {
        SetHidden(true);
        yield return new WaitForSeconds(vanishTime / Haste);
        transform.position = getPoint();
        SetHidden(false);
    }

    // Al azar alrededor del jugador, a la distancia que diga getDistance para cada dirección, y
    // dentro de la sala. Si no hay sitio, el más alejado de él
    private Vector2 FindPoint(Func<Vector2, float> getDistance)
    {
        Vector2 center = player.position;
        Vector2 best = center;

        for (int i = 0; i < PositionAttempts; i++)
        {
            Vector2 direction = GetDirection(Random.Range(0f, 360f));
            Vector2 point = center + (direction * getDistance(direction));
            Vector2 inside = RunManager.Instance.Combat.ClampInside(point, BodySize / 2f);

            if (Vector2.Distance(point, inside) < 0.01f)
                return point;

            if (Vector2.Distance(inside, center) > Vector2.Distance(best, center))
                best = inside;
        }

        return best;
    }

    private void CreateLine()
    {
        if (line == null)
            line = CreateMark(AttackVisuals.CreateBox(transform), markColor);
    }

    // Desde su centro
    private void ShowLine(float angle, float length, float width, float alpha)
    {
        Vector2 center = (Vector2)transform.position + (GetDirection(angle) * (length / 2f));
        Show(line, center, new Vector2(length, width), angle, alpha);
    }

    private static SpriteRenderer CreateMark(SpriteRenderer mark, Color color)
    {
        mark.sortingOrder = MarkOrder;
        mark.color = color;
        mark.enabled = false;
        return mark;
    }

    private static void Show(SpriteRenderer mark, Vector2 center, Vector2 size, float angle, float alpha)
    {
        AttackVisuals.Place(mark, center, size, angle);
        AttackVisuals.SetAlpha(mark, alpha);
        mark.enabled = true;
    }

    private static void Hide(SpriteRenderer mark)
    {
        if (mark != null)
            mark.enabled = false;
    }
}
