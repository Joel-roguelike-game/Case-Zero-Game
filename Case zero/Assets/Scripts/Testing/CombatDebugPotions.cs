#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugPotions (TEMPORAL)
 *
 * Pruebas de pociones, cooldowns de las habilidades, munición y nivel de los enemigos
 * dentro de una sala, solo en el editor. Los valores esperados están escritos aquí.
 */
public static partial class CombatDebug
{
    private const string CasePotion = "beber una poción";
    private const string CasePotionHit = "beber recibiendo daño";
    private const string CaseRest = "el descanso recarga las pociones";
    private const string CaseCooldowns = "cooldown de las 5 habilidades";
    private const string CaseRitualDeath = "morir en el ritual también cura";
    private const string CaseAmmo = "munición máxima y de las cajas";
    private const string CaseLevelSpread = "niveles distintos en la misma sala";

    private static readonly Dictionary<string, float> expectedCooldowns = new()
    {
        ["Class_Levee"] = 8f, ["Class_Xeno"] = 30f, ["Class_Blade"] = 3f, ["Class_Caela"] = 15f, ["Class_Zhex"] = 20f
    };

    private static readonly Dictionary<string, int> expectedMaxAmmo = new()
    {
        ["Weapons_Pistol"] = 400, ["Weapons_SMG"] = 800, ["Weapons_Shotgun"] = 160, ["Weapons_Rifle"] = 200,
        ["Weapons_Crossbow"] = 100, ["Weapons_AutoRifle"] = 700, ["Weapons_AutoShotgun"] = 320,
        ["Weapons_Sniper"] = 160, ["Weapons_Shredder"] = 240, ["Weapons_Magnum"] = 300
    };

    private static List<MenuTest> CreatePotionTests() => new()
    {
        new MenuTest { name = CasePotion, prepare = () => PreparePotions(TestPotion),
            help = "Automática (6 s): no toques nada. Mira la barra sobre el jugador, el contador y la vida." },
        new MenuTest { name = CasePotionHit, prepare = () => PreparePotions(TestPotionHit),
            help = "Automática (5 s): no toques nada. Un golpe a mitad no corta la poción." },
        new MenuTest { name = CaseRest, prepare = () => PreparePotions(TestRest),
            help = "Automática (2 s): gasta una poción y entra en una sala de descanso." }
    };

    private static MenuTest CreateCooldownTest() => new MenuTest { name = CaseCooldowns, prepare = PrepareCooldowns,
        help = "Automática (3 s): usa las 5 habilidades. Mira los segundos sobre el círculo de focus." };

    private static MenuTest CreateRitualDeathTest() => new MenuTest { name = CaseRitualDeath, prepare = PrepareRitualDeath,
        help = "Automática (2 s): un enemigo muere por las semillas antes de acabar el ritual." };

    private static MenuTest CreateAmmoTest() => new MenuTest { name = CaseAmmo, prepare = PrepareAmmo,
        help = "Automática: máximos de las 10 armas y 2000 cajas de cada una." };

    private static MenuTest CreateLevelSpreadTest() => new MenuTest { name = CaseLevelSpread, prepare = PrepareLevelSpread,
        help = "Automática (2 s): 6 enemigos del final del piso 4. Deben ser de nivel 7 a 11." };

    // =========================
    // POCIONES
    // =========================

    // Xeno, porque a los demás no les caben 100 de vida desde 20
    private static void PreparePotions(System.Func<IEnumerator> test)
    {
        PrepareRoom();
        UseClass("Class_Xeno");
        runner.StartCoroutine(test());
    }

