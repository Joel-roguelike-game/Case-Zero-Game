using UnityEngine;

/*
 * FadingVisual
 *
 * Dibujo provisional que aparece de golpe y se borra poco a poco: la onda de una explosión
 * o la línea entre dos enemigos. No hace daño.
 */
public class FadingVisual : MonoBehaviour
{
    private const float FadeTime = 0.35f;
    private const float StartAlpha = 0.55f;

    private SpriteRenderer visual;
    private float elapsed;

    public static void CreateCircle(Vector2 center, float radius, Color color)
    {
        FadingVisual fading = Create(center);
        fading.visual = AttackVisuals.CreateSector(fading.transform, 360f);
        AttackVisuals.Place(fading.visual, center, Vector2.one * (radius * 2f), 0f);
        fading.visual.color = color;
    }

    public static void CreateLine(Vector2 from, Vector2 to, Color color)
    {
        FadingVisual fading = Create(from);
        Vector2 offset = to - from;
        fading.visual = AttackVisuals.CreateBox(fading.transform);
        AttackVisuals.Place(fading.visual, (from + to) / 2f, new Vector2(offset.magnitude, 0.12f), Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg);
        fading.visual.color = color;
    }

    private static FadingVisual Create(Vector2 position)
    {
        FadingVisual fading = new GameObject("FadingVisual").AddComponent<FadingVisual>();
        fading.transform.position = position;
        return fading;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        AttackVisuals.SetAlpha(visual, StartAlpha * (1f - Mathf.Clamp01(elapsed / FadeTime)));

        if (elapsed >= FadeTime)
            Destroy(gameObject);
    }
}
