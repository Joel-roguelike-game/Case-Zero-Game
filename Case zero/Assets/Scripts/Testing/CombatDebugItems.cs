#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

/*
 * CombatDebugItems (TEMPORAL)
 *
 * Pruebas de los objetos, los maletines, el despacho y su interfaz, solo en el editor.
 *
 * Como en las armas, los números esperados están escritos aquí y no se leen de los assets.
 */
public static partial class CombatDebug
{
    private const string CaseItemData = "datos de los objetos";
    private const string CaseItemChances = "rareza de los objetos por piso";
    private const string CaseItemStats = "poner y quitar los objetos";
    private const string CaseItemDamage = "objetos que cambian el daño";
    private const string CaseItemStatus = "objetos de rotura y sangrado";
    private const string CaseItemSurvival = "objetos de vida, parry y focus";
    private const string CaseItemKills = "objetos que se activan al matar";
    private const string CaseItemBoss = "El abismo contra un jefe";
    private const string CaseCasePlaces = "maletines de cada piso, con 6 a 8 salas";
    private const string CaseOpenCase = "abrir un maletín";
    private const string CaseItemHover = "ver los datos de un objeto";
    private const string CaseItemReplace = "cambiar un objeto con los huecos llenos";
    private const string CaseEffects = "ventajas y desventajas con reloj";
    private const string CaseOffice = "despacho";
    private const string CaseFiveWaves = "combate con maletín";
    private const string CaseSurvivalCase = "supervivencia mejorada con maletín";

    // Mínimo y máximo de maletines de cada piso, sin contar los fijos
    private static readonly int[] minCases = { 1, 0, 1, 1, 1, 1, 1, 1 };
    private static readonly int[] maxCases = { 1, 2, 2, 2, 2, 3, 3, 3 };

    // Cuántos ha puesto RunManager cada vez, por piso
    private static readonly Dictionary<int, List<int>> placedCases = new();
    private static string casesError;
    private static bool countingCases;
    private static int nextItem;

    private static List<MenuTest> CreateItemTests() => new()
    {
        new MenuTest { name = CaseItemData, prepare = PrepareItemData,
            help = "Automática: están los 46, con nombre, icono, estadísticas y pasiva desde los únicos." },
        new MenuTest { name = CaseItemChances, prepare = PrepareItemChances,
            help = "Automática: sortea 20000 rarezas en los pisos 1, 3, 5 y 8, y nunca sale un objeto que ya llevas." },
        new MenuTest { name = CaseItemStats, prepare = () => PrepareWeapon("Class_Levee", null, TestItemStats),
            help = "Automática (3 s): pone y quita cada objeto. Todo debe volver a como estaba." },
        new MenuTest { name = CaseItemDamage, prepare = () => PrepareWeapon("Class_Levee", null, TestItemDamage),
            help = "Automática (4 s): golpes con cada objeto que cambia el daño." },
        new MenuTest { name = CaseItemStatus, prepare = () => PrepareWeapon("Class_Levee", null, TestItemStatus),
            help = "Automática (14 s): explosión al romper la estabilidad, rotura más larga y sangrados." },
        new MenuTest { name = CaseItemSurvival, prepare = () => PrepareWeapon("Class_Levee", null, TestItemSurvival),
            help = "Automática (4 s): cura de emergencia, golpe mortal, energía del parry y focus al empezar una sala." },
        new MenuTest { name = CaseItemKills, prepare = () => PrepareWeapon("Class_Levee", null, TestItemKills),
            help = "Automática (3 s): munición, focus, velocidades, remate y la copia que explota." },
        new MenuTest { name = CaseItemBoss, prepare = () => PrepareBoss(10f, TestItemBoss),
            help = "Automática (14 s): al 20 % de vida, el jefe recibe un solo golpe extra." },
        new MenuTest { name = CaseCasePlaces, prepare = PrepareCasePlaces,
            help = "Automática (8 s): reparte los maletines de cada piso 40 veces y cuenta los despachos." },
        new MenuTest { name = CaseOpenCase, prepare = PrepareOpenCase,
            help = "Abre el maletín con Espacio y recoge el objeto. Míralo abajo, en los huecos." },
        new MenuTest { name = CaseItemHover, prepare = PrepareItemHover,
            help = "Sin atacar, pon el ratón sobre un objeto del suelo: sale al momento. En un hueco de abajo, tras 1 s." },
        new MenuTest { name = CaseItemReplace, prepare = PrepareItemReplace,
            help = "Llevas 6. Recoge el del suelo y cámbialo por otro: el que dejas se queda en el suelo." },
        new MenuTest { name = CaseEffects, prepare = PrepareEffects,
            help = "Mira encima de los huecos: 3 ventajas con flecha blanca y 1 desventaja roja. El reloj avanza." },
        new MenuTest { name = CaseOffice, prepare = PrepareOffice,
            help = "Un despacho: sin enemigos, de 3 a 6 cajas, un maletín y las puertas abiertas." },
        new MenuTest { name = CaseFiveWaves, prepare = () => PrepareCaseRoom("Room_Basic"),
            help = "Supera 3 o 4 oleadas, con más enemigos. El texto no dice cuántas hay, y al final sale un maletín. F1 permite quitar enemigos." },
        new MenuTest { name = CaseSurvivalCase, prepare = () => PrepareCaseRoom("Room_Survival"),
            help = "Aguanta 45 s. Se llama Supervivencia, sin más, y al final sale un maletín." }
    };

