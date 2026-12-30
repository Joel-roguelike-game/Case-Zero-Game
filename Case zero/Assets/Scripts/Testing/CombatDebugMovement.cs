#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * CombatDebugMovement (TEMPORAL)
 *
 * Pruebas de cómo se mueven los enemigos básicos: distancia, fallos y descansos. Solo en el editor.
 */
public static partial class CombatDebug
{
    private const string CaseMovementFight = "Movimiento: pelea";
    private const string CaseSquishyDistance = "Squishy: guarda la distancia y descansa si falla";
    private const string CaseSquishyCorner = "Squishy: acorralado embiste";
    private const string CaseShooterMelee = "Shooter: golpe de cerca y se aleja";
    private const string CaseBruiserMiss = "Bruiser: se queda quieto si falla";

    private static List<MenuTest> CreateMovementTests() => new()
    {
        new MenuTest { name = CaseMovementFight, prepare = PrepareMovementFight,
            help = "3 Squishies, 2 Shooters y 2 Bruisers. Fíjate en si sigue siendo pegar y echarse atrás. Acaba al morir todos." },
        new MenuTest { name = CaseSquishyDistance, prepare = () => PrepareWeapon("Class_Levee", null, TestSquishyDistance),
            help = "Automática (10 s): de cerca se aleja antes de embestir. Si falla recorre 13 y descansa 2 s. Si acierta, se para 0,5 s y se aleja." },
        new MenuTest { name = CaseSquishyCorner, prepare = () => PrepareWeapon("Class_Levee", null, TestSquishyCorner),
            help = "Automática (2 s): en una esquina no puede alejarse, y embiste sin esperar." },
        new MenuTest { name = CaseShooterMelee, prepare = () => PrepareWeapon("Class_Levee", null, TestShooterMelee),
            help = "Automática (3 s): pegado a ti golpea con la mitad de daño, sin disparar, y después se aleja." },
        new MenuTest { name = CaseBruiserMiss, prepare = () => PrepareWeapon("Class_Levee", null, TestBruiserMiss),
            help = "Automática (5 s): si falla el golpe está de 1 a 2,5 s quieto. Si acierta, sigue persiguiendo." }
    };

    private static void PrepareMovementFight()
    {
        PrepareRoom();
        runner.StartCoroutine(TestMovementFight());
    }

    private static IEnumerator TestMovementFight()
    {
        string[] names = { "Squishy", "Bruiser", "Shooter", "Squishy", "Shooter", "Bruiser", "Squishy" };

        for (int i = 0; i < names.Length; i++)
            SpawnAt(names[i], -15f + (5f * i), 7f);

        yield return WaitUntil(() => EnemyCombat.Alive.Count == 0, float.PositiveInfinity);
        PassCase(CaseMovementFight, "todos muertos");
    }

    private static bool IsDashing(GameObject enemy) => enemy.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude > 1f;

    private static float GetPlayerDistance(GameObject enemy) => Vector2.Distance(enemy.transform.position, player.transform.position);

    // Segundos que tarda en moverse, hasta limit
    private static IEnumerator WatchStill(GameObject enemy, float limit, System.Action<float> onMoved)
    {
        Vector3 before = enemy.transform.position;
        float start = Time.time;
        yield return WaitUntil(() => Vector3.Distance(enemy.transform.position, before) > 0.05f, limit);
        onMoved(Time.time - start);
    }

    // =========================
    // SQUISHY
    // =========================

