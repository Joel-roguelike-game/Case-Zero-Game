#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugRun (TEMPORAL)
 *
 * Pruebas del herrero, los enemigos en grupo, los destellos de aviso, la supervivencia que se
 * adelanta y el botín junto a las paredes, solo en el editor.
 */
public static partial class CombatDebug
{
    private const string CaseSmithAppears = "cuándo aparece el herrero";
    private const string CaseSmith = "evolucionar un arma en el herrero";
    private const string CaseSeparation = "enemigos que se evitan sin bloquearse";
    private const string CaseFlash = "destello antes de embestir y disparar";
    private const string CaseFocusShare = "focus repartido por sala: 100 a 150";
    private const string CaseSummonsDie = "los invocados mueren con su Necromancer";
    private const string CasePuddlesDie = "los charcos desaparecen con su Trapper";
    private const string CaseSurvivalSkip = "supervivencia: sin enemigos se adelanta";
    private const string CaseDrops = "el botín no cae fuera de la sala";

    private static List<MenuTest> CreateSmithTests() => new()
    {
        new MenuTest { name = CaseSmithAppears, prepare = PrepareSmithAppears,
            help = "Automática (1 s): visita salas de descanso con distintos pisos, niveles y evoluciones." },
        new MenuTest { name = CaseSmith, prepare = PrepareSmith,
            help = "Piso 6 y nivel 20: hay dos evoluciones. Acércate al herrero (naranja, abajo), pulsa Espacio y elige una de las 4 cartas." }
    };

    private static List<MenuTest> CreateGroupTests() => new()
    {
        new MenuTest { name = CaseSeparation, prepare = PrepareSeparation,
            help = "Automática (7 s): no te muevas. 6 Bruisers salen juntos, se separan y te rodean. Después, otro atraviesa una fila de 3 quietos." },
        new MenuTest { name = CaseFlash, prepare = PrepareFlash,
            help = "Automática (8 s): no te muevas. Un Squishy, una Abomination y un Shooter avisan con la estrella amarilla." },
        new MenuTest { name = CaseFocusShare, prepare = PrepareFocusShare,
            help = "Automática (1 s): el mismo golpe con 1 y 12 enemigos, y salas enteras: las de 12 y 15 unidades dan de 100 a 150, y las de 25 y 30, con maletín, de 150 a 190." },
        new MenuTest { name = CaseSummonsDie, prepare = () => PrepareOwnerDeath(TestSummonsDie),
            help = "Automática (2 s): un Necromancer invoca y muere aturdido. Mueren sus 2 Bruisers, y otro que no es suyo sigue vivo." },
        new MenuTest { name = CasePuddlesDie, prepare = () => PrepareOwnerDeath(TestPuddlesDie),
            help = "Automática (1 s): de 2 Trappers muere uno. Solo desaparece su charco." }
    };

    private static void PrepareOwnerDeath(System.Func<IEnumerator> test)
    {
        PrepareRoom();
        runner.StartCoroutine(test());
    }

    private static IEnumerator TestSummonsDie()
    {
        EnemyCombat stranger = SpawnStillEnemy("Bruiser").GetComponent<EnemyCombat>();
        GameObject necromancer = SpawnEnemy("Necromancer");
        necromancer.GetComponent<EnemyNecromancerAI>().summonTime = 0.5f;
        yield return new WaitForSeconds(0.8f);
        int before = EnemyCombat.Alive.Count;

        // Aturdido, su script está apagado: es el caso más fácil de fallar
        necromancer.GetComponent<EnemyCombat>().Paralyze(1f);
        int kills = RunManager.Instance.Kills;
        PlayerAttack.HitDirect(player, necromancer.GetComponent<EnemyCombat>(), 9999f);
        yield return null;
        string error = null;

        if (before != 4)
            error = $"hay {before} enemigos antes de matarlo y deberían ser 4";
        else if (stranger.health.isDead)
            error = "muere también un Bruiser que no ha invocado";
        else if (EnemyCombat.Alive.Count != 1)
            error = $"quedan {EnemyCombat.Alive.Count - 1} invocados vivos";
        else if (RunManager.Instance.Kills != kills + 1)
            error = "los invocados cuentan como bajas";

        RemoveEnemies();
        Report(CaseSummonsDie, error, "mueren los 2 suyos y ninguno más");
    }

