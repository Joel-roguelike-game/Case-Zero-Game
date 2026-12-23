/*
 * SharedDamage
 *
 * Daño del jugador compartido por todos los impactos de un mismo ataque: los enemigos
 * de un golpe melee o los perdigones de un disparo.
 *
 * El primer impacto fija el valor y los demás lo repiten. Así, un bonus que se gasta
 * con el primer impacto, como el de la activa de Caela, vale para el ataque entero.
 */
public class SharedDamage
{
    private bool isSet;
    private float value;

    public float Get(float current)
    {
        if (!isSet)
        {
            value = current;
            isSet = true;
        }

        return value;
    }
}
