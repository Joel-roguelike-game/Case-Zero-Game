using System;
using UnityEngine;

/*
 * MeleeSlash
 *
 * Golpe cuerpo a cuerpo del jugador. Mientras dura, daña una vez a cada enemigo que
 * toca y rompe los bloques. MeleeArea decide a quién toca.
 */
public class MeleeSlash : MonoBehaviour
{
    public float duration = 1f;
    private float timer;
    private MeleeArea area;

    [Header("Hitbox visible")]
    public Color hitboxColor = new Color(1f, 1f, 1f, 0.4f);

    // La crea WeaponHandler. El golpe se queda donde nace, aunque el jugador se mueva
    public void Init(PlayerStats owner, MeleeHit hit, Vector2 direction, Action<EnemyCombat> onHit)
    {
        area = new MeleeArea(owner, hit, transform.position, direction, transform, hitboxColor, 1f, onHit);
    }

    private void Update()
    {
        if (area != null)
        {
            area.Hit();
            area.Fade(timer / duration);
        }

        timer += Time.deltaTime;

        if (timer >= duration)
            Destroy(gameObject);
    }
}