    private static IEnumerator TestPuddlesDie()
    {
        EnemyCombat trapper = SpawnEnemy("Trapper").GetComponent<EnemyCombat>();
        SpawnEnemy("Trapper");
        yield return new WaitForSeconds(0.3f);
        int before = Object.FindObjectsByType<ToxicPuddle>(FindObjectsSortMode.None).Length;
        trapper.health.Kill();
        yield return new WaitForSeconds(0.1f);
        int after = Object.FindObjectsByType<ToxicPuddle>(FindObjectsSortMode.None).Length;
        RemoveEnemies();
        Report(CasePuddlesDie, before != 2 || after != 1 ? $"de {before} charcos quedan {after}, y deberían pasar de 2 a 1" : null, "desaparece solo el suyo");
    }

    private static MenuTest CreateSurvivalSkipTest() => new MenuTest { name = CaseSurvivalSkip, prepare = PrepareSurvivalSkip,
        help = "Automática (5 s): al morir todo el primer grupo, el segundo sale al momento y el contador baja." };

    private static MenuTest CreateDropsTest() => new MenuTest { name = CaseDrops, prepare = PrepareDrops,
        help = "Automática (1 s): suelta oro, munición y objetos en las 4 paredes." };

    // =========================
    // HERRERO
    // =========================

