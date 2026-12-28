using System.Collections.Generic;
using UnityEngine;

/*
 * SORoomLayout
 *
 * Forma de una sala: cuánto mide y dónde tiene muros. Va aparte de SORoom para que varias salas
 * puedan compartirla. Una sala sin forma usa la común, que es la de la escena, sin muros.
 */
[CreateAssetMenu(fileName = "Layout", menuName = "Rooms/Layout")]
public class SORoomLayout : ScriptableObject
{
    [Tooltip("Ancho y alto del suelo por el que se puede andar.")]
    public Vector2 size = new Vector2(39.2f, 21.2f);
    [Tooltip("Muros. X e Y son su esquina inferior izquierda, medidas desde el centro de la sala.")]
    public List<Rect> obstacles = new();
}
