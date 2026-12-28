using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * SORoomLayout
 *
 * Forma de una sala: cuánto mide, dónde tiene muros y dónde puede haber cajas. Va aparte de SORoom
 * para que varias salas puedan compartirla. Una sala sin forma usa la común, que es la de la
 * escena, sin muros. Todas las medidas salen desde el centro de la sala.
 */
[CreateAssetMenu(fileName = "Layout", menuName = "Rooms/Layout")]
public class SORoomLayout : ScriptableObject
{
    // Un sitio con enemigos ya colocados
    [Serializable]
    public class Zone
    {
        public Vector2 center;
        [Tooltip("Lo que mide desde el centro hacia cada lado.")]
        public Vector2 extents = new Vector2(3f, 3f);
        [Tooltip("Cuántos enemigos hay. Los que cuentan como 2 ocupan dos.")]
        public int enemies = 3;
    }

    [Tooltip("Ancho y alto del suelo por el que se puede andar.")]
    public Vector2 size = new Vector2(39.2f, 21.2f);
    [Tooltip("Muros. X e Y son su esquina inferior izquierda.")]
    public List<Rect> obstacles = new();
    [Tooltip("Únicos sitios donde puede salir una caja. Vacío, en cualquiera que esté libre.")]
    public List<Vector2> boxes = new();
    [Tooltip("Solo las usa la escena del crimen.")]
    public List<Zone> zones = new();
}
