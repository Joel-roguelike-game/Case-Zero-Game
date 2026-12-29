#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/*
 * CombatDebugTexts (TEMPORAL)
 *
 * Prueba de los textos (Texts), solo en el editor. Sirve también después de editarlos: avisa de
 * una clave borrada sin querer.
 */
public static partial class CombatDebug
{
    private const string CaseTexts = "textos e idioma";

    private static MenuTest CreateTextsTest() => new MenuTest { name = CaseTexts, prepare = PrepareTexts,
        help = "Automática: pide los nombres de todo, busca claves que falten y cambia de idioma dos veces. Pásala después de editar textos, y prueba también Idioma en Configuración." };

    private static void PrepareTexts()
    {
        PrepareRoom();
        Language before = GameSettings.Language;

        // Las que ya haya pedido el juego en este idioma, y todos los nombres
        string error = CheckNames();
        GameSettings.NextLanguage();
        error ??= GameSettings.Language == before ? "el idioma no cambia" : CheckNames();

        while (GameSettings.Language != before)
            GameSettings.NextLanguage();

        Report(CaseTexts, error, "no falta ninguna clave, y lo que no está en inglés sale en español");
    }

    // null si están todos
    private static string CheckNames()
    {
        List<string> names = new();
        names.AddRange(SOItem.LoadAll().Select(item => item.DisplayName + item.PassiveText));
        names.AddRange(Resources.LoadAll<SORoom>("Rooms").Select(room => room.DisplayName));
        names.AddRange(Resources.LoadAll<SORoomBoss>("Rooms").Select(room => room.bossPrefab.GetComponent<Boss>().DisplayName));
        names.AddRange(((StatType[])Enum.GetValues(typeof(StatType))).Select(SOItem.GetLabel));
        names.AddRange(((GameControl[])Enum.GetValues(typeof(GameControl))).Select(ControlBindings.GetLabel));
        names.AddRange(((Faction[])Enum.GetValues(typeof(Faction))).Select(FactionInfo.GetName));

        foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
        {
            names.Add(RarityInfo.GetClueName(rarity));
            names.Add(RarityInfo.GetItemName(rarity));
        }

        foreach (SOPlayerClass c in classes)
        {
            names.AddRange(new[] { c.DisplayName, c.Description, c.passive.DisplayName, c.passive.Description, c.passive.GetDetails(c),
                c.active.DisplayName, c.active.Description, c.active.GetDetails(c) });
            names.AddRange(c.passive.GetUpgrades());
            names.AddRange(c.active.GetUpgrades());

            foreach (SOWeapon weapon in new[] { c.weaponMelee, c.weaponRanged })
            {
                names.Add(weapon.DisplayName);

                foreach (SOWeapon evolution in new[] { weapon.evolveOptionA, weapon.evolveOptionB })
                    names.Add(evolution.DisplayName + evolution.evolutionPassivePrefab.GetComponent<WeaponPassive>().Details);
            }
        }

        if (Texts.Missing.Count > 0)
            return $"faltan {string.Join(", ", Texts.Missing)}";

        return names.Exists(string.IsNullOrWhiteSpace) ? "hay un nombre vacío" : null;
    }
}
#endif
