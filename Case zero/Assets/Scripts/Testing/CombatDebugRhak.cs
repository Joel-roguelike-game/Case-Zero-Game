#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * CombatDebugRhak (TEMPORAL)
 *
 * Pruebas de Rhak, solo en el editor. Como en las de Nhoi (CombatDebugBoss), el jefe solo hace lo
 * que se le pide y los números esperados están escritos aquí. Son los de nivel 1.
 */
public static partial class CombatDebug
{
    private const string CaseRhakFight = "Rhak: pelea completa";
    private const string CaseRhakChains = "Rhak: cadenas";
    private const string CaseRhakLasers = "Rhak: embestida y láseres";
    private const string CaseRhakBurst = "Rhak: embestida y explosión";
    private const string CaseRhakNeedles = "Rhak: agujas y arco";
    private const string CaseRhakParry = "Rhak: parry a la aguja central";
    private const string CaseRhakSpiral = "Rhak: espiral";
    private const string CaseRhakUnlock = "Rhak: ataque del 60 % y base";
    private const string CaseRhakRhythm = "Rhak: 2 ataques y descanso";

    private const string RhakPath = "Assets/Prefabs/Enemy/Bosses/Rhak.prefab";
    private const float RhakDamage = 20f;
    private const float RhakHalf = 10f;

    private static List<MenuTest> CreateRhakTests() => new()
    {
        new MenuTest { name = CaseRhakFight, prepare = () => PrepareBossFight(6, 20, "Room_Rhak", 6, 25, 1, 3),
            help = "Como al final del piso 6: jefe de nivel 14, y tú de nivel 20 con 25 pistas al azar y 6 objetos: 1 legendario, 3 únicos y 2 al azar." },
        new MenuTest { name = CaseRhakChains, prepare = () => PrepareBoss(7f, TestRhakChains, RhakPath),
            help = "Automática (10 s): 4 cadenas en vertical y 4 en horizontal. Avisan 1 s y duran 8. Te pone encima de una." },
        new MenuTest { name = CaseRhakLasers, prepare = () => PrepareBoss(8f, TestRhakLasers, RhakPath),
            help = "Automática (5 s): te aparta de la embestida y te deja delante de un láser de cada una de las 3 tandas. Cada una sale por los huecos de la anterior." },
        new MenuTest { name = CaseRhakBurst, prepare = () => PrepareBoss(8f, TestRhakBurst, RhakPath),
            help = "Automática (5 s): te aparta de la embestida. La primera explosión te alcanza y la segunda, no." },
        new MenuTest { name = CaseRhakNeedles, prepare = () => PrepareBoss(8f, TestRhakNeedles, RhakPath),
            help = "Automática (5 s): 3 agujas te atraviesan, salen 5 del borde de la izquierda y, donde llega la del centro, otras 7." },
        new MenuTest { name = CaseRhakParry, prepare = () => PrepareBoss(8f, TestRhakParry, RhakPath),
            help = "Automática (3 s): el parry devuelve la aguja central, que pasa por Rhak sin dañarlo. Las otras 5 salen del borde que tiene detrás." },
        new MenuTest { name = CaseRhakSpiral, prepare = () => PrepareBoss(8f, TestRhakSpiral, RhakPath),
            help = "Automática (11 s): va al centro y dispara 6 brazos que giran cada vez más rápido. Tu vida se rellena." },
        new MenuTest { name = CaseRhakUnlock, prepare = () => PrepareBoss(10f, TestRhakUnlock, RhakPath),
            help = "Automática (6 s): la espiral solo se puede usar desde el 60 % de vida." },
        new MenuTest { name = CaseRhakRhythm, prepare = () => PrepareBoss(8f, TestRhakRhythm, RhakPath),
            help = "Automática (45 s): ataca solo y tu vida se rellena. Dos ataques y un descanso de 3 a 5 s, quieto. Tras las cadenas siempre embiste." }
    };

