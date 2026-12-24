using UnityEngine;

/*
 * MeleeSlashEco
 *
 * Golpe cuerpo a cuerpo de los ecos de Blade: el mismo cono que el del jugador, pero
 * desde el eco. No lanza OnPlayerAttack: si lo hiciera, los ecos se imitarían a sí mismos.
 */
public class MeleeSlashEco : MonoBehaviour
{
    private static readonly Color HitboxColor = new Color(0.6f, 0.8f, 1f, 0.25f);

    private float duration = 1f;
    private float timer;
    private MeleeArea area;

    public void Init(PlayerStats player, Transform echo, Vector2 direction, float damageMultiplier)
    {
        area = new MeleeArea(player, echo.position, direction, transform, HitboxColor, damageMultiplier);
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
