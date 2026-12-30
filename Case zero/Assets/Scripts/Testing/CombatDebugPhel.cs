#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugPhel (TEMPORAL)
 *
 * Pruebas de Phel, solo en el editor. Como en las de los otros jefes, solo hace lo que se le pide y
 * los números esperados están escritos aquí. Son los de nivel 1. Las posiciones se miden desde el
 * centro de su sala, como en CombatDebugMap.
 */
public static partial class CombatDebug
{
    private const string CasePhelFight = "Phel: pelea completa";
    private const string CasePhelJudgment = "Phel: ataque a toda la sala";
    private const string CasePhelRoots = "Phel: círculos";
    private const string CasePhelAntlers = "Phel: astas que rebotan";
    private const string CasePhelTrees = "Phel: árboles";
    private const string CasePhelCharge = "Phel: embestida y arco";
    private const string CasePhelCrash = "Phel: embestida contra un muro";
    private const string CasePhelSweep = "Phel: barrido de cerca";
    private const string CasePhelWaves = "Phel: ondas";
    private const string CasePhelGates = "Phel: umbrales y muros";
    private const string CasePhelRhythm = "Phel: 2 ataques y descanso";

    private const string PhelPath = "Assets/Prefabs/Enemy/Bosses/Phel.prefab";
    private const float PhelDamage = 22.5f;
    private const float PhelHalf = 11.25f;

    private static List<MenuTest> CreatePhelTests() => new()
    {
        new MenuTest { name = CasePhelFight, prepare = () => PrepareBossFight(8, 24, "Room_Phel", 6, 32, 2, 3),
            help = "Como al final del piso 8: jefe de nivel 18, y tú de nivel 24 con 32 pistas al azar y 6 objetos: 2 legendarios, 3 únicos y 1 al azar." },
        new MenuTest { name = CasePhelJudgment, prepare = () => PreparePhel(new Vector2(6f, 5f), Vector2.zero, TestPhelJudgment),
            help = "Automática (7 s): avisa 3 s y ataca 3. Detrás del muro no te daña, y al salir sí." },
        new MenuTest { name = CasePhelRoots, prepare = () => PreparePhel(new Vector2(-6f, -5f), new Vector2(3f, 3f), TestPhelRoots),
            help = "Automática (12 s): 3 tandas de 8 a 12 círculos. Tu vida se rellena." },
        new MenuTest { name = CasePhelAntlers, prepare = () => PreparePhel(new Vector2(-5f, -5f), Vector2.zero, TestPhelAntlers),
            help = "Automática (8 s): 4 agujas rebotan 6 s en paredes y muros. Un parry rompe una." },
        new MenuTest { name = CasePhelTrees, prepare = () => PreparePhel(new Vector2(3f, -3f), new Vector2(-3f, 3f), TestPhelTrees),
            help = "Automática (hasta 12 s): salen 4 árboles y te disparan. No puede repetirlo hasta un minuto después de que mueran todos. La prueba acorta el minuto a 1 s." },
        new MenuTest { name = CasePhelCharge, prepare = () => PreparePhel(new Vector2(5f, 3f), new Vector2(-5f, 3f), TestPhelCharge),
            help = "Automática (4 s): te aparta de la embestida y el arco te alcanza. En la segunda te pone detrás de él y no." },
        new MenuTest { name = CasePhelCrash, prepare = () => PreparePhel(new Vector2(14.5f, 0f), new Vector2(-1f, 0f), TestPhelCrash),
            help = "Automática (8 s): choca con el muro, lanza las astas y queda aturdido 3 s. Después, contra el borde de la sala, solo lanza las astas." },
        new MenuTest { name = CasePhelSweep, prepare = () => PreparePhel(new Vector2(10.5f, -1.5f), new Vector2(10.5f, 2f), TestPhelSweep),
            help = "Automática (hasta 8 s): contigo cerca elige el barrido, y después otro ataque. Con un muro en medio, no." },
        new MenuTest { name = CasePhelWaves, prepare = () => PreparePhel(new Vector2(15f, 0f), new Vector2(-4f, 4f), TestPhelWaves),
            help = "Automática (15 s): va al centro y lanza de 9 a 12 ondas, que cruzan los muros. Tu vida se rellena." },
        new MenuTest { name = CasePhelGates, prepare = () => PreparePhel(new Vector2(-5f, -5f), new Vector2(3f, 3f), TestPhelGates),
            help = "Automática (12 s): cada umbral rompe un muro. Ondas desde el 60 %, y sin ataque a toda la sala al 20 %." },
        new MenuTest { name = CasePhelRhythm, prepare = () => PreparePhel(new Vector2(-5f, -5f), new Vector2(3f, 3f), TestPhelRhythm),
            help = "Automática (60 s): ataca solo y tu vida se rellena. Dos ataques y un descanso quieto de 3 a 5 s." }
    };