    // Cuando empieza a moverse ya ha elegido a dónde va
    private static IEnumerator WaitForCharge(Boss boss)
    {
        Vector2 start = boss.transform.position;
        float limit = Time.time + 2f;

        while (Vector2.Distance(start, boss.transform.position) < 0.01f && Time.time < limit)
            yield return null;
    }

    private static IEnumerator WaitForStop(Boss boss)
    {
        Vector2 last = Vector2.positiveInfinity;

        while (Vector2.Distance(last, boss.transform.position) > 0.001f)
        {
            last = boss.transform.position;
            yield return null;
        }
    }

    private static IEnumerator TestRhakChains(Boss boss)
    {
        RhakAI rhak = (RhakAI)boss;
        boss.UseAttack(RhakAI.Chains);
        yield return null;
        BossChains chains = Object.FindFirstObjectByType<BossChains>();
        List<float> xs = new();
        List<float> ys = new();
        Bounds room = RunManager.Instance.Combat.area.bounds;

        foreach (Transform chain in chains.transform)
        {
            if (chain.lossyScale.y > chain.lossyScale.x)
                xs.Add(chain.position.x);
            else
                ys.Add(chain.position.y);
        }

        string error = xs.Count != 4 || ys.Count != 4 ? $"hay {xs.Count} en vertical y {ys.Count} en horizontal" : null;

        foreach (List<float> positions in new[] { xs, ys })
        {
            positions.Sort();

            for (int i = 1; i < positions.Count; i++)
                if (positions[i] - positions[i - 1] < 2.49f)
                    error ??= $"dos están a {positions[i] - positions[i - 1]:F2}";
        }

        if (xs[0] < room.min.x || xs[^1] > room.max.x || ys[0] < room.min.y || ys[^1] > room.max.y)
            error ??= "alguna está fuera de la sala";

        // Encima de la vertical más alejada del jefe
        float bossX = boss.transform.position.x;
        float farthest = Mathf.Abs(xs[0] - bossX) > Mathf.Abs(xs[^1] - bossX) ? xs[0] : xs[^1];
        player.transform.position = new Vector3(farthest, (ys[1] + ys[2]) / 2f, player.transform.position.z);
        yield return new WaitForSeconds(0.8f);
        float early = LostHealth;
        yield return new WaitForSeconds(0.5f);

        if (early > 0f)
            error ??= "dañan durante el aviso";
        else if (!Same(LostHealth, RhakHalf))
            error ??= $"quitan {LostHealth:F1} y deberían quitar {RhakHalf}";
        else if (boss.CanUse(RhakAI.Needles) || boss.CanUse(RhakAI.Chains) || !boss.CanUse(RhakAI.Lasers) || !boss.CanUse(RhakAI.Burst))
            error ??= "después no le toca una embestida";
        else if (!Same(rhak.chainCooldown, 60f))
            error ??= $"las repite a los {rhak.chainCooldown:F0} s";

        for (float t = 0f; t < 7.3f; t += Time.deltaTime)
        {
            player.currentHp = player.maxHP.Current;
            yield return null;
        }

        bool stillThere = chains != null;
        yield return new WaitForSeconds(0.8f);

        if (!stillThere || chains != null)
            error ??= "no duran 8 segundos";

        FinishBossTest(boss, CaseRhakChains, error, $"4 y 4, {RhakHalf} de daño y 8 s");
    }

    // Al empezar a moverse, el jugador se aparta: la embestida no debe tocarlo
    private static IEnumerator DodgeCharge(Boss boss, string attack, Vector2 offset)
    {
        player.currentHp = player.maxHP.Current;
        Vector3 aimed = player.transform.position;
        boss.UseAttack(attack);
        yield return WaitForCharge(boss);
        player.transform.position = aimed + (Vector3)offset;
        yield return WaitForStop(boss);
    }

