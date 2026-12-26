using UnityEngine;

/*
 * ClassMeter
 *
 * Lo que muestra ahora mismo la barra de una pasiva. Lo da SOClassPassive.GetMeter y lo
 * dibuja PassiveMeter.
 */
public struct ClassMeter
{
    public string name;
    public float value;
    public float max;
    public Color color;
    public Color textColor;

    // Con valor, se muestran estos segundos en vez de "valor/máximo". Con 0, nada
    public float? seconds;

    public ClassMeter(string name, float value, float max, Color color)
    {
        this.name = name;
        this.value = value;
        this.max = max;
        this.color = color;
        textColor = color;
        seconds = null;
    }
}
