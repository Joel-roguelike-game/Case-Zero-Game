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
    private const string CaseFactionRandom = "Aleatoria: facción abierta y más conocimiento";

    private static List<MenuTest> CreateFactionTests() => new()
    {
        new MenuTest { name = CaseFaction, prepare = PrepareLobby,
            help = "En la puerta Comenzar run, pulsa Espacio. Hay 6 tarjetas, 4 apagadas. Prueba Escape y Volver al lobby, y después entra con una." },
        new MenuTest { name = CaseFactionRandom, prepare = PrepareFactionRandom,
            help = "Automática: empieza una run con Aleatoria y otra con Ángeles Caídos, y compara el conocimiento que da el mismo oro. El focus no cambia." }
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

        (int randomKnowledge, float randomFocus) = StartTestRun();
        run.ChooseFaction(Faction.FallenAngels);
        (int chosenKnowledge, float chosenFocus) = StartTestRun();

        // 450 de oro dan 4, y con un 25 % más, 5,6: se redondea hacia abajo después de sumar
        if (randomKnowledge != 5 || chosenKnowledge != 4)
            error ??= $"450 de oro dan {randomKnowledge} de conocimiento con Aleatoria y {chosenKnowledge} sin ella, y deberían ser 5 y 4";
        else if (Mathf.Abs(randomFocus - chosenFocus) > 0.01f)
            error ??= $"Aleatoria cambia el focus que se gana: {randomFocus:0.##} en vez de {chosenFocus:0.##}";

        Report(CaseFactionRandom, error, $"450 de oro dan {randomKnowledge} de conocimiento en vez de {chosenKnowledge}, y el focus no cambia");
    }

    private static (int knowledge, float focus) StartTestRun()
    {
        RunManager.Instance.BeginRun();
        RunManager.Instance.SetDanger(1);
        player.currentFocus = 0f;
        player.GainFocus(20f);

        int gold = player.goldEarned;
        player.goldEarned = 450;
        int knowledge = RunManager.Instance.Knowledge;
        player.goldEarned = gold;
        return (knowledge, player.currentFocus);
    }

    private static int GetExpectedKnowledge(int gold)
    {
        return (int)(gold * (1f + (RunManager.Instance.IsRandomFaction ? 0.25f : 0f) + DangerInfo.Current.knowledge) / 100f);
    }

    // Al entrar en la sala inicial desde el lobby
    private static void CheckFactionChosen(RunManager run)
    {
        float expected = player.focusGain.Base;

        if (!FactionInfo.IsOpen(run.Faction))
            Fail($"Facción: {FactionInfo.GetName(run.Faction)} está bloqueada");
        else if (Mathf.Abs(player.focusGain.Current - expected) > 0.01f)
            Fail($"Facción: la ganancia de focus es {player.focusGain.Current:0.##} y debería ser {expected:0.##}");
        else
            PassCase(CaseFaction, $"{FactionInfo.GetName(run.Faction)}{(run.IsRandomFaction ? ", con Aleatoria" : "")}. Ganancia de focus: x{expected:0.##}");
    }
}
#endif
