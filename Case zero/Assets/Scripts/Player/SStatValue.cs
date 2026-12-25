using System.Collections.Generic;
using UnityEngine;

/*
 * StatValue
 *
 * Estadística con un valor base y modificadores identificados por origen.
 * Cada origen tiene su propio modificador: volver a aplicarlo lo sustituye y
 * quitarlo no afecta a los de otros efectos.
 *
 * Como origen se usa el propio efecto (this) si solo puede estar activo una vez,
 * o un objeto nuevo por lanzamiento si puede solaparse consigo mismo.
 */
[System.Serializable]
public class StatValue
{
    public float Base;

    private readonly Dictionary<object, float> flatModifiers = new();
    private readonly Dictionary<object, float> percentModifiers = new();
    private readonly Dictionary<object, float> fixedValues = new();

    // Totales, visibles en el Inspector. Solo se cambian mediante modificadores
    [field: SerializeField] public float FlatBonus { get; private set; }
    [field: SerializeField] public float PercentBonus { get; private set; }

    public float Current;

    public StatValue(float baseValue)
    {
        Base = baseValue;
        Recalculate();
    }

    // Cambia el valor inicial, como al subir de nivel. Los modificadores siguen puestos
    public void SetBase(float value)
    {
        Base = value;
        Recalculate();
    }

    // Cuánto valdría con un modificador más, sin ponerlo
    public float Preview(float flat, float percent)
    {
        return (Base + FlatBonus + flat) * Mathf.Max(0f, 1f + PercentBonus + percent);
    }

    /*
     * Suma una cantidad fija. Sustituye la anterior del mismo origen.
     */
    public void SetFlat(object source, float value)
    {
        flatModifiers[source] = value;
        Recalculate();
    }

    /*
     * Suma un porcentaje (0.3 = +30 %). Sustituye el anterior del mismo origen.
     */
    public void SetPercent(object source, float value)
    {
        percentModifiers[source] = value;
        Recalculate();
    }

    /*
     * Fija el valor final e ignora los demás modificadores mientras dure.
     * Si hay varios, se usa el menor.
     */
    public void SetFixed(object source, float value)
    {
        fixedValues[source] = value;
        Recalculate();
    }

    /*
     * Quita todo lo que haya aplicado un origen.
     */
    public void RemoveModifiers(object source)
    {
        flatModifiers.Remove(source);
        percentModifiers.Remove(source);
        fixedValues.Remove(source);
        Recalculate();
    }

    /*
     * Recalcula el valor final. Los totales se suman de cero cada vez,
     * así que no arrastran errores de redondeo.
     */
    private void Recalculate()
    {
        FlatBonus = Sum(flatModifiers);
        PercentBonus = Sum(percentModifiers);

        // Los porcentajes negativos nunca invierten la estadística
        float value = (Base + FlatBonus) * Mathf.Max(0f, 1f + PercentBonus);

        if (fixedValues.Count > 0)
        {
            value = float.MaxValue;

            foreach (float fixedValue in fixedValues.Values)
                value = Mathf.Min(value, fixedValue);
        }

        Current = Mathf.Round(value * 1000f) / 1000f;
    }

    private static float Sum(Dictionary<object, float> modifiers)
    {
        float total = 0f;

        foreach (float value in modifiers.Values)
            total += value;

        return total;
    }
}
