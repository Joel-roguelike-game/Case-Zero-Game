#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

/*
 * CombatDebugFactions (TEMPORAL)
 *
 * Pruebas de la elección de facción, solo en el editor.
 */
public static partial class CombatDebug
{
    private const string CaseFaction = "elegir la primera facción";
    private const string CaseFactionRandom = "Aleatoria: facción abierta y más focus";

    private static List<MenuTest> CreateFactionTests() => new()
    {
        new MenuTest { name = CaseFaction, prepare = PrepareLobby,
            help = "En la puerta Comenzar run, pulsa Espacio. Hay 6 tarjetas, 4 apagadas. Prueba Escape y Volver al lobby, y después entra con una." },
        new MenuTest { name = CaseFactionRandom, prepare = PrepareFactionRandom,
            help = "Automática: empieza una run con Aleatoria y otra con Ángeles Caídos, y compara el focus que ganas." }
    };

    private static void PrepareFactionRandom()
    {
        PrepareRoom();
        RunManager run = RunManager.Instance;
        string error = null;

        for (int i = 0; i < 50; i++)
        {
            run.ChooseFaction(null);

            if (run.Faction != Faction.FallenAngels)
                error = $"sale {FactionInfo.GetName(run.Faction)}, que está bloqueada";
        }

        float random = GainTestFocus();
        run.ChooseFaction(Faction.FallenAngels);
        float chosen = GainTestFocus();

        if (Mathf.Abs(random - (chosen * 1.25f)) > 0.01f)
            error ??= $"con Aleatoria se ganan {random:0.##} de focus y sin ella {chosen:0.##}";

        Report(CaseFactionRandom, error, $"el mismo focus pasa de {chosen:0.##} a {random:0.##}");
    }

    private static float GainTestFocus()
    {
        RunManager.Instance.BeginRun();
        player.currentFocus = 0f;
        player.GainFocus(20f);
        return player.currentFocus;
    }

    // Al entrar en la sala inicial desde el lobby
    private static void CheckFactionChosen(RunManager run)
    {
        float expected = player.focusGain.Base * (run.IsRandomFaction ? 1.25f : 1f);

        if (!FactionInfo.IsOpen(run.Faction))
            Fail($"Facción: {FactionInfo.GetName(run.Faction)} está bloqueada");
        else if (Mathf.Abs(player.focusGain.Current - expected) > 0.01f)
            Fail($"Facción: la ganancia de focus es {player.focusGain.Current:0.##} y debería ser {expected:0.##}");
        else
            PassCase(CaseFaction, $"{FactionInfo.GetName(run.Faction)}{(run.IsRandomFaction ? ", con Aleatoria" : "")}. Ganancia de focus: x{expected:0.##}");
    }
}
#endif
