using System;
using System.Collections.Generic;
using UnityEngine;

public enum Rarity { Common, Rare, Unique, Legendary, Relic }

public enum StatType
{
    MaxHealth, MeleeDamage, RangedDamage, MaxStamina, StaminaRegen, MeleeSpeed,
    RangedSpeed, CritChance, CritDamage, MoveSpeed, FocusGain,

    // Solo en los objetos: ninguna pista las sube. Las nuevas, siempre al final, porque los
    // assets guardan el número de cada una
    ParryMultiplier, StabilityMultiplier, AllDamage
}

/*
 * SOProgression
 *
 * Todos los números de la progresión, en un solo asset (Resources/Progression): enemigos
 * por piso, niveles del jugador, pistas y rareza de los objetos. Se cambian en el Inspector.
 *
 * No guarda nada de la partida: el nivel y las pistas del jugador están en PlayerStats.
 */
[CreateAssetMenu(fileName = "Progression", menuName = "Progression")]
public class SOProgression : ScriptableObject
{
    private const string AssetName = "Progression";

    [Serializable]
    public class ClueData
    {
        public StatType stat;
        public string label;

        [Tooltip("Suma puntos en lugar de un porcentaje. Para el crítico, que ya se mide en %.")]
        public bool addsPoints;

        [Tooltip("De la estadística interna a lo que lee el jugador: la velocidad 1 se muestra como 100 %.")]
        public float shownScale = 1f;
        public string shownUnit = "";

        [Tooltip("Valor mínimo (X) y máximo (Y) de cada rareza, de común a reliquia.")]
        public Vector2[] ranges;

        public ClueData(StatType stat, string label, Vector2[] ranges)
        {
            this.stat = stat;
            this.label = label;
            this.ranges = ranges;
        }
    }

    [Header("Enemigos")]
    [Tooltip("Desactivado, todos son de nivel 1. Para comparar.")]
    public bool scaleEnemies = true;
    [Tooltip("Nivel de los enemigos al acabar cada piso. Suben poco a poco, sala a sala.")]
    public int[] floorLevels = { 3, 5, 7, 9, 11, 13, 15, 17 };
    [Tooltip("Niveles del jefe por encima de los enemigos de su piso.")]
    public int bossExtraLevels = 2;
    [Tooltip("Cada enemigo puede tener hasta estos niveles más o menos que los de su sala.")]
    public int levelSpread = 1;
    [Tooltip("Parte de su experiencia que dan los enemigos que no son jefes.")]
    [Range(0f, 1f)] public float normalEnemyXp = 0.7f;
    [Tooltip("La misma, de su oro.")]
    [Range(0f, 1f)] public float normalEnemyGold = 0.6f;

    [Header("Vida enemiga: cada nivel multiplica la del anterior")]
    public float firstHealthStep = 1.375f;
    [Tooltip("Último nivel que usa el primer multiplicador.")]
    public int firstHealthStepUntil = 5;
    [Tooltip("Multiplicador del nivel siguiente. Desde ahí baja en cada nivel hasta el mínimo.")]
    public float secondHealthStep = 1.255f;
    public float healthStepDrop = 0.015f;
    public float minHealthStep = 1.05f;

    [Header("Daño y estabilidad enemigos: parte de la base por nivel")]
    public float enemyDamagePerLevel = 0.12f;
    public float enemyStabilityPerLevel = 0.03f;

    [Header("Jugador")]
    public int maxLevel = 30;
    [Tooltip("Vida y los dos daños: parte de la base de la clase que suma cada nivel.")]
    public float statsPerLevel = 0.07f;
    [Tooltip("Lo que suma cada nivel a los dos daños crece poco a poco, hasta multiplicarse por esto.")]
    public float damageStepGrowth = 2.5f;
    [Tooltip("Nivel en el que llega a ese máximo. Desde ahí, todos suman lo mismo.")]
    public int damageStepFullLevel = 25;
    [Tooltip("Experiencia para pasar del nivel 1 al 2.")]
    public float firstLevelXp = 200f;
    [Tooltip("Cada nivel cuesta lo del anterior, más esto, más lo siguiente por el nivel actual.")]
    public float extraXp = 30f;
    public float extraXpPerLevel = 12f;

    [Header("Pistas")]
    public int cluesOffered = 3;
    [Tooltip("Oro del primer cambio de cartas de la run.")]
    public int rerollCost = 10;
    [Tooltip("Cada cambio multiplica por esto el precio del siguiente.")]
    public int rerollCostGrowth = 2;
    [Tooltip("Probabilidad de cada rareza a nivel 1, de común a reliquia, en %.")]
    public float[] firstChances = { 75f, 18f, 5f, 1.5f, 0.5f };
    [Tooltip("La misma, en el último nivel desde el que se puede subir.")]
    public float[] lastChances = { 10f, 30f, 40f, 15f, 5f };

