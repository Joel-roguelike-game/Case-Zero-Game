using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * PhelAI
 *
 * Primordial Ascendido: Phel, cuarto y último jefe de los Ángeles Caídos. Su sala tiene cuatro
 * muros en T, y rompe uno en cada umbral de vida. Sus siete ataques:
 * - Juicio: carga y daña toda la sala, menos lo que tapan los muros. Lo pierde con el último.
 * - Raíces: tres tandas de círculos que estallan en el suelo, hacia el jugador (BossBlasts).
 * - Astas: cuatro agujas que rebotan por la sala (BossAntlers).
 * - Árboles: cuatro torretas que se pueden destruir (EnemyTurretAI).
 * - Embestida: si llega, da un golpe en arco. Si choca con un muro, lanza las astas hacia atrás y
 *   queda aturdido.
 * - Barrido: el mismo golpe en arco, sin embestir. Lo prefiere si tiene al jugador cerca.
 * - Ondas (desde el 60 % de vida): va al centro y lanza ondas que cruzan la sala (BossWaves).
 *
 * Encadena dos ataques y descansa quieto. El resto del tiempo sigue al jugador, también durante
 * las Raíces. Lo demás lo hace Boss.
 */
public class PhelAI : Boss
{
    public const string Judgment = "Juicio";
    public const string Roots = "Raíces";
    public const string Antlers = "Astas";
    public const string Trees = "Árboles";
    public const string Charge = "Embestida";
    public const string Sweep = "Barrido";
    public const string Waves = "Ondas";

    // Más cerca, el jugador está encima y su dirección no dice nada
    private const float DirectAimDistance = 0.5f;

    [Header("Phel")]
    public Color markColor = new Color(1f, 0.15f, 0.1f);

    [Header("Juicio")]
    [Tooltip("Segundos de aviso. Se acorta al 40 % de vida.")]
    public float judgmentCharge = 3f;
    public float judgmentTime = 3f;

    [Header("Raíces")]
    public int rootVolleys = 3;
    [Tooltip("Círculos por tanda, como mínimo (X) y como máximo (Y).")]
    public Vector2Int rootCount = new Vector2Int(8, 12);
    [Tooltip("Uno de cada tantos sale donde está el jugador. El primero, siempre.")]
    public int rootsPerAimed = 4;
    public float rootRadius = 2f;
    [Tooltip("Grados que ocupa cada tanda, con el jugador en el centro.")]
    public float rootAngle = 90f;
    public float rootInterval = 0.2f;
    [Tooltip("Segundos desde que se ve hasta que daña. No se acorta al 40 % de vida.")]
    public float rootWarning = 1f;
    [Tooltip("Segundos que sigue dañando.")]
    public float rootTime = 0.5f;
    [Tooltip("Segundos desde que daña el último hasta la tanda siguiente.")]
    public float rootPause = 0.5f;
    [Tooltip("Respecto al daño base.")]
    public float rootDamageRatio = 0.5f;

    [Header("Astas")]
    [Tooltip("Grados de cada una respecto al jugador.")]
    public float[] antlerAngles = { -50f, -35f, 35f, 50f };
    public Vector2 antlerSize = new Vector2(1.6f, 0.3f);
    public float antlerSpeed = 25f;
    public float antlerTime = 6f;
    [Tooltip("Segundos quietas antes de salir. No se acorta al 40 % de vida.")]
    public float antlerCharge = 0.5f;
    [Tooltip("Del centro del jefe al centro de cada una.")]
    public float antlerDistance = 2.8f;

    [Header("Árboles")]
    public GameObject treePrefab;
    public int treeCount = 4;
    [Tooltip("Segundos que se ve dónde van a salir. No se acorta al 40 % de vida.")]
    public float treeWarning = 1f;
    [Tooltip("Respecto al daño base.")]
    public float treeDamageRatio = 0.5f;
    [Tooltip("Segundos sin repetirlo desde que muere el último.")]
    public float treeCooldown = 60f;

