using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * SORoomWaves
 *
 * Sala de combate: varias oleadas. Cada una empieza al eliminar la anterior.
 */
[CreateAssetMenu(fileName = "RoomWaves", menuName = "Rooms/Combat")]
public class SORoomWaves : SORoom
{
    [Serializable]
    public class EnemyGroup
    {
        public GameObject prefab;
        public int count = 1;
    }

    [Serializable]
    public class Wave
    {
        public List<EnemyGroup> groups = new();
    }

    [Header("Oleadas")]
    public List<Wave> waves = new();
    [Tooltip("Descanso entre limpiar una oleada y avisar de la siguiente.")]
    public float timeBetweenWaves = 2f;

    public override IEnumerator Run(RoomCombat room)
    {
        ShowWave(room, 1);
        yield return new WaitForSeconds(startDelay);

        for (int i = 0; i < waves.Count; i++)
        {
            if (i > 0)
                yield return new WaitForSeconds(timeBetweenWaves);

            List<GameObject> enemies = GetEnemies(waves[i]);
            CombatDebug.WaveStarted(i + 1);
            yield return room.SpawnGroup(enemies);
            CombatDebug.WaveSpawned(i + 1, waves.Count, enemies.Count);

            // También cuentan los enemigos que invoca el Necromancer
            while (EnemyCombat.Alive.Count > 0)
            {
                ShowWave(room, i + 1);
                yield return null;
            }

            ShowWave(room, i + 1);
        }

        CombatDebug.WavesCleared(waves.Count);
    }

    private void ShowWave(RoomCombat room, int number)
    {
        room.SetStatus("Elimina a los enemigos", $"Oleada {number}/{waves.Count}   Enemigos: {EnemyCombat.Alive.Count}");
    }

    private static List<GameObject> GetEnemies(Wave wave)
    {
        List<GameObject> enemies = new();

        foreach (EnemyGroup group in wave.groups)
            for (int i = 0; i < group.count; i++)
                enemies.Add(group.prefab);

        return enemies;
    }
}
