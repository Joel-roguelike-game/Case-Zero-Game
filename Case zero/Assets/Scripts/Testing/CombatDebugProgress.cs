#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/*
 * CombatDebugProgress (TEMPORAL)
 *
 * Pruebas de niveles, experiencia, enemigos por piso y pistas, solo en el editor. Los
 * números esperados están copiados del diseño, no leídos de SOProgression.
 */
public static partial class CombatDebug
{
    private const string CaseLevels = "subir de nivel";
    private const string CaseEnemyLevels = "nivel y vida de los enemigos por piso";
    private const string CaseEnemyXp = "experiencia de cada enemigo";
    private const string CaseClueChances = "rarezas y valores de las pistas";
    private const string CaseClueEffects = "efecto de cada pista";
    private const string CaseReroll = "cambiar las cartas por oro";
    private const string CaseLevelSquare = "nivel junto a la vida del enemigo";
    private const string CaseChooseClues = "elegir pistas al completar la sala";

    // De común a reliquia: el mínimo de cada rareza. Su máximo es una décima menos que el siguiente
    private static readonly Dictionary<StatType, float[]> clueMinimums = new()
    {
        [StatType.MaxHealth] = new[] { 2.3f, 4.5f, 7.5f, 8.6f, 11.3f },
        [StatType.MeleeDamage] = new[] { 3f, 4.5f, 6f, 7.5f, 9.8f },
        [StatType.RangedDamage] = new[] { 3.8f, 5.3f, 6.8f, 8.3f, 10.5f },
        [StatType.MaxStamina] = new[] { 5.3f, 7.5f, 9.8f, 12f, 15f },
        [StatType.StaminaRegen] = new[] { 3f, 4.5f, 6f, 7.5f, 9.8f },
        [StatType.MeleeSpeed] = new[] { 1.9f, 3.3f, 4.8f, 6.1f, 8.5f },
        [StatType.RangedSpeed] = new[] { 1.9f, 3.3f, 4.8f, 6.1f, 8.5f },
        [StatType.CritChance] = new[] { 2.5f, 4.2f, 5.8f, 7.5f, 10f },
        [StatType.CritDamage] = new[] { 6.3f, 9.4f, 12.5f, 15.6f, 20f },
        [StatType.MoveSpeed] = new[] { 1.1f, 1.9f, 2.6f, 3.4f, 4.5f },
        [StatType.FocusGain] = new[] { 2.3f, 4.5f, 7.5f, 8.6f, 11.3f }
    };

    private static List<MenuTest> CreateProgressTests() => new()
    {
        new MenuTest { name = CaseReroll, prepare = PrepareReroll,
            help = "Automática (4 s): no toques nada. Con 75 de oro cambia las cartas 3 veces, por 10, 20 y 40." },
        new MenuTest { name = CaseLevelSquare, prepare = PrepareLevelSquare,
            help = "Automática: un Bruiser de nivel 3 y otro de nivel 17. Mira si se lee el número." },
        new MenuTest { name = CaseLevels, prepare = PrepareLevels,
            help = "Automática: sube a Levee al nivel 3 y después al 30. Mira la barra de experiencia." },
        new MenuTest { name = CaseEnemyLevels, prepare = PrepareEnemyLevels,
            help = "Automática: nivel en los 8 pisos con cada Peligro, y vida, daño y firmeza en el I." },
        new MenuTest { name = CaseEnemyXp, prepare = PrepareEnemyXp,
            help = "Automática (4 s): mata a un enemigo de cada tipo a nivel 5, y a un invocado." },
        new MenuTest { name = CaseClueChances, prepare = PrepareClueChances,
            help = "Automática: sortea 30 000 elecciones y cuenta las rarezas." },
        new MenuTest { name = CaseClueEffects, prepare = PrepareClueEffects,
            help = "Automática: aplica una reliquia de cada tipo y mira cuánto cambia." },
        new MenuTest { name = CaseChooseClues, prepare = PrepareChooseClues,
            help = "Has subido 2 niveles y tienes 30 de oro. Elige una carta en cada pantalla, o cámbialas antes." }
    };