    // =========================
    // AYUDAS
    // =========================

    private static SOItem LoadItem(string file)
    {
        SOItem item = Resources.Load<SOItem>("Items/Item_" + file);

        if (item == null)
            Fail($"No se encuentra el objeto {file}");

        return item != null ? item.CreateCopy() : null;
    }

    // Deja al jugador solo con ese objeto
    private static SOItem HoldOnly(string file)
    {
        player.Items.Clear();
        SOItem item = LoadItem(file);
        player.Items.TryAdd(item);
        return item;
    }

    // Por cuánto multiplica el objeto un golpe normal del arma
    private static float HitRatio(EnemyCombat enemy, AttackType type)
    {
        bool isMelee = type == AttackType.Melee;
        float normal = isMelee ? MeleeDamage(player.weaponMelee.damagePercent) : RangedDamage(player.weaponRanged.damagePercent);
        PlayerAttack.HitWithWeapon(player, enemy, type);
        return weaponHits.FindLast(hit => hit.triggersOnHit).damage / normal;
    }

    private static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.005f;

    private static float HighestPlayerDamage => Mathf.Max(player.caCDmg.Current, player.distDmg.Current);

    // Suelta en fila los seis siguientes, de comunes a reliquias, para probarlos a mano
    private static void DropNextItems()
    {
        List<SOItem> items = SOItem.LoadAll().OrderBy(item => item.rarity).ThenBy(item => item.name).ToList();

        for (int i = 0; i < 6; i++, nextItem++)
        {
            Vector2 position = (Vector2)player.transform.position + new Vector2((i - 2.5f) * 4f, 3f);
            ItemPickup.Create(items[nextItem % items.Count].CreateCopy(), position);
        }
    }

    private static void CreateTestCase()
    {
        Briefcase.Create((Vector2)player.transform.position + (Vector2.up * 3f), new Vector2Int(30, 100));
    }

    // =========================
    // DATOS Y SORTEO
    // =========================

    private static void PrepareItemData()
    {
        PrepareRoom();
        List<SOItem> items = SOItem.LoadAll();
        int[] expected = { 10, 10, 9, 10, 7 };
        string error = null;

        for (int i = 0; i < expected.Length; i++)
        {
            int count = items.Count(item => (int)item.rarity == i);

            if (count != expected[i])
                error ??= $"hay {count} de rareza {(Rarity)i} y deberían ser {expected[i]}";
        }

        if (items.Select(item => item.DisplayName).Distinct().Count() != items.Count)
            error ??= "hay dos con el mismo nombre";

        foreach (SOItem item in items)
        {
            bool shouldHavePassive = item.rarity >= Rarity.Unique;

            if (item.stats.Count == 0 || item.Icon == null || string.IsNullOrWhiteSpace(item.StatsText))
                error ??= $"a {item.DisplayName} le faltan estadísticas o icono";
            else if (item.PassiveText != "" != shouldHavePassive)
                error ??= $"{item.DisplayName} {(shouldHavePassive ? "no tiene" : "tiene")} pasiva";
        }

        Report(CaseItemData, error, $"{items.Count} objetos completos");
    }

    private static void PrepareItemChances()
    {
        const int rolls = 20000;
        PrepareRoom();
        (int floor, float[] chances)[] expected =
        {
            (1, new[] { 37.2f, 31.9f, 30.9f, 0f, 0f }),
            (3, new[] { 30f, 29.2f, 36.1f, 4.6f, 0f }),
            (5, new[] { 22.8f, 26.7f, 42f, 6.8f, 1.6f }),
            (8, new[] { 11.7f, 23.3f, 52.5f, 10f, 2.5f })
        };
        string error = null;
        string detail = "";

        foreach (var (floor, chances) in expected)
        {
            float[] real = new float[chances.Length];

            for (int i = 0; i < rolls; i++)
                real[(int)SOProgression.RollRarity(rarity => SOProgression.Current.GetItemChance(rarity, floor))] += 100f / rolls;

            detail += $"piso {floor}: {ToText(real)}. ";

            for (int i = 0; i < chances.Length; i++)
                if (Mathf.Abs(real[i] - chances[i]) > 1.5f || (chances[i] == 0f && real[i] > 0f))
                    error ??= $"piso {floor}, {(Rarity)i}: {real[i]:F1} % y debería ser {chances[i]} %";
        }

        // Con seis reliquias en los huecos, nunca repite ninguna
        foreach (SOItem relic in SOItem.LoadAll().FindAll(item => item.rarity == Rarity.Relic).Take(6))
            player.Items.TryAdd(relic.CreateCopy());

        for (int i = 0; i < 300; i++)
        {
            SOItem item = SOItem.Roll(player.Items, 8);

            if (item == null || player.Items.Has(item))
                error ??= "sale un objeto que ya llevas";

            Object.Destroy(item);
        }

        player.Items.Clear();
        Report(CaseItemChances, error, detail);
    }

