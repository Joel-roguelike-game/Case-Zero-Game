using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * SORoomWaves
 *
 * Sala de combate: varias oleadas. Cada una empieza al eliminar la anterior. Al entrar se
 * sortea cuántos enemigos hay en total y en cuántas oleadas, y cada oleada es un grupo de
 * SOEnemyGroups. Si le ha tocado un maletín hay más enemigos, en las mismas oleadas.
 */
[CreateAssetMenu(fileName = "RoomWaves", menuName = "Rooms/Combat")]
public class SORoomWaves : SORoom
{
    [Header("Oleadas")]
    [Tooltip("Enemigos de toda la sala, como mínimo (X) y como máximo (Y).")]
    public Vector2Int enemyCount = new Vector2Int(12, 15);
    [Tooltip("Los mismos, cuando la sala da un maletín.")]
    public Vector2Int upgradedCount = new Vector2Int(22, 30);
    [Tooltip("Oleadas, como mínimo (X) y como máximo (Y).")]
    public Vector2Int waveCount = new Vector2Int(5, 7);
    [Tooltip("Descanso entre limpiar una oleada y avisar de la siguiente.")]
    public float timeBetweenWaves = 2f;

    // Es la única de combate: sin esto, después de una no se podría elegir otra
    public override bool CanRepeat => true;

    public override IEnumerator Run(RoomCombat room)
    {
        List<int> sizes = SOEnemyGroups.Split(Roll(room.HasExtraCase ? upgradedCount : enemyCount), Roll(waveCount));
        int total = sizes.Count;
        ShowWave(room, 1);
        yield return new WaitForSeconds(startDelay);

        for (int i = 0; i < total; i++)
        {
            if (i > 0)
                yield return new WaitForSeconds(timeBetweenWaves);

            List<GameObject> enemies = SOEnemyGroups.Current.Pick(sizes[i]);
            CombatDebug.WaveStarted(i + 1);
            yield return room.SpawnGroup(enemies);
            CombatDebug.WaveSpawned(i + 1, sizes[i], enemies);

            // También cuentan los enemigos que invoca el Necromancer
            while (EnemyCombat.Alive.Count > 0)
            {
                ShowWave(room, i + 1);
                yield return null;
            }

            ShowWave(room, i + 1);
        }

        CombatDebug.WavesCleared(total);
    }

    private static void ShowWave(RoomCombat room, int number)
    {
        room.SetStatus("Elimina a los enemigos", $"Oleada {number}   Enemigos: {EnemyCombat.Alive.Count}");
    }
}