    [Header("Embestida")]
    [Tooltip("Segundos de destello antes de salir. No se acorta al 40 % de vida.")]
    public float chargeWarning = 0.5f;
    public float chargeSpeed = 40f;
    [Tooltip("Segundos que queda aturdido al chocar con un muro.")]
    public float crashStun = 3f;
    public float arcRange = 8f;
    public float arcAngle = 180f;
    [Tooltip("Segundos desde que llega hasta el golpe. No se acorta al 40 % de vida.")]
    public float arcWarning = 0.5f;

    [Header("Barrido")]
    [Tooltip("Distancia al jugador, entre centros, a la que lo prefiere a los demás.")]
    public float sweepDistance = 4.5f;

    [Header("Ondas")]
    [Tooltip("Cuántas, como mínimo (X) y como máximo (Y).")]
    public Vector2Int waveCount = new Vector2Int(9, 12);
    [Tooltip("Segundos quieto en el centro. Se acorta al 40 % de vida.")]
    public float waveCharge = 2f;
    [Tooltip("Espera corta entre dos ondas. Un solo dash debe cubrir las dos.")]
    public Vector2 waveShortGap = new Vector2(0.25f, 0.4f);
    [Tooltip("Espera larga, siempre después de una corta. Debe dar tiempo a recuperar el dash.")]
    public Vector2 waveLongGap = new Vector2(0.9f, 1f);
    public float waveSpeed = 8f;
    public float waveWidth = 0.4f;

    private readonly List<EnemyCombat> trees = new();
    private readonly List<SpriteRenderer> treeMarks = new();
    private AttackFlash flash;
    private SpriteRenderer line;
    private SpriteRenderer arc;
    private SpriteRenderer judgmentArea;
    private BossAntlers antlers;
    private BossBlasts roots;
    private BossWaves waves;

    // Hasta que se comprueba que han muerto todos
    private bool treesPending;
    private float nextTrees;

    private float BodySize => transform.localScale.x;

    // Entre los dos ataques sigue andando
    protected override bool IsResting => LastAttack != "" && AttacksDone == 0 && base.IsResting;

    protected override void Awake()
    {
        base.Awake();
        flash = AttackFlash.Get(gameObject);
        chargeSpeed = GetDashSpeed(chargeSpeed);
        DangerInfo.Quicken(ref judgmentCharge);
        DangerInfo.Quicken(ref rootInterval);
        DangerInfo.Quicken(ref rootWarning);
        DangerInfo.Quicken(ref rootPause);
        DangerInfo.Quicken(ref antlerCharge);
        DangerInfo.Quicken(ref treeWarning);
        DangerInfo.Quicken(ref chargeWarning);
        DangerInfo.Quicken(ref arcWarning);
        DangerInfo.Quicken(ref waveCharge);
        DangerInfo.Quicken(ref waveShortGap);
        DangerInfo.Quicken(ref waveLongGap);

        // Sin muros no habría dónde cubrirse
        AddAttack(Judgment, (distance, last) => Phase < Gates.Length && RoomMap.Current.Obstacles.Count > 0, JudgmentRoutine);
        AddAttack(Roots, (distance, last) => true, RootsRoutine);
        AddAttack(Antlers, (distance, last) => !BossAntlers.AnyLeft, AntlersRoutine);
        AddAttack(Trees, (distance, last) => !treesPending && Time.time >= nextTrees, TreesRoutine);
        AddAttack(Charge, (distance, last) => true, ChargeRoutine);
        AddAttack(Sweep, (distance, last) => last != Sweep && distance <= sweepDistance && CanReachPlayer(transform.position), () => ArcRoutine(DirectionToPlayer));
        AddAttack(Waves, (distance, last) => IsUpgraded, WavesRoutine);
    }

    // Con el jugador cerca. No lo repite dos veces seguidas: el siguiente es otro
    protected override string PreferredAttack => Sweep;

    // Aturdido no se ejecuta: si el último muere entonces, la espera empieza al recuperarse
    private void LateUpdate()
    {
        if (!treesPending || HasTrees)
            return;

        treesPending = false;
        nextTrees = Time.time + treeCooldown;
    }

    protected override void OnGatePassed()
    {
        RoomMap.Current.BreakRandomGroup();
    }