    [Header("Herrero: qué hace falta para cada evolución")]
    [Tooltip("Piso a partir del que aparece para la primera y para la segunda.")]
    public int[] evolutionFloors = { 3, 6 };
    [Tooltip("Nivel del jugador que pide cada una.")]
    public int[] evolutionLevels = { 10, 20 };

    [Header("Objetos")]
    [Tooltip("Probabilidad de cada rareza en el piso 1, de común a reliquia, en %.")]
    public float[] firstItemChances = { 35f, 30f, 29f, 2.5f, 0.5f };
    [Tooltip("La misma, en el último piso. En los demás cambia poco a poco.")]
    public float[] lastItemChances = { 10f, 20f, 45f, 10f, 2.5f };
    [Tooltip("Primer piso en el que puede salir cada rareza.")]
    public int[] firstItemFloors = { 1, 1, 1, 3, 5 };

    public List<ClueData> clues = new()
    {
        new ClueData(StatType.MaxHealth, "Vida máxima", Ranges(2.3f, 4.4f, 4.5f, 7.4f, 7.5f, 8.5f, 8.6f, 11.2f, 11.3f)),
        new ClueData(StatType.MeleeDamage, "Daño cuerpo a cuerpo", Ranges(3f, 4.4f, 4.5f, 5.9f, 6f, 7.4f, 7.5f, 9.7f, 9.8f)),
        new ClueData(StatType.RangedDamage, "Daño a distancia", Ranges(3.8f, 5.2f, 5.3f, 6.7f, 6.8f, 8.2f, 8.3f, 10.4f, 10.5f)),
        new ClueData(StatType.MaxStamina, "Energía máxima", Ranges(5.3f, 7.4f, 7.5f, 9.7f, 9.8f, 11.9f, 12f, 14.9f, 15f)),
        new ClueData(StatType.StaminaRegen, "Regeneración de energía", Ranges(3f, 4.4f, 4.5f, 5.9f, 6f, 7.4f, 7.5f, 9.7f, 9.8f)) { shownScale = 10f, shownUnit = " /s" },
        new ClueData(StatType.MeleeSpeed, "Vel. de ataque CaC", Ranges(1.5f, 2.5f, 2.6f, 3.7f, 3.8f, 4.8f, 4.9f, 6.7f, 6.8f)) { shownScale = 100f, shownUnit = " %" },
        new ClueData(StatType.RangedSpeed, "Vel. de ataque a distancia", Ranges(1.5f, 2.5f, 2.6f, 3.7f, 3.8f, 4.8f, 4.9f, 6.7f, 6.8f)) { shownScale = 100f, shownUnit = " %" },
        new ClueData(StatType.CritChance, "Probabilidad de crítico", Ranges(2.5f, 4.1f, 4.2f, 5.7f, 5.8f, 7.4f, 7.5f, 9.9f, 10f)) { addsPoints = true, shownUnit = " %" },
        new ClueData(StatType.CritDamage, "Daño crítico", Ranges(6.3f, 9.3f, 9.4f, 12.4f, 12.5f, 15.5f, 15.6f, 19.9f, 20f)) { addsPoints = true, shownUnit = " %" },
        new ClueData(StatType.MoveSpeed, "Velocidad de movimiento", Ranges(1.1f, 1.8f, 1.9f, 2.5f, 2.6f, 3.3f, 3.4f, 4.4f, 4.5f)),
        new ClueData(StatType.FocusGain, "Ganancia de focus", Ranges(2.3f, 4.4f, 4.5f, 7.4f, 7.5f, 8.5f, 8.6f, 11.2f, 11.3f))
    };

    private static SOProgression current;

    public static SOProgression Current
    {
        get
        {
            if (current == null)
                current = Resources.Load<SOProgression>(AssetName);

            return current;
        }
    }

    // La reliquia es fija: su mínimo y su máximo son el mismo
    private static Vector2[] Ranges(float commonMin, float commonMax, float rareMin, float rareMax,
        float uniqueMin, float uniqueMax, float legendaryMin, float legendaryMax, float relic)
    {
        return new[]
        {
            new Vector2(commonMin, commonMax), new Vector2(rareMin, rareMax), new Vector2(uniqueMin, uniqueMax),
            new Vector2(legendaryMin, legendaryMax), new Vector2(relic, relic)
        };
    }

    // =========================
    // ENEMIGOS
    // =========================

    /*
     * progress va de 0, al empezar el piso, a 1, en su última sala.
     */
    public int GetEnemyLevel(int floor, float progress, bool isBoss)
    {
        if (!scaleEnemies)
            return 1;

        int start = floor > 1 ? floorLevels[floor - 2] : 1;
        int end = floorLevels[floor - 1];
        int level = Mathf.FloorToInt(Mathf.Lerp(start, end, progress) + 0.5f);
        return isBoss ? level + bossExtraLevels : level;
    }

