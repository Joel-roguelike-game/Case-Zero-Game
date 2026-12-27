using UnityEngine;

/*
 * CombatClock
 *
 * Reloj que solo avanza en combate. Lo usan las pasivas que pierden cargas con el tiempo
 * (Levee, Caela y Zhex): entre salas no se pierde nada.
 *
 * RoomCombat lo para al empezar y al completar cada sala, y el primer enemigo que aparece
 * lo pone en marcha (EnemyCombat). Las esperas de las habilidades siguen con Time.time.
 */
public static class CombatClock
{
    public static bool Paused { get; private set; }

    // Segundos de combate. Parado, siempre da el mismo valor
    public static float Now => (Paused ? pausedAt : Time.time) - pausedTime;

    private static float pausedAt;

    // Lo que han durado todas las pausas anteriores
    private static float pausedTime;

    public static void Pause()
    {
        if (Paused)
            return;

        Paused = true;
        pausedAt = Time.time;
    }

    public static void Resume()
    {
        if (!Paused)
            return;

        Paused = false;
        pausedTime += Time.time - pausedAt;
    }

    // Al darle a Play, por si Unity conserva los valores de la partida anterior
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetClock()
    {
        Paused = false;
        pausedAt = 0f;
        pausedTime = 0f;
    }
}