    // =========================
    // INVENTARIO
    // =========================

    private static float[] GetAllStats()
    {
        return Enum.GetValues(typeof(StatType)).Cast<StatType>().Select(type => player.GetStat(type).Current).ToArray();
    }

    private static IEnumerator TestItemStats()
    {
        string error = null;
        yield return null;
        float[] before = GetAllStats();

        foreach (SOItem asset in SOItem.LoadAll())
        {
            player.currentHp = player.maxHP.Current / 2f;
            player.Items.TryAdd(asset.CreateCopy());

            if (player.Items.Items.Count != 1 || !Near(player.currentHp / player.maxHP.Current, 0.5f))
                error ??= $"{asset.DisplayName}: no se guarda, o la vida no sigue a la mitad";
            else if (player.Items.TryAdd(asset.CreateCopy()))
                error ??= $"{asset.DisplayName}: se pueden llevar dos iguales";

            // Las pasivas que miran algo sin parar lo aplican en el siguiente frame
            yield return null;

            if (player.caCDmg.FlatBonus != 0f || player.distDmg.FlatBonus != 0f)
                error ??= $"{asset.DisplayName}: suma daño base, y ningún objeto debe hacerlo";

            player.Items.Clear();
            float[] after = GetAllStats();

            for (int i = 0; i < before.Length; i++)
                if (!Near(before[i], after[i]))
                    error ??= $"{asset.DisplayName}: al quitarlo, {(StatType)i} pasa de {before[i]} a {after[i]}";
        }

        string[] files = { "SharpBlade", "PiercingTips", "SpikedRing", "ChippedTip", "LeatherGrip", "HammerSpring" };

        foreach (string file in files)
            player.Items.TryAdd(LoadItem(file));

        if (!player.Items.IsFull || player.Items.TryAdd(LoadItem("StrongCoffee")))
            error ??= "cabe un séptimo";

        if (!Near(player.caCDmg.Current, player.caCDmg.Base * 1.1f))
            error ??= $"Hoja afilada: el daño es {player.caCDmg.Current} y debería ser {player.caCDmg.Base * 1.1f}";

        player.currentHp = player.maxHP.Current;
        player.Items.Clear();
        Report(CaseItemStats, error, "ninguno deja restos, y caben 6");
    }

    // =========================
    // PASIVAS
    // =========================

    private static IEnumerator TestItemDamage()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(Vector2.right * 3f, Vector2.right * 5f);
        EnemyCombat a = targets[0];
        EnemyCombat b = targets[1];
        EnemyStats bStats = b.GetComponent<EnemyStats>();
        string error = null;

        HoldOnly("WillToLive");
        float full = HitRatio(a, AttackType.Melee);
        player.currentHp = player.maxHP.Current * 0.4f;
        float half = HitRatio(a, AttackType.Melee);
        player.currentHp = player.maxHP.Current;

        if (!Near(full, 1f) || !Near(half, 1.12f))
            error ??= $"Ganas de vivir: x{full:F2} con la vida llena y x{half:F2} con poca";

        HoldOnly("WantedVeyra");
        bStats.currentHealth = 50000f;
        float strongest = HitRatio(a, AttackType.Melee);
        float weaker = HitRatio(b, AttackType.Melee);

        if (!Near(strongest, 1.12f) || !Near(weaker, 1f))
            error ??= $"Cartel de Veyra: x{strongest:F2} al de más vida y x{weaker:F2} al otro";

        HoldOnly("VampireSlayer");
        bStats.currentHealth = 30000f;
        float ranged = HitRatio(b, AttackType.Ranged);
        float melee = HitRatio(b, AttackType.Melee);
        bStats.currentHealth = bStats.baseHealth;

        if (!Near(ranged, 1.2f) || !Near(melee, 1f))
            error ??= $"Munición matavampiros: x{ranged:F2} a distancia y x{melee:F2} cuerpo a cuerpo";

        HoldOnly("SpectralRounds");
        weaponHits.Clear();
        PlayerAttack.HitWithWeapon(player, a, AttackType.Ranged);
        List<DamageContext> chained = weaponHits.FindAll(hit => hit.target == b);

        if (chained.Count != 1 || weaponHits.Count != 2 || !Same(chained[0].damage, DirectHits(a)[0] * 0.25f))
            error ??= $"Munición espectral: hay {chained.Count} saltos y {weaponHits.Count} daños";

        HoldOnly("ApocalipsSeal");
        player.currentFocus = player.maxFocus.Current;
        player.ConsumeFocus(10f);
        float seal = HitRatio(a, AttackType.Melee);

