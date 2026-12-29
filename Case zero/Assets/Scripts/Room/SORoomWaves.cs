using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/*
 * SORoomWaves
 *
 * Sala de combate: 2 o 3 oleadas grandes. Cada una empieza al eliminar la anterior. Al entrar se
 * sortea cuántos enemigos hay en total y la forma de la sala (Shape), que dice en cuántas oleadas
 * salen y cómo de grande es cada una. Si le ha tocado un maletín hay más enemigos, siempre en 3.
 */
[CreateAssetMenu(fileName = "RoomWaves", menuName = "Rooms/Combat")]
public class SORoomWaves : SORoom
{
    // Lo que pesa cada oleada. Con 1 y 2, la segunda lleva el doble que la primera
    [Serializable]
    public class Shape
    {
        public string name;
        public List<int> weights = new();
    }

    [Header("Oleadas")]
    [Tooltip("Enemigos de toda la sala, como mínimo (X) y como máximo (Y).")]
    public Vector2Int enemyCount = new Vector2Int(12, 15);
    [Tooltip("Los mismos, cuando la sala da un maletín.")]
    public Vector2Int upgradedCount = new Vector2Int(22, 30);
    [Tooltip("Formas de repartirlos. Al entrar se sortea una.")]
    public List<Shape> shapes = new();
    [Tooltip("Las mismas, cuando la sala da un maletín.")]
    public List<Shape> upgradedShapes = new();
    [Tooltip("Descanso entre limpiar una oleada y avisar de la siguiente.")]
    public float timeBetweenWaves = 2f;

    // Es la única de combate: sin esto, después de una no se podría elegir otra
    public override bool CanRepeat => true;

    public override IEnumerator Run(RoomCombat room)
    {
        List<Shape> options = room.HasExtraCase ? upgradedShapes : shapes;
        Shape shape = options[Random.Range(0, options.Count)];
        List<int> sizes = Split(Roll(room.HasExtraCase ? upgradedCount : enemyCount), shape.weights);
        int total = sizes.Count;
        room.ShareFocus(sizes.Sum());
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

    /*
     * Reparte total según lo que pesa cada oleada. Al redondear hacia abajo sobran algunos: van a
     * las que más decimales han perdido, así que cada una queda lo más cerca posible de lo suyo.
     */
    public static List<int> Split(int total, List<int> weights)
    {
        float sum = weights.Sum();
        List<float> exact = weights.ConvertAll(weight => total * weight / sum);
        List<int> sizes = exact.ConvertAll(Mathf.FloorToInt);
        int left = total - sizes.Sum();

        foreach (int i in Enumerable.Range(0, sizes.Count).OrderByDescending(i => exact[i] - sizes[i]).Take(left).ToList())
            sizes[i]++;

        return sizes;
    }

    private static void ShowWave(RoomCombat room, int number)
    {
        room.SetStatus(Texts.Get("objective.waves"), Texts.Get("objective.wave", number, EnemyCombat.Alive.Count));
    }
}
