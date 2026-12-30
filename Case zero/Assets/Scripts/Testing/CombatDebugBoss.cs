#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugBoss (TEMPORAL)
 *
 * Pruebas de Nhoi, solo en el editor. En las de ataques, el jefe solo hace lo que se le
 * pide. Los números esperados están escritos aquí, no leídos del prefab.
 */
public static partial class CombatDebug
{
    private const string CaseBossPull = "Nhoi: tirón";
    private const string CaseBossCage = "Nhoi: jaula de 6 cuchillas";
    private const string CaseBossCross = "Nhoi: cruz";
    private const string CaseBossFall = "Nhoi: caída y aturdimiento";
    private const string CaseBossArc = "Nhoi: arco de 8 cuchillas";
    private const string CaseBossGates = "Nhoi: umbrales y mejoras";
    private const string CaseBossRhythm = "Nhoi: ritmo de ataques";
    private const string CaseBossFight = "Nhoi: pelea completa";

    private const string NhoiPath = "Assets/Prefabs/Enemy/Bosses/Nhoi.prefab";
    private const float BossBlade = 18f;
    private const float BossBody = 15f;

    private static readonly List<float> bossAttackTimes = new();

    private static List<MenuTest> CreateBossTests() => new()
    {
        new MenuTest { name = CaseBossFight, prepare = () => PrepareBossFight(2, 7, "Room_Nhoi"),
            help = "Como al final del piso 2: jefe de nivel 6, y tú de nivel 7 con 6 pistas al azar." },
        new MenuTest { name = CaseBossPull, prepare = () => PrepareBoss(5f, TestBossPull),
            help = "Automática: no te muevas. Te golpea en línea recta y te acerca." },
        new MenuTest { name = CaseBossCage, prepare = () => PrepareBoss(12f, TestBossCage),
            help = "Automática: no te muevas. 6 cuchillas te rodean y se cierran." },
        new MenuTest { name = CaseBossCross, prepare = () => PrepareBoss(7f, TestBossCross),
            help = "Automática: no te muevas. Se lanza hacia ti con dos cuchillas cruzadas." },
        new MenuTest { name = CaseBossFall, prepare = () => PrepareBoss(10f, TestBossFall),
            help = "Automática (4 s): te aparta, cae donde estabas y queda aturdido 2 segundos." },
        new MenuTest { name = CaseBossArc, prepare = () => PrepareBoss(9f, TestBossArc),
            help = "Automática: no te muevas. 8 cuchillas, y una apunta hacia ti." },
        new MenuTest { name = CaseBossGates, prepare = () => PrepareBoss(10f, TestBossGates),
            help = "Automática (16 s): no te muevas. Pasa los 4 umbrales y muere." },
        new MenuTest { name = CaseBossRhythm, prepare = () => PrepareBoss(5f, TestBossRhythm),
            help = "Automática (30 s): no te muevas. Ataca solo; tu vida se rellena sin parar." }
    };

    private static void PrepareBossFight(int floor, int level, string room, int items = 0, int clues = 0, int legendaries = 0, int uniques = 0)
    {
        PrepareRoom();
        SetRoomNumber(floorEnds[floor - 1]);

        while (player.level < level)
            player.GainXp(player.XpToNextLevel - player.xP);

        while (player.PendingClues.Count > 0)
        {
            player.ApplyClue(Clue.Roll(player.PendingClues.Dequeue())[0]);
            clues--;
        }

        // Las que faltan hasta clues, como si las hubiera comprado
        for (; clues > 0; clues--)
            player.ApplyClue(Clue.Roll(player.level)[0]);

        GiveRandomItems(items, floor, legendaries, uniques);
        RefillPlayer();
        StartRoom(room);
    }

    /*
     * Con las probabilidades de los maletines de ese piso, pero sin reliquias y con 2
     * legendarios como mucho. Lo que no valga se vuelve a sortear.
     * fixedLegendaries y fixedUniques salen siempre; el resto, hasta count, al azar.
     */
    private static void GiveRandomItems(int count, int floor, int fixedLegendaries = 0, int fixedUniques = 0)
    {
        const int MaxLegendaries = 2;
        int legendaries = fixedLegendaries;
        player.Items.Clear();
        GiveItems(Rarity.Legendary, fixedLegendaries);
        GiveItems(Rarity.Unique, fixedUniques);

        while (player.Items.Items.Count < count)
        {
            SOItem item = SOItem.Roll(player.Items, floor);

            if (item.rarity == Rarity.Relic || (item.rarity == Rarity.Legendary && legendaries == MaxLegendaries))
                continue;

            if (player.Items.TryAdd(item) && item.rarity == Rarity.Legendary)
                legendaries++;
        }
    }