    private static IEnumerator TestPotion()
    {
        PlayerPotions potions = player.Potions;
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        string error = potions.Count != 3 ? $"la run empieza con {potions.Count} pociones" : null;
        yield return new WaitForSeconds(0.2f);

        if (potions.TryDrink())
            error ??= "deja beber con la vida llena";

        player.currentHp = 20f;
        float speed = player.moveSpeed.Current;
        float focus = player.currentFocus;
        float start = Time.time;

        if (!potions.TryDrink() || potions.Count != 2)
            error ??= $"no bebe, o quedan {potions.Count} y deberían ser 2";

        yield return new WaitForSeconds(0.5f);

        if (!Same(player.moveSpeed.Current, speed * 0.7f))
            error ??= $"va a {player.moveSpeed.Current:F2} y debería ir a {speed * 0.7f:F2}";

        if (movement.TryParry() || Handler.TryMelee(Vector2.right) || Handler.TryShoot(Vector2.right))
            error ??= "puede atacar o hacer parry mientras bebe";

        player.TryActivate();

        if (player.currentFocus < focus)
            error ??= "puede usar la habilidad mientras bebe";

        if (potions.TryDrink())
            error ??= "puede beber dos a la vez";

        CheckText(Object.FindFirstObjectByType<PlayerHUD>(), "Potions", "2/3", ref error);

        while (potions.IsDrinking)
        {
            if (player.currentHp > 20.01f)
                error ??= "cura antes de terminar de beber";

            yield return null;
        }

        float drinkTime = Time.time - start;

        if (Mathf.Abs(drinkTime - 1.5f) > 0.1f || !Same(player.moveSpeed.Current, speed))
            error ??= $"tarda {drinkTime:F2} s en beber y queda a {player.moveSpeed.Current:F2} de velocidad. Deberían ser 1,5 s y {speed:F2}";

        yield return new WaitForSeconds(1.5f);

        if (Mathf.Abs(player.currentHp - 70f) > 4f)
            error ??= $"a mitad de la curación tiene {player.currentHp:F0} de vida y debería rondar los 70";

        yield return new WaitForSeconds(1.7f);

        if (!Same(player.currentHp, 120f))
            error ??= $"de 20 de vida pasa a {player.currentHp:F1} y debería pasar a 120";

        Report(CasePotion, error, "1,5 s bebiendo, un 30 % más lento, y 100 de vida en 3 s");
    }

    private static IEnumerator TestPotionHit()
    {
        yield return new WaitForSeconds(0.2f);
        player.currentHp = 30f;
        player.Potions.TryDrink();
        yield return new WaitForSeconds(0.7f);

        bool hurt = player.GetComponent<PlayerHealth>().TakeDamage(10f);
        yield return null;
        string error = null;

        if (!hurt || !Same(player.currentHp, 20f))
            error = $"beber no hace invulnerable: tiene {player.currentHp:F0} de vida y debería tener 20";
        else if (!player.Potions.IsDrinking)
            error = "el golpe corta la poción";

        yield return new WaitForSeconds(4f);

        if (!Same(player.currentHp, 120f))
            error ??= $"después tiene {player.currentHp:F1} de vida y debería tener 120";

        Report(CasePotionHit, error, "recibe 10 de daño, sigue bebiendo y cura 100");
    }

    private static IEnumerator TestRest()
    {
        player.currentHp = 30f;
        player.Potions.TryDrink();
        yield return new WaitForSeconds(0.5f);
        int before = player.Potions.Count;
        StartRoom("Room_Rest");
        yield return null;
        int after = player.Potions.Count;
        Report(CaseRest, before != 2 || after != 3 ? $"pasa de {before} a {after} y debería pasar de 2 a 3" : null, "de 2 a 3");
    }

    // =========================
    // HABILIDADES
    // =========================

    private static void PrepareCooldowns()
    {
        PrepareRoom();
        SpawnStillEnemy("Abomination");
        runner.StartCoroutine(TestCooldowns());
    }

    private static IEnumerator TestCooldowns()
    {
        string error = null;

        foreach (KeyValuePair<string, float> expected in expectedCooldowns)
        {
            UseClass(expected.Key);
            yield return new WaitForSeconds(0.2f);

            // Blade necesita un eco al que ir
            if (expected.Key == "Class_Blade")
                CombatEvents.OnDash?.Invoke(player);

            // Levee marca a quien tenga cerca del cursor: aquí vale en cualquier sitio
            LeveeActive levee = player.classActive as LeveeActive;
            float radius = levee != null ? levee.cursorRadius : 0f;

            if (levee != null)
                levee.cursorRadius = 1000f;

            player.TryActivate();

            if (levee != null)
                levee.cursorRadius = radius;

            if (Mathf.Abs(player.ActiveCooldownLeft - expected.Value) > 0.05f)
                error ??= $"{expected.Key}: el cooldown es de {player.ActiveCooldownLeft:F1} s y debería ser de {expected.Value}";

            yield return new WaitForSeconds(0.2f);
            player.currentFocus = player.maxFocus.Current;

            if (expected.Key == "Class_Blade")
                CombatEvents.OnDash?.Invoke(player);

            player.TryActivate();

            if (player.currentFocus < player.maxFocus.Current)
                error ??= $"{expected.Key}: se puede repetir durante el cooldown";
        }

        UseClass("Class_Levee");
        Report(CaseCooldowns, error, "Levee 8, Xeno 30, Blade 3, Caela 15 y Zhex 20");
    }

