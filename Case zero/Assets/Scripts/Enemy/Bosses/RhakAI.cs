using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * RhakAI
 *
 * Soberano: Rhak, tercer jefe de los Ángeles Caídos. Sus cinco ataques:
 * - Cadenas: cruzan la sala y se quedan puestas mientras sigue atacando (BossChains). Lo siguiente
 *   es siempre una de las dos embestidas.
 * - Láseres: embiste hacia el jugador y dispara 8 alrededor, tres veces, cada una por los huecos de la anterior.
 * - Explosión: embiste hacia el jugador y estalla.
 * - Agujas: tres hacia el jugador, otras cinco desde el borde al que llega la central, y otras
 *   siete desde el borde al que llega la central de esas cinco (BossNeedles).
 * - Espiral (desde el 60 % de vida): va al centro y seis orbes giran a su alrededor disparando
 *   sin parar (BossOrbs).
 *
 * Encadena dos ataques y descansa. Las cadenas solo salen como el primero de los dos, para que la
 * embestida que las sigue sea el segundo.
 *
 * El daño base es el de sus golpes y el de su cuerpo. Las cadenas y los orbes hacen una parte.
 * El resto lo hace Boss.
 */
public class RhakAI : Boss
{
    public const string Chains = "Cadenas";
    public const string Lasers = "Láseres";
    public const string Burst = "Explosión";
    public const string Needles = "Agujas";
    public const string Spiral = "Espiral";

    [Header("Rhak")]
    public Color markColor = new Color(1f, 0.15f, 0.1f);

    [Header("Cadenas")]
    [Tooltip("Cuántas en vertical, y otras tantas en horizontal.")]
    public int chainCount = 4;
    public float chainWidth = 0.4f;
    [Tooltip("Separación mínima entre los centros de dos paralelas.")]
    public float chainSpacing = 2.5f;
    [Tooltip("Separación con las paredes.")]
    public float chainMargin = 2f;
    [Tooltip("Segundos que se ven antes de hacer daño.")]
    public float chainWarning = 1f;
    public float chainTime = 8f;
    [Tooltip("Segundos sin poder repetirlas, desde que las lanza.")]
    public float chainCooldown = 60f;
    [Tooltip("Respecto al daño base: 20 x 0,5 = 10.")]
    public float chainDamageRatio = 0.5f;
    [Tooltip("Segundos desde que termina de lanzarlas hasta la embestida.")]
    public float pauseAfterChains = 1f;

    [Header("Embestidas (Láseres y Explosión)")]
    [Tooltip("Segundos de destello antes de salir. No se acorta al 40 % de vida.")]
    public float chargeWarning = 0.5f;
    public float chargeSpeed = 40f;
    [Tooltip("Segundos desde que llega hasta la explosión. No se acorta al 40 % de vida.")]
    public float chargeDelay = 0.5f;

    [Header("Láseres")]
    public int laserCount = 8;
    [Tooltip("Tandas seguidas. Cada una sale por los huecos de la anterior.")]
    public int laserWaves = 3;
    [Tooltip("Segundos de aviso antes de cada tanda. No se acorta al 40 % de vida.")]
    public float laserWarning = 0.25f;
    public float laserWidth = 0.6f;
    public float laserTime = 1f;

    [Header("Explosión")]
    public float burstRadius = 6.5f;

    [Header("Agujas")]
    [Tooltip("Segundos quietas antes de salir. No se acorta al 40 % de vida.")]
    public float needleCharge = 0.25f;
    [Tooltip("Grados entre la central y las de los lados.")]
    public float needleAngle = 30f;
    public Vector2 needleSize = new Vector2(1.6f, 0.3f);
    public float needleSpeed = 42f;
    [Tooltip("Del centro del jefe al centro de cada aguja.")]
    public float needleRadius = 2.8f;
    [Tooltip("Cuántas salen del borde en cada arco. La del centro de un arco abre el siguiente: mejor impares.")]
    public int[] arcCounts = { 5, 7 };
    [Tooltip("Grados entre la primera y la última de las que salen del borde.")]
    public float arcSpread = 120f;
    public float arcDelay = 0.25f;