    private static IEnumerator TestRhakLasers(Boss boss)
    {
        Vector2 aimed = player.transform.position;
        yield return DodgeCharge(boss, RhakAI.Lasers, Vector2.up * 6f);
        float dashed = LostHealth;
        float distance = Vector2.Distance(boss.transform.position, aimed);
        yield return new WaitForSeconds(0.12f);
        float early = LostHealth;
        yield return new WaitForSeconds(0.3f);
        float hit = LostHealth;
        yield return new WaitForSeconds(0.9f);

        // En medio de dos de los primeros, donde sale uno de los segundos
        Vector2 gap = Quaternion.Euler(0f, 0f, 22.5f) * Vector2.up * 6f;
        player.transform.position = boss.transform.position + (Vector3)gap;
        yield return new WaitForSeconds(0.08f);
        float between = LostHealth;
        yield return new WaitForSeconds(0.35f);
        float second = LostHealth;
        yield return new WaitForSeconds(0.85f);

        // Los terceros salen donde los primeros
        player.transform.position = boss.transform.position + (Vector3.up * 6f);
        yield return new WaitForSeconds(0.45f);
        float third = LostHealth;
        yield return new WaitForSeconds(1f);
        string error = null;

        if (distance > 0.3f)
            error = $"se queda a {distance:F1} de donde estabas";
        else if (dashed > 0f)
            error = "la embestida te da aunque te apartes";
        else if (early > 0f)
            error = "los láseres dañan durante el aviso";
        else if (!Same(hit, RhakDamage) || !Same(between, RhakDamage))
            error = $"los primeros quitan {hit:F1}, y {between:F1} antes de los segundos. Deberían quitar {RhakDamage} una sola vez";
        else if (!Same(second, RhakDamage * 2f))
            error = $"entre dos tandas quitan {second:F1} y deberían quitar {RhakDamage * 2f}";
        else if (!Same(third, RhakDamage * 3f) || !Same(LostHealth, RhakDamage * 3f))
            error = $"entre las tres tandas quitan {third:F1} y al final {LostHealth:F1}, y deberían quitar {RhakDamage * 3f}";
        else if (boss.IsAttacking)
            error = "cada tanda dura más de 1 segundo";

        FinishBossTest(boss, CaseRhakLasers, error, $"3 tandas de {RhakDamage} de daño, con 0,25 s de aviso cada una");
    }

    private static IEnumerator TestRhakBurst(Boss boss)
    {
        yield return DodgeCharge(boss, RhakAI.Burst, Vector2.up * 6f);
        yield return new WaitForSeconds(0.35f);
        float early = LostHealth;
        yield return new WaitForSeconds(0.6f);
        float near = LostHealth;

        // Hacia un lado, fuera de su camino. El borde del jugador queda a 7,5 y la explosión llega a 6,5
        yield return DodgeCharge(boss, RhakAI.Burst, Vector2.right * 8f);
        yield return new WaitForSeconds(0.9f);
        string error = null;

        if (early > 0f)
            error = "daña antes de los 0,5 s";
        else if (!Same(near, RhakDamage))
            error = $"a 6 quita {near:F1} y debería quitar {RhakDamage}";
        else if (LostHealth > 0f)
            error = $"a 8 quita {LostHealth:F1} y no debería llegar";

        FinishBossTest(boss, CaseRhakBurst, error, $"{RhakDamage} de daño a 6,5 o menos");
    }

