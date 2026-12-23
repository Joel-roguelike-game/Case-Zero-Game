using System.Collections;
using UnityEngine;

/*
 * SORoom
 *
 * Datos comunes a todos los tipos de sala. Cada tipo hereda de esta clase y escribe en
 * Run cómo se juega: SORoomWaves (combate) y SORoomSurvival (supervivencia).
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
    public float warningTime = 0.8f;
    public float minPlayerDistance = 7f;
    public float maxPlayerDistance = 14f;

    /*
     * La sala de principio a fin. Al terminar esta rutina se abren las puertas.
     */
    public abstract IEnumerator Run(RoomCombat room);
}
