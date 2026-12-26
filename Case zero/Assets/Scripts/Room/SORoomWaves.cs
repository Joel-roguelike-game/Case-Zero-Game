using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * SORoomWaves
 *
 * Sala de combate: varias oleadas. Cada una empieza al eliminar la anterior. Si le ha tocado
 * un maletín, tiene más: el jugador no lo sabe, y por eso el texto no dice cuántas hay.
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
    [Tooltip("Oleadas cuando la sala da un maletín.")]
    public int wavesWithCase = 5;

    public override IEnumerator Run(RoomCombat room)
    {
        int total = room.HasExtraCase ? wavesWithCase : waves.Count;
        ShowWave(room, 1);
        yield return new WaitForSeconds(startDelay);

        for (int i = 0; i < total; i++)
        {
            if (i > 0)
                yield return new WaitForSeconds(timeBetweenWaves);

            List<GameObject> enemies = GetEnemies(GetWave(i));
            CombatDebug.WaveStarted(i + 1);
            yield return room.SpawnGroup(enemies);
            CombatDebug.WaveSpawned(i + 1, total, enemies.Count);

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

    /*
     * Las de más repiten las de la sala, desde la última hacia atrás: con 3 oleadas son
     * 1, 2, 3, 3 y 2.
     */
    private Wave GetWave(int index)
    {
        int extra = index - waves.Count;
        return waves[extra < 0 ? index : waves.Count - 1 - (extra % waves.Count)];
    }

    private static void ShowWave(RoomCombat room, int number)
    {
        room.SetStatus("Elimina a los enemigos", $"Oleada {number}   Enemigos: {EnemyCombat.Alive.Count}");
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