    private static IEnumerator TestRhakNeedles(Boss boss)
    {
        boss.UseAttack(RhakAI.Needles);
        yield return new WaitForSeconds(0.15f);
        BossNeedles needles = Object.FindFirstObjectByType<BossNeedles>();
        int count = needles.transform.childCount;
        bool early = needles.Launched || LostHealth > 0f;
        float limit = Time.time + 3f;

        while (needles.arcOrigins.Count == 0 && Time.time < limit)
            yield return null;

        float lost = LostHealth;

        // Las que se han quitado siguen siendo hijas hasta el frame siguiente
        yield return new WaitForSeconds(0.1f);
        int arc = needles.transform.childCount;
        Bounds room = RunManager.Instance.Combat.area.bounds;
        Vector2 origin = needles.arcOrigins.Count > 0 ? needles.arcOrigins[0] : Vector2.zero;
        limit = Time.time + 3f;

        while (needles != null && needles.arcOrigins.Count < 2 && Time.time < limit)
            yield return null;

        bool hasSecond = needles != null && needles.arcOrigins.Count == 2;
        yield return new WaitForSeconds(0.1f);
        int secondArc = needles != null ? needles.transform.childCount : 0;
        yield return new WaitForSeconds(2.3f);
        string error = null;

        if (count != 3)
            error = $"aparecen {count} agujas y deberían ser 3";
        else if (early)
            error = "salen o dañan antes de 0,25 s";
        else if (!Same(lost, RhakDamage))
            error = $"quitan {lost:F1} y deberían quitar {RhakDamage}";
        else if (Mathf.Abs(origin.x - room.min.x) > 0.1f)
            error = $"el arco sale de {origin} y debería salir de la pared izquierda";

        // Alguna de los lados puede seguir en camino
        else if (arc < 5 || arc > 7)
            error = $"hay {arc} agujas al salir el arco y deberían ser 5";
        else if (!hasSecond)
            error = "la del centro del arco no abre otro";

        // Alguna de las 5 puede seguir en camino
        else if (secondArc < 7 || secondArc > 11)
            error = $"hay {secondArc} agujas al salir el segundo arco y deberían ser 7";
        else if (needles != null)
            error = "quedan agujas a los 2 s, o abren más arcos";

        FinishBossTest(boss, CaseRhakNeedles, error, "3 agujas que atraviesan, 5 desde el borde y otras 7");
    }

    private static IEnumerator TestRhakParry(Boss boss)
    {
        float health = boss.Stats.currentHealth;
        boss.UseAttack(RhakAI.Needles);
        player.GetComponent<PlayerHealth>().StartParryInvulnerability(0.8f);
        yield return null;
        BossNeedles needles = Object.FindFirstObjectByType<BossNeedles>();
        float limit = Time.time + 4f;

        while (needles.arcOrigins.Count == 0 && Time.time < limit)
            yield return null;

        Bounds room = RunManager.Instance.Combat.area.bounds;
        Vector2 origin = needles.arcOrigins.Count > 0 ? needles.arcOrigins[0] : Vector2.zero;
        float lost = LostHealth;
        string error = null;

        if (Mathf.Abs(origin.x - room.max.x) > 0.1f)
            error = $"el arco sale de {origin} y debería salir de la pared que tiene Rhak detrás";
        else if (lost > 0f)
            error = $"te quita {lost:F1} de vida";
        else if (!Same(boss.Stats.currentHealth, health))
            error = "la aguja devuelta daña a Rhak";

        yield return new WaitForSeconds(0.5f);
        FinishBossTest(boss, CaseRhakParry, error, "vuelve, atraviesa a Rhak sin dañarlo y el arco sale de detrás");
    }

    private static IEnumerator TestRhakSpiral(Boss boss)
    {
        RhakAI rhak = (RhakAI)boss;
        boss.UseAttack(RhakAI.Spiral);
        BossOrbs orbs = null;
        float started = 0f;
        float firstLoss = 0f;
        float turnAtStart = 99f;
        float turn = 0f;
        int most = 0;
        float limit = Time.time + 13f;

        while (boss.IsAttacking && Time.time < limit)
        {
            if (orbs == null)
            {
                orbs = Object.FindFirstObjectByType<BossOrbs>();
                started = Time.time;
            }
            else
            {
                most = Mathf.Max(most, orbs.Count);
                turn = Mathf.Max(turn, rhak.TurnSpeed);

                if (turnAtStart > 90f)
                    turnAtStart = rhak.TurnSpeed;
            }

            if (firstLoss <= 0f)
                firstLoss = LostHealth;

            player.currentHp = player.maxHP.Current;
            yield return null;
        }

        float seconds = Time.time - started;
        float distance = Vector2.Distance(boss.transform.position, RunManager.Instance.Combat.area.bounds.center);
        string error = null;

        if (orbs == null)
            error = "no dispara orbes";
        else if (distance > 0.1f)
            error = $"no está en el centro, sino a {distance:F1}";
        else if (Mathf.Abs(seconds - 8f) > 0.2f)
            error = $"dura {seconds:F1} s y deberían ser 8";
        else if (turnAtStart > 5f || !Same(turn, 70f))
            error = $"gira de {turnAtStart:F0} a {turn:F0} grados por segundo y debería ir de 0 a 70";
        else if (most < 60)
            error = $"como mucho hay {most} orbes a la vez";
        else if (!Same(firstLoss, RhakHalf))
            error = $"un orbe quita {firstLoss:F1} y debería quitar {RhakHalf}";
        else if (!Same(rhak.spiralCooldown, 30f))
            error = $"la repite a los {rhak.spiralCooldown:F0} s";

        FinishBossTest(boss, CaseRhakSpiral, error, $"8 s, hasta {most} orbes a la vez y 70 grados por segundo");
    }