    private static void PrepareSmithAppears()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        runner.StartCoroutine(TestSmithAppears());
    }

    private static IEnumerator TestSmithAppears()
    {
        // Sala de descanso de la run, su piso, nivel, evoluciones hechas y si debe estar
        (int room, int floor, int level, int evolved, bool expected)[] visits =
        {
            (restRooms[0], 2, 15, 0, false),
            (restRooms[1], 3, 9, 0, false),
            (restRooms[1], 3, 10, 0, true),
            (restRooms[1], 3, 10, 1, false),
            (restRooms[3], 5, 25, 0, true),
            (restRooms[3], 5, 25, 1, false),
            (restRooms[4], 6, 19, 1, false),
            (restRooms[4], 6, 20, 1, true),
            (restRooms[7], 8, 30, 2, false)
        };
        string error = CheckEvolutionTexts();

        foreach (var (room, floor, level, evolved, expected) in visits)
        {
            ResetWeapons();
            player.level = level;

            if (evolved > 0)
                player.EquipWeapon(player.weaponMelee.evolveOptionA);

            if (evolved > 1)
                player.EquipWeapon(player.weaponRanged.evolveOptionA);

            SetRoomNumber(room);

            // Lo de la visita anterior desaparece al final del frame
            RoomCombat.ClearInteractables();
            yield return null;
            StartRoom("Room_Rest");
            yield return null;
            int smiths = Object.FindObjectsByType<Blacksmith>(FindObjectsSortMode.None).Length;

            if (RunManager.Instance.Floor != floor)
                error ??= $"la sala {room} es del piso {RunManager.Instance.Floor} y debería ser del {floor}";
            else if (smiths != (expected ? 1 : 0))
                error ??= $"piso {floor}, nivel {level} y {evolved} evoluciones: hay {smiths} herreros";
        }

        PrepareRoomAgain();
        Report(CaseSmithAppears, error, "piso 3 y nivel 10 para la primera; piso 6 y nivel 20 para la segunda");
    }

    // Deja la sala vacía y a la clase como al empezar, sin cortar la prueba en marcha
    private static void PrepareRoomAgain()
    {
        StopRoom();
        RoomCombat.ClearInteractables();
        RemoveEnemies();
        SetRoomNumber(1);
        player.LoadClass(player.pClass);
        ResetWeapons();
        RefillPlayer();
    }

    // Las dos evoluciones de cada arma de cada personaje, con su texto
    private static string CheckEvolutionTexts()
    {
        foreach (SOWeapon weapon in classes.SelectMany(c => new[] { c.weaponMelee, c.weaponRanged }))
        {
            foreach (SOWeapon option in new[] { weapon.evolveOptionA, weapon.evolveOptionB })
            {
                if (option == null || !option.isEvolution || option.category != weapon.category)
                    return $"a {weapon.DisplayName} le falta una evolución, o no es de su tipo";

                WeaponPassive passive = option.evolutionPassivePrefab != null ? option.evolutionPassivePrefab.GetComponent<WeaponPassive>() : null;

                if (passive == null || string.IsNullOrWhiteSpace(passive.Details))
                    return $"{option.DisplayName} no explica su pasiva";
            }
        }

        return null;
    }

    private static void PrepareSmith()
    {
        PrepareRoom();
        SetRoomNumber(restRooms[4]);
        player.level = 20;
        StartRoom("Room_Rest");
    }

    // Blacksmith avisa de cada evolución
    private static void CheckWeaponEvolved(PlayerStats owner, SOWeapon evolution)
    {
        SOWeapon equipped = evolution.category == WeaponCategory.Melee ? owner.weaponMelee : owner.weaponRanged;
        SOWeapon before = evolution.category == WeaponCategory.Melee ? owner.pClass.weaponMelee : owner.pClass.weaponRanged;

        if (equipped != evolution)
            Fail($"Herrero: lleva {equipped.DisplayName} y debería llevar {evolution.DisplayName}");
        else if (before.evolveOptionA != evolution && before.evolveOptionB != evolution)
            Fail($"Herrero: {evolution.DisplayName} no es una evolución de {before.DisplayName}");
        else if (owner.GetComponentsInChildren<WeaponPassive>().Length == 0)
            Fail($"Herrero: {evolution.DisplayName} no tiene su pasiva");
        else
            PassCase(CaseSmith, $"{before.DisplayName} pasa a ser {evolution.DisplayName}");
    }

    // =========================
    // ENEMIGOS EN GRUPO
    // =========================

    private static void PrepareSeparation()
    {
        PrepareRoom();
        runner.StartCoroutine(TestSeparation());
    }

    private static IEnumerator TestSeparation()
    {
        // Dos que no actúan, uno encima de otro: a los aturdidos no los mueve nadie
        List<EnemyCombat> still = SpawnMeleeTargets(new Vector2(-9f, 4f), new Vector2(-9f, 4.2f));
        Vector3 stillBefore = still[1].transform.position;
        List<EnemyCombat> group = new();

        for (int i = 0; i < 6; i++)
        {
            GameObject enemy = SpawnEnemy("Bruiser");
            enemy.transform.position += new Vector3(0.1f * i, 0.05f * i);
            group.Add(enemy.GetComponent<EnemyCombat>());
        }

        yield return new WaitForSeconds(4f);
        float closest = float.MaxValue;

        for (int i = 0; i < group.Count; i++)
            for (int j = i + 1; j < group.Count; j++)
                closest = Mathf.Min(closest, Vector2.Distance(group[i].transform.position, group[j].transform.position));

        // Miden 1,25 de lado. Pueden pisarse un poco
        string error = closest < 0.9f ? $"dos están a {closest:F2} entre centros, y miden 1,25" : null;

        if (Vector3.Distance(still[1].transform.position, stillBefore) > 0.01f)
            error ??= "mueve a uno que no actúa";

        // Una fila que no se aparta, entre un Bruiser y el jugador
        RemoveEnemies();
        RefillPlayer();
        yield return null;
        SpawnMeleeTargets(new Vector2(5f, -1.3f), new Vector2(5f, 0f), new Vector2(5f, 1.3f));
        GameObject walker = SpawnEnemy("Bruiser");
        walker.transform.position = player.transform.position + (Vector3.right * 8f);
        yield return new WaitForSeconds(3f);
        float distance = Vector2.Distance(walker.transform.position, player.transform.position);

        if (distance > 3f)
            error ??= $"una fila de enemigos le cierra el paso a otro, que se queda a {distance:F1}";

        RemoveEnemies();
        RefillPlayer();
        Report(CaseSeparation, error, $"los dos más juntos están a {closest:F2} entre centros, y una fila no corta el paso");
    }

    private static void PrepareFlash()
    {
        PrepareRoom();
        runner.StartCoroutine(TestFlash());
    }

    private static IEnumerator TestFlash()
    {
        string error = null;

        foreach (string enemyName in new[] { "Squishy", "Abomination" })
        {
            GameObject enemy = SpawnEnemy(enemyName);

            // Sin elegir ataque: se le pide la embestida directamente
            if (enemy.TryGetComponent(out EnemyAbominationAI abomination))
            {
                abomination.engageDistance = 0f;
                abomination.StartCoroutine("DashAttack");
            }

            Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
            float warned = 0f;
            yield return WatchFlash(enemy, () => body.linearVelocity.sqrMagnitude > 1f, time => warned = time);
            error ??= CheckFlash(enemyName, warned, 0.5f);
            RemoveEnemies();
            yield return null;
        }

        GameObject shooter = SpawnEnemy("Shooter");
        float first = 0f;
        yield return WatchFlash(shooter, HasProjectile, time => first = time);
        float firstAt = Time.time;
        RemoveProjectiles();
        yield return null;
        float second = 0f;
        yield return WatchFlash(shooter, HasProjectile, time => second = time);
        float cadence = Time.time - firstAt;
        error ??= CheckFlash("Shooter", first, 0.4f) ?? CheckFlash("Shooter", second, 0.4f);

        if (Mathf.Abs(cadence - 3f) > 0.15f)
            error ??= $"el Shooter dispara cada {cadence:F2} s y deberían ser 3";

        RemoveEnemies();
        RefillPlayer();
        Report(CaseFlash, error, $"0,5 s, 0,5 s y 0,4 s de aviso. El Shooter sigue disparando cada {cadence:F1} s");
    }

    // Espera al ataque y dice cuánto antes empezó el último destello. -1 si no hubo ataque
    private static IEnumerator WatchFlash(GameObject enemy, System.Func<bool> attacked, System.Action<float> onWarned)
    {
        AttackFlash flash = enemy.GetComponent<AttackFlash>();
        float limit = Time.time + 6f;
        float startedAt = float.NaN;
        bool wasPlaying = false;

        while (!attacked())
        {
            if (Time.time > limit)
            {
                onWarned(-1f);
                yield break;
            }

            if (flash.IsPlaying && !wasPlaying)
                startedAt = Time.time;

            wasPlaying = flash.IsPlaying;
            yield return null;
        }

        onWarned(float.IsNaN(startedAt) ? 0f : Time.time - startedAt);
    }

    private static string CheckFlash(string enemyName, float warned, float expected)
    {
        if (warned < 0f)
            return $"{enemyName} no llega a atacar";

        // La embestida se nota en el siguiente paso de física
        return warned < expected - 0.05f || warned > expected + 0.1f
            ? $"{enemyName} avisa {warned:F2} s antes y deberían ser {expected:F1}"
            : null;
    }

    private static bool HasProjectile() => Object.FindFirstObjectByType<EnemyProjectile>() != null;

    private static void RemoveProjectiles()
    {
        foreach (EnemyProjectile projectile in Object.FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None))
            Object.Destroy(projectile.gameObject);
    }

    private static void PrepareFocusShare()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        runner.StartCoroutine(TestFocusShare());
    }

    private static IEnumerator TestFocusShare()
    {
        string error = null;
        float gain = player.focusGain.Current;

        foreach (int count in new[] { 1, 12 })
        {
            RemoveEnemies();
            yield return null;
            Vector2[] places = Enumerable.Range(0, count).Select(i => new Vector2(-9f + (1.5f * i), 5f)).ToArray();
            EnemyCombat target = SpawnMeleeTargets(places)[0];
            EnemyStats stats = target.GetComponent<EnemyStats>();
            stats.baseHealth = 100f;
            stats.currentHealth = 100f;

            // Un Squishy da 13 fuera de una sala: un octavo por cuarto de vida, y al matarlo, el resto
            player.currentFocus = 0f;
            PlayerAttack.HitDirect(player, target, 25f);
            float hurt = player.currentFocus;
            player.currentFocus = 0f;
            PlayerAttack.HitDirect(player, target, 999f);
            float killed = player.currentFocus;

            if (!Same(hurt, 1.625f * gain) || !Same(killed, 11.375f * gain))
                error ??= $"con {count} enemigos da {hurt:F2} y {killed:F2}, y deberían ser {1.625f * gain:F2} y {11.375f * gain:F2}";
        }

        List<string> totals = new();

        foreach (int units in new[] { 12, 15, 25, 30 })
        {
            RemoveEnemies();
            yield return null;
            bool hasCase = units > 15;
            RunManager.Instance.Combat.HasExtraCase = hasCase;
            float total = KillRoomForFocus(units) / gain;
            float min = hasCase ? 150f : 100f;
            float max = hasCase ? 190f : 150f;
            totals.Add($"{total:F0}");

            if (total < min - 0.1f || total > max + 0.1f)
                error ??= $"una sala de {units} unidades da {total:F1}, y debería dar de {min:F0} a {max:F0}";
        }

        RunManager.Instance.Combat.HasExtraCase = false;

        PrepareRoomAgain();
        Report(CaseFocusShare, error, $"lo mismo con 1 que con 12, y las salas dan {string.Join(", ", totals)}");
    }

    // Crea de golpe a los enemigos de una sala, los hiere y los mata. Devuelve el focus que dan
    private static float KillRoomForFocus(int units)
    {
        RoomCombat combat = RunManager.Instance.Combat;
        combat.ShareFocus(units);
        List<EnemyCombat> enemies = SOEnemyGroups.Current.Pick(units)
            .ConvertAll(prefab => combat.CreateEnemy(prefab, (Vector2)player.transform.position + (Vector2.up * 6f)));
        float total = 0f;

        foreach (EnemyCombat enemy in enemies)
        {
            EnemyStats stats = enemy.GetComponent<EnemyStats>();
            stats.xpBase = 0f;
            stats.xpPerLevel = 0f;
            stats.goldDropChance = 0f;
            stats.ammoDropChance = 0f;

            // Desde cero cada vez: si se llena, lo que sobra se pierde
            foreach (float damage in new[] { stats.baseHealth * 0.6f, stats.baseHealth * 10f })
            {
                player.currentFocus = 0f;
                PlayerAttack.HitDirect(player, enemy, damage);
                total += player.currentFocus;
            }
        }

        return total;
    }

    // =========================
    // SALAS
    // =========================

    private static void PrepareSurvivalSkip()
    {
        PrepareRoom();
        StartRoom("Room_Survival", true);
        runner.StartCoroutine(TestSurvivalSkip());
    }

    private static IEnumerator TestSurvivalSkip()
    {
        float limit = Time.time + 8f;

        // survivalGroups puede ser aún el de otra sala: se espera a ver enemigos
        while (EnemyCombat.Alive.Count == 0 && Time.time < limit)
            yield return null;

        int before = survivalGroups;
        float killedAt = Time.time;
        RunManager.Instance.Combat.KillAll();

        while (survivalGroups == before && Time.time < killedAt + 2f)
            yield return null;

        float wait = Time.time - killedAt;
        string error = null;

        // Los grupos llegan cada 8 s, y el primero tarda 1,3 en aparecer
        if (before != 1 || survivalGroups != 2 || wait > 0.3f)
            error = $"había {before} grupos y ahora hay {survivalGroups}, {wait:F1} s después de matar al último";
        else if (survivalSkipped < 6f || survivalSkipped > 9f)
            error = $"el contador salta {survivalSkipped:F1} s y deberían ser unos 6,7 u 8,7";

        float skipped = survivalSkipped;
        PrepareRoomAgain();
        Report(CaseSurvivalSkip, error, $"el segundo grupo llega {skipped:F1} s antes");
    }

    private static void PrepareDrops()
    {
        PrepareRoom();
        runner.StartCoroutine(TestDrops());
    }

    private static IEnumerator TestDrops()
    {
        Bounds bounds = RunManager.Instance.Combat.area.bounds;
        string error = null;

        // Lo de otra prueba sigue en el suelo hasta el final del frame
        yield return null;

        foreach (Vector2 side in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
        {
            // Medio metro más allá de la pared
            Vector2 outside = (Vector2)bounds.center + (side * ((Vector2)bounds.extents + (Vector2.one * 0.5f)));
            GoldPickup.Create(outside, player, 1);
            AmmoPickup.Create(outside, player, 1);
            ItemPickup.Create(LoadItem("SharpBlade"), outside);
        }

        // Pegado a la pared izquierda: la munición no puede caer encima del oro
        GameObject enemy = SpawnStillEnemy("Squishy");
        enemy.transform.position = new Vector3(bounds.min.x + 0.5f, bounds.center.y + 3f, enemy.transform.position.z);
        EnemyStats stats = enemy.GetComponent<EnemyStats>();
        stats.goldDropChance = 1f;
        stats.ammoDropChance = 1f;
        PlayerAttack.HitDirect(player, enemy.GetComponent<EnemyCombat>(), 99999f);

        List<Transform> dropped = Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Select(pickup => pickup.transform)
            .Concat(Object.FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).Select(pickup => pickup.transform)).ToList();

        foreach (Transform drop in dropped)
        {
            Vector2 offset = drop.position - bounds.center;

            if (Mathf.Abs(offset.x) > bounds.extents.x - 0.9f || Mathf.Abs(offset.y) > bounds.extents.y - 0.9f)
                error ??= $"{drop.name} cae en {(Vector2)drop.position}, fuera o pegado a la pared";
        }

        if (dropped.Count != 14)
            error ??= $"hay {dropped.Count} cosas en el suelo y deberían ser 14";

        List<Transform> loot = dropped.FindAll(drop => Mathf.Abs(drop.position.y - bounds.center.y - 3f) < 0.1f);

        if (loot.Count != 2 || Vector2.Distance(loot[0].position, loot[1].position) < 0.9f)
            error ??= "el oro y la munición de un mismo enemigo caen juntos";

        yield return new WaitForSeconds(0.5f);
        PrepareRoomAgain();
        Report(CaseDrops, error, "todo a 1 m o más de las paredes");
    }
}
#endif
