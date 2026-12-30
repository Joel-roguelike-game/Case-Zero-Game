using UnityEngine;

/*
 * Torch
 *
 * Antorcha de la pared: mueve la llama y hace temblar su luz. La luz es un dibujo transparente, no
 * una Light2D: no cambia el color de los personajes ni cuesta más por haber muchas. La crea RoomArt.
 */
public class Torch : MonoBehaviour
{
    private const int FrameWidth = 12;
    private const float FlameSpeed = 8f;
    private const float FlickerSpeed = 6f;
    private const float MinLight = 0.8f;

    private Sprite[] frames;
    private SpriteRenderer flame;
    private SpriteRenderer glow;

    // Para que no ardan todas a la vez
    private float offset;

    public static void Create(Transform parent, Vector2 position, int flameOrder, int glowOrder)
    {
        Torch torch = new GameObject("Torch").AddComponent<Torch>();
        torch.transform.SetParent(parent, false);
        torch.transform.position = position;
        torch.offset = Random.Range(0f, 10f);
        torch.frames = SpriteStrip.Load("Art/Room/Torch", FrameWidth);
        torch.flame = AttackVisuals.Create("Flame", torch.transform, torch.frames[0], flameOrder);

        Sprite light = SpriteStrip.Load("Art/Room/Glow", 160)[0];
        torch.glow = AttackVisuals.Create("Glow", torch.transform, light, glowOrder);
    }

    private void Update()
    {
        float time = Time.time + offset;
        flame.sprite = frames[(int)(time * FlameSpeed) % frames.Length];

        // PerlinNoise cambia poco a poco. Random daría un parpadeo brusco en cada frame
        AttackVisuals.SetAlpha(glow, Mathf.Lerp(MinLight, 1f, Mathf.PerlinNoise(time * FlickerSpeed, 0f)));
    }
}
