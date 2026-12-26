using UnityEngine;

/*
 * AttackFlash
 *
 * Destello amarillo en forma de estrella que avisa de un ataque enemigo: golpes,
 * embestidas y disparos. Cada script de ataque llama a Play justo antes de atacar y a Stop si
 * pierde el ataque.
 */
public class AttackFlash : MonoBehaviour
{
    // Tamaño de la estrella por cada unidad que mide el enemigo
    private const float SizePerUnit = 1.3f;
    private static readonly Color StarColor = new Color(1f, 0.85f, 0.1f);

    public bool IsPlaying { get; private set; }

    private SpriteRenderer star;
    private float startedAt;
    private float duration;
    private float size;

    // Uno por enemigo, aunque tenga varios scripts que ataquen
    public static AttackFlash Get(GameObject enemy)
    {
        return enemy.TryGetComponent(out AttackFlash flash) ? flash : enemy.AddComponent<AttackFlash>();
    }

    public void Play(float seconds)
    {
        Play(seconds, transform.localScale.x * SizePerUnit);
    }

    public void Play(float seconds, float starSize)
    {
        if (star == null)
            star = AttackVisuals.CreateStar(transform);

        startedAt = Time.time;
        duration = Mathf.Max(seconds, 0.01f);
        size = starSize;
        IsPlaying = true;
        star.color = StarColor;
        star.enabled = true;
        Draw();
    }

    public void Stop()
    {
        IsPlaying = false;

        // Al destruir al enemigo puede haberse destruido antes
        if (star != null)
            star.enabled = false;
    }

    private void LateUpdate()
    {
        if (IsPlaying)
            Draw();
    }

    // La estrella crece y luego encoge
    private void Draw()
    {
        float progress = (Time.time - startedAt) / duration;

        if (progress >= 1f)
        {
            Stop();
            return;
        }

        AttackVisuals.Place(star, transform.position, Vector2.one * (size * Mathf.Sin(progress * Mathf.PI)), 0f);
    }

    private void OnDisable()
    {
        Stop();
    }
}
