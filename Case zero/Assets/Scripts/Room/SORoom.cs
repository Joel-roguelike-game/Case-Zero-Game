using System.Collections;
using UnityEngine;

// En qué parte de un piso puede salir una sala
public enum RoomPlacement { Anywhere, EndOfOddFloor, EndOfEvenFloor, StartAndMiddle }

/*
 * SORoom
 *
 * Datos comunes a todos los tipos de sala. Cada tipo hereda de esta clase y escribe en
 * Run cómo se juega: SORoomWaves (combate), SORoomSurvival (supervivencia), SORoomBoss
 * (jefe) y SORoomSafe
 * (sin enemigos: inicial, lobby, descanso y despacho).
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
    [Tooltip("Anywhere sale al azar. EndOf..., solo como última sala de su piso. StartAndMiddle, solo al empezar y a mitad de piso.")]
    public RoomPlacement placement = RoomPlacement.Anywhere;

    [Header("Forma")]
    [Tooltip("Tamaño y muros. Vacío, la sala común.")]
    public SORoomLayout layout;

    [Header("Aparición de enemigos")]
    [Tooltip("Espera desde que se entra en la sala hasta los primeros enemigos.")]
    public float startDelay = 1.5f;
    [Tooltip("Lo que dura la marca del suelo antes de que aparezca el enemigo.")]
    public float warningTime = 1.3f;
    public float minPlayerDistance = 7f;
    public float maxPlayerDistance = 14f;

    [Header("Bloques con munición")]
    [Tooltip("Si puede tener bloques. Cuántos salen lo sortea RoomCombat.")]
    public bool hasBlocks = true;

    [Header("Maletín")]
    [Tooltip("Da uno siempre al completarla. En las demás lo decide RunManager.")]
    public bool alwaysHasCase;
    [Tooltip("Oro que da, como mínimo (X) y como máximo (Y).")]
    public Vector2Int caseGold = new Vector2Int(30, 100);

    // Lo que se lee arriba a la derecha con las puertas abiertas
    public virtual string ClearedText => "Elige una puerta";

    /*
     * La sala de principio a fin. Al terminar esta rutina se abren las puertas.
     */
    public abstract IEnumerator Run(RoomCombat room);
}
