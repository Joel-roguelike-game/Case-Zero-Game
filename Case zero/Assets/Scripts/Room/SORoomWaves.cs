using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * SORoomWaves
 *
 * Oleadas de una sala: qué enemigos aparecen en cada una y con qué tiempos.
 */
[CreateAssetMenu(fileName = "RoomWaves", menuName = "Rooms/Room Waves")]
public class SORoomWaves : ScriptableObject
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

    [Header("Puerta")]
    public string roomName = "Sala";
    public Color doorColor = Color.gray;

    [Header("Oleadas")]
    public List<Wave> waves = new();

    [Header("Tiempos")]
    [Tooltip("Espera desde que empieza la partida hasta la primera oleada.")]
    public float startDelay = 1.5f;
    [Tooltip("Descanso entre limpiar una oleada y avisar de la siguiente.")]
    public float timeBetweenWaves = 2f;
    [Tooltip("Lo que dura la marca del suelo antes de que aparezca el enemigo.")]
    public float warningTime = 0.8f;

    [Header("Distancia al jugador")]
    public float minPlayerDistance = 7f;
    public float maxPlayerDistance = 14f;
}
