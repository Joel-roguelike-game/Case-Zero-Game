using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// En qué parte de un piso puede salir una sala
public enum RoomPlacement { Anywhere, EndOfOddFloor, EndOfEvenFloor, Rest }

/*
 * SORoom
 *
 * Datos comunes a todos los tipos de sala. Cada tipo hereda de esta clase y escribe en
 * Run cómo se juega: SORoomWaves (combate), SORoomSurvival (supervivencia), SORoomBoss
 * (jefe), SORoomCrimeScene (enemigos dormidos) y SORoomSafe (sin enemigos: inicial, lobby,
 * descanso y despacho).
 *
 * Un ScriptableObject no guarda nada de la partida: lo que cambia (enemigos, texto,
 * marcas) está en RoomCombat, que ejecuta la sala.
 */
public abstract class SORoom : ScriptableObject
{
    // Tipo de sala que lee el jugador. El asset Room_Basic usa la clave "room.Basic"
    public string DisplayName => Texts.Get("room." + name.Replace("Room_", ""));

    [Header("Puerta")]
    public Color doorColor = Color.gray;
    [Tooltip("Anywhere sale al azar. EndOf..., solo como última sala de su piso. Rest, solo donde toca descanso.")]
    public RoomPlacement placement = RoomPlacement.Anywhere;

    [Header("Forma")]
    [Tooltip("Tamaño y muros: una al azar cada vez. Vacío, la sala común.")]
    public List<SORoomLayout> layouts = new();
    [Tooltip("Las grandes, para cuando da un maletín. Vacío, las mismas.")]
    public List<SORoomLayout> largeLayouts = new();
    [Tooltip("Sin maletín, probabilidad de que también sea grande: así el tamaño no lo delata.")]
    [Range(0f, 1f)] public float largeChance = 0.3f;

    [Header("Aparición de enemigos")]
    [Tooltip("Espera desde que se entra en la sala hasta los primeros enemigos.")]
    public float startDelay = 1.5f;
    [Tooltip("Lo que dura la marca del suelo antes de que aparezca el enemigo.")]
    public float warningTime = 1.3f;
    public float minPlayerDistance = 7f;
    public float maxPlayerDistance = 14f;

    [Header("Focus")]
    [Tooltip("El que dan entre todos los enemigos de la sala, como mínimo (X) y como máximo (Y). Los jefes no lo usan.")]
    public Vector2Int focusRange = new Vector2Int(100, 150);
    [Tooltip("El mismo, si le ha tocado un maletín.")]
    public Vector2Int caseFocusRange = new Vector2Int(150, 190);

    [Header("Bloques con munición")]
    [Tooltip("Si puede tener bloques. Cuántos salen lo sortea RoomCombat.")]
    public bool hasBlocks = true;
    [Tooltip("Cuántos, como mínimo (X) y como máximo (Y). Con 0, las probabilidades de siempre.")]
    public Vector2Int blockRange;

    [Header("Maletín")]
    [Tooltip("Da uno siempre al completarla. En las demás lo decide RunManager.")]
    public bool alwaysHasCase;
    [Tooltip("Oro que da, como mínimo (X) y como máximo (Y).")]
    public Vector2Int caseGold = new Vector2Int(30, 100);

    // Lo que se lee arriba a la derecha con las puertas abiertas
    public virtual string ClearedText => Texts.Get("objective.door");

    // Si puede salir en las puertas de una sala igual
    public virtual bool CanRepeat => false;

    /*
     * La forma que toca. No repite la de la sala anterior si tiene otra.
     */
    public SORoomLayout PickLayout(bool hasCase, SORoomLayout previous)
    {
        bool isLarge = largeLayouts.Count > 0 && (hasCase || alwaysHasCase || Random.value < largeChance);
        List<SORoomLayout> options = new(isLarge ? largeLayouts : layouts);

        if (options.Count > 1)
            options.Remove(previous);

        return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
    }

    // Con enteros, Random.Range no incluye el máximo
    protected static int Roll(Vector2Int range) => Random.Range(range.x, range.y + 1);

    /*
     * La sala de principio a fin. Al terminar esta rutina se abren las puertas.
     */
    public abstract IEnumerator Run(RoomCombat room);
}