    /*
     * Nivel de un enemigo suelto a partir del de su sala. Cerca del nivel 1 varía menos, lo
     * mismo hacia arriba que hacia abajo: así la media sigue siendo la de la sala.
     */
    public int RollEnemyLevel(int roomLevel)
    {
        int spread = Mathf.Min(levelSpread, roomLevel - 1);
        return roomLevel + UnityEngine.Random.Range(-spread, spread + 1);
    }

    // Por cuánto se multiplica la vida de nivel 1
    public float GetHealthMultiplier(int level)
    {
        float multiplier = 1f;

        for (int i = 2; i <= level; i++)
            multiplier *= GetHealthStep(i);

        return multiplier;
    }

    private float GetHealthStep(int level)
    {
        if (level <= firstHealthStepUntil)
            return firstHealthStep;

        return Mathf.Max(minHealthStep, secondHealthStep - (healthStepDrop * (level - firstHealthStepUntil - 1)));
    }

    // =========================
    // JUGADOR
    // =========================

    // Por cuánto se multiplica la vida de la clase a ese nivel. Todos los niveles suman lo mismo
    public float GetPlayerHealthMultiplier(int level)
    {
        return 1f + (statsPerLevel * (level - 1));
    }

    /*
     * Lo mismo para los dos daños, pero cada nivel suma más que el anterior: x1 al llegar al
     * 2, y el máximo desde damageStepFullLevel.
     */
    public float GetPlayerDamageMultiplier(int level)
    {
        float multiplier = 1f;

        for (int i = 2; i <= level; i++)
            multiplier += statsPerLevel * Mathf.Lerp(1f, damageStepGrowth, (i - 2f) / (damageStepFullLevel - 2f));

        return multiplier;
    }

    // Lo que cuesta pasar de ese nivel al siguiente. 0 en el máximo
    public float GetXpToNextLevel(int level)
    {
        if (level >= maxLevel)
            return 0f;

        float cost = firstLevelXp;

        for (int i = 2; i <= level; i++)
            cost += extraXp + (extraXpPerLevel * i);

        return cost;
    }

    // Probabilidad de cada rareza al subir desde ese nivel
    public float GetChance(Rarity rarity, int level)
    {
        float progress = (level - 1f) / (maxLevel - 2f);
        return Mathf.Lerp(firstChances[(int)rarity], lastChances[(int)rarity], progress);
    }

    // Cuántas armas puede haber evolucionado el jugador en ese piso y con ese nivel
    public int GetEvolutionsAllowed(int floor, int level)
    {
        int allowed = 0;

        for (int i = 0; i < evolutionFloors.Length; i++)
            if (floor >= evolutionFloors[i] && level >= evolutionLevels[i])
                allowed++;

        return allowed;
    }

    // =========================
    // OBJETOS
    // =========================

    /*
     * Probabilidad de cada rareza en los maletines de ese piso. Lo que falta hasta 100, por
     * las que son más raras o todavía no pueden salir, se reparte entre las tres primeras en
     * proporción a lo que ya tenían.
     */
    public float GetItemChance(Rarity rarity, int floor)
    {
        if (rarity >= Rarity.Legendary)
            return GetBaseItemChance(rarity, floor);

        float high = GetBaseItemChance(Rarity.Legendary, floor) + GetBaseItemChance(Rarity.Relic, floor);
        float low = GetBaseItemChance(Rarity.Common, floor) + GetBaseItemChance(Rarity.Rare, floor) + GetBaseItemChance(Rarity.Unique, floor);
        return GetBaseItemChance(rarity, floor) * (100f - high) / low;
    }

    private float GetBaseItemChance(Rarity rarity, int floor)
    {
        if (floor < firstItemFloors[(int)rarity])
            return 0f;

        float progress = (floor - 1f) / (floorLevels.Length - 1f);
        return Mathf.Lerp(firstItemChances[(int)rarity], lastItemChances[(int)rarity], progress);
    }

    /*
     * Un número de 0 a 100 cae en el tramo de una rareza: con 75 y 18, del 0 al 75 es
     * común y del 75 al 93, rara.
     */
    public static Rarity RollRarity(Func<Rarity, float> getChance)
    {
        float roll = UnityEngine.Random.Range(0f, 100f);
        Rarity last = Rarity.Common;

        for (Rarity rarity = Rarity.Common; rarity <= Rarity.Relic; rarity++)
        {
            float chance = getChance(rarity);

            if (chance <= 0f)
                continue;

            if (roll < chance)
                return rarity;

            roll -= chance;
            last = rarity;
        }

        // Por los decimales la suma puede quedarse un poco por debajo de 100
        return last;
    }
}
