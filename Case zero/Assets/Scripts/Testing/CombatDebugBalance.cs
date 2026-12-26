#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/*
 * CombatDebugBalance (TEMPORAL)
 *
 * Pruebas del aturdimiento de los enemigos (rotura y parry), de la pasiva de Xeno y del
 * borde rojo con poca vida, solo en el editor.
 */
public static partial class CombatDebug
{
    private const string CaseBreakStun = "romper la estabilidad aturde 2 s";
    private const string CaseParryStun = "un parry aturde 1 s";
    private const string CaseBaseDamage = "daño base de los enemigos";
    private const string CaseXeno = "vida y pasiva de Xeno";
    private const string CaseLowHealth = "borde rojo con poca vida";

    private static List<MenuTest> CreateStunTests() => new()
    {
        new MenuTest { name = CaseBreakStun, prepare = () => PrepareWeapon("Class_Levee", null, TestBreakStun),
            help = "Automática (4 s): el Bruiser pierde el golpe que preparaba, se queda quieto 2 s y vuelve a andar." },
        new MenuTest { name = CaseParryStun, prepare = () => PrepareWeapon("Class_Levee", null, TestParryStun),
            help = "Automática (3 s): tras el parry, el Bruiser se queda quieto 1 s y vuelve a andar." },
        new MenuTest { name = CaseBaseDamage, prepare = PrepareBaseDamage,
            help = "Automática: los 6 tipos hacen la mitad de daño que antes, y Nhoi, 15." }
    };

    private static MenuTest CreateXenoTest() => new MenuTest { name = CaseXeno,
        prepare = () => PrepareWeapon("Class_Xeno", null, TestXeno),
        help = "Automática: 120 de vida, y un 5, 10 o 15 % de ella como daño según la que le quede." };

    private static MenuTest CreateLowHealthTest() => new MenuTest { name = CaseLowHealth,
        prepare = () => PrepareWeapon("Class_Levee", null, TestLowHealth),
        help = "Automática (6 s): la vida baja poco a poco. Mira si el borde rojo se nota bien y no molesta." };

    // =========================
    // ATURDIMIENTO
    // =========================

    private static EnemyCombat SpawnLiveBruiser(Vector2 offset)
    {
        GameObject enemy = SpawnEnemy("Bruiser");
        enemy.transform.position = player.transform.position + (Vector3)offset;
        EnemyStats stats = enemy.GetComponent<EnemyStats>();
        stats.baseHealth = 100000f;
        stats.currentHealth = stats.baseHealth;
        return enemy.GetComponent<EnemyCombat>();
    }

    private static IEnumerator TestBreakStun()
    {
        EnemyCombat enemy = SpawnLiveBruiser(Vector2.right * 3f);
        EnemyMeleeAttack melee = enemy.GetComponent<EnemyMeleeAttack>();
        float limit = Time.time + 3f;

        while (!melee.IsAttacking && Time.time < limit)
            yield return null;

        bool wasAttacking = melee.IsAttacking;
        float health = player.currentHp;
        enemy.GetComponent<EnemyStats>().currentStability = 1f;
        PlayerAttack.HitWithWeapon(player, enemy, AttackType.Melee);
        string error = null;

        if (!wasAttacking)
            error = "el Bruiser no llega a atacar";
        else if (melee.IsAttacking || !enemy.IsParalyzed)
            error = "no pierde el ataque al romperse la estabilidad";

        yield return CheckStunTime(enemy, 2f, health, error, CaseBreakStun);
    }

    private static IEnumerator TestParryStun()
    {
        EnemyCombat enemy = SpawnLiveBruiser(Vector2.right * 5f);
        yield return null;
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        float before = player.currentHp;
        health.StartParryInvulnerability(0.3f);
        health.TakeDamage(10f, enemy);
        string error = enemy.IsParalyzed && enemy.IsParryAffected ? null : "el parry no lo aturde, o no lo marca";
        yield return CheckStunTime(enemy, 1f, before, error, CaseParryStun);
    }

