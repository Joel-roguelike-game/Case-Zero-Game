using UnityEngine;

/*
 * SpriteBurst
 *
 * Una tira de dibujos que se ve una vez y desaparece, como la explosión del Kamikaze. No hace daño.
 */
public class SpriteBurst : MonoBehaviour
{
    // Por encima de los personajes (89) y sus barras
    private const int Order = 93;

    private Sprite[] frames;
    private SpriteRenderer visual;
    private float duration;
    private float elapsed;

    // width es lo que mide en el mundo. El dibujo es cuadrado
    public static void Create(Vector2 position, string path, int frameWidth, float width, float seconds)
    {
        SpriteBurst burst = new GameObject("SpriteBurst").AddComponent<SpriteBurst>();
        burst.transform.position = position;
        burst.frames = SpriteStrip.Load(path, frameWidth);
        burst.visual = AttackVisuals.Create("Art", burst.transform, burst.frames[0], Order);
        burst.visual.transform.localScale = Vector3.one * (width / burst.frames[0].bounds.size.x);
        burst.duration = seconds;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        if (elapsed >= duration)
            Destroy(gameObject);
        else
            visual.sprite = frames[(int)(elapsed / duration * frames.Length)];
    }
}