    private static void PreparePhel(Vector2 playerPosition, Vector2 bossPosition, Func<Boss, IEnumerator> test)
    {
        PrepareBoss(5f, test, PhelPath);
        Map.Apply(Resources.Load<SORoomLayout>(PhelLayout));
        MovePlayer(playerPosition.x, playerPosition.y);
        Boss boss = Object.FindFirstObjectByType<Boss>();

        if (boss != null)
            MoveBoss(boss, bossPosition.x, bossPosition.y);
    }

    private static void MoveBoss(Boss boss, float x, float y)
    {
        boss.transform.position = InRoom(x, y);
        Physics2D.SyncTransforms();
    }

    private static Vector2 FromCenter(Vector3 point) => point - InRoom(0f, 0f);

    // =========================
    // PRUEBAS
    // =========================

    private static IEnumerator TestPhelJudgment(Boss boss)
    {
        float start = Time.time;
        boss.UseAttack(PhelAI.Judgment);
        yield return new WaitForSeconds(2.7f);
        string error = LostHealth > 0f ? "daña durante el aviso" : null;

        // Detrás de la barra del muro de la derecha
        MovePlayer(14.5f, 0f);
        yield return new WaitForSeconds(1.5f);

        if (LostHealth > 0f)
            error ??= $"detrás del muro quita {LostHealth:F1}";

        MovePlayer(6f, 5f);
        yield return new WaitForSeconds(0.2f);

        if (!Same(LostHealth, PhelDamage))
            error ??= $"fuera del muro quita {LostHealth:F1} y debería quitar {PhelDamage}";

        while (boss.IsAttacking && Time.time - start < 9f)
        {
            player.currentHp = player.maxHP.Current;
            yield return null;
        }

        float seconds = Time.time - start;

        if (Mathf.Abs(seconds - 6f) > 0.2f)
            error ??= $"dura {seconds:F1} s y deberían ser 6";

        FinishBossTest(boss, CasePhelJudgment, error, $"3 s de aviso, 3 de ataque y {PhelDamage} por golpe");
    }

    private static IEnumerator TestPhelRoots(Boss boss)
    {
        float start = Time.time;
        Vector2 bossStart = boss.transform.position;
        boss.UseAttack(PhelAI.Roots);
        yield return null;
        BossBlasts roots = Object.FindFirstObjectByType<BossBlasts>();
        List<Vector2> positions = roots.positions;
        float firstLoss = 0f;
        float hitAt = 0f;
        float limit = Time.time + 16f;

        while (boss.IsAttacking && Time.time < limit)
        {
            if (firstLoss <= 0f && LostHealth > 0f)
            {
                firstLoss = LostHealth;
                hitAt = Time.time - start;
            }

            player.currentHp = player.maxHP.Current;
            yield return null;
        }

        Bounds room = RunManager.Instance.Combat.area.bounds;
        string error = null;

        if (positions.Count < 24 || positions.Count > 36)
            error = $"salen {positions.Count} y deberían ser de 24 a 36";
        else if (positions.Exists(point => Mathf.Abs(point.x - room.center.x) > room.extents.x + 0.1f || Mathf.Abs(point.y - room.center.y) > room.extents.y + 0.1f))
            error = "alguno sale fuera de la sala";
        else if (!Same(firstLoss, PhelHalf))
            error = $"uno quita {firstLoss:F1} y debería quitar {PhelHalf}";
        else if (hitAt < 0.95f)
            error = $"daña a los {hitAt:F2} s y debería avisar 1";
        else if (Vector2.Distance(bossStart, boss.transform.position) < 1f)
            error = "no te sigue mientras tanto";

        FinishBossTest(boss, CasePhelRoots, error, $"{positions.Count} círculos de {PhelHalf}, y te sigue");
    }