    // =========================
    // NIVELES
    // =========================

    private static float ExpectedXpCost(int level)
    {
        float cost = 200f;

        for (int i = 2; i <= level; i++)
            cost += 30f + (12f * i);

        return cost;
    }

    private static void PrepareLevels()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        string error = null;

        // Del 1 al 3 cuesta 200 + 254, y sobran 10. Con 60 de vida perdida
        player.currentHp = 40f;
        player.GainXp(464f);

        if (player.level != 3 || !Same(player.xP, 10f))
            error = $"con 464 de experiencia queda a nivel {player.level} con {player.xP:F0}, y debería ser el 3 con 10";
        else if (!Same(player.maxHP.Current, 114f) || !Near(player.caCDmg.Current, 11.446f) || !Near(player.distDmg.Current, 17.168f))
            error = $"a nivel 3 tiene {player.maxHP.Current:F1} de vida y {player.caCDmg.Current:F2} y {player.distDmg.Current:F2} de daño, y deberían ser 114, 11,45 y 17,17";
        else if (!Same(player.currentHp, 54f))
            error = $"tenía 40 de vida y tiene {player.currentHp:F1}: debería curarse solo los 14 ganados";
        else if (player.PendingClues.Count != 2)
            error = $"hay {player.PendingClues.Count} pistas pendientes y deberían ser 2";

        for (int level = 3; level < 30; level++)
        {
            if (!Same(player.XpToNextLevel, ExpectedXpCost(level)))
                error ??= $"el nivel {level} cuesta {player.XpToNextLevel:F0} y debería costar {ExpectedXpCost(level):F0}";

            player.GainXp(player.XpToNextLevel - player.xP);

            if (player.level != level + 1)
                error ??= $"con la experiencia justa no pasa del nivel {level}";

            // De 10 a 39,4: con 7 % fijo serían 26,8. Desde el 25 cada nivel suma 1,75
            if (player.level == 25 && !Same(player.caCDmg.Current, 39.4f))
                error ??= $"a nivel 25 tiene {player.caCDmg.Current:F1} de daño cuerpo a cuerpo y debería tener 39,4";
        }

        player.GainXp(100000f);

        if (player.level != 30 || player.xP != 0f || !Same(player.maxHP.Current, 303f))
            error ??= $"en el máximo queda a nivel {player.level}, con {player.xP:F0} de experiencia y {player.maxHP.Current:F0} de vida";
        else if (!Same(player.caCDmg.Current, 48.15f) || !Same(player.distDmg.Current, 57.78f))
            error ??= $"a nivel 30 tiene {player.caCDmg.Current:F1} y {player.distDmg.Current:F1} de daño, y deberían ser 48,2 y 57,8";