    protected override void ClearAttack()
    {
        combat.dealsContactDamage = true;
        flash.Stop();
        Hide(line);
        Hide(arc);
        ClearJudgment();

        foreach (SpriteRenderer mark in treeMarks)
            Hide(mark);

        // Lo que ya ha salido sigue su camino
        if (antlers != null && !antlers.Launched)
            Destroy(antlers.gameObject);

        if (roots != null)
            roots.Finish();

        if (waves != null)
            waves.Finish();
    }

    // =========================
    // JUICIO
    // =========================

    /*
     * No se mueve, así que la zona segura es la misma durante el aviso y durante el ataque. Lo que
     * se ve sin dibujar es justo lo que tapan los muros. El jugador recibe daño siempre que puede:
     * cada golpe le deja medio segundo de invulnerabilidad.
     */
    private IEnumerator JudgmentRoutine()
    {
        Bounds room = RunManager.Instance.Combat.area.bounds;
        judgmentArea = AttackVisuals.CreateShape(transform, RoomMap.Current.GetVisibleArea(transform.position), room);
        judgmentArea.sortingOrder = MarkOrder;
        judgmentArea.color = markColor;
        float charge = judgmentCharge / Haste;
        flash.Play(charge);

        for (float elapsed = 0f; elapsed < charge; elapsed += Time.deltaTime)
        {
            // Parpadea cada vez más deprisa
            float pulse = 0.05f * Mathf.Sin(elapsed * elapsed * 5f);
            AttackVisuals.SetAlpha(judgmentArea, Mathf.Lerp(0.15f, 0.4f, elapsed / charge) + pulse);
            yield return null;
        }

        Step = AttackStep.Channel;

        for (float elapsed = 0f; elapsed < judgmentTime; elapsed += Time.deltaTime)
        {
            AttackVisuals.SetAlpha(judgmentArea, 0.8f + (0.1f * Mathf.Sin(elapsed * 30f)));

            if (CanReachPlayer(transform.position))
                StrikePlayer(Stats.baseDamage);

            yield return null;
        }
    }

    private void ClearJudgment()
    {
        if (judgmentArea == null)
            return;

        // Se creó solo para este ataque
        Destroy(judgmentArea.sprite);
        Destroy(judgmentArea.gameObject);
        judgmentArea = null;
    }

    // =========================
    // RAÍCES
    // =========================

    // Cada tanda apunta a donde está el jugador al empezar. Mientras tanto lo sigue
    private IEnumerator RootsRoutine()
    {
        roots = BossBlasts.Create(combat, Stats.baseDamage * rootDamageRatio, rootRadius, rootWarning, rootTime);

        for (int volley = 0; volley < rootVolleys; volley++)
        {
            float aim = GetAngle(DirectionToPlayer);
            int count = Random.Range(rootCount.x, rootCount.y + 1);
            flash.Play(rootInterval * 2f);
            MarkStrike();

            for (int i = 0; i < count; i++)
            {
                roots.Add(i % rootsPerAimed == 0 ? player.position : GetRootPosition(aim));
                yield return FollowFor(rootInterval);
            }

            // El último salió hace un intervalo
            yield return FollowFor(rootWarning - rootInterval + (volley < rootVolleys - 1 ? rootPause : 0f));
        }
    }

    /*
     * Al azar dentro del ángulo, hasta la pared. La raíz reparte por igual en toda el área: sin
     * ella, la mitad caería en la mitad más cercana, que es mucho más estrecha.
     */
    private Vector2 GetRootPosition(float aim)
    {
        float angle = aim + Random.Range(-rootAngle / 2f, rootAngle / 2f);
        float distance = GetWallDistance(angle) * Mathf.Sqrt(Random.value);
        return (Vector2)transform.position + (GetDirection(angle) * distance);
    }

    private IEnumerator FollowFor(float seconds)
    {
        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
        {
            FollowPlayer();
            yield return null;
        }
    }

    // =========================
    // ASTAS
    // =========================

    private IEnumerator AntlersRoutine()
    {
        flash.Play(antlerCharge);
        ThrowAntlers(DirectionToPlayer, antlerCharge);
        yield return new WaitForSeconds(antlerCharge);
        MarkStrike();
    }