    private static IEnumerator TestPhelAntlers(Boss boss)
    {
        boss.UseAttack(PhelAI.Antlers);
        yield return null;
        BossAntlers antlers = Object.FindFirstObjectByType<BossAntlers>();
        int count = antlers.Count;
        string error = count != 4 ? $"salen {count} agujas y deberían ser 4" : null;

        while (!antlers.Launched)
            yield return null;

        float launched = Time.time;
        Bounds room = RunManager.Instance.Combat.area.bounds;

        // Lejos de casi todas, para que ninguna estorbe en la primera mitad
        MovePlayer(-19f, 19f);

        while (antlers != null && Time.time - launched < 3f)
        {
            for (int i = 0; i < antlers.Count; i++)
            {
                Vector2 point = antlers.GetPosition(i);

                if (Map.Overlaps(point, 0f) || Mathf.Abs(point.x - room.center.x) > room.extents.x || Mathf.Abs(point.y - room.center.y) > room.extents.y)
                    error ??= $"una entra en un muro o sale de la sala, en {FromCenter(point)}";
            }

            yield return null;
        }

        if (antlers == null)
            error ??= "duran menos de 3 s";
        else if (boss.CanUse(PhelAI.Antlers))
            error ??= "puede repetirlas con las primeras puestas";

        // Encima de una, para que lo toque
        player.currentHp = player.maxHP.Current;
        yield return TouchAntler(antlers, 1f, true);
        float firstLoss = LostHealth;

        if (!Same(firstLoss, PhelDamage))
            error ??= $"una quita {firstLoss:F1} y debería quitar {PhelDamage}";

        int before = antlers != null ? antlers.Count : 0;
        player.GetComponent<PlayerHealth>().StartParryInvulnerability(0.3f);
        yield return TouchAntler(antlers, 0.1f, false);

        if (antlers != null && antlers.Count >= before)
            error ??= "el parry no la rompe";

        while (antlers != null && Time.time - launched < 8f)
            yield return null;

        float seconds = Time.time - launched;

        if (Mathf.Abs(seconds - 6f) > 0.3f)
            error ??= $"duran {seconds:F1} s y deberían ser 6";

        FinishBossTest(boss, CasePhelAntlers, error, $"4 agujas de {PhelDamage}, rebotan 6 s y el parry las rompe");
    }

    /*
     * Pone al jugador en la primera. Un golpe anterior puede dejarlo invulnerable: por eso insiste.
     * Para al romperse una: si siguiera, el mismo parry las rompería todas, una por frame.
     */
    private static IEnumerator TouchAntler(BossAntlers antlers, float seconds, bool untilHurt)
    {
        int count = antlers != null ? antlers.Count : 0;

        for (float t = 0f; t < seconds && !(untilHurt && LostHealth > 0f) && antlers != null && antlers.Count > 0 && antlers.Count == count; t += Time.deltaTime)
        {
            Vector2 point = FromCenter(antlers.GetPosition(0));
            MovePlayer(point.x, point.y);
            yield return null;
        }
    }