    private static void PrepareRitualDeath()
    {
        PrepareRoom();
        UseClass("Class_Zhex");
        runner.StartCoroutine(TestRitualDeath());
    }

    private static IEnumerator TestRitualDeath()
    {
        EnemyCombat target = SpawnStillEnemy("Bruiser").GetComponent<EnemyCombat>();
        EnemyCombat outsider = SpawnStillEnemy("Bruiser").GetComponent<EnemyCombat>();

        // Fuera de la zona, que mide 3, y al alcance de la plaga, que llega a 5
        outsider.transform.position = target.transform.position + (Vector3.up * 4.2f);
        yield return new WaitForSeconds(0.2f);

        player.currentHp = 40f;
        target.GetComponent<EnemyStats>().currentHealth = 1f;
        ((ZhexActive)player.classActive).Cast(player, target.transform.position);
        yield return new WaitForSeconds(1.5f);
        string error = null;

        if (target != null && !target.health.isDead)
            error = "las semillas no lo matan";
        else if (!Same(player.currentHp, 41.6f))
            error = $"de 40 de vida pasa a {player.currentHp:F1} y debería pasar a 41,6";
        else if (Seeds(outsider) != 0)
            error = "además de curar, la semilla salta al otro enemigo";

        ZhexRitualZone.Clear();
        Report(CaseRitualDeath, error, "cura un 2 % sin esperar al final");
    }

    // =========================
    // MUNICIÓN Y NIVELES
    // =========================

    private static void PrepareAmmo()
    {
        PrepareRoom();
        string error = null;
        int found = 0;

        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:SOWeapon"))
        {
            SOWeapon weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<SOWeapon>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));

            if (weapon.category != WeaponCategory.Ranged)
                continue;

            if (!expectedMaxAmmo.TryGetValue(weapon.name, out int max) || weapon.maxAmmo != max)
            {
                error ??= $"{weapon.name} tiene un máximo de {weapon.maxAmmo} y debería ser {max}";
                continue;
            }

            found++;

            for (int i = 0; i < 2000; i++)
            {
                int ammo = BreakableBlock.RollAmmo(max);

                // Medio punto de margen por el redondeo
                if (ammo < 1 || ammo < (max * 0.0125f) - 0.51f || ammo > (max * 0.05f) + 0.51f)
                    error ??= $"una caja da {ammo} con un máximo de {max}";
            }
        }

        if (found != expectedMaxAmmo.Count)
            error ??= $"hay {found} armas a distancia y deberían ser {expectedMaxAmmo.Count}";

        Report(CaseAmmo, error, "el doble de máximo, y cajas del 1,25 al 5 %");
    }

    private static void PrepareLevelSpread()
    {
        PrepareRoom();
        runner.StartCoroutine(TestLevelSpread());
    }

    private static IEnumerator TestLevelSpread()
    {
        const int rolls = 5000;
        string error = null;

        // Nivel de la sala y cuánto puede variar
        foreach ((int level, int spread) in new[] { (1, 0), (2, 1), (3, 2), (9, 2), (17, 2) })
        {
            int min = int.MaxValue;
            int max = int.MinValue;
            float average = 0f;

            for (int i = 0; i < rolls; i++)
            {
                int rolled = SOProgression.Current.RollEnemyLevel(level);
                min = Mathf.Min(min, rolled);
                max = Mathf.Max(max, rolled);
                average += (float)rolled / rolls;
            }

            if (min != level - spread || max != level + spread || Mathf.Abs(average - level) > 0.1f)
                error ??= $"en una sala de nivel {level} salen del {min} al {max}, con media {average:F1}. Deberían ser del {level - spread} al {level + spread}";
        }

        // Los de verdad, creados como en una sala. La 36 es la última del piso 4, de nivel 9
        SetRoomNumber(36);
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}Squishy.prefab");
        yield return RunManager.Instance.Combat.SpawnGroup(new List<GameObject> { prefab, prefab, prefab, prefab, prefab, prefab });
        List<float> levels = new();

        foreach (EnemyCombat enemy in EnemyCombat.Alive)
            levels.Add(enemy.GetComponent<EnemyStats>().level);

        if (levels.Count != 6 || levels.Exists(level => level < 7 || level > 11))
            error ??= $"aparecen con niveles {ToText(levels)}";

        SetRoomNumber(1);
        RemoveEnemies();
        Report(CaseLevelSpread, error, $"niveles {ToText(levels)} en una sala de nivel 9");
    }
}
#endif
