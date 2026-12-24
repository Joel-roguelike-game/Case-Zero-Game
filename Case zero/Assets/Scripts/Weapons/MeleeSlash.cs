using UnityEngine;

/*
 * MeleeSlash
 *
 * Golpe cuerpo a cuerpo del jugador. Mientras dura, daña una vez a cada enemigo que
 * toca y rompe los bloques. MeleeArea decide a quién toca.
 */
public class MeleeSlash : MonoBehaviour
{
    public PlayerStats owner;
    public Vector2 direction;

    public float duration = 1f;
    private float timer;
    private MeleeArea area;

    [Header("Hitbox visible")]
    public Color hitboxColor = new Color(1f, 1f, 1f, 0.4f);

    private void Start()
    {
        area = new MeleeArea(owner, owner.transform.position, direction, transform, hitboxColor);
    }

    private void Update()
    {
        area.Hit();
        timer += Time.deltaTime;
        area.Fade(timer / duration);

        if (timer >= duration)
            Destroy(gameObject);
    }
}
