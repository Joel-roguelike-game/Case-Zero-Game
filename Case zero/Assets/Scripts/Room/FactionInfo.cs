using System.Collections.Generic;
using UnityEngine;

// La primera es la que usan los jefes que no digan otra cosa
public enum Faction { FallenAngels, Bloodsuckers, Psychopaths, BlackSect, Corrupted }

/*
 * FactionInfo
 *
 * Nombre de cada facción y cuáles se pueden elegir. Para abrir una basta con añadirla a Open,
 * cuando sus jefes tengan su sala en Resources/Rooms.
 */
public static class FactionInfo
{
    private static readonly string[] Names = { "Ángeles Caídos", "Chupasangre", "Psicópatas", "Secta Negra", "Corruptos" };

    public static readonly IReadOnlyList<Faction> Open = new[] { Faction.FallenAngels };

    public static int Count => Names.Length;

    public static string GetName(Faction faction) => Names[(int)faction];

    public static bool IsOpen(Faction faction)
    {
        foreach (Faction open in Open)
            if (open == faction)
                return true;

        return false;
    }

    // Nunca una bloqueada
    public static Faction Roll() => Open[Random.Range(0, Open.Count)];
}
