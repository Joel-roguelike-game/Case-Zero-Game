#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugDanger (TEMPORAL)
 *
 * Pruebas del Peligro: elegirlo en el tablón, lo que cambia en los enemigos, el conocimiento y las
 * medallas. PrepareRoom deja siempre el Peligro I, que es el juego normal.
 */
public static partial class CombatDebug
{
    private const string CaseDangerBoard = "Peligro: elegirlo en el tablón";
    private const string CaseDangerStats = "Peligro: enemigos en cada nivel";
    private const string CaseDangerProjectiles = "Peligro: velocidad de los proyectiles";
    private const string CaseDangerKnowledge = "Peligro: conocimiento";
    private const string CaseDangerMedals = "Peligro: medallas y guardado";
    private const string CaseDangerEnd = "Peligro: ganar una medalla";
    private const string CaseDangerFight = "Peligro V: sala de combate";
    private const string CaseDangerBoss = "Peligro V: Nhoi";

    private static List<MenuTest> CreateDangerTests() => new()
    {
        new MenuTest { name = CaseDangerBoard, prepare = PrepareDangerBoard,
            help = "Prueba una puerta: no deja pasar. Usa el tablón, mira las 5 tarjetas y elige. Después abre la pausa y cruza una puerta." },
        new MenuTest { name = CaseDangerStats, prepare = PrepareDangerStats,
            help = "Automática: vida, daño, velocidad y tiempos de ataque de un Shooter y de Nhoi con los 5 Peligros." },
        new MenuTest { name = CaseDangerProjectiles, prepare = PrepareDangerProjectiles,
            help = "Automática (3 s): mide cuánto vuela una bala con cada Peligro." },
        new MenuTest { name = CaseDangerKnowledge, prepare = PrepareDangerKnowledge,
            help = "Automática: el mismo oro con cada Peligro, y el V con Aleatoria." },
        new MenuTest { name = CaseDangerMedals, prepare = PrepareDangerMedals,
            help = "Automática: usa un archivo de prueba aparte, no los tuyos." },
        new MenuTest { name = CaseDangerEnd, prepare = PrepareDangerEnd,
            help = "Termina la run en la puerta: ganas la medalla del Peligro más alto que tengas abierto. SE GUARDA en tu archivo. F1, Siguiente medalla, la cambia." },
        new MenuTest { name = CaseDangerFight, prepare = PrepareDangerFight,
            help = "Un combate del piso 5 con nivel 15 y 4 objetos. Acaba al completarlo. F1 permite rellenar la vida." },
        new MenuTest { name = CaseDangerBoss, prepare = PrepareDangerBoss,
            help = "Nhoi en el piso 2 con el doble de vida, un 70 % más de daño y todo más rápido. Acaba al derrotarlo." }
    };

    // =========================
    // ELEGIRLO
    // =========================

    private static void PrepareDangerBoard()
    {
        PrepareRoom();
        RunManager.Instance.SetDanger(0);
        StartRoom("Room_Start", true);
        runner.StartCoroutine(TestDangerBoard());
    }

    private static IEnumerator TestDangerBoard()
    {
        RunManager run = RunManager.Instance;

        while (!run.IsChangingRoom)
            yield return null;

        if (run.Danger == 0)
            Fail($"{CaseDangerBoard}: se puede salir sin elegirlo");
        else
            PassCase(CaseDangerBoard, $"sale de la sala inicial con {DangerInfo.GetTitle(run.Danger)}");
    }

    // =========================
    // ENEMIGOS
    // =========================

    private static void PrepareDangerStats()
    {
        PrepareRoom();

        // Los números de Joel, escritos otra vez: así un error al copiarlos se ve
        float[] health = { 1f, 1.2f, 1.5f, 1.75f, 2f };
        float[] damage = { 1f, 1.15f, 1.3f, 1.5f, 1.7f };
        float[] speed = { 1f, 1f, 1.15f, 1.25f, 1.35f };
        float[] attack = { 1f, 1f, 1f, 1f, 1.25f };
        string error = null;
        EnemyValues[] first = null;

        for (int i = 0; i < DangerInfo.Max; i++)
        {
            RunManager.Instance.SetDanger(i + 1);
            EnemyValues[] now = { ReadShooter(), ReadNhoi() };
            first ??= now;

            for (int j = 0; j < now.Length; j++)
            {
                string who = $"{(j == 0 ? "Shooter" : "Nhoi")} con Peligro {i + 1}";

                // La vida se redondea
                if (Mathf.Abs(now[j].health - (first[j].health * health[i])) > 1f)
                    error ??= $"{who} tiene {now[j].health:F0} de vida";
                else if (!Same(now[j].damage, first[j].damage * damage[i]))
                    error ??= $"{who} hace {now[j].damage:F1} de daño";
                else if (!Same(now[j].speed, first[j].speed * speed[i]))
                    error ??= $"{who} se mueve a {now[j].speed:F2}";
                else if (Mathf.Abs(now[j].wait - (first[j].wait / attack[i])) > 0.01f || Mathf.Abs(now[j].warning - (first[j].warning / attack[i])) > 0.01f)
                    error ??= $"{who} espera {now[j].wait:F2} s y avisa {now[j].warning:F2} s";
            }
        }

        RunManager.Instance.SetDanger(1);
        RemoveEnemies();
        Report(CaseDangerStats, error, "vida, daño, velocidad y ataques, bien en los 5");
    }