    [Header("Espiral")]
    public int spiralArms = 6;
    [Tooltip("Del centro del jefe al centro de cada orbe que dispara.")]
    public float spiralRadius = 2.2f;
    [Tooltip("Segundos en el centro antes de empezar a disparar.")]
    public float spiralCharge = 0.75f;
    public float spiralTime = 8f;
    public float spiralInterval = 0.1f;
    [Tooltip("Grados por segundo que alcanza.")]
    public float spiralTurnSpeed = 70f;
    [Tooltip("Segundos que tarda en alcanzarlos.")]
    public float spiralTurnTime = 4f;
    public float orbSpeed = 8f;
    [Tooltip("Mitad de su ancho.")]
    public float orbRadius = 0.25f;
    [Tooltip("Respecto al daño base: 20 x 0,5 = 10.")]
    public float orbDamageRatio = 0.5f;
    [Tooltip("Segundos sin poder repetirla, desde que empieza.")]
    public float spiralCooldown = 30f;

    // Grados por segundo a los que gira ahora la Espiral
    public float TurnSpeed { get; private set; }

    private readonly List<SpriteRenderer> lasers = new();
    private readonly List<SpriteRenderer> emitters = new();
    private AttackFlash flash;
    private SpriteRenderer line;
    private SpriteRenderer zone;
    private BossChains chains;
    private BossNeedles needles;
    private BossOrbs orbs;
    private float nextChains;
    private float nextSpiral;

    // Ha lanzado las cadenas y le toca embestir
    private bool mustCharge;

    private float BodySize => transform.localScale.x;

    protected override void Awake()
    {
        base.Awake();
        flash = AttackFlash.Get(gameObject);
        chargeSpeed = GetDashSpeed(chargeSpeed);
        DangerInfo.Quicken(ref chainWarning);
        DangerInfo.Quicken(ref pauseAfterChains);
        DangerInfo.Quicken(ref chargeWarning);
        DangerInfo.Quicken(ref chargeDelay);
        DangerInfo.Quicken(ref laserWarning);
        DangerInfo.Quicken(ref needleCharge);
        DangerInfo.Quicken(ref arcDelay);
        DangerInfo.Quicken(ref spiralCharge);

        AddAttack(Chains, (distance, last) => !mustCharge && AttacksDone == 0 && chains == null && Time.time >= nextChains, ChainsRoutine);
        AddAttack(Lasers, (distance, last) => true, LasersRoutine);
        AddAttack(Burst, (distance, last) => true, BurstRoutine);
        AddAttack(Needles, (distance, last) => !mustCharge, NeedlesRoutine);

        // Con las cadenas puestas no habría sitio para seguir el giro
        AddAttack(Spiral, (distance, last) => !mustCharge && IsUpgraded && chains == null && Time.time >= nextSpiral, SpiralRoutine);
    }

    protected override float RollPause() => LastAttack == Chains ? pauseAfterChains : base.RollPause();

    protected override void ClearAttack()
    {
        combat.dealsContactDamage = true;
        flash.Stop();
        Hide(line);
        Hide(zone);
        TurnSpeed = 0f;

        foreach (SpriteRenderer laser in lasers)
            Hide(laser);

        foreach (SpriteRenderer emitter in emitters)
            Hide(emitter);

        // Lo que ya ha salido sigue su camino
        if (needles != null && !needles.Launched)
            Destroy(needles.gameObject);

        if (orbs != null)
            orbs.Finish();
    }

    // =========================
    // CADENAS
    // =========================

    private IEnumerator ChainsRoutine()
    {
        nextChains = Time.time + chainCooldown;
        mustCharge = true;
        flash.Play(chainWarning);
        chains = BossChains.Create(combat, Stats.baseDamage * chainDamageRatio, chainCount, chainWidth, chainSpacing, chainMargin, chainWarning, chainTime);
        yield return new WaitForSeconds(chainWarning);
    }

    // =========================
    // EMBESTIDAS
    // =========================

