#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/*
 * CombatDebugKamikaze (TEMPORAL)
 *
 * Pruebas del Kamikaze, solo en el editor.
 */
public static partial class CombatDebug
{
    private const string CaseKamikazeFight = "Kamikaze: pelea";
    private const string CaseKamikazeCycle = "Kamikaze: fases y explosión";
    private const string CaseKamikazeKill = "Kamikaze: matarlo antes y en rojo";
    private const string CaseKamikazeWall = "Kamikaze: los muros tapan la explosión";

    private static List<MenuTest> CreateKamikazeTests() => new()
    {
        new MenuTest { name = CaseKamikazeFight, prepare = PrepareKamikazeFight,
            help = "2 Kamikazes, 2 Bruisers y un Shooter. Prueba a matarlo en rojo entre los demás. Acaba al morir todos." },
        new MenuTest { name = CaseKamikazeCycle, prepare = () => PrepareWeapon("Class_Levee", null, TestKamikazeCycle),
            help = "Automática (5 s): espera 1 s, huye 2 s, corre y explota. Te quita 30, y 250 a un enemigo." },
        new MenuTest { name = CaseKamikazeKill, prepare = () => PrepareWeapon("Class_Levee", null, TestKamikazeKill),
            help = "Automática (5 s): si muere antes de ponerse rojo no explota. En rojo, sí, y a nivel 5 hace más daño a los enemigos." },
        new MenuTest { name = CaseKamikazeWall, prepare = () => PrepareMap(TestKamikazeWall),
            help = "Automática (2 s): con un muro en medio la explosión no te daña. Sin él, sí." }
    };

    private static void PrepareKamikazeFight()
    {
        PrepareRoom();
        runner.StartCoroutine(TestKamikazeFight());
    }

    private static IEnumerator TestKamikazeFight()
    {
        SpawnAt("Kamikaze", -14f, 6f);
        SpawnAt("Kamikaze", 14f, 6f);
        SpawnAt("Bruiser", -12f, -6f);
        SpawnAt("Bruiser", 12f, -6f);
        SpawnAt("Shooter", 0f, 8f);
        yield return null;

        while (EnemyCombat.Alive.Count > 0)
            yield return null;

        PassCase(CaseKamikazeFight, "todos muertos");
    }

    private static float[] GetHits(EnemyCombat enemy) => weaponHits.Where(hit => hit.target == enemy).Select(hit => hit.damage).ToArray();

    private static IEnumerator WaitPhase(EnemyKamikazeAI kamikaze, EnemyKamikazeAI.Phase phase, float limit)
    {
        float end = Time.time + limit;

        while (kamikaze.Current != phase && Time.time < end)
            yield return null;
    }

    private static IEnumerator TestKamikazeCycle()
    {
        MovePlayer(-6f, 0f);
        EnemyCombat target = SpawnMeleeTargets(Vector2.up * 2.5f)[0];
        EnemyKamikazeAI kamikaze = SpawnAt("Kamikaze", 1f, 0f).GetComponent<EnemyKamikazeAI>();
        int kills = RunManager.Instance.Kills;
        string error = null;

        yield return WaitPhase(kamikaze, EnemyKamikazeAI.Phase.Wait, 1f);
        float start = Time.time;
        float x = kamikaze.transform.position.x;
        yield return WaitPhase(kamikaze, EnemyKamikazeAI.Phase.Flee, 2f);

        if (Mathf.Abs(Time.time - start - 1f) > 0.15f || Mathf.Abs(kamikaze.transform.position.x - x) > 0.1f)
            error = $"espera {Time.time - start:F2} s y se mueve {kamikaze.transform.position.x - x:F1}";

        start = Time.time;
        yield return WaitPhase(kamikaze, EnemyKamikazeAI.Phase.Run, 3f);
        float fled = kamikaze.transform.position.x - x;

        if (Mathf.Abs(Time.time - start - 2f) > 0.15f || Mathf.Abs(fled - 4f) > 0.4f)
            error ??= $"huye {Time.time - start:F2} s y se aleja {fled:F1}. Deberían ser 2 y 4";

        if (LostHealth > 0f || weaponHits.Count > 0)
            error ??= "hace daño antes de explotar";

        yield return WaitPhase(kamikaze, EnemyKamikazeAI.Phase.Lit, 2f);
        yield return new WaitForSeconds(0.4f);
        float[] hits = GetHits(target);

        if (!Same(LostHealth, 30f))
            error ??= $"te quita {LostHealth:F1} y deberían ser 30";
        else if (hits.Length != 1 || !Same(hits[0], 250f))
            error ??= $"el otro enemigo recibe [{string.Join(", ", hits)}] y debería ser 250";
        else if (!kamikaze.GetComponent<EnemyHealth>().isDead || RunManager.Instance.Kills != kills)
            error ??= "no muere al explotar, o cuenta como baja tuya";

        RemoveEnemies();
        MovePlayer(0f, 0f);
        Report(CaseKamikazeCycle, error, "1 s quieto, 2 s huyendo, 30 a ti y 250 a un enemigo");
    }

