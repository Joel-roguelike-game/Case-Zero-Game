using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * PlayerEffects
 *
 * Ventajas y desventajas con duración que tiene el jugador ahora mismo. ItemsHUD las dibuja
 * con su icono y un reloj.
 *
 * Las de los objetos se quitan solas al acabar (onEnd). Las habilidades ya controlan su
 * tiempo: solo avisan aquí para que se vean.
 */
public class PlayerEffects : MonoBehaviour
{
    public class Effect
    {
        public object source;
        public StatType icon;
        public bool isPositive;
        public float duration;
        public float end;
        public Action onEnd;

        // De 1, recién empezado, a 0
        public float TimeLeft => Mathf.Clamp01((end - Time.time) / duration);
    }

    private readonly List<Effect> effects = new();

    public IReadOnlyList<Effect> Active => effects;

    /*
     * Añade un efecto. Repetirlo, con el mismo origen e icono, lo renueva.
     */
    public void Add(object source, StatType icon, float duration, bool isPositive = true, Action onEnd = null)
    {
        Effect effect = effects.Find(other => other.source == source && other.icon == icon);

        if (effect == null)
        {
            effect = new Effect { source = source, icon = icon };
            effects.Add(effect);
        }

        effect.isPositive = isPositive;
        effect.duration = duration;
        effect.end = Time.time + duration;
        effect.onEnd = onEnd;
    }

    // Antes de tiempo, sin llamar a onEnd: quien lo quita ya sabe que ha terminado
    public void Remove(object source)
    {
        effects.RemoveAll(effect => effect.source == source);
    }

    public void Clear()
    {
        effects.Clear();
    }

    private void Update()
    {
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            Effect effect = effects[i];

            if (Time.time < effect.end)
                continue;

            effects.RemoveAt(i);
            effect.onEnd?.Invoke();
        }
    }
}