    private static IEnumerator TestSquishyDistance()
    {
        MovePlayer(-8f, 0f);
        RefillPlayer();
        GameObject squishy = SpawnAt("Squishy", -5f, 0f);
        yield return WaitUntil(() => IsDashing(squishy), 3f);
        float distance = GetPlayerDistance(squishy);

        // Cuando se ve la embestida ya ha dado algún paso, de 0,36 cada uno
        string error = distance is < 6.3f or > 8f ? $"embiste desde {distance:F1} y debería ser desde 7" : null;

        // Se aparta al empezar: falla
        Vector3 from = squishy.transform.position;
        MovePlayer(-8f, 9f);
        yield return WaitUntil(() => !IsDashing(squishy), 2f);
        float travelled = Vector2.Distance(from, squishy.transform.position);
        float rest = 0f;
        yield return WatchStill(squishy, 3f, time => rest = time);

        if (LostHealth > 0f)
            error ??= "te da aunque te hayas apartado";
        else if (travelled is < 12f or > 14f)
            error ??= $"recorre {travelled:F1} y deberían ser 13";
        else if (Mathf.Abs(rest - 2f) > 0.15f)
            error ??= $"descansa {rest:F2} s y deberían ser 2";

        // Quieto, para que acierte
        RemoveEnemies();
        MovePlayer(0f, 0f);
        yield return null;
        squishy = SpawnAt("Squishy", 8f, 0f);
        yield return WaitUntil(() => LostHealth > 0f, 3f);
        yield return null;
        float hitDistance = GetPlayerDistance(squishy);
        float hitRest = 0f;
        yield return WatchStill(squishy, 3f, time => hitRest = time);
        yield return new WaitForSeconds(0.8f);
        float fled = GetPlayerDistance(squishy) - hitDistance;

        if (!Same(LostHealth, 7.5f))
            error ??= $"te quita {LostHealth:F1} y deberían ser 7,5";
        else if (Mathf.Abs(hitRest - 0.5f) > 0.15f)
            error ??= $"después de acertar se para {hitRest:F2} s y deberían ser 0,5";
        else if (fled < 2.5f)
            error ??= $"después de acertar solo se aleja {fled:F1}";

        RemoveEnemies();
        RefillPlayer();
        Report(CaseSquishyDistance, error, $"embiste desde {distance:F1}, recorre {travelled:F1} y descansa {rest:F1} s");
    }

    private static IEnumerator TestSquishyCorner()
    {
        MovePlayer(-16.5f, -7.5f);
        RefillPlayer();
        GameObject squishy = SpawnAt("Squishy", -19.1f, -10.1f);
        float start = Time.time;
        yield return WaitUntil(() => IsDashing(squishy) || LostHealth > 0f, 3f);
        float waited = Time.time - start;

        // Solo los 0,5 s del aviso
        string error = waited > 0.8f ? $"tarda {waited:F2} s en embestir y deberían ser 0,5" : null;
        yield return WaitUntil(() => LostHealth > 0f, 1f);

        if (LostHealth <= 0f)
            error ??= "embiste, pero no te da";

        RemoveEnemies();
        RefillPlayer();
        MovePlayer(0f, 0f);
        Report(CaseSquishyCorner, error, $"embiste a los {waited:F2} s");
    }

    // =========================
    // SHOOTER Y BRUISER
    // =========================

    private static IEnumerator TestShooterMelee()
    {
        MovePlayer(0f, 0f);
        RefillPlayer();
        GameObject shooter = SpawnAt("Shooter", 2.5f, 0f);
        yield return WaitUntil(() => LostHealth > 0f, 2f);
        string error = null;

        if (!Same(LostHealth, 5.625f))
            error = $"te quita {LostHealth:F2} y deberían ser 5,625, la mitad que una bala";
        else if (HasProjectile())
            error = "dispara mientras golpea";

        float before = GetPlayerDistance(shooter);
        yield return new WaitForSeconds(1.1f);
        float fled = GetPlayerDistance(shooter) - before;

        if (Mathf.Abs(fled - 6f) > 1f)
            error ??= $"después se aleja {fled:F1} y deberían ser unos 6";

        yield return WaitUntil(HasProjectile, 3f);

        if (!HasProjectile())
            error ??= "después de alejarse no dispara";

        RemoveEnemies();
        RefillPlayer();
        Report(CaseShooterMelee, error, $"5,625 de daño, se aleja {fled:F1} y vuelve a disparar");
    }

    private static IEnumerator TestBruiserMiss()
    {
        MovePlayer(0f, 0f);
        RefillPlayer();
        GameObject bruiser = SpawnAt("Bruiser", 3f, 0f);
        EnemyMeleeAttack melee = bruiser.GetComponent<EnemyMeleeAttack>();
        yield return WaitUntil(() => melee.IsAttacking, 2f);
        MovePlayer(-7f, 0f);
        yield return WaitUntil(() => melee.IsResting, 2f);
        float rest = 0f;
        yield return WatchStill(bruiser, 3f, time => rest = time);
        string error = LostHealth > 0f ? "te da aunque te hayas alejado"
            : rest < 0.85f || rest > 2.65f ? $"está quieto {rest:F2} s y debería ser de 1 a 2,5" : null;

        yield return WaitUntil(() => LostHealth > 0f, 4f);

        if (LostHealth <= 0f)
            error ??= "no vuelve a golpearte";
        else if (melee.IsResting)
            error ??= "descansa aunque ha acertado";

        RemoveEnemies();
        RefillPlayer();
        MovePlayer(0f, 0f);
        Report(CaseBruiserMiss, error, $"{rest:F1} s quieto al fallar, y nada al acertar");
    }
}
#endif