    private static IEnumerator TestRhakUnlock(Boss boss)
    {
        EnemyStats stats = boss.Stats;
        string error = null;

        if (!Same(stats.baseHealth, 1500f) || !Same(stats.baseDamage, RhakDamage) || !Same(stats.baseStability, 250f))
            error = $"tiene {stats.baseHealth} de vida, {stats.baseDamage} de daño y {stats.baseStability} de estabilidad";
        else if (boss.CanUse(RhakAI.Spiral))
            error = "puede usar la espiral con toda la vida";

        HitBoss(boss, 9999f);
        yield return new WaitForSeconds(2.7f);

        if (boss.CanUse(RhakAI.Spiral))
            error ??= "puede usar la espiral al 80 %";

        HitBoss(boss, 9999f);
        yield return new WaitForSeconds(2.7f);

        if (!boss.CanUse(RhakAI.Spiral))
            error ??= "no puede usar la espiral al 60 %";

        RemoveSummoned(boss);
        FinishBossTest(boss, CaseRhakUnlock, error, "1500 de vida, 20 de daño, 250 de estabilidad y espiral desde el 60 %");
    }

    /*
     * Con las esperas de siempre. Mide desde que termina un ataque hasta que empieza el siguiente.
     */
    private static IEnumerator TestRhakRhythm(Boss boss)
    {
        boss.autoAttack = true;
        string error = null;
        int attacks = 0;
        bool wasAttacking = false;
        float stoppedAt = 0f;
        Vector2 stoppedIn = Vector2.zero;
        string previous = "";
        float limit = Time.time + 45f;

        while (Time.time < limit)
        {
            player.currentHp = player.maxHP.Current;

            if (!wasAttacking && boss.IsAttacking)
            {
                float seconds = Time.time - stoppedAt;
                bool rested = attacks % 2 == 0;
                attacks++;

                if (attacks > 1 && rested && (seconds < 2.95f || seconds > 5.1f))
                    error ??= $"descansa {seconds:F1} s después de 2 ataques";
                else if (attacks > 1 && !rested && seconds > 1.5f)
                    error ??= $"tarda {seconds:F1} s en encadenar el segundo ataque";

                if (previous == RhakAI.Chains && boss.LastAttack != RhakAI.Lasers && boss.LastAttack != RhakAI.Burst)
                    error ??= $"tras las cadenas usa {boss.LastAttack}";
                else if (rested == false && boss.LastAttack == RhakAI.Chains)
                    error ??= "lanza las cadenas como segundo ataque";

                previous = boss.LastAttack;
            }
            else if (wasAttacking && !boss.IsAttacking)
            {
                stoppedAt = Time.time;
                stoppedIn = boss.transform.position;
            }
            else if (!boss.IsAttacking && attacks > 0 && Vector2.Distance(stoppedIn, boss.transform.position) > 0.01f)
                error ??= "se mueve mientras espera";

            wasAttacking = boss.IsAttacking;
            yield return null;
        }

        if (attacks < 6)
            error ??= $"solo ataca {attacks} veces en 45 s";

        FinishBossTest(boss, CaseRhakRhythm, error, $"{attacks} ataques en 45 s, de dos en dos");
    }
}
#endif