        Report(CaseLevels, error, "vida, 7 % de la base por nivel; daño, del 7 al 17,5 %. La experiencia sobrante se conserva y el máximo es 30");
    }

    // =========================
    // ENEMIGOS
    // =========================

    private static void PrepareEnemyLevels()
    {
        // Al acabar cada piso, en Peligro I
        int[] levels = { 3, 5, 7, 9, 11, 13, 15, 17 };
        float[] bruiserHealth = { 75.6f, 143f, 222.6f, 329.9f, 465.1f, 623.1f, 792.1f, 954.1f };
        Dictionary<int, float> bossHealth = new() { [7] = 5006f, [11] = 10464f, [15] = 17821f, [19] = 24459f };

        PrepareRoom();
        RunManager run = RunManager.Instance;
        string error = null;

        for (int danger = 1; danger <= DangerInfo.Max; danger++)
        {
            run.SetDanger(danger);
            error ??= FindLevelError(danger);
        }

        run.SetDanger(1);

        EnemyStats bruiser = SpawnStillEnemy("Bruiser").GetComponent<EnemyStats>();

        for (int i = 0; i < levels.Length; i++)
        {
            int level = levels[i];
            bruiser.InitializeFromLevel(level);

            // 7,5 de daño y 25 de firmeza a nivel 1
            float damage = 7.5f * (1f + (0.12f * (level - 1)));
            float stability = 25f * (1f + (0.03f * (level - 1)));

            if (Mathf.Abs(bruiser.baseHealth - bruiserHealth[i]) > 1f)
                error ??= $"el Bruiser de nivel {level} tiene {bruiser.baseHealth:F0} de vida y debería tener {bruiserHealth[i]:F0}";
            else if (!Same(bruiser.baseDamage, damage) || !Same(bruiser.baseStability, stability))
                error ??= $"el Bruiser de nivel {level} tiene {bruiser.baseDamage:F1} de daño y {bruiser.baseStability:F1} de firmeza, y deberían ser {damage:F1} y {stability:F1}";
        }

        foreach (KeyValuePair<int, float> expected in bossHealth)
        {
            float health = 900f * SOProgression.Current.GetHealthMultiplier(expected.Key);

            if (Mathf.Abs(health - expected.Value) > 1f)
                error ??= $"Nhoi a nivel {expected.Key} tendría {health:F0} de vida y debería tener {expected.Value:F0}";
        }

        SetRoomNumber(1);
        RemoveEnemies();
        Report(CaseEnemyLevels, error, "los 8 pisos y los 4 jefes, bien en los 5 Peligros");
    }

    /*
     * Las tablas de Joel, escritas otra vez. De cada piso, el primer nivel y el último; aparte, los
     * jefes. Entre una sala y la siguiente nunca bajan, y ningún enemigo se sale de su piso.
     */
    private static string FindLevelError(int danger)
    {
        string floors = danger switch
        {
            1 => "1-3 3-5 5-7 7-9 9-11 11-13 13-15 15-17",
            2 => "2-4 4-6 6-8 8-10 10-12 12-14 14-16 16-18",
            3 => "3-5 5-7 7-9 9-11 11-13 13-16 16-19 19-21",
            4 => "4-6 6-8 8-10 10-13 13-15 15-18 18-20 21-23",
            _ => "5-7 7-10 10-13 13-16 16-20 20-23 23-26 26-28"
        };
        int[] bosses = danger switch
        {
            1 => new[] { 6, 10, 14, 18 },
            2 => new[] { 8, 12, 16, 20 },
            3 => new[] { 9, 13, 18, 22 },
            4 => new[] { 10, 15, 20, 25 },
            _ => new[] { 12, 18, 25, 30 }
        };
        RunManager run = RunManager.Instance;
        string[] ranges = floors.Split(' ');
        int previous = 0;

        for (int i = 0; i < ranges.Length; i++)
        {
            int first = i == 0 ? 1 : floorEnds[i - 1] + 1;
            int min = int.MaxValue;
            int max = 0;
            int rolledMin = int.MaxValue;
            int rolledMax = 0;

            for (int number = first; number <= floorEnds[i]; number++)
            {
                SetRoomNumber(number);
                int level = run.EnemyLevel;

                if (level < previous)
                    return $"Peligro {danger}: de la sala {number - 1} a la {number} bajan del nivel {previous} al {level}";

                previous = level;
                min = Mathf.Min(min, level);
                max = Mathf.Max(max, level);

                for (int roll = 0; roll < 100; roll++)
                {
                    int rolled = run.RollEnemyLevel();
                    rolledMin = Mathf.Min(rolledMin, rolled);
                    rolledMax = Mathf.Max(rolledMax, rolled);
                }
            }

            if ($"{min}-{max}" != ranges[i] || $"{rolledMin}-{rolledMax}" != ranges[i])
                return $"Peligro {danger}, piso {i + 1}: salas de nivel {min}-{max} y enemigos de {rolledMin}-{rolledMax}. Deberían ser {ranges[i]}";

            if (i % 2 == 1 && run.BossLevel != bosses[i / 2])
                return $"Peligro {danger}, piso {i + 1}: el jefe es de nivel {run.BossLevel} y debería ser {bosses[i / 2]}";
        }

        return null;
    }

    private static void PrepareEnemyXp()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        runner.StartCoroutine(TestEnemyXp());
    }

    private static IEnumerator TestEnemyXp()
    {
        // A nivel 5, antes de multiplicar por lo que sube con pocas salas
        const float multiplier = 1.2f;
        Dictionary<string, float> expected = new()
        {
            ["Squishy"] = 27f, ["Bruiser"] = 36f, ["Shooter"] = 36f, ["Trapper"] = 54f, ["Necromancer"] = 68f, ["Abomination"] = 115f, ["Kamikaze"] = 68f,
            ["FallenGladiator"] = 36f, ["FallenGuardian"] = 170f, ["FallenDivinity"] = 90f
        };
        string error = null;

        foreach (string enemyName in enemyNames)
        {
            float gained = KillForXp(enemyName, true);

            if (!Same(gained, expected[enemyName] * multiplier))
                error ??= $"{enemyName} da {gained:F1} y debería dar {expected[enemyName] * multiplier:F1}";

            yield return new WaitForSeconds(0.5f);
        }

        float summoned = KillForXp("Bruiser", false);

        if (summoned != 0f)
            error ??= $"un invocado da {summoned:F0}";

        GameObject nhoi = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(NhoiPath);
        EnemyStats boss = nhoi.GetComponent<EnemyStats>();

        if (boss.xpBase != 250f || boss.xpPerLevel != 50f)
            error ??= $"Nhoi da {boss.xpBase:F0} + {boss.xpPerLevel:F0} x nivel, y debería ser 250 + 50 x nivel";

        Report(CaseEnemyXp, error, "los 7 tipos dan lo suyo y los invocados, nada");
    }

    private static float KillForXp(string enemyName, bool givesRewards)
    {
        GameObject enemy = SpawnStillEnemy(enemyName);
        EnemyCombat combat = enemy.GetComponent<EnemyCombat>();
        combat.givesRewards = givesRewards;
        enemy.GetComponent<EnemyStats>().InitializeFromLevel(5);

        // El comprobador de focus reconoce a los invocados por su nombre
        if (!givesRewards)
            enemy.name += "(Clone)";

        float before = GetTotalXp();
        DamageContext ctx = DamageCalculator.CreatePureDamage(player, 99999f, false);
        ctx.triggersOnHit = false;
        combat.ReceiveHit(ctx, 0f, 1f);
        return GetTotalXp() - before;
    }

    // Toda la conseguida, también la gastada en subir
    private static float GetTotalXp()
    {
        float total = player.xP;

        for (int level = 1; level < player.level; level++)
            total += ExpectedXpCost(level);

        return total;
    }

    // =========================
    // PISTAS
    // =========================

    private static void PrepareClueChances()
    {
        const int rolls = 10000;
        PrepareRoom();
        string error = null;
        Dictionary<int, float[]> chances = new()
        {
            [1] = new[] { 75f, 18f, 5f, 1.5f, 0.5f },
            [15] = new[] { 42.5f, 24f, 22.5f, 8.25f, 2.75f },
            [29] = new[] { 10f, 30f, 40f, 15f, 5f }
        };

        foreach (KeyValuePair<int, float[]> expected in chances)
        {
            float[] real = new float[5];

            for (int i = 0; i < rolls; i++)
            {
                List<Clue> clues = Clue.Roll(expected.Key);
                HashSet<StatType> stats = new();

                foreach (Clue clue in clues)
                {
                    real[(int)clue.Rarity] += 100f / (rolls * 3f);
                    stats.Add(clue.Data.stat);
                    error ??= CheckClueValue(clue);
                }

                if (clues.Count != 3 || stats.Count != 3)
                    error ??= $"salen {clues.Count} cartas de {stats.Count} estadísticas y deberían ser 3 distintas";
            }

            for (int i = 0; i < real.Length; i++)
                if (Mathf.Abs(real[i] - expected.Value[i]) > 1.5f)
                    error ??= $"a nivel {expected.Key} salen {ToText(real)} % y deberían ser {ToText(expected.Value)} %";
        }

        Report(CaseClueChances, error, "3 cartas distintas, y rarezas correctas a nivel 1, 15 y 29");
    }

    private static string CheckClueValue(Clue clue)
    {
        float[] minimums = clueMinimums[clue.Data.stat];
        int rarity = (int)clue.Rarity;
        float max = rarity == 4 ? minimums[4] : minimums[rarity + 1] - 0.1f;

        // Las legendarias acaban una décima antes de la reliquia, como las demás
        return clue.Value < minimums[rarity] - 0.01f || clue.Value > max + 0.01f
            ? $"{clue.Data.Label}, rareza {clue.Rarity}, vale {clue.Value} y debería estar entre {minimums[rarity]} y {max}"
            : null;
    }

    private static void PrepareClueEffects()
    {
        PrepareRoom();

        // La pasiva de Caela no cambia nada hasta hacer un parry
        UseClass("Class_Caela");
        string error = null;

        foreach (SOProgression.ClueData data in SOProgression.Current.clues)
        {
            float value = clueMinimums[data.stat][4];
            StatValue stat = player.GetStat(data.stat);
            float before = stat.Current;
            bool isCrit = data.stat is StatType.CritChance or StatType.CritDamage;

            // Dos veces: deben sumarse, no sustituirse ni multiplicarse
            player.ApplyClue(new Clue(data, Rarity.Relic, value));
            player.ApplyClue(new Clue(data, Rarity.Relic, value));
            float expected = isCrit ? before + (value * 2f) : before * (1f + (value * 2f / 100f));

            if (Mathf.Abs(stat.Current - expected) > 0.01f)
                error ??= $"{data.Label}: con dos de {value} pasa de {before} a {stat.Current} y debería ser {expected}";
        }

        if (!Same(player.currentHp, player.maxHP.Current) || !Same(player.currentStamina, player.maxStamina.Current))
            error ??= "la vida o la energía ganadas no llegan llenas";

        player.LoadClass(player.pClass);

        if (!Same(player.maxHP.Current, player.pClass.maxHP))
            error ??= "las pistas siguen puestas en la run siguiente";

        Report(CaseClueEffects, error, "las 11 estadísticas mejoran lo que dice la carta");
    }

    private static void PrepareChooseClues()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        player.GainXp(454f);
        player.gold = 30;
        runner.StartCoroutine(TestChooseClues());
    }

    private static IEnumerator TestChooseClues()
    {
        // Las puertas de otra prueba desaparecen al final del frame
        yield return null;
        CompleteRoom();
        string error = Object.FindFirstObjectByType<RoomDoor>() != null ? "las puertas se abren antes de elegir" : null;
        float[] before = GetClueStats();
        float limit = Time.unscaledTime + 3f;

        while (GameMenu.Instance.Current != GameMenu.MenuScreen.ClueSelect && Time.unscaledTime < limit)
            yield return null;

        if (GameMenu.Instance.Current != GameMenu.MenuScreen.ClueSelect)
        {
            Report(CaseChooseClues, "no sale la pantalla de pistas", "");
            yield break;
        }

        while (GameMenu.Instance.Current == GameMenu.MenuScreen.ClueSelect)
            yield return null;

        float[] after = GetClueStats();
        int changed = 0;

        for (int i = 0; i < before.Length; i++)
            if (after[i] > before[i])
                changed++;

        // Las dos elecciones pueden ser de la misma estadística
        if (player.PendingClues.Count > 0)
            error ??= $"quedan {player.PendingClues.Count} pistas sin elegir";
        else if (changed is < 1 or > 2)
            error ??= $"cambian {changed} estadísticas con 2 pistas";
        else if (Object.FindObjectsByType<RoomDoor>(FindObjectsSortMode.None).Length < 2)
            error ??= "no se abren las puertas al terminar";

        Report(CaseChooseClues, error, "2 elecciones seguidas y después se abren las puertas");
    }

    // Pulsa los botones de verdad, como haría el jugador
    private static void PrepareReroll()
    {
        PrepareRoom();
        UseClass("Class_Levee");
        player.GainXp(200f);
        player.gold = 75;
        runner.StartCoroutine(TestReroll());
    }

    private static IEnumerator TestReroll()
    {
        int[] costs = { 10, 20, 40 };
        int gold = player.gold;
        int earned = player.goldEarned;
        bool finished = false;
        string error = null;

        yield return null;
        GameMenu.Instance.OpenClues(player, () => finished = true);
        Transform screen = GameMenu.Instance.transform.Find("ClueSelect");
        Button reroll = screen.Find("Reroll").GetComponent<Button>();
        Button card = screen.Find("Card1").GetComponent<Button>();

        foreach (int cost in costs)
        {
            yield return new WaitForSecondsRealtime(0.8f);

            if (!reroll.interactable || !reroll.GetComponentInChildren<TextMeshProUGUI>().text.Contains($" {cost} "))
                error ??= $"el botón debería pedir {cost} y poderse pulsar";

            string before = GetCardsText(screen);
            reroll.onClick.Invoke();
            gold -= cost;

            if (player.gold != gold)
                error ??= $"tras pagar {cost} quedan {player.gold} de oro y deberían quedar {gold}";
            else if (GetCardsText(screen) == before)
                error ??= "las cartas no cambian";
            else if (player.PendingClues.Count != 1)
                error ??= "cambiar las cartas gasta la elección";
        }

        // Quedan 5 y el siguiente cuesta 80
        yield return new WaitForSecondsRealtime(0.8f);

        if (reroll.interactable || player.RerollCost != 80)
            error ??= $"con {player.gold} de oro, el siguiente cuesta {player.RerollCost} y debería costar 80 y estar apagado";
        else if (player.goldEarned != earned)
            error ??= "gastar cambia el oro conseguido en la run";

        card.onClick.Invoke();

        if (!finished || player.PendingClues.Count > 0)
            error ??= "después no se puede elegir una carta";
        else if (player.RerollCost != 10)
            error ??= $"tras elegir una carta cuesta {player.RerollCost} y debería volver a 10";

        Report(CaseReroll, error, "10, 20 y 40; el siguiente, 80, no se puede pagar. Al elegir vuelve a 10");
    }

    private static string GetCardsText(Transform screen)
    {
        string text = "";

        for (int i = 1; i <= 3; i++)
            foreach (string line in new[] { "Rarity", "Value", "Label" })
                text += screen.Find($"Card{i}/{line}").GetComponent<TextMeshProUGUI>().text + "|";

        return text;
    }

    private static void PrepareLevelSquare()
    {
        PrepareRoom();
        runner.StartCoroutine(TestLevelSquare());
    }

    private static IEnumerator TestLevelSquare()
    {
        string error = null;

        foreach (int level in new[] { 3, 17 })
        {
            GameObject enemy = SpawnStillEnemy("Bruiser");
            enemy.transform.position = player.transform.position + new Vector3(level == 3 ? -4f : 4f, 3f);
            enemy.GetComponent<EnemyStats>().InitializeFromLevel(level);

            DamageContext ctx = DamageCalculator.CreatePureDamage(player, 10f, false);
            ctx.triggersOnHit = false;
            enemy.GetComponent<EnemyCombat>().ReceiveHit(ctx, 0f, 1f);
            yield return new WaitForSeconds(0.2f);

            Transform text = enemy.transform.Find("EnemyBars/Level");

            if (text == null || !text.gameObject.activeInHierarchy || text.GetComponent<TextMeshPro>().text != $"{level}")
                error ??= $"no se ve el nivel {level}";
        }

        Report(CaseLevelSquare, error, "se ven el 3 y el 17");
    }

    private static float[] GetClueStats()
    {
        List<StatType> stats = new(clueMinimums.Keys);
        return stats.ConvertAll(stat => player.GetStat(stat).Current).ToArray();
    }
}
#endif