    private static void GiveItems(Rarity rarity, int count)
    {
        for (int i = 0; i < count; i++)
        {
            List<SOItem> options = SOItem.LoadAll().FindAll(item => item.rarity == rarity && !player.Items.Has(item));
            player.Items.TryAdd(options[Random.Range(0, options.Count)].CreateCopy());
        }
    }

    // El jugador, un poco a la izquierda del centro: así caben las distancias largas
    private static void PrepareBoss(float distance, System.Func<Boss, IEnumerator> test, string path = NhoiPath)
    {
        PrepareRoom();
        UseClass("Class_Levee");
        player.transform.position += Vector3.left * 5f;

        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);

        if (prefab == null)
        {
            Fail($"No se encuentra {path}");
            return;
        }

        GameObject obj = Object.Instantiate(prefab, player.transform.position + (Vector3.right * distance), Quaternion.identity);
        obj.name = prefab.name;
        KnowAllEnemies();
        Boss boss = obj.GetComponent<Boss>();
        boss.autoAttack = false;
        runner.StartCoroutine(BossTestRoutine(boss, test));
    }

    private static IEnumerator BossTestRoutine(Boss boss, System.Func<Boss, IEnumerator> test)
    {
        yield return new WaitForSeconds(0.3f);
        player.currentHp = player.maxHP.Current;
        yield return test(boss);
    }

    private static void FinishBossTest(Boss boss, string scenario, string error, string detail)
    {
        if (boss != null)
            Object.Destroy(boss.gameObject);

        Boss.ClearLeftovers();

        // Las que han soltado los umbrales
        RoomCombat.ClearBlocks();
        Report(scenario, error, detail);
    }

    private static float LostHealth => player.maxHP.Current - player.currentHp;

    private static BossVolley FindVolley() => Object.FindFirstObjectByType<BossVolley>();

    private static float DistanceTo(Boss boss)
    {
        return Vector2.Distance(boss.transform.position, player.transform.position);
    }

    // =========================
    // ATAQUES
    // =========================

    private static IEnumerator TestBossPull(Boss boss)
    {
        Vector2 start = boss.transform.position;
        boss.UseAttack(NhoiAI.Pull);
        yield return new WaitForSeconds(1.2f);
        float distance = DistanceTo(boss);
        string error = null;

        // En horizontal: medio jefe (1,25), 1 de separación y medio jugador (0,5)
        if (!Same(LostHealth, BossBlade))
            error = $"quita {LostHealth:F1} y debería quitar {BossBlade}";
        else if (Mathf.Abs(distance - 2.75f) > 0.2f)
            error = $"deja al jugador a {distance:F2} y debería ser a 2,75";
        else if (Vector2.Distance(start, boss.transform.position) > 0.01f)
            error = "el jefe se mueve durante el ataque";

        FinishBossTest(boss, CaseBossPull, error, $"quita {BossBlade} y deja 1 de separación");
    }

    private static IEnumerator TestBossCage(Boss boss)
    {
        boss.UseAttack(NhoiAI.Cage);
        yield return null;
        int count = FindVolley() != null ? FindVolley().transform.childCount : 0;

        // Al centro de la cuchilla: 5 hasta la punta y la mitad de su largo
        float distance = count > 0
            ? Vector2.Distance(FindVolley().transform.GetChild(0).position, player.transform.position)
            : 0f;

        yield return new WaitForSeconds(0.6f);
        float lostBefore = LostHealth;
        yield return new WaitForSeconds(0.7f);
        string error = null;

        if (count != 6)
            error = $"aparecen {count} cuchillas y deberían ser 6";
        else if (Mathf.Abs(distance - 5.8f) > 0.1f)
            error = $"aparecen a {distance:F1} y debería ser a 5,8";
        else if (lostBefore > 0f)
            error = $"quieto en el centro pierde {lostBefore:F1} antes de que se lancen";
        else if (!Same(LostHealth, BossBlade))
            error = $"quita {LostHealth:F1} y debería quitar {BossBlade}, una sola vez";
        else if (FindVolley() != null)
            error = "quedan cuchillas después de cerrarse";

        FinishBossTest(boss, CaseBossCage, error, $"6 cuchillas, 0,75 s de aviso y {BossBlade} de daño");
    }

    private static IEnumerator TestBossCross(Boss boss)
    {
        Vector2 target = player.transform.position;
        boss.UseAttack(NhoiAI.Cross);
        yield return null;
        int count = FindVolley() != null ? FindVolley().transform.childCount : 0;
        yield return new WaitForSeconds(1.2f);
        float gap = Vector2.Distance(boss.transform.position, target);
        string error = null;

        // Puede llegar antes el cuerpo o una cuchilla
        if (count != 2)
            error = $"aparecen {count} cuchillas y deberían ser 2";
        else if (gap > 0.1f)
            error = $"el jefe acaba a {gap:F1} de la posición del jugador";
        else if (!Same(LostHealth, BossBlade) && !Same(LostHealth, BossBody))
            error = $"quita {LostHealth:F1} y debería quitar {BossBlade} o {BossBody}";

        FinishBossTest(boss, CaseBossCross, error, $"2 cuchillas, llega al jugador y quita {LostHealth:F0}");
    }

    private static IEnumerator TestBossFall(Boss boss)
    {
        EnemyCombat combat = boss.GetComponent<EnemyCombat>();
        Vector2 target = player.transform.position;
        boss.UseAttack(NhoiAI.Fall);
        yield return new WaitForSeconds(0.3f);
        player.transform.position += Vector3.up * 6f;
        yield return new WaitForSeconds(1f);
        float gap = Vector2.Distance(boss.transform.position, target);
        bool stunned = combat.IsParalyzed && !boss.enabled;

        // Un golpe de Zhex no debe alargarlo
        combat.Paralyze(10f);
        yield return new WaitForSeconds(2.1f);
        string error = null;

        if (gap > 0.1f)
            error = $"cae a {gap:F1} de donde estaba el jugador";
        else if (!stunned)
            error = "no queda aturdido al llegar";
        else if (combat.IsParalyzed || !boss.enabled)
            error = "sigue aturdido más de 2 segundos";
        else if (LostHealth > 0f)
            error = $"quita {LostHealth:F1} a un jugador que se ha apartado";

        FinishBossTest(boss, CaseBossFall, error, "cae en la posición inicial y se recupera tras 2 s");
    }

    private static IEnumerator TestBossArc(Boss boss)
    {
        boss.UseAttack(NhoiAI.Arc);
        yield return null;
        BossVolley volley = FindVolley();
        int count = volley != null ? volley.transform.childCount : 0;
        float closest = 180f;
        Vector2 toPlayer = player.transform.position - boss.transform.position;

        if (volley != null)
            foreach (Transform blade in volley.transform)
                closest = Mathf.Min(closest, Vector2.Angle(toPlayer, blade.position - boss.transform.position));

        yield return new WaitForSeconds(2.2f);
        string error = null;

        if (count != 8)
            error = $"aparecen {count} cuchillas y deberían ser 8";
        else if (closest > 1f)
            error = $"la más próxima se desvía {closest:F0} grados del jugador";
        else if (!Same(LostHealth, BossBlade))
            error = $"quita {LostHealth:F1} y debería quitar {BossBlade}";
        else if (FindVolley() != null)
            error = "quedan cuchillas después de llegar a las paredes";

        FinishBossTest(boss, CaseBossArc, error, $"8 cuchillas, una hacia el jugador, y {BossBlade} de daño");
    }

    // =========================
    // UMBRALES Y RITMO
    // =========================

    private static void HitBoss(Boss boss, float damage)
    {
        DamageContext ctx = DamageCalculator.CreatePureDamage(player, damage, false);
        ctx.triggersOnHit = false;
        boss.GetComponent<EnemyCombat>().ReceiveHit(ctx, 0f, 1f);
    }

    /*
     * Golpes de 9999: cada uno debe quedarse en el siguiente umbral. El primero llega
     * mientras prepara la caída, que no debe terminar.
     */
    private static IEnumerator TestBossGates(Boss boss)
    {
        EnemyCombat combat = boss.GetComponent<EnemyCombat>();
        float[] expected = { 720f, 540f, 360f, 180f };
        string error = null;

        for (int i = 0; i < expected.Length; i++)
        {
            Vector2 start = boss.transform.position;

            if (i == 0)
            {
                boss.UseAttack(NhoiAI.Fall);
                yield return new WaitForSeconds(0.3f);
            }

            HitBoss(boss, 9999f);
            HitBoss(boss, 9999f);
            float health = boss.Stats.currentHealth;
            bool stunned = combat.IsParalyzed && boss.IsInvulnerable;
            yield return new WaitForSeconds(2.3f);
            bool stillStunned = combat.IsParalyzed && boss.IsInvulnerable;
            float moved = Vector2.Distance(start, boss.transform.position);
            int summoned = RemoveSummoned(boss);
            int expectedSummoned = i is 0 or 3 ? 2 : 0;
            yield return new WaitForSeconds(0.4f);

            if (Mathf.Abs(health - expected[i]) > 0.1f)
                error ??= $"tras el umbral {i + 1} tiene {health:F0} de vida y deberían ser {expected[i]}";
            else if (!stunned || !stillStunned)
                error ??= $"en el umbral {i + 1} no aguanta quieto e invulnerable 2,5 s";
            else if (combat.IsParalyzed || boss.IsInvulnerable)
                error ??= $"en el umbral {i + 1} pasa de 2,5 s";
            else if (moved > 0.01f)
                error ??= "termina el ataque que estaba preparando";
            else if (summoned != expectedSummoned)
                error ??= $"en el umbral {i + 1} invoca {summoned} esbirros y deberían ser {expectedSummoned}";

            if (i == 1)
            {
                boss.UseAttack(NhoiAI.Cage);
                yield return null;
                int cage = FindVolley() != null ? FindVolley().transform.childCount : 0;
                yield return new WaitForSeconds(1.2f);
                player.currentHp = player.maxHP.Current;

                HashSet<BossVolley> arcs = new();
                boss.UseAttack(NhoiAI.Arc);

                for (float t = 0f; t < 2f; t += Time.deltaTime)
                {
                    arcs.UnionWith(Object.FindObjectsByType<BossVolley>(FindObjectsSortMode.None));
                    yield return null;
                }

                player.currentHp = player.maxHP.Current;

                if (cage != 8 || arcs.Count != 3)
                    error ??= $"desde el 60 % la jaula tiene {cage} cuchillas y salen {arcs.Count} arcos, y deberían ser 8 y 3";
            }
        }

        if (!Same(boss.Stats.baseDamage, BossBody * 1.5f))
            error ??= $"al 20 % su daño es {boss.Stats.baseDamage:F1} y debería ser {BossBody * 1.5f:F1}";

        if (!Same(boss.Stats.baseStability, 150f))
            error ??= $"tiene {boss.Stats.baseStability:F0} de firmeza y deberían ser 150";

        HitBoss(boss, 9999f);

        if (!boss.IsDead)
            error ??= "no muere después del último umbral";

        // Sin destruirlo: así se comprueba también que muerto no hace nada
        FinishBossTest(null, CaseBossGates, error, "se detiene en 80, 60, 40 y 20 %, invoca 2 veces, mejora y muere");
    }

    private static int RemoveSummoned(Boss boss)
    {
        int count = 0;

        foreach (EnemyCombat enemy in Object.FindObjectsByType<EnemyCombat>(FindObjectsSortMode.None))
        {
            if (enemy.gameObject == boss.gameObject)
                continue;

            count++;
            enemy.gameObject.SetActive(false);
            Object.Destroy(enemy.gameObject);
        }

        return count;
    }

    private static IEnumerator TestBossRhythm(Boss boss)
    {
        bossAttackTimes.Clear();
        boss.autoAttack = true;

        for (float t = 0f; t < 30f; t += Time.deltaTime)
        {
            player.currentHp = player.maxHP.Current;
            yield return null;
        }

        string error = bossAttackTimes.Count < 7 ? $"solo ataca {bossAttackTimes.Count} veces en 30 s" : null;

        for (int i = 1; i < bossAttackTimes.Count; i++)
        {
            float gap = bossAttackTimes[i] - bossAttackTimes[i - 1];
            float minimum = i % 3 == 0 ? 3f : 1.5f;

            if (gap < minimum - 0.05f)
                error ??= $"entre los ataques {i} y {i + 1} pasan {gap:F2} s y el mínimo es {minimum}";
        }

        FinishBossTest(boss, CaseBossRhythm, error, $"{bossAttackTimes.Count} ataques en 30 s, con un descanso cada 3");
    }

    private static void CheckBossKilled(EnemyCombat enemy)
    {
        if (enemy.GetComponent<Boss>() != null && RunManager.Instance.Combat.room is SORoomBoss)
            PassCase(enemy.GetComponent<PhelAI>() != null ? CasePhelFight : enemy.GetComponent<RhakAI>() != null ? CaseRhakFight : enemy.GetComponent<WhusAI>() != null ? CaseWhusFight : CaseBossFight, $"derrotado con {player.currentHp:F0} de vida");
    }
}
#endif