        if (!Near(seal, 1.25f))
            error ??= $"Sello de Apocalips: x{seal:F2} tras la activa";

        HoldOnly("EliasBirth");
        player.currentFocus = 200f;
        player.ConsumeFocus(100f);

        if (!Same(player.currentFocus, 125f) || !Near(player.caCDmg.Current, player.caCDmg.Base * 1.35f))
            error ??= $"El nacimiento de Elias: quedan {player.currentFocus:F0} de focus y {player.caCDmg.Current:F1} de daño";

        HoldOnly("SealPlush");
        player.gold = 450;
        yield return null;
        yield return null;

        if (!Near(player.caCDmg.Current, player.caCDmg.Base * 1.05f))
            error ??= $"Peluche de foca: con 450 de oro el daño es {player.caCDmg.Current:F1}";

        player.gold = 0;
        HoldOnly("BloodsuckerFangs");
        yield return null;
        yield return null;
        // Un 20 % del objeto y un 1 % por cada 15 de vida
        float expected = player.distDmg.Base * (1.2f + (Mathf.Floor(player.maxHP.Current / 15f) / 100f));

        if (!Same(player.distDmg.Current, expected))
            error ??= $"Colmillos chupasangre: el daño a distancia es {player.distDmg.Current:F1} y debería ser {expected:F1}";

        HoldOnly("VireliaEye");
        yield return null;
        float critDamage = player.critDamage.Current;
        player.critChance.SetFixed(noCritSource, 120f);
        yield return null;
        yield return null;

        if (!Same(player.critDamage.Current - critDamage, 50f))
            error ??= $"Ojo de Virelia: con 120 de crítico suma {player.critDamage.Current - critDamage:F0} de daño crítico y deberían ser 50";

        player.critChance.SetFixed(noCritSource, 0f);
        HoldOnly("Frenzy");
        yield return null;
        yield return null;

        if (!Near(player.atkSpeedCaC.Current, player.atkSpeedCaC.Base * 1.05f) || !Near(player.atkSpeedDist.Current, player.atkSpeedDist.Base * 1.3f) || !Near(player.maxHP.Current, player.maxHP.Base * 0.8f))
            error ??= $"Frenetismo: velocidades {player.atkSpeedCaC.Current:F2} y {player.atkSpeedDist.Current:F2}, vida {player.maxHP.Current:F0}";

        HoldOnly("WhusFigurine");
        CombatEvents.OnDash?.Invoke(player);
        float dodged = HitRatio(a, AttackType.Melee);
        yield return new WaitForSeconds(1.4f);
        float later = HitRatio(a, AttackType.Melee);

        if (!Near(dodged, 1.2f) || !Near(later, 1f))
            error ??= $"Figurita de Whus: x{dodged:F2} tras esquivar y x{later:F2} al acabar";

