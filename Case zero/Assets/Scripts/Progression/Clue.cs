using System.Collections.Generic;
using UnityEngine;

/*
 * Clue
 *
 * Una pista ya sorteada: qué estadística mejora, su rareza y cuánto. Dura lo que la run.
 *
 * Es a la vez el origen de su modificador en StatValue: cada pista es un objeto distinto,
 * así que dos de la misma estadística se suman en lugar de sustituirse.
 */
public class Clue
{
    // Los valores tienen un decimal
    private const float Decimals = 10f;

    public SOProgression.ClueData Data { get; }
    public ClueRarity Rarity { get; }
    public float Value { get; }

    public Clue(SOProgression.ClueData data, ClueRarity rarity, float value)
    {
        Data = data;
        Rarity = rarity;
        Value = value;
    }

    /*
     * Sortea las cartas de una elección: estadísticas distintas, y cada una con su rareza.
     */
    public static List<Clue> Roll(int level)
    {
        SOProgression progression = SOProgression.Current;
        List<SOProgression.ClueData> options = new(progression.clues);
        List<Clue> rolled = new();

        while (rolled.Count < progression.cluesOffered && options.Count > 0)
        {
            int index = Random.Range(0, options.Count);
            SOProgression.ClueData data = options[index];
            options.RemoveAt(index);

            ClueRarity rarity = RollRarity(level);
            rolled.Add(new Clue(data, rarity, RollValue(data.ranges[(int)rarity])));
        }

        return rolled;
    }

    /*
     * Un número de 0 a 100 cae en el tramo de una rareza: con 75 y 18, del 0 al 75 es
     * común y del 75 al 93, rara.
     */
    private static ClueRarity RollRarity(int level)
    {
        float roll = Random.Range(0f, 100f);

        for (ClueRarity rarity = ClueRarity.Common; rarity < ClueRarity.Relic; rarity++)
        {
            float chance = SOProgression.Current.GetChance(rarity, level);

            if (roll < chance)
                return rarity;

            roll -= chance;
        }

        return ClueRarity.Relic;
    }

    // En décimas y con enteros: todos los valores del tramo salen igual, extremos incluidos
    private static float RollValue(Vector2 range)
    {
        int min = Mathf.RoundToInt(range.x * Decimals);
        int max = Mathf.RoundToInt(range.y * Decimals);
        return Random.Range(min, max + 1) / Decimals;
    }

    public void ApplyTo(StatValue stat)
    {
        if (Data.addsPoints)
            stat.SetFlat(this, Value);
        else
            stat.SetPercent(this, Value / 100f);
    }

    // =========================
    // LO QUE LEE EL JUGADOR
    // =========================

    public string ValueText => $"+{Value:0.#}{(Data.addsPoints ? "" : " %")}";

    // "100 -> 108,2": lo que tiene ahora y lo que tendría
    public string GetPreview(StatValue stat)
    {
        float after = Data.addsPoints ? stat.Preview(Value, 0f) : stat.Preview(0f, Value / 100f);
        return $"{Show(stat.Current)} -> {Show(after)}{Data.shownUnit}";
    }

    private string Show(float value)
    {
        return $"{value * Data.shownScale:0.##}";
    }
}