    private static IEnumerator TestPhelTrees(Boss boss)
    {
        boss.UseAttack(PhelAI.Trees);
        yield return new WaitForSeconds(1.2f);
        List<EnemyCombat> trees = new();
        string error = null;

        foreach (EnemyTurretAI turret in Object.FindObjectsByType<EnemyTurretAI>(FindObjectsSortMode.None))
            trees.Add(turret.GetComponent<EnemyCombat>());

        if (trees.Count != 4)
            error = $"salen {trees.Count} árboles y deberían ser 4";
        else if (trees.Exists(tree => IsInWall(tree.transform)))
            error = "uno sale encima de un muro";
        else if (trees.Exists(tree => !Same(tree.CurrentHealth, 30f) || tree.givesRewards))
            error = "no tienen 30 de vida, o dan recompensa";
        else if (boss.CanUse(PhelAI.Trees))
            error = "puede repetirlos con árboles vivos";

        // En el centro casi siempre lo ve alguno
        MoveBoss(boss, -8f, 8f);
        MovePlayer(0f, 0f);
        player.currentHp = player.maxHP.Current;
        float limit = Time.time + 6f;

        while (LostHealth <= 0f && Time.time < limit)
            yield return null;

        if (!Same(LostHealth, PhelHalf))
            error ??= $"un disparo quita {LostHealth:F1} y debería quitar {PhelHalf}";

        PhelAI phel = (PhelAI)boss;

        if (!Same(phel.treeCooldown, 60f))
            error ??= $"espera {phel.treeCooldown} s para repetirlos y deberían ser 60";

        phel.treeCooldown = 1f;

        foreach (EnemyCombat tree in trees)
            tree.health.Kill();

        yield return new WaitForSeconds(0.5f);

        if (boss.CanUse(PhelAI.Trees))
            error ??= "puede repetirlos nada más morir el último";

        yield return new WaitForSeconds(0.7f);

        if (!boss.CanUse(PhelAI.Trees))
            error ??= "no puede repetirlos al acabar la espera";

        FinishBossTest(boss, CasePhelTrees, error, $"4 árboles de 30 de vida y {PhelHalf} de daño");
    }

    private static IEnumerator TestPhelCharge(Boss boss)
    {
        boss.UseAttack(PhelAI.Charge);
        yield return WaitForCharge(boss);

        // Se aparta hacia delante: el arco lo alcanza y la embestida no
        MovePlayer(11.2f, 3f);
        yield return WaitForStop(boss);
        Vector2 stopped = FromCenter(boss.transform.position);
        float dashed = LostHealth;
        yield return new WaitForSeconds(0.3f);
        float early = LostHealth;
        yield return new WaitForSeconds(0.4f);
        float struck = LostHealth;
        string error = null;

        if (Vector2.Distance(stopped, new Vector2(5f, 3f)) > 0.1f)
            error = $"para en {stopped} y debería parar donde estabas, en (5, 3)";
        else if (dashed > 0f || early > 0f)
            error = "daña antes de dar el golpe";
        else if (!Same(struck, PhelDamage))
            error = $"el arco quita {struck:F1} y debería quitar {PhelDamage}";
        else if (BossAntlers.AnyLeft || boss.GetComponent<EnemyCombat>().IsParalyzed)
            error = "actúa como si hubiera chocado";

        yield return new WaitForSeconds(0.4f);
        MovePlayer(-5f, 3f);
        player.currentHp = player.maxHP.Current;
        boss.UseAttack(PhelAI.Charge);
        yield return WaitForCharge(boss);
        MovePlayer(-10.5f, 3f);
        yield return WaitForStop(boss);

        // El golpe ya apunta a la izquierda: a su derecha no llega
        yield return new WaitForSeconds(0.1f);
        MovePlayer(-1f, 3f);
        yield return new WaitForSeconds(0.6f);

        if (LostHealth > 0f)
            error ??= $"detrás de él quita {LostHealth:F1}";

        FinishBossTest(boss, CasePhelCharge, error, $"llega a donde estabas y el arco quita {PhelDamage}, menos por detrás");
    }

