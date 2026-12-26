using UnityEngine;

/*
 * RarityInfo
 *
 * Nombre y color de cada rareza, iguales para pistas y objetos.
 */
public static class RarityInfo
{
    private static readonly string[] ClueNames = { "Común", "Rara", "Única", "Legendaria", "Reliquia" };
    private static readonly string[] ItemNames = { "Común", "Raro", "Único", "Legendario", "Reliquia" };
    private static readonly Color[] Colors =
    {
        new Color(0.75f, 0.75f, 0.78f), new Color(0.35f, 0.6f, 1f), new Color(0.75f, 0.4f, 1f),
        new Color(1f, 0.6f, 0.15f), new Color(1f, 0.25f, 0.25f)
    };

    public static string GetClueName(Rarity rarity) => ClueNames[(int)rarity];
    public static string GetItemName(Rarity rarity) => ItemNames[(int)rarity];
    public static Color GetColor(Rarity rarity) => Colors[(int)rarity];

    // Un texto con el color de esa rareza
    public static string Paint(string text, Rarity rarity)
    {
        return $"<color=#{ColorUtility.ToHtmlStringRGB(GetColor(rarity))}>{text}</color>";
    }
}
