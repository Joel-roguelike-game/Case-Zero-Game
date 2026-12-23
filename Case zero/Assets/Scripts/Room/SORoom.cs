using System.Collections;
using UnityEngine;

/*
 * SORoom
 *
 * Datos comunes a todos los tipos de sala. Cada tipo hereda de esta clase y escribe en
 * Run cómo se juega: SORoomWaves (combate), SORoomSurvival (supervivencia) y SORoomSafe
 * (sin enemigos: inicial, lobby y descanso).
 *
 * Un ScriptableObject no guarda nada de la partida: lo que cambia (enemigos, texto,
 * marcas) está en RoomCombat, que ejecuta la sala.
 */
public abstract class SORoom : ScriptableObject
{
    [Header("Puerta")]
    [Tooltip("Tipo de sala que lee el jugador.")]
    public string roomName = "Sala";
    public Color doorColor = Color.gray;

    [Header("Aparición de enemigos")]
    [Tooltip("Espera desde que se entra en la sala hasta los primeros enemigos.")]
    public float startDelay = 1.5f;
    [Tooltip("Lo que dura la marca del suelo antes de que aparezca el enemigo.")]
    public float warningTime = 1.3f;
    public float minPlayerDistance = 7f;
    public float maxPlayerDistance = 14f;

    [Header("Bloques con munición")]
    [Tooltip("Probabilidad de que la sala tenga bloques, de 0 a 1.")]
    [Range(0f, 1f)] public float blockChance = 0.5f;
    [Tooltip("Si los tiene, salen de 1 a este número.")]
    public int maxBlocks = 3;

    // Lo que se lee arriba a la derecha con las puertas abiertas
    public virtual string ClearedText => "Sala completada\nElige una puerta";

    /*
     * La sala de principio a fin. Al terminar esta rutina se abren las puertas.
     */
    public abstract IEnumerator Run(RoomCombat room);
}