    private static IEnumerator TestPhelCrash(Boss boss)
    {
        EnemyCombat combat = boss.GetComponent<EnemyCombat>();
        boss.UseAttack(PhelAI.Charge);
        yield return WaitForCharge(boss);
        yield return WaitForStop(boss);
        float stunned = Time.time;
        float x = FromCenter(boss.transform.position).x;
        string error = null;

        // El palo del muro empieza en 8,5, y la mitad de Phel mide 1,5
        if (Mathf.Abs(x - 7f) > 0.1f)
            error = $"para en x {x:F2} y debería ser 7";
        else if (!BossAntlers.AnyLeft)
            error = "no lanza las astas";
        else if (!combat.IsParalyzed)
            error = "no queda aturdido";

        while (combat.IsParalyzed && Time.time - stunned < 5f)
            yield return null;

        float seconds = Time.time - stunned;

        if (Mathf.Abs(seconds - 3f) > 0.2f)
            error ??= $"queda aturdido {seconds:F1} s y deberían ser 3";

        // Pegado al borde de la sala, sin muros en medio
        yield return null;
        BossAntlers.Clear();
        yield return null;
        MoveBoss(boss, 10f, 6f);
        MovePlayer(20.4f, 6f);
        boss.UseAttack(PhelAI.Charge);
        yield return WaitForCharge(boss);
        yield return WaitForStop(boss);
        yield return null;

        if (!BossAntlers.AnyLeft)
            error ??= "contra el borde no lanza las astas";
        else if (combat.IsParalyzed)
            error ??= "contra el borde queda aturdido";

        FinishBossTest(boss, CasePhelCrash, error, "astas y 3 s aturdido con un muro; solo astas con el borde");
    }

    private static IEnumerator TestPhelSweep(Boss boss)
    {
        string error = boss.CanUse(PhelAI.Sweep) ? "lo usaría con un muro en medio" : null;
        MoveBoss(boss, -4f, 3f);
        MovePlayer(-4f, -5f);

        if (boss.CanUse(PhelAI.Sweep))
            error ??= "lo usaría desde lejos";

        MovePlayer(-4f, -1f);
        player.currentHp = player.maxHP.Current;
        boss.autoAttack = true;
        yield return WaitForAttack(boss);

        if (boss.LastAttack != PhelAI.Sweep)
            error ??= $"contigo cerca elige {boss.LastAttack}";

        while (boss.IsAttacking)
            yield return null;

        if (!Same(LostHealth, PhelDamage))
            error ??= $"quita {LostHealth:F1} y debería quitar {PhelDamage}";

        yield return WaitForAttack(boss);

        if (boss.LastAttack == PhelAI.Sweep)
            error ??= "lo repite, o no vuelve a atacar";

        FinishBossTest(boss, CasePhelSweep, error, $"lo elige de cerca, quita {PhelDamage} y no lo repite");
    }

    private static IEnumerator WaitForAttack(Boss boss)
    {
        float limit = Time.time + 3f;

        while (!boss.IsAttacking && Time.time < limit)
            yield return null;
    }

    private static IEnumerator TestPhelWaves(Boss boss)
    {
        boss.UseAttack(PhelAI.Waves);
        BossWaves waves = null;
        List<float> times = null;
        float arrived = 0f;
        float firstLoss = 0f;
        float limit = Time.time + 20f;

        while (boss.IsAttacking && Time.time < limit)
        {
            if (arrived <= 0f && FromCenter(boss.transform.position).magnitude < 0.05f)
                arrived = Time.time;

            if (waves == null)
            {
                waves = Object.FindFirstObjectByType<BossWaves>();
                times ??= waves != null ? waves.launchTimes : null;
            }

            if (firstLoss <= 0f)
                firstLoss = LostHealth;

            player.currentHp = player.maxHP.Current;
            yield return null;
        }

        string error = null;

        if (times == null || arrived <= 0f)
            error = "no llega al centro o no lanza ondas";
        else if (times.Count < 9 || times.Count > 12)
            error = $"lanza {times.Count} y deberían ser de 9 a 12";
        else if (Mathf.Abs(times[0] - arrived - 2f) > 0.15f)
            error = $"espera {times[0] - arrived:F1} s en el centro y deberían ser 2";
        else if (!Same(firstLoss, PhelDamage))
            error = $"detrás del muro quita {firstLoss:F1} y debería quitar {PhelDamage}";

        for (int i = 1; error == null && i < times.Count; i++)
        {
            float gap = times[i] - times[i - 1];

            if (gap < 0.24f || gap > 1.1f)
                error = $"entre dos ondas pasan {gap:F2} s";
            else if (i >= 2 && times[i] - times[i - 2] < 1.14f)
                error = $"salen tres ondas en {times[i] - times[i - 2]:F2} s: no se pueden esquivar";
        }

        FinishBossTest(boss, CasePhelWaves, error, $"{times?.Count} ondas de {PhelDamage}, a través de los muros");
    }

