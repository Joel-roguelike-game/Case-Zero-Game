#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * CombatDebugZhex (TEMPORAL)
 *
 * Pruebas de Zhex, solo en el editor. Usa la preparación y las ayudas de
 * CombatDebugWeapons. Los números esperados están escritos aquí, no leídos de los assets.
 */
public static partial class CombatDebug
{
    private const string CaseZhexShot = "Zhex: bala de sangre y semilla";
    private const string CaseZhexDevour = "Zhex: máximo 3 semillas y devorar";
    private const string CaseZhexPlague = "Zhex: plaga al morir";
    private const string CaseZhexRitual = "Zhex: ritual";

    // Rifle con el daño de Zhex: 12 + 125 % de 10. Cada semilla hace el 33 %
    private const float ZhexShot = 24.5f;
    private const float ZhexSeed = 8.085f;

    private static List<MenuTest> CreateZhexTests() => new()
    {
        new MenuTest { name = CaseZhexShot, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexShot),
            help = "Automática (11 s): 6 disparos. El sexto es rojo y planta una semilla, con 8 números negros." },
        new MenuTest { name = CaseZhexDevour, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexDevour),
            help = "Automática: un golpe a dos enemigos. Devora al de 3 semillas y no al de 1." },
        new MenuTest { name = CaseZhexPlague, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexPlague),
            help = "Automática (3 s): un enemigo muere con semillas y el más cercano recibe una." },
        new MenuTest { name = CaseZhexRitual, prepare = () => PrepareWeapon("Class_Zhex", null, TestZhexRitual),
            help = "Automática (5 s): el Bruiser se queda quieto 3 segundos, es devorado y vuelve a andar." }
    };

    private static ZhexPassive Zhex => (ZhexPassive)player.classPassive;

    private static int Seeds(EnemyCombat enemy)
    {
        return EnemyDotController.GetStacks(enemy, DotType.Seed);
    }

    private static IEnumerator TestZhexShot()
    {
        EnemyCombat target = SpawnMeleeTargets(new Vector2(3f, 0f))[0];
        yield return new WaitForSeconds(0.2f);

        // Con la cadencia del Rifle serían 6 segundos solo de disparos
        player.atkSpeedDist.SetFixed(noCritSource, 5f);
        yield return FireShots(5, new List<float>());
        int before = Seeds(target);
        yield return FireShots(1, new List<float>());
        int after = Seeds(target);
        player.atkSpeedDist.RemoveModifiers(noCritSource);
        yield return new WaitForSeconds(8.5f);

        string error =
            CheckHits("el enemigo", target, ZhexShot, ZhexShot, ZhexShot, ZhexShot, ZhexShot, ZhexShot) ??
            CheckDot("el enemigo", target, 8, ZhexSeed, DotType.Seed);

        if (before != 0 || after != 1)
            error = $"{before} semillas tras 5 disparos y {after} tras 6, y deberían ser 0 y 1";

        Report(CaseZhexShot, error, $"la sexta bala planta, y la semilla hace 8 veces {ZhexSeed:F1}");
    }

    /*
     * Todo ocurre antes del primer segundo: ninguna semilla llega a hacer daño, y el único
     * daño negro es el de devorar.
     */
    private static IEnumerator TestZhexDevour()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(1.8f, 0f), new Vector2(1.8f, 1.2f));
        yield return new WaitForSeconds(0.2f);

        player.currentHp = 40f;
        EnemyDotController.Apply(targets[0], DotType.Bleed, player, 1f, 3f);
        Zhex.Plant(player, targets[0], 2);
        Zhex.Plant(player, targets[0], 2);
        Zhex.Plant(player, targets[1], 1);
        int most = Seeds(targets[0]);
        MeleeWithFullStamina(Vector2.right);
        yield return new WaitForSeconds(0.4f);

        float devoured = ZhexSeed * 3f * 8f * 1.25f;
        float melee = MeleeDamage(115.5f);
        string error =
            CheckHits("el primero", targets[0], melee) ??
            CheckHits("el segundo", targets[1], melee) ??
            CheckDot("el de 3 semillas", targets[0], 1, devoured, DotType.Seed) ??
            CheckDot("el de 1 semilla", targets[1], 0, 0f, DotType.Seed);

        if (most != 3)
            error = $"acumula {most} semillas y el máximo es 3";
        else if (Seeds(targets[0]) != 0 || Seeds(targets[1]) != 1)
            error = $"quedan {Seeds(targets[0])} y {Seeds(targets[1])} semillas, y deberían ser 0 y 1";
        else if (EnemyDotController.GetStacks(targets[0], DotType.Bleed) != 1)
            error = "devorar también gasta el sangrado";
        else if (!Same(player.currentHp, 41.6f))
            error = $"la vida pasa de 40 a {player.currentHp:F1} y debería ser 41,6";

        Report(CaseZhexDevour, error, $"devorar 3 semillas hace {devoured:F1}, cura un 2 % y respeta el sangrado");
    }

    /*
     * Dos muertes: en la primera hay un enemigo a 2 y otro a 3,5; en la segunda, el único
     * que queda está a 6.
     */
    private static IEnumerator TestZhexPlague()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(new Vector2(2f, 0f), new Vector2(4f, 0f), new Vector2(2f, 3.5f));
        yield return new WaitForSeconds(0.2f);

        targets[0].GetComponent<EnemyStats>().currentHealth = 1f;
        Zhex.Plant(player, targets[0], 3);
        yield return new WaitForSeconds(1.2f);
        bool firstDead = targets[0].health.isDead;
        int near = Seeds(targets[1]);
        int far = Seeds(targets[2]);

        targets[2].transform.position = targets[1].transform.position + (Vector3.up * 6f);
        targets[1].GetComponent<EnemyStats>().currentHealth = 1f;
        yield return new WaitForSeconds(1.2f);
        bool secondDead = targets[1].health.isDead;
        int outside = Seeds(targets[2]);

        string error = null;

        if (!firstDead || !secondDead)
            error = "las semillas no matan a los enemigos";
        else if (near != 1 || far != 0)
            error = $"el más cercano recibe {near} semillas y el otro {far}, y deberían ser 1 y 0";
        else if (outside != 0)
            error = "salta a un enemigo que está a 6 unidades, y el máximo es 5";

        Report(CaseZhexPlague, error, "salta una semilla al más cercano, y no pasa de 5 unidades");
    }

    /*
     * El tercer daño de las semillas coincide con el final del ritual: puede salir antes de
     * devorar o quedar dentro de lo devorado. Las dos cosas son correctas.
     */
    private static IEnumerator TestZhexRitual()
    {
        EnemyCombat outsider = SpawnMeleeTargets(new Vector2(0f, 5f))[0];
        GameObject bruiser = SpawnEnemy("Bruiser");
        EnemyStats stats = bruiser.GetComponent<EnemyStats>();
        EnemyCombat target = bruiser.GetComponent<EnemyCombat>();
        stats.baseHealth = 100000f;
        stats.currentHealth = stats.baseHealth;

        ((ZhexActive)player.classActive).Cast(player, bruiser.transform.position);
        yield return new WaitForSeconds(0.2f);
        int planted = Seeds(target);
        Vector2 start = bruiser.transform.position;
        yield return new WaitForSeconds(2.6f);
        float movedInside = Vector2.Distance(start, bruiser.transform.position);
        yield return new WaitForSeconds(0.5f);
        int left = Seeds(target);
        start = bruiser.transform.position;
        yield return new WaitForSeconds(0.6f);
        float movedAfter = Vector2.Distance(start, bruiser.transform.position);

        List<float> hits = DotHits(target).ConvertAll(hit => hit.damage);
        int ticks = hits.Count - 1;
        string error = null;

        if (planted != 3 || Seeds(outsider) != 0)
            error = $"planta {planted} semillas dentro y {Seeds(outsider)} fuera, y deberían ser 3 y 0";
        else if (movedInside > 0.01f)
            error = $"el Bruiser se mueve {movedInside:F2} estando paralizado";
        else if (left != 0)
            error = $"al terminar quedan {left} semillas";
        else if (ticks < 2 || ticks > 3 || !Same(hits[ticks], ZhexSeed * 3f * (8 - ticks) * 1.25f))
            error = $"daño [{ToText(hits)}], y deberían ser 2 o 3 de {ZhexSeed * 3f:F1} y el 125 % de lo que queda";
        else if (movedAfter < 0.1f)
            error = "el Bruiser no vuelve a moverse al terminar";

        Report(CaseZhexRitual, error, $"3 semillas, 3 s quieto y daño {ToText(hits)}");
    }
}
#endif
