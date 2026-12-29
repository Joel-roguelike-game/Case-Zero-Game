#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugFallen (TEMPORAL)
 *
 * Pruebas de los enemigos propios de los Ángeles Caídos, solo en el editor.
 */
public static partial class CombatDebug
{
    private const string CaseGladiatorFight = "Gladiator: pelea";
    private const string CaseGladiator = "Gladiator: estocada, descanso y disparo";
    private const string CaseGuardianFight = "Guardian: pelea";
    private const string CaseGuardian = "Guardian: barrera y estocada";
    private const string CaseDivinityFight = "Divinity: pelea";
    private const string CaseDivinity = "Divinity: oleadas de cuchillas";
    private const string CaseFallenGroups = "Obsesión: grupos con enemigos de la facción";

    private static List<MenuTest> CreateFallenTests() => new()
    {
        new MenuTest { name = CaseGladiatorFight, prepare = () => PrepareFallenFight(CaseGladiatorFight, "FallenGladiator", "FallenGladiator", "FallenGladiator", "Shooter"),
            help = "3 Gladiators (dorados) y un Shooter. Nunca cargan más de 2 a la vez. Aléjate para ver el disparo. Acaba al morir todos." },
        new MenuTest { name = CaseGladiator, prepare = () => PrepareWeapon("Class_Levee", null, TestGladiator),
            help = "Automática (6 s): te atraviesa y queda 2 detrás, descansa cerca, y otro lejano dispara 3 balas." },
        new MenuTest { name = CaseGuardianFight, prepare = () => PrepareFallenFight(CaseGuardianFight, "FallenGuardian", "Shooter", "Shooter", "Bruiser"),
            help = "Un Guardian (azul, grande), 2 Shooters y un Bruiser. Va muy rápido hasta uno, sin decir a cuál. Ataca la barrera de frente y después por detrás. Acaba al morir todos." },
        new MenuTest { name = CaseGuardian, prepare = () => PrepareWeapon("Class_Levee", null, TestGuardian),
            help = "Automática (4 s): protege a un Squishy. De frente nadie recibe daño y te responde; por detrás, sí." },
        new MenuTest { name = CaseDivinityFight, prepare = () => PrepareFallenFight(CaseDivinityFight, "FallenDivinity", "Bruiser", "Bruiser"),
            help = "Una Divinity (blanca, pequeña) y 2 Bruisers. Acércate para ver su golpe en círculo. Acaba al morir todos." },
        new MenuTest { name = CaseDivinity, prepare = () => PrepareWeapon("Class_Levee", null, TestDivinity),
            help = "Automática (7 s): 5 oleadas de 8 cuchillas, 3 o 4 hacia ti. Aturdida, no invoca más." },
        new MenuTest { name = CaseFallenGroups, prepare = PrepareFallenGroups,
            help = "Automática: sortea grupos con Obsesión de 0 a 3. Gladiator desde la I, Guardian desde la II y Divinity con la III." }
    };

    private static void PrepareFallenFight(string test, params string[] names)
    {
        PrepareRoom();
        runner.StartCoroutine(TestFallenFight(test, names));
    }

    private static IEnumerator TestFallenFight(string test, string[] names)
    {
        for (int i = 0; i < names.Length; i++)
            SpawnAt(names[i], -9f + (6f * i), 7f);

        yield return null;

        while (EnemyCombat.Alive.Count > 0)
            yield return null;

        PassCase(test, "todos muertos");
    }

    private static IEnumerator WaitUntil(System.Func<bool> condition, float limit)
    {
        float end = Time.time + limit;

        while (!condition() && Time.time < end)
            yield return null;
    }

    // =========================
    // GLADIATOR
    // =========================