    private static IEnumerator TestPhelGates(Boss boss)
    {
        EnemyStats stats = boss.Stats;
        string error = null;

        if (!Same(stats.baseHealth, 2000f) || !Same(stats.baseDamage, PhelDamage) || !Same(stats.baseStability, 300f) || !Same(stats.moveSpeed, 6f))
            error = $"tiene {stats.baseHealth} de vida, {stats.baseDamage} de daño, {stats.baseStability} de estabilidad y {stats.moveSpeed} de velocidad";

        for (int gate = 1; gate <= 4; gate++)
        {
            HitBoss(boss, 9999f);
            yield return null;

            // Cada muro en T son dos rectángulos
            if (Map.Obstacles.Count != 8 - (gate * 2))
                error ??= $"tras el umbral {gate} quedan {Map.Obstacles.Count} rectángulos y deberían ser {8 - (gate * 2)}";
            else if (!boss.IsInvulnerable)
                error ??= $"en el umbral {gate} se le puede herir";

            yield return new WaitForSeconds(2.7f);
            RemoveSummoned(boss);
            player.currentHp = player.maxHP.Current;

            if (boss.CanUse(PhelAI.Waves) != gate >= 2)
                error ??= $"tras el umbral {gate}, las ondas están {(gate >= 2 ? "bloqueadas" : "disponibles")}";
            else if (boss.CanUse(PhelAI.Judgment) != gate < 4)
                error ??= $"tras el umbral {gate}, el ataque a toda la sala está {(gate < 4 ? "bloqueado" : "disponible")}";
        }

        FinishBossTest(boss, CasePhelGates, error, "un muro menos en cada umbral, y ninguno al 20 %");
    }

    /*
     * Con las esperas de siempre. Una embestida contra un muro alarga la suya con el aturdimiento.
     */
    private static IEnumerator TestPhelRhythm(Boss boss)
    {
        boss.autoAttack = true;
        EnemyCombat combat = boss.GetComponent<EnemyCombat>();
        string error = null;
        int attacks = 0;
        bool wasAttacking = false;
        float stoppedAt = 0f;
        Vector2 stoppedIn = Vector2.zero;
        float limit = Time.time + 60f;

        while (Time.time < limit)
        {
            player.currentHp = player.maxHP.Current;
            bool resting = attacks > 0 && attacks % 2 == 0;

            if (IsInWall(boss.transform))
                error ??= $"pisa un muro, en {FromCenter(boss.transform.position)}";

            if (!wasAttacking && boss.IsAttacking)
            {
                float seconds = Time.time - stoppedAt;

                if (resting && (seconds < 2.95f || seconds > 5.1f))
                    error ??= $"descansa {seconds:F1} s después de 2 ataques";
                else if (attacks > 0 && !resting && seconds > 1.6f)
                    error ??= $"tarda {seconds:F1} s en encadenar el segundo ataque";

                attacks++;
            }
            else if (!boss.IsAttacking && (wasAttacking || combat.IsParalyzed))
            {
                stoppedAt = Time.time;
                stoppedIn = boss.transform.position;
            }
            else if (!boss.IsAttacking && resting && Vector2.Distance(stoppedIn, boss.transform.position) > 0.05f)
                error ??= "se mueve mientras descansa";

            wasAttacking = boss.IsAttacking;
            yield return null;
        }

        if (attacks < 5)
            error ??= $"solo ataca {attacks} veces en 60 s";

        RemoveSummoned(boss);
        FinishBossTest(boss, CasePhelRhythm, error, $"{attacks} ataques en 60 s, de dos en dos");
    }
}
#endif