    private void ThrowAntlers(Vector2 direction, float charge)
    {
        antlers = BossAntlers.Create(combat, Stats.baseDamage, antlerSize, antlerSpeed * Haste, charge, antlerTime);

        foreach (float angle in antlerAngles)
            antlers.Add(transform.position, GetDirection(GetAngle(direction) + angle), antlerDistance);
    }

    // =========================
    // ÁRBOLES
    // =========================

    private bool HasTrees => trees.Exists(tree => tree != null && !tree.health.isDead);

    /*
     * Donde aparecería cualquier enemigo: lejos del jugador y separados de los muros y entre sí.
     * Mueren con él, y no dan nada.
     */
    private IEnumerator TreesRoutine()
    {
        RoomCombat room = RunManager.Instance.Combat;
        List<Vector2> positions = new();
        flash.Play(treeWarning);

        while (treeMarks.Count < treeCount)
            treeMarks.Add(CreateMark(AttackVisuals.CreateSector(transform, 360f), markColor));

        for (int i = 0; i < treeCount; i++)
            positions.Add(room.FindPosition(positions));

        for (float elapsed = 0f; elapsed < treeWarning; elapsed += Time.deltaTime)
        {
            float progress = elapsed / treeWarning;

            for (int i = 0; i < treeCount; i++)
                Show(treeMarks[i], positions[i], Vector2.one * (treePrefab.transform.localScale.x * Mathf.Lerp(0.4f, 1.3f, progress)), 0f, Mathf.Lerp(0.2f, 0.6f, progress));

            yield return null;
        }

        MarkStrike();
        trees.Clear();

        foreach (Vector2 position in positions)
        {
            EnemyCombat tree = room.Summon(treePrefab, position, Stats.level);
            tree.name = treePrefab.name;
            tree.GetComponent<EnemyStats>().baseDamage = Stats.baseDamage * treeDamageRatio;
            combat.health.AddSummon(tree.health);
            trees.Add(tree);
        }

        treesPending = true;
    }

    // =========================
    // EMBESTIDA
    // =========================

    /*
     * Va hasta donde está el jugador al salir. Tres finales:
     * - Llega: golpe en arco.
     * - Un muro en medio: astas hacia atrás, y aturdido.
     * - El jugador estaba pegado al borde de la sala y no cabe: solo las astas hacia atrás.
     */
    private IEnumerator ChargeRoutine()
    {
        combat.dealsContactDamage = false;
        flash.Play(chargeWarning);

        if (line == null)
            line = CreateMark(AttackVisuals.CreateBox(transform), markColor);

        for (float elapsed = 0f; elapsed < chargeWarning; elapsed += Time.deltaTime)
        {
            float length = DistanceToPlayer;
            Vector2 aim = DirectionToPlayer;
            Show(line, (Vector2)transform.position + (aim * (length / 2f)), new Vector2(length, BodySize), GetAngle(aim), Mathf.Lerp(0.1f, 0.3f, elapsed / chargeWarning));
            yield return null;
        }

        Hide(line);
        Vector2 wanted = player.position;
        Vector2 target = RunManager.Instance.Combat.ClampInside(wanted, BodySize / 2f);
        bool hitsEdge = target != wanted;
        Vector2 start = transform.position;
        Vector2 direction = target == start ? DirectionToPlayer : (target - start).normalized;
        bool struck = false;
        Step = AttackStep.Dash;

        while ((Vector2)transform.position != target)
        {
            Vector2 before = transform.position;
            float step = Mathf.Min(chargeSpeed * Haste * Time.deltaTime, Vector2.Distance(before, target));
            float free = RoomMap.Current.GetFreeDistance(before, direction, step, BodySize / 2f);
            bool crashed = free < step - 0.0001f;
            Vector2 after = crashed ? before + (direction * free) : Vector2.MoveTowards(before, target, step);
            transform.position = after;

            // Golpea en todo el tramo de este frame, una vez como mucho en toda la embestida
            if (!struck && CanReachPlayer(after))
            {
                Vector2 size = new Vector2(Vector2.Distance(before, after) + BodySize, BodySize);
                struck = Strike(Physics2D.OverlapBoxAll((before + after) / 2f, size, GetAngle(direction)), Stats.baseDamage) != StrikeResult.None;
            }

            if (crashed)
            {
                ThrowAntlers(-direction, 0f);

                // Detiene esta corrutina: no puede haber nada después
                combat.Stun(crashStun);
                yield break;
            }

            yield return null;
        }

        if (hitsEdge)
            ThrowAntlers(-direction, 0f);
        else
            yield return ArcRoutine(direction);
    }