    private static IEnumerator TestGladiator()
    {
        MovePlayer(0f, 0f);
        RefillPlayer();
        EnemyGladiatorAI gladiator = SpawnAt("FallenGladiator", 7f, 0f).GetComponent<EnemyGladiatorAI>();
        float start = Time.time;
        yield return WaitUntil(() => gladiator.IsLunging, 2f);
        float charged = Time.time - start;
        string error = charged is < 0.55f or > 0.75f ? $"carga {charged:F2} s y deberían ser 0,6" : null;

        yield return WaitUntil(() => !gladiator.IsLunging, 1f);
        float halves = RoomMap.GetHalf(gladiator.transform) + player.GetComponent<Collider2D>().bounds.extents.x;
        float behind = player.transform.position.x - gladiator.transform.position.x - halves;

        if (Mathf.Abs(behind - 2f) > 0.5f)
            error ??= $"queda a {behind:F1} por detrás y deberían ser 2";
        else if (!Same(LostHealth, 10f))
            error ??= $"te quita {LostHealth:F1} y deberían ser 10";

        yield return new WaitForSeconds(1.3f);
        float distance = Vector2.Distance(gladiator.transform.position, player.transform.position);

        if (distance > 5.2f || gladiator.IsLunging)
            error ??= $"descansa a {distance:F1} y debería ser a 5 como mucho";

        RemoveEnemies();
        MovePlayer(-9f, 0f);
        yield return null;
        SpawnAt("FallenGladiator", 9f, 0f);
        yield return WaitUntil(() => Object.FindFirstObjectByType<EnemyProjectile>() != null, 2f);
        int bullets = Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None).Length;

        if (bullets != 3)
            error ??= $"de lejos dispara {bullets} balas y deberían ser 3";