        player.Items.Clear();
        Report(CaseItemDamage, error, "11 objetos con su daño justo");
    }

    private static IEnumerator TestItemStatus()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(Vector2.right * 3f, Vector2.right * 4.2f, Vector2.left * 6f);
        EnemyCombat a = targets[0];
        EnemyCombat b = targets[1];
        EnemyCombat c = targets[2];
        string error = null;

        // La explosión busca por colliders, y hasta el siguiente paso de física siguen donde
        // aparecieron los enemigos
        yield return new WaitForFixedUpdate();
        yield return null;

        HoldOnly("RhakFigurine");
        a.GetComponent<EnemyStats>().currentStability = 1f;
        weaponHits.Clear();
        PlayerAttack.HitWithWeapon(player, a, AttackType.Melee);
        float explosion = HighestPlayerDamage * 2f;
        List<DamageContext> blasts = weaponHits.FindAll(hit => !hit.triggersOnHit);

        if (blasts.Count != 2 || blasts.Exists(hit => hit.target == c || !Same(hit.damage, explosion)))
            error ??= $"Figurita de Rhak: {blasts.Count} golpes de explosión, [{ToText(blasts.ConvertAll(hit => hit.damage))}], y deberían ser 2 de {explosion:F1}";

        HoldOnly("FatigueTouch");
        EnemyStats cStats = c.GetComponent<EnemyStats>();
        cStats.currentStability = 1f;
        PlayerAttack.HitWithWeapon(player, c, AttackType.Melee);
        float brokenAt = Time.time;

        // Mientras tanto, los sangrados en los otros dos
        HoldOnly("CrystalBlade");
        float weak = player.caCDmg.Current * 0.2f;
        weaponHits.Clear();
        PlayerAttack.HitWithWeapon(player, a, AttackType.Melee);
        yield return new WaitForSeconds(1.2f);
        error ??= CheckDot("Hoja cristalizada", a, 1, weak, DotType.Bleed);

        HoldOnly("PhelSoul");
        float strong = player.caCDmg.Current * 0.5f;
        weaponHits.Clear();
        PlayerAttack.HitWithWeapon(player, a, AttackType.Melee);
        PlayerAttack.HitWithWeapon(player, b, AttackType.Melee);
        yield return new WaitForSeconds(1.1f);
        error ??= CheckDot("Alma de Phel, al que ya sangraba", a, 1, weak, DotType.Bleed) ??
                  CheckDot("Alma de Phel, al que no", b, 1, strong, DotType.Bleed);

        // Un sangrado flojo no debe pisar al fuerte
        weaponHits.Clear();
        EnemyDotController.Apply(b, DotType.Bleed, player, 0.1f, 5f);
        yield return new WaitForSeconds(1.1f);
        error ??= CheckDot("un sangrado flojo sobre otro fuerte", b, 1, strong, DotType.Bleed);
        player.Items.Clear();

        yield return new WaitForSeconds(Mathf.Max(0f, brokenAt + 6.5f - Time.time));
        bool stillBroken = cStats.stabilityBroken;
        yield return new WaitForSeconds(1.5f);

        if (!stillBroken || cStats.stabilityBroken)
            error ??= $"Fatiga al contacto: a los 6,5 s {(stillBroken ? "sigue" : "ya no está")} rota, y a los 8 s {(cStats.stabilityBroken ? "sigue" : "no")}";

        Report(CaseItemStatus, error, "explosión, 7,5 s de rotura y sangrados que no se pisan");
    }

    private static IEnumerator TestItemSurvival()
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        string error = null;

        HoldOnly("PureHeart");
        SetHealthPart(0.3f);
        health.TakeDamage(player.maxHP.Current * 0.1f);

        if (!Near(player.currentHp / player.maxHP.Current, 0.5f))
            error ??= $"Corazón puro: deja la vida al {player.currentHp / player.maxHP.Current * 100f:F0} % y debería curar hasta el 50 %";

        yield return new WaitForSeconds(1.1f);
        SetHealthPart(0.3f);
        health.TakeDamage(player.maxHP.Current * 0.1f);

        if (!Near(player.currentHp / player.maxHP.Current, 0.2f))
            error ??= "Corazón puro: cura dos veces en el mismo piso";

        yield return new WaitForSeconds(1.1f);
        SOItem heart = HoldOnly("UnbreakableHeart");
        SetHealthPart(1f);
        health.TakeDamage(99999f);

        if (health.IsDead)
        {
            Fail($"{CaseItemSurvival}: Corazón inquebrantable no evita la muerte");
            yield break;
        }

        if (!Same(player.currentHp, 1f))
            error ??= $"Corazón inquebrantable: deja {player.currentHp:F1} de vida y debería dejar 1";

        // Pasado 1 s ya no protege el parpadeo normal, solo el objeto
        yield return new WaitForSeconds(1.2f);

        if (health.TakeDamage(10f))
            error ??= "Corazón inquebrantable: no hace invulnerable";

        player.Items.Clear();
        player.Items.TryAdd(heart);

        if (heart.PreventDeath())
            error ??= "Corazón inquebrantable: se recarga al soltarlo y cogerlo";

        SetHealthPart(1f);
        HoldOnly("CrackedMirror");
        player.currentStamina = 0f;
        CombatEvents.OnParry?.Invoke(player);
        CombatEvents.OnParrySuccess?.Invoke(player, null);
        CombatEvents.OnParrySuccess?.Invoke(player, null);
        float once = player.currentStamina / player.maxStamina.Current;
        CombatEvents.OnParry?.Invoke(player);
        CombatEvents.OnParrySuccess?.Invoke(player, null);
        float twice = player.currentStamina / player.maxStamina.Current;

        if (!Near(once, 0.2f) || !Near(twice, 0.4f))
            error ??= $"Espejo agrietado: un parry da {once * 100f:F0} % y dos, {twice * 100f:F0} %";

        HoldOnly("DustyBadge");
        player.currentFocus = 0f;
        CombatEvents.OnRoomStarted?.Invoke();

        if (!Same(player.currentFocus, player.maxFocus.Current * 0.15f))
            error ??= $"Chapa polvorienta: da {player.currentFocus:F1} de focus y debería dar {player.maxFocus.Current * 0.15f:F1}";

        player.Items.Clear();
        RefillPlayer();
        Report(CaseItemSurvival, error, "cura una vez por piso, evita una muerte, y da energía y focus");
    }

    private static void SetHealthPart(float part)
    {
        player.currentHp = player.maxHP.Current * part;
    }

    private static IEnumerator TestItemKills()
    {
        List<EnemyCombat> targets = SpawnMeleeTargets(Vector2.right * 2.5f, Vector2.right * 9f, Vector2.left * 9f);
        EnemyCombat a = targets[0];
        string error = null;

        SOItem badge = HoldOnly("SeniorBadge");
        player.currentFocus = 0f;
        badge.OnKill(a);

        if (!Same(player.currentFocus, 5f) || player.Effects.Active.Count != 2)
            error ??= $"Chapa de detective senior: da {player.currentFocus:F1} de focus y {player.Effects.Active.Count} mejoras";

        HoldOnly("WantedJarek").OnKill(a);

        if (!Near(player.atkSpeedCaC.Current, player.atkSpeedCaC.Base * 1.4f) || !Near(player.atkSpeedDist.Current, player.atkSpeedDist.Base * 1.2f))
            error ??= $"Cartel de Jarek: velocidades {player.atkSpeedCaC.Current:F2} y {player.atkSpeedDist.Current:F2}";

        SOItem adrenaline = HoldOnly("Adrenaline");

        for (int i = 0; i < 3; i++)
            adrenaline.OnKill(a);

        // 6 % del objeto y dos cargas de 1,67 %
        float adrenalineSpeed = player.moveSpeed.Base * 1.0934f;

        if (!Near(player.moveSpeed.Current, adrenalineSpeed))
            error ??= $"Adrenalina: 3 muertes dejan la velocidad en {player.moveSpeed.Current:F2} y debería ser {adrenalineSpeed:F2}";

        // Con el focus lleno, bajarle la vida a mano no confunde a la comprobación del focus
        RefillPlayer();
        HoldOnly("SilverRounds");
        player.critChance.SetFixed(noCritSource, 100f);
        player.currentAmmo = 0;
        targets[1].GetComponent<EnemyStats>().currentHealth = 1f;
        PlayerAttack.HitWithWeapon(player, targets[1], AttackType.Ranged);
        int ammo = Mathf.RoundToInt(player.weaponRanged.maxAmmo * 0.02f);

        if (player.currentAmmo != ammo)
            error ??= $"Munición plateada: devuelve {player.currentAmmo} balas y deberían ser {ammo}";

        // Otra muerte enseguida, antes de los 15 s
        EnemyCombat second = SpawnMeleeTargets(Vector2.up * 4f)[0];
        second.GetComponent<EnemyStats>().currentHealth = 1f;
        PlayerAttack.HitWithWeapon(player, second, AttackType.Ranged);
        player.critChance.SetFixed(noCritSource, 0f);

        if (player.currentAmmo != ammo)
            error ??= $"Munición plateada: matar otra vez enseguida la deja en {player.currentAmmo} balas, y debería seguir en {ammo}";

        HoldOnly("Abyss");
        EnemyStats weak = targets[2].GetComponent<EnemyStats>();
        weak.baseHealth = 100f;
        weak.currentHealth = 100f;
        PlayerAttack.HitDirect(player, targets[2], 75f);
        bool tooSoon = targets[2].health.isDead;
        PlayerAttack.HitDirect(player, targets[2], 10f);

        if (tooSoon || !targets[2].health.isDead)
            error ??= $"El abismo: {(tooSoon ? "mata con un 25 % de vida" : "no mata con un 15 %")}";

        HoldOnly("LiarMask");
        weaponHits.Clear();
        CombatEvents.OnDash?.Invoke(player);
        yield return new WaitForSeconds(0.7f);

        if (weaponHits.Count != 1 || weaponHits[0].target != a || !Same(weaponHits[0].damage, HighestPlayerDamage))
            error ??= $"Máscara de Liar: {weaponHits.Count} golpes de la copia, [{ToText(weaponHits.ConvertAll(hit => hit.damage))}], y debería ser 1 de {HighestPlayerDamage:F1}";

        player.Items.Clear();
        RefillPlayer();
        Report(CaseItemKills, error, "focus, velocidades, munición, remate y copia");
    }

    // El jefe de prueba tiene 900 de vida: el 20 % son 180
    private static IEnumerator TestItemBoss(Boss boss)
    {
        HoldOnly("Abyss");

        for (int i = 0; i < 4; i++)
        {
            HitBoss(boss, 9999f);
            yield return new WaitForSeconds(2.6f);
        }

        yield return new WaitForSeconds(0.2f);
        float expected = 180f - (HighestPlayerDamage * 5f);
        float first = boss.Stats.currentHealth;
        HitBoss(boss, 1f);
        yield return new WaitForSeconds(0.2f);
        float second = boss.Stats.currentHealth;
        string error = null;

        if (!Same(first, expected) || !Same(second, expected - 1f))
            error = $"al jefe le quedan {first:F1} y después {second:F1}, y deberían ser {expected:F1} y {expected - 1f:F1}";

        player.Items.Clear();
        RemoveEnemies();
        FinishBossTest(boss, CaseItemBoss, error, $"un solo golpe de {HighestPlayerDamage * 5f:F0}");
    }

    // =========================
    // MALETINES Y SALAS
    // =========================

    // RunManager avisa cada vez que reparte los de un piso
    private static void CheckCasesPlaced(int floor, HashSet<int> places)
    {
        int first = floor == 1 ? 1 : floorEnds[floor - 2] + 1;

        if (!placedCases.TryGetValue(floor, out List<int> counts))
            placedCases[floor] = counts = new List<int>();

        counts.Add(places.Count);
        casesError = null;

        if (places.Count < minCases[floor - 1] || places.Count > maxCases[floor - 1])
            casesError = $"piso {floor}: hay {places.Count} y deberían ser de {minCases[floor - 1]} a {maxCases[floor - 1]}";

        foreach (int place in places)
            if (place < first || place == 1 || place >= floorEnds[floor - 1] || Array.IndexOf(restRooms, place) >= 0)
                casesError = $"piso {floor}: hay uno en la sala {place} de la run, que no es normal";

        if (casesError != null)
            Fail($"Maletines, {casesError}");
        else if (!countingCases)
            Info($"Maletines del piso {floor}: {(places.Count == 0 ? "ninguno" : $"salas {string.Join(", ", places.OrderBy(place => place))} de la run")}");
    }

    private static void PrepareCasePlaces()
    {
        PrepareRoom();
        runner.StartCoroutine(TestCasePlaces());
    }

    // Cambiar de piso obliga a repartirlos otra vez
    private static IEnumerator TestCasePlaces()
    {
        const int repeats = 40;
        string error = null;
        int offices = 0;
        placedCases.Clear();
        casesError = null;
        countingCases = true;

        for (int i = 0; i < repeats; i++)
        {
            for (int floor = 1; floor <= 8; floor++)
            {
                SetRoomNumber(floor == 1 ? 1 : floorEnds[floor - 2] + 1);
                CompleteRoom();
                error ??= casesError;

                if (doorsFailed)
                    error ??= "las puertas están mal";

                foreach (Interactable item in Interactable.All)
                    if (item is RoomDoor door && door.Room is SORoomOffice)
                        offices++;

                // Las puertas anteriores no desaparecen hasta el final del frame
                yield return null;
            }
        }

        countingCases = false;

        string detail = "";

        for (int floor = 1; floor <= 8; floor++)
        {
            List<int> counts = placedCases[floor];
            detail += $"{counts.Min()}-{counts.Max()} ";

            if (counts.Min() != minCases[floor - 1] || counts.Max() != maxCases[floor - 1])
                error ??= $"en el piso {floor} salen de {counts.Min()} a {counts.Max()} y deberían llegar de {minCases[floor - 1]} a {maxCases[floor - 1]}";
        }

        if (offices == 0)
            error ??= "nunca sale un despacho";

        SetRoomNumber(1);
        CompleteRoom();
        Report(CaseCasePlaces, error, $"{detail}y {offices} despachos en {repeats * 8} salas");
    }

    // Briefcase avisa al abrirse
    private static void CheckCaseOpened(Briefcase briefcase, int gold, SOItem item)
    {
        bool isBoss = RunManager.Instance.Combat.room is SORoomBoss;
        int min = isBoss ? 100 : 30;
        int max = isBoss ? 300 : 100;

        if (gold < min || gold > max)
            Fail($"Maletín: da {gold} de oro y debería dar entre {min} y {max}");
        else if (item == null || player.Items.Has(item))
            Fail($"Maletín: {(item == null ? "no da ningún objeto" : $"da {item.DisplayName}, que ya llevas")}");
        else
        {
            Info($"Maletín: {gold} de oro y {item.DisplayName} ({item.rarity})");
            PassCase(CaseOpenCase, $"{gold} de oro y {item.DisplayName}");
        }
    }

    private static void PrepareOpenCase()
    {
        PrepareRoom();
        CreateTestCase();
    }

    private static void PrepareCaseRoom(string roomName)
    {
        PrepareRoom();
        RunManager.Instance.Combat.HasExtraCase = true;
        StartRoom(roomName, true);
        runner.StartCoroutine(WatchCaseRoom(roomName));
    }

    // Espera a que se complete jugándola, y mira cómo ha sido
    private static IEnumerator WatchCaseRoom(string roomName)
    {
        RoomCombat room = RunManager.Instance.Combat;
        string shown = "";

        while (!room.IsCleared)
        {
            shown = GameObject.Find("RoomText").GetComponentInChildren<TMPro.TextMeshProUGUI>().text;
            yield return null;
        }

        string error = null;
        bool isSurvival = roomName == "Room_Survival";

        Briefcase briefcase = Object.FindFirstObjectByType<Briefcase>();

        if (briefcase == null)
            error = "no deja ningún maletín";
        else if (Vector2.Distance(briefcase.transform.position, room.GetCasePosition()) > 0.01f)
            error = "el maletín no está delante de las puertas";
        else if (isSurvival && Time.time - survivalStart < 44f)
            error = $"dura {Time.time - survivalStart:F0} s";
        else if (!isSurvival && lastWave != 3)
            error = $"termina en la oleada {lastWave}";
        else if (shown.Contains("/5") || shown.Contains(Texts.Get("room.SurvivalPlus")))
            error = $"el texto delata la sala: {shown}";

        Report(isSurvival ? CaseSurvivalCase : CaseFiveWaves, error, "al terminar deja un maletín, sin avisar antes");
    }

    private static void PrepareOffice()
    {
        PrepareRoom();
        runner.StartCoroutine(TestOffice());
    }

    private static IEnumerator TestOffice()
    {
        // Lo que quita PrepareRoom sigue ahí hasta el final del frame
        yield return null;
        StartRoom("Room_Office");
        yield return null;
        yield return null;
        int blocks = Object.FindObjectsByType<BreakableBlock>(FindObjectsSortMode.None).Length;
        int cases = Object.FindObjectsByType<Briefcase>(FindObjectsSortMode.None).Length;
        string error = null;

        if (blocks < 3 || blocks > 6)
            error = $"hay {blocks} cajas";
        else if (cases != 1)
            error = $"hay {cases} maletines";
        else if (EnemyCombat.Alive.Count > 0 || !RunManager.Instance.Combat.IsCleared)
            error = "hay enemigos o las puertas no se abren";

        Report(CaseOffice, error, $"{blocks} cajas y un maletín");
    }

    // =========================
    // INTERFAZ
    // =========================

    private static void PrepareItemHover()
    {
        PrepareRoom();
        player.Items.TryAdd(LoadItem("CrystalBlade"));
        player.Items.TryAdd(LoadItem("SharpBlade"));
        Vector2 center = player.transform.position;
        ItemPickup.Create(LoadItem("SealPlush"), center + new Vector2(-4f, 3f));
        ItemPickup.Create(LoadItem("SilverBlade"), center + new Vector2(4f, 3f));
        runner.StartCoroutine(WatchHover());
    }

    private static IEnumerator WatchHover()
    {
        bool seenGround = false;
        bool seenSlot = false;

        while (!seenGround || !seenSlot)
        {
            yield return null;
            GameObject canvas = GameObject.Find("ItemPanelCanvas");
            ItemPanel panel = canvas.GetComponentInChildren<ItemPanel>();

            if (panel == null)
                continue;

            Rect rect = GetScreenRect((RectTransform)panel.transform);

            if (rect.xMin < -1f || rect.yMin < -1f || rect.xMax > Screen.width + 1f || rect.yMax > Screen.height + 1f)
            {
                Fail($"{CaseItemHover}: el panel se sale de la ventana");
                yield break;
            }

            if (player.Items.Has(panel.Shown))
                seenSlot = true;
            else
                seenGround = true;
        }

        PassCase(CaseItemHover, "el del suelo y el de un hueco, dentro de la ventana");
    }

    private static void PrepareItemReplace()
    {
        PrepareRoom();

        foreach (string file in new[] { "SharpBlade", "PolishedRounds", "PureHeart", "WantedJarek", "Frenzy", "CleanBandages" })
            player.Items.TryAdd(LoadItem(file));

        ItemPickup.Create(LoadItem("LiarMask"), player.transform.position + (Vector3.up * 3f));
        runner.StartCoroutine(WatchReplace(LoadItem("LiarMask"), player.Items.Items.ToList()));
    }

    private static IEnumerator WatchReplace(SOItem wanted, List<SOItem> before)
    {
        while (!player.Items.Has(wanted))
            yield return null;

        // Destroy espera al final del frame
        yield return null;
        SOItem left = before.Find(item => !player.Items.Has(item));
        List<ItemPickup> ground = Object.FindObjectsByType<ItemPickup>(FindObjectsSortMode.None).ToList();
        string error = null;

        if (player.Items.Items.Count != 6 || left == null)
            error = $"hay {player.Items.Items.Count} objetos en los huecos";
        else if (ground.Count != 1 || ground[0].Item != left)
            error = $"en el suelo hay {ground.Count} objetos y debería estar {left.DisplayName}";
        else if (Time.timeScale != 1f || !IsInputActive())
            error = "la partida no continúa";

        Report(CaseItemReplace, error, $"entra {wanted.DisplayName} y {left?.DisplayName} se queda en el suelo");
    }

    private static void PrepareEffects()
    {
        PrepareRoom();
        player.Effects.Add(runner, StatType.MoveSpeed, 10f);
        player.Effects.Add(runner, StatType.AllDamage, 6f);
        player.Effects.Add(runner, StatType.CritChance, 8f);
        player.Effects.Add(testGroups, StatType.MeleeSpeed, 7f, false);
        runner.StartCoroutine(WatchEffects());
    }

    private static IEnumerator WatchEffects()
    {
        yield return new WaitForSeconds(0.5f);
        Transform hud = Object.FindFirstObjectByType<ItemsHUD>().transform;
        int shown = CountEffects(hud);
        yield return new WaitForSeconds(9.8f);
        int left = CountEffects(hud);
        string error = shown != 4 || left != 0 ? $"se ven {shown} al empezar y {left} al acabar, y deberían ser 4 y 0" : null;
        Report(CaseEffects, error, "4 efectos, y cada uno se va a su tiempo");
    }

    private static int CountEffects(Transform hud)
    {
        int count = 0;

        foreach (Transform child in hud)
            if (child.name.StartsWith("Effect") && child.gameObject.activeSelf)
                count++;

        return count;
    }
}
#endif