    /*
     * Aparta al jugador para que el enemigo tenga que andar, y mira que esté quieto justo ese
     * tiempo.
     */
    private static IEnumerator CheckStunTime(EnemyCombat enemy, float seconds, float health, string error, string scenario)
    {
        player.transform.position += Vector3.left * 5f;
        Vector2 start = enemy.transform.position;
        yield return new WaitForSeconds(seconds - 0.1f);
        float moved = Vector2.Distance(start, enemy.transform.position);
        bool stillStunned = enemy.IsParalyzed;
        yield return new WaitForSeconds(0.6f);
        float movedAfter = Vector2.Distance(start, enemy.transform.position);

        if (moved > 0.01f || !stillStunned)
            error ??= $"se mueve {moved:F2} o se recupera antes de {seconds} s";
        else if (enemy.IsParalyzed || movedAfter < 0.1f)
            error ??= $"no vuelve a moverse pasados {seconds} s";
        else if (!Same(player.currentHp, health))
            error ??= $"el jugador pierde {health - player.currentHp:F1} de vida";

        RemoveEnemies();
        Report(scenario, error, $"quieto {seconds} s, sin hacer daño, y después sigue");
    }

    // =========================
    // NÚMEROS
    // =========================

    private static void PrepareBaseDamage()
    {
        PrepareRoom();
        Dictionary<string, float> expected = new()
        {
            ["Squishy"] = 5f, ["Bruiser"] = 5f, ["Shooter"] = 7.5f, ["Trapper"] = 6f, ["Necromancer"] = 2f, ["Abomination"] = 12.5f
        };
        string error = null;

        foreach (KeyValuePair<string, float> enemy in expected)
        {
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}{enemy.Key}.prefab");
            float damage = prefab.GetComponent<EnemyStats>().baseDamage;

            if (!Same(damage, enemy.Value))
                error ??= $"{enemy.Key} hace {damage:F1} y debería hacer {enemy.Value:F1}";
        }

        float boss = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(NhoiPath).GetComponent<EnemyStats>().baseDamage;

        if (!Same(boss, BossBody))
            error ??= $"Nhoi hace {boss:F1} y debería hacer {BossBody:F1}";

        Report(CaseBaseDamage, error, "los 6 tipos y Nhoi, a nivel 1");
    }

    private static IEnumerator TestXeno()
    {
        (float health, float damage)[] expected = { (1f, 11f), (0.5f, 17f), (0.2f, 23f) };
        string error = Same(player.maxHP.Current, 120f) ? null : $"tiene {player.maxHP.Current:F0} de vida y deberían ser 120";

        foreach (var (health, damage) in expected)
        {
            SetHealthPart(health);
            yield return null;
            yield return null;

            if (!Same(player.caCDmg.Current, damage) || !Same(player.distDmg.Current, damage))
                error ??= $"con el {health * 100f:F0} % de la vida hace {player.caCDmg.Current:F1} y {player.distDmg.Current:F1}, y deberían ser {damage:F0}";
        }

        SetHealthPart(1f);
        Report(CaseXeno, error, "120 de vida, y 11, 17 y 23 de daño a nivel 1");
    }

    private static IEnumerator TestLowHealth()
    {
        Image border = Object.FindFirstObjectByType<PlayerHUD>().transform.Find("LowHealth").GetComponent<Image>();
        SetHealthPart(1f);
        yield return null;
        yield return null;
        string error = border.enabled ? "se ve con la vida llena" : null;
        float last = 0f;

        for (float health = 0.9f; health > 0.05f; health -= 0.1f)
        {
            SetHealthPart(health);
            yield return new WaitForSeconds(0.6f);

            if (!border.enabled || border.color.a <= last)
                error ??= $"con el {health * 100f:F0} % de la vida no es más intenso que antes";

            last = border.color.a;
        }

        if (last < 0.6f)
            error ??= $"con un 10 % de vida apenas se ve: {last:F2}";

        SetHealthPart(1f);
        Report(CaseLowHealth, error, "invisible con la vida llena, y crece hasta el final");
    }
}
#endif