    private struct EnemyValues
    {
        public float health;
        public float damage;
        public float speed;
        public float wait;
        public float warning;
    }

    private static EnemyValues ReadShooter()
    {
        GameObject enemy = SpawnEnemy("Shooter");
        EnemyShooterAI shooter = enemy.GetComponent<EnemyShooterAI>();
        return ReadValues(enemy, shooter.shootCooldown, shooter.warningTime);
    }

    private static EnemyValues ReadNhoi()
    {
        GameObject enemy = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(NhoiPath), player.transform.position + (Vector3.right * 8f), Quaternion.identity);
        NhoiAI nhoi = enemy.GetComponent<NhoiAI>();
        return ReadValues(enemy, nhoi.attackInterval, nhoi.cageCharge);
    }

    // Todo se calcula en Awake: se puede quitar en el mismo frame, antes de que actúe
    private static EnemyValues ReadValues(GameObject enemy, float wait, float warning)
    {
        EnemyStats stats = enemy.GetComponent<EnemyStats>();
        EnemyValues values = new() { health = stats.baseHealth, damage = stats.baseDamage, speed = stats.CurrentSpeed, wait = wait, warning = warning };
        enemy.SetActive(false);
        Object.Destroy(enemy);
        return values;
    }

    private static void PrepareDangerProjectiles()
    {
        PrepareRoom();
        runner.StartCoroutine(TestDangerProjectiles());
    }

    private static IEnumerator TestDangerProjectiles()
    {
        float[] expected = { 1f, 1f, 1f, 1.3f, 1.5f };
        string error = null;

        for (int i = 0; i < DangerInfo.Max; i++)
        {
            RunManager.Instance.SetDanger(i + 1);
            GameObject shooter = SpawnStillEnemy("Shooter");
            yield return null;
            EnemyProjectile bullet = ShootAtPlayer(shooter);
            yield return null;
            Vector2 start = bullet.transform.position;
            float elapsed = 0f;

            while (elapsed < 0.2f)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            float speed = bullet == null ? 0f : Vector2.Distance(start, bullet.transform.position) / elapsed;

            if (bullet == null || Mathf.Abs(speed - (bullet.speed * expected[i])) > 0.2f)
                error ??= $"con Peligro {i + 1} vuela a {speed:F1}";

            RemoveEnemies();
            RefillPlayer();
            yield return null;
        }

        RunManager.Instance.SetDanger(1);
        Report(CaseDangerProjectiles, error, "un 30 % más con el IV y un 50 % con el V");
    }

    // =========================
    // CONOCIMIENTO Y MEDALLAS
    // =========================

    private static void PrepareDangerKnowledge()
    {
        PrepareRoom();
        RunManager run = RunManager.Instance;
        int[] expected = { 10, 12, 15, 17, 20 };
        string error = null;
        int gold = player.goldEarned;
        player.goldEarned = 1000;

        for (int i = 0; i < expected.Length; i++)
        {
            run.SetDanger(i + 1);

            if (run.Knowledge != expected[i])
                error ??= $"1000 de oro dan {run.Knowledge} con Peligro {i + 1} y deberían ser {expected[i]}";
        }

        run.ChooseFaction(null);

        if (run.Knowledge != 22)
            error ??= $"con Aleatoria y Peligro V dan {run.Knowledge} y deberían ser 22";

        run.ChooseFaction(Faction.FallenAngels);
        run.SetDanger(1);
        player.goldEarned = gold;
        Report(CaseDangerKnowledge, error, "1000 de oro dan 10, 12, 15, 17 y 20, y 22 con Aleatoria");
    }

    private static void PrepareDangerMedals()
    {
        PrepareRoom();
        const int slot = 0;
        string error = null;
        SaveData data = new();

        if (data.GetMedal("A") != null || DangerInfo.GetUnlocked(null) != 1)
            error ??= "sin medallas debería estar abierto solo el Peligro I";

        for (int danger = 1; danger <= DangerInfo.Max; danger++)
        {
            Medal medal = DangerInfo.GetMedal(danger);

            if (!data.RaiseMedal("A", medal) || data.GetMedal("A") != medal)
                error ??= $"completar el Peligro {danger} no da {medal}";
            else if (DangerInfo.GetUnlocked(medal) != Mathf.Min(danger + 1, DangerInfo.Max))
                error ??= $"con {medal} se abre hasta el Peligro {DangerInfo.GetUnlocked(medal)}";
        }

        if (data.RaiseMedal("A", Medal.Bronze) || data.GetMedal("A") != Medal.Ruby)
            error ??= "un Peligro más bajo quita la medalla mejor";

        if (data.GetMedal("B") != null)
            error ??= "la medalla de un personaje cuenta para otro";

        SaveSystem.Write(slot, data);

        if (!SaveSystem.TryRead(slot, out SaveData read) || read.GetMedal("A") != Medal.Ruby)
            error ??= "la medalla no se guarda";

        // Como los archivos de antes, sin medallas
        File.WriteAllText(SaveSystem.GetPath(slot), "{ \"playTime\": 12.0, \"knowledge\": 3 }");

        if (!SaveSystem.TryRead(slot, out SaveData old) || old.knowledge != 3 || old.GetMedal("A") != null)
            error ??= "un archivo antiguo no se lee bien";

        File.Delete(SaveSystem.GetPath(slot));
        Report(CaseDangerMedals, error, "cada una abre el siguiente, no se pierden, van por personaje y se guardan");
    }

    private static void PrepareDangerEnd()
    {
        PrepareDoorsAt(floorEnds[^1]);

        if (!SaveSystem.HasSlot)
        {
            Fail($"{CaseDangerEnd}: entra desde el menú y elige un archivo");
            return;
        }

        RunManager.Instance.ChooseDanger(DangerInfo.GetUnlocked(Medals.Get(player.pClass)));
        runner.StartCoroutine(TestDangerEnd());
    }

    private static IEnumerator TestDangerEnd()
    {
        Medal expected = DangerInfo.GetMedal(RunManager.Instance.Danger);

        while (GameMenu.Instance.Current != GameMenu.MenuScreen.RunEnd)
            yield return null;

        if (Medals.Get(player.pClass) != expected)
            Fail($"{CaseDangerEnd}: debería tener {expected}");
        else
            PassCase(CaseDangerEnd, $"{player.pClass.DisplayName} tiene {expected}");
    }

    // De ninguna a la de rubí, y otra vez ninguna. Para ver las pantallas sin completar 5 runs
    private static void NextMedal()
    {
        if (!SaveSystem.HasSlot)
        {
            Info("Sin archivo de guardado no hay medallas: entra desde el menú y elige uno");
            return;
        }

        Medal? now = Medals.Get(player.pClass);
        Medal? next = now == null ? Medal.Bronze : now == Medal.Ruby ? null : now + 1;
        SaveSystem.Current.SetMedal(player.pClass.name, next);
        SaveSystem.Write(SaveSystem.CurrentSlot, SaveSystem.Current);
        Info($"{player.pClass.DisplayName}: {(next == null ? "sin medalla" : next.ToString())}, guardado");
    }

    // =========================
    // PELEAS
    // =========================

    private static void PrepareDangerFight()
    {
        PrepareBossFight(5, 15, "Room_Basic", 4, 13);
        RunManager.Instance.PlacePlayerAtEntrance();
        RunManager.Instance.SetDanger(5);
        runner.StartCoroutine(WaitDangerFight(CaseDangerFight));
    }

    private static void PrepareDangerBoss()
    {
        PrepareBossFight(2, 7, "Room_Nhoi");
        RunManager.Instance.SetDanger(5);
        runner.StartCoroutine(WaitDangerFight(CaseDangerBoss));
    }

    private static IEnumerator WaitDangerFight(string test)
    {
        while (!RunManager.Instance.Combat.IsCleared)
            yield return null;

        PassCase(test, $"completada con {player.currentHp:F0} de vida");
    }
}
#endif