    private static IEnumerator TestKamikazeKill()
    {
        MovePlayer(-6f, 0f);
        EnemyCombat target = SpawnMeleeTargets(Vector2.right * 10f)[0];
        EnemyKamikazeAI kamikaze = SpawnAt("Kamikaze", 1f, 0f).GetComponent<EnemyKamikazeAI>();
        yield return WaitPhase(kamikaze, EnemyKamikazeAI.Phase.Flee, 3f);
        PlayerAttack.HitDirect(player, kamikaze.GetComponent<EnemyCombat>(), 99999f);
        yield return new WaitForSeconds(0.5f);
        string error = GetHits(target).Length > 0 ? "explota al matarlo antes de ponerse rojo" : null;

        kamikaze = SpawnAt("Kamikaze", 1f, 0f).GetComponent<EnemyKamikazeAI>();
        kamikaze.GetComponent<EnemyStats>().InitializeFromLevel(5);
        yield return WaitPhase(kamikaze, EnemyKamikazeAI.Phase.Run, 5f);
        target.transform.position = kamikaze.transform.position + (Vector3.right * 2f);
        Physics2D.SyncTransforms();
        weaponHits.Clear();
        PlayerAttack.HitDirect(player, kamikaze.GetComponent<EnemyCombat>(), 99999f);
        yield return new WaitForSeconds(0.5f);

        // Cuatro niveles a x1,375
        float expected = 250f * Mathf.Pow(1.375f, 4f);
        float[] hits = GetHits(target);

        if (hits.Length != 1 || !Near(hits[0], expected))
            error ??= $"en rojo, el otro enemigo recibe [{string.Join(", ", hits)}] y debería ser {expected:F1}";
        else if (LostHealth > 0f)
            error ??= "te daña desde lejos";

        RemoveEnemies();
        MovePlayer(0f, 0f);
        Report(CaseKamikazeKill, error, $"antes de ponerse rojo, nada; en rojo, {expected:F0} a nivel 5");
    }

    private static IEnumerator TestKamikazeWall()
    {
        ResetPlayerForWall();
        MovePlayer(11.6f, 1.2f);
        yield return ExplodeAt(14f, 1.2f);
        string error = LostHealth > 0f ? "la explosión te daña a través del muro" : null;

        Map.Apply(null);
        yield return ExplodeAt(14f, 1.2f);

        if (LostHealth <= 0f)
            error ??= "sin muro tampoco te daña";

        RemoveEnemies();
        MovePlayer(0f, 0f);
        Report(CaseKamikazeWall, error, "el muro la tapa, y sin él te da");
    }

    private static IEnumerator ExplodeAt(float x, float y)
    {
        GameObject kamikaze = SpawnAt("Kamikaze", x, y, true);
        EnemyExplosion.Create(kamikaze.GetComponent<EnemyCombat>(), 4f, 0.2f, 10f, 0f);
        yield return new WaitForSeconds(0.4f);
    }
}
#endif