        RemoveEnemies();
        MovePlayer(0f, 0f);
        Report(CaseGladiator, error, "0,6 s de carga, 10 de daño, 2 detrás de ti y 3 balas de lejos");
    }

    // =========================
    // GUARDIAN
    // =========================

    private static IEnumerator TestGuardian()
    {
        MovePlayer(-8f, 0f);
        RefillPlayer();
        EnemyCombat ally = SpawnMeleeTargets(Vector2.right * 12f)[0];
        EnemyCombat enemy = SpawnAt("FallenGuardian", 6f, 6f).GetComponent<EnemyCombat>();
        EnemyGuardianAI guardian = enemy.GetComponent<EnemyGuardianAI>();
        Vector2 before = enemy.transform.position;
        float fastest = 0f;
        float limit = Time.time + 2f;

        while (!guardian.IsProtecting && Time.time < limit)
        {
            yield return null;
            fastest = Mathf.Max(fastest, Vector2.Distance(before, enemy.transform.position) / Time.deltaTime);
            before = enemy.transform.position;
        }

        string error = guardian.IsProtecting ? null : "no protege a nadie";

        // Teletransportarse sería cientos de unidades por segundo
        if (fastest is < 25f or > 40f)
            error ??= $"va a {fastest:F0} de velocidad y deberían ser 35";

        // 0,5 del Squishy, 1,25 suyo y 0,5 de hueco
        Vector2 expected = InRoom(1.75f, 0f);

        if (Vector2.Distance(guardian.transform.position, expected) > 0.3f)
            error ??= "no se pone justo delante de su protegido";

        PlayerAttack.HitDirect(player, ally, 5f);
        PlayerAttack.HitDirect(player, enemy, 5f);

        if (weaponHits.Count > 0)
            error ??= "la barrera deja pasar daño de frente";

        if (!EnemyGuardianAI.TryBlockShot(player.transform.position, Vector2.right, 30f, out _, out float at) || Mathf.Abs(at - 7.25f) > 0.4f)
            error ??= $"una bala debería pararse a 7,25 y se para a {at:F2}";

        MovePlayer(9f, 0f);
        PlayerAttack.HitDirect(player, enemy, 5f);

        if (weaponHits.Count != 1)
            error ??= "por detrás no recibe daño";

        MovePlayer(-8f, 0f);
        yield return new WaitForSeconds(0.4f);

        if (LostHealth > 0f)
            error ??= "responde sin que lo ataques con un arma";

        PlayerAttack.HitWithWeapon(player, enemy, AttackType.Ranged);
        yield return new WaitForSeconds(0.5f);

        if (!Same(LostHealth, 20f))
            error ??= $"su respuesta te quita {LostHealth:F1} y deberían ser 20";

        yield return new WaitForSeconds(1.5f);

        if (guardian.IsProtecting)
            error ??= "sigue protegiendo después de 2 s";

        RemoveEnemies();
        MovePlayer(0f, 0f);
        Report(CaseGuardian, error, "llega a 35 de velocidad; de frente, nada; por detrás, sí, y responde con 20 de daño");
    }

    // =========================
    // DIVINITY
    // =========================

    private static IEnumerator TestDivinity()
    {
        MovePlayer(-8f, 0f);
        SpawnAt("FallenDivinity", 0f, 0f);
        HashSet<BossVolley> seen = new();
        string error = null;
        float end = Time.time + 4f;

        while (Time.time < end)
        {
            player.currentHp = player.maxHP.Current;
            error = CheckNewVolleys(seen, error);
            yield return null;
        }

        if (seen.Count != 5)
            error ??= $"invoca {seen.Count} oleadas y deberían ser 5";

        RemoveEnemies();
        BossVolley.Clear();
        yield return null;
        EnemyCombat divinity = SpawnAt("FallenDivinity", 0f, 0f).GetComponent<EnemyCombat>();
        yield return WaitUntil(() => Object.FindFirstObjectByType<BossVolley>() != null, 2f);
        divinity.Paralyze(3f);
        yield return null;
        BossVolley.Clear();
        yield return new WaitForSeconds(1f);

        if (Object.FindFirstObjectByType<BossVolley>() != null)
            error ??= "sigue invocando aturdida";

        RemoveEnemies();
        BossVolley.Clear();
        RefillPlayer();
        MovePlayer(0f, 0f);
        Report(CaseDivinity, error, "5 oleadas de 8, con 3 o 4 hacia ti, y aturdida se cortan");
    }

    private static string CheckNewVolleys(HashSet<BossVolley> seen, string error)
    {
        foreach (BossVolley volley in Object.FindObjectsByType<BossVolley>(FindObjectsSortMode.None))
        {
            if (!seen.Add(volley))
                continue;

            int aimed = 0;

            // El jugador está justo a la izquierda. Medio grado de margen
            foreach (Transform blade in volley.transform)
                if (Vector2.Angle(blade.right, Vector2.left) < 25.5f)
                    aimed++;

            if (volley.transform.childCount != 8)
                error ??= $"una oleada tiene {volley.transform.childCount} cuchillas y deberían ser 8";
            else if (aimed is < 3 or > 5)
                error ??= $"{aimed} cuchillas van hacia ti y deberían ser 3 o 4";
        }

        return error;
    }

    // =========================
    // GRUPOS
    // =========================

    private static void PrepareFallenGroups()
    {
        PrepareRoom();
        RunManager run = RunManager.Instance;
        (string name, int obsession)[] expected = { ("FallenGladiator", 1), ("FallenGuardian", 2), ("FallenDivinity", 3) };
        string error = null;

        for (int obsession = 0; obsession <= 3; obsession++)
        {
            run.SetObsession(obsession);
            HashSet<string> found = new();

            for (int size = 2; size <= 13; size++)
                for (int i = 0; i < 500; i++)
                {
                    List<GameObject> group = SOEnemyGroups.Current.Pick(size);
                    found.UnionWith(group.Select(prefab => prefab.name));

                    if (GetSize(group) != size)
                        error ??= $"un grupo de {size} cuenta como {GetSize(group)}";

                    if (group.Count(prefab => prefab.name == "FallenDivinity") > 1)
                        error ??= "salen dos Divinity en la misma oleada";
                }

            foreach ((string name, int first) in expected)
                if (found.Contains(name) != obsession >= first)
                    error ??= $"con Obsesión {obsession}, {name} {(found.Contains(name) ? "sale" : "no sale")}";
        }

        run.SetObsession(0);
        Report(CaseFallenGroups, error, "cada uno desde su nivel, y una Divinity por oleada como mucho");
    }
}
#endif