    // No gira durante el aviso: se esquiva saliendo de su alcance, pasando detrás de él o con un muro
    private IEnumerator ArcRoutine(Vector2 chargeDirection)
    {
        Vector2 direction = DistanceToPlayer > DirectAimDistance ? DirectionToPlayer : chargeDirection;

        if (arc == null)
            arc = CreateMark(AttackVisuals.CreateSector(transform, arcAngle), markColor);

        Step = AttackStep.Channel;
        flash.Play(arcWarning);

        for (float elapsed = 0f; elapsed < arcWarning; elapsed += Time.deltaTime)
        {
            ShowArc(direction, Mathf.Lerp(0.15f, 0.45f, elapsed / arcWarning));
            yield return null;
        }

        ShowArc(direction, 0.85f);
        MarkStrike();

        if (IsPlayerInArc(direction))
            StrikePlayer(Stats.baseDamage);

        yield return new WaitForSeconds(0.15f);
    }

    private void ShowArc(Vector2 direction, float alpha)
    {
        Show(arc, transform.position, Vector2.one * (arcRange * 2f), GetAngle(direction), alpha);
    }

    // Basta con su centro o una esquina, si no la tapa un muro
    private bool IsPlayerInArc(Vector2 direction)
    {
        Vector2 center = PlayerBody.center;
        Vector2 extents = PlayerBody.extents;
        Vector2[] points =
        {
            center, center + extents, center - extents,
            center + new Vector2(extents.x, -extents.y), center + new Vector2(-extents.x, extents.y)
        };

        foreach (Vector2 point in points)
        {
            Vector2 offset = point - (Vector2)transform.position;

            if (offset.magnitude <= arcRange && Vector2.Angle(direction, offset) <= arcAngle / 2f && !RoomMap.Current.Blocks(transform.position, point))
                return true;
        }

        return false;
    }

    // =========================
    // ONDAS
    // =========================

    /*
     * Cada espera es distinta, pero se alternan una corta y una larga: las dos ondas de la corta
     * se pasan con el mismo dash, y la larga da tiempo a recuperarlo. Al azar del todo
     * podrían salir varias cortas seguidas, imposibles de esquivar.
     */
    private IEnumerator WavesRoutine()
    {
        Vector2 center = RunManager.Instance.Combat.area.bounds.center;
        combat.dealsContactDamage = false;
        Step = AttackStep.Dash;

        while (Vector2.Distance(transform.position, center) > 0.01f)
        {
            RoomMap.Current.Walk(transform, center, chargeSpeed * Haste * Time.deltaTime);
            yield return null;
        }

        // Desde aquí, tocarlo vuelve a hacer daño: no se puede esperar dentro de él
        combat.dealsContactDamage = true;
        Step = AttackStep.Windup;
        float charge = waveCharge / Haste;
        flash.Play(charge);
        yield return new WaitForSeconds(charge);

        waves = BossWaves.Create(combat, center, Stats.baseDamage, waveSpeed * Haste, waveWidth);
        int count = Random.Range(waveCount.x, waveCount.y + 1);

        for (int i = 0; i < count; i++)
        {
            waves.Launch(BodySize / 2f);
            MarkStrike();

            if (i == count - 1)
                break;

            // Vuelve a levantar el brazo para la siguiente
            Step = AttackStep.Windup;
            Vector2 gap = i % 2 == 0 ? waveShortGap : waveLongGap;
            yield return new WaitForSeconds(Random.Range(gap.x, gap.y));
        }

        waves.Finish();

        // Hasta que cruce la última: no ataca con las ondas puestas
        while (waves != null)
            yield return null;
    }
}