    /*
     * Avisa y va hasta donde está el jugador al salir. Golpea una vez como mucho, así que el daño
     * por contacto se apaga: con él, quedarse quieto costaría dos golpes. Va muy rápido: cada paso
     * golpea en todo el tramo recorrido, para no saltarse a nadie entre dos frames.
     */
    private IEnumerator Charge()
    {
        mustCharge = false;
        combat.dealsContactDamage = false;
        flash.Play(chargeWarning);
        CreateLine();

        for (float elapsed = 0f; elapsed < chargeWarning; elapsed += Time.deltaTime)
        {
            ShowLine(line, GetAngle(DirectionToPlayer), DistanceToPlayer, BodySize, Mathf.Lerp(0.1f, 0.3f, elapsed / chargeWarning));
            yield return null;
        }

        Hide(line);
        Vector2 target = RunManager.Instance.Combat.ClampInside(player.position, BodySize / 2f);
        float angle = GetAngle(target - (Vector2)transform.position);
        bool struck = false;
        Step = AttackStep.Dash;

        while ((Vector2)transform.position != target)
        {
            Vector2 before = transform.position;
            Vector2 after = Vector2.MoveTowards(before, target, chargeSpeed * Haste * Time.deltaTime);
            transform.position = after;

            if (!struck)
            {
                Vector2 size = new Vector2(Vector2.Distance(before, after) + BodySize, BodySize);
                struck = Strike(Physics2D.OverlapBoxAll((before + after) / 2f, size, angle), Stats.baseDamage) != StrikeResult.None;
            }

            yield return null;
        }
    }

    /*
     * Uno hacia donde está el jugador cuando llega, y los demás repartidos. No giran: durante el
     * aviso basta con apartarse hacia un lado. Salen de su centro, así que pegarse a él no sirve.
     * Cada tanda gira medio hueco: el sitio seguro de una es el peligroso de la siguiente. Su
     * aviso empieza al apagarse la anterior, para que se pueda cruzar.
     */
    private IEnumerator LasersRoutine()
    {
        yield return Charge();
        Step = AttackStep.Channel;

        while (lasers.Count < laserCount)
            lasers.Add(CreateMark(AttackVisuals.CreateBox(transform), markColor));

        float firstAngle = GetAngle(DirectionToPlayer);

        for (int wave = 0; wave < laserWaves; wave++)
            yield return LaserWave(firstAngle + (180f * wave / laserCount));
    }

    // Cada tanda golpea una vez como mucho
    private IEnumerator LaserWave(float firstAngle)
    {
        flash.Play(laserWarning);

        for (float elapsed = 0f; elapsed < laserWarning; elapsed += Time.deltaTime)
        {
            ShowLasers(firstAngle, laserWidth * 0.25f, Mathf.Lerp(0.2f, 0.6f, elapsed / laserWarning));
            yield return null;
        }

        ShowLasers(firstAngle, laserWidth, 0.9f);
        bool struck = false;

        for (float elapsed = 0f; elapsed < laserTime; elapsed += Time.deltaTime)
        {
            for (int i = 0; i < laserCount && !struck; i++)
            {
                float angle = GetLaserAngle(firstAngle, i);
                float length = GetWallDistance(angle);
                Vector2 center = (Vector2)transform.position + (GetDirection(angle) * (length / 2f));
                struck = Strike(Physics2D.OverlapBoxAll(center, new Vector2(length, laserWidth), angle), Stats.baseDamage) != StrikeResult.None;
            }

            yield return null;
        }
    }

    private float GetLaserAngle(float firstAngle, int index) => firstAngle + (360f * index / laserCount);

    private void ShowLasers(float firstAngle, float width, float alpha)
    {
        for (int i = 0; i < laserCount; i++)
        {
            float angle = GetLaserAngle(firstAngle, i);
            ShowLine(lasers[i], angle, GetWallDistance(angle), width, alpha);
        }
    }

    // El círculo se ve entero desde el principio del aviso: así se sabe hasta dónde hay que salir
    private IEnumerator BurstRoutine()
    {
        yield return Charge();
        Step = AttackStep.Channel;

        if (zone == null)
            zone = CreateMark(AttackVisuals.CreateSector(transform, 360f), markColor);

        flash.Play(chargeDelay);

        for (float elapsed = 0f; elapsed < chargeDelay; elapsed += Time.deltaTime)
        {
            Show(zone, transform.position, Vector2.one * (burstRadius * 2f), 0f, Mathf.Lerp(0.15f, 0.45f, elapsed / chargeDelay));
            yield return null;
        }

        Show(zone, transform.position, Vector2.one * (burstRadius * 2f), 0f, 0.85f);
        MarkStrike();
        Strike(Physics2D.OverlapCircleAll(transform.position, burstRadius), Stats.baseDamage);
        yield return new WaitForSeconds(0.15f);
    }

    // =========================
    // AGUJAS
    // =========================

    private IEnumerator NeedlesRoutine()
    {
        flash.Play(needleCharge);
        needles = BossNeedles.Create(combat, Stats.baseDamage, needleSize, needleSpeed * Haste, needleCharge);
        needles.SetArcs(arcCounts, arcSpread, arcDelay);
        float angle = GetAngle(DirectionToPlayer);

        for (int side = -1; side <= 1; side++)
        {
            Vector2 direction = GetDirection(angle + (needleAngle * side));
            needles.Add((Vector2)transform.position + (direction * needleRadius), direction, side == 0);
        }

        yield return new WaitForSeconds(needleCharge);
        MarkStrike();
    }

    // =========================
    // ESPIRAL
    // =========================

    /*
     * Cada orbe sale recto, pero de un punto que gira: juntos dibujan brazos en espiral. En el
     * centro de la sala, porque el hueco entre dos brazos da vueltas y junto a una pared se cerraría.
     */
    private IEnumerator SpiralRoutine()
    {
        nextSpiral = Time.time + spiralCooldown;
        combat.dealsContactDamage = false;
        Step = AttackStep.Dash;
        yield return DashTo(RunManager.Instance.Combat.area.bounds.center, chargeSpeed);
        Step = AttackStep.Channel;

        while (emitters.Count < spiralArms)
            emitters.Add(CreateMark(AttackVisuals.CreateSector(transform, 360f), markColor));

        float charge = spiralCharge / Haste;
        float angle = 0f;
        flash.Play(charge);

        for (float elapsed = 0f; elapsed < charge; elapsed += Time.deltaTime)
        {
            ShowEmitters(angle, elapsed / charge);
            yield return null;
        }

        // Desde aquí, tocarlo vuelve a hacer daño: no se puede esperar dentro de él
        combat.dealsContactDamage = true;
        orbs = BossOrbs.Create(combat, Stats.baseDamage * orbDamageRatio, orbRadius, orbSpeed * Haste);
        float nextShot = 0f;

        for (float elapsed = 0f; elapsed < spiralTime; elapsed += Time.deltaTime)
        {
            TurnSpeed = Mathf.Lerp(0f, spiralTurnSpeed, elapsed / spiralTurnTime);
            angle += TurnSpeed * Time.deltaTime;
            ShowEmitters(angle, 1f);

            // Con pocos frames por segundo puede tocar más de un disparo en el mismo
            for (; nextShot <= elapsed; nextShot += spiralInterval)
                for (int i = 0; i < spiralArms; i++)
                {
                    Vector2 direction = GetDirection(GetArmAngle(angle, i));
                    orbs.Fire((Vector2)transform.position + (direction * spiralRadius), direction, elapsed - nextShot);
                }

            yield return null;
        }
    }

    private float GetArmAngle(float angle, int index) => angle + (360f * index / spiralArms);

    private void ShowEmitters(float angle, float progress)
    {
        for (int i = 0; i < spiralArms; i++)
        {
            Vector2 position = (Vector2)transform.position + (GetDirection(GetArmAngle(angle, i)) * spiralRadius);
            Show(emitters[i], position, Vector2.one * (orbRadius * 3f * progress), 0f, 0.9f);
        }
    }

    // =========================
    // AYUDAS
    // =========================

    private void CreateLine()
    {
        if (line == null)
            line = CreateMark(AttackVisuals.CreateBox(transform), markColor);
    }

    // Desde su centro
    private void ShowLine(SpriteRenderer mark, float angle, float length, float width, float alpha)
    {
        Vector2 center = (Vector2)transform.position + (GetDirection(angle) * (length / 2f));
        Show(mark, center, new Vector2(length, width), angle, alpha);
    }
}
