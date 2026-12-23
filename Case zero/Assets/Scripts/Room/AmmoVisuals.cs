using UnityEngine;

/*
 * AmmoVisuals
 *
 * Dibujos provisionales de la munición, creados por código:
 * - Bloque: una caja con una bala dentro.
 * - Bala: la munición en el suelo.
 */
public static class AmmoVisuals
{
    // Bajo los enemigos (80) y sobre los proyectiles enemigos (50)
    private const int Order = 60;
    private const int Pixels = 32;

    private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    private static readonly Color32 Edge = new Color32(66, 42, 24, 255);
    private static readonly Color32 Wood = new Color32(140, 94, 52, 255);
    private static readonly Color32 Case = new Color32(240, 196, 70, 255);
    private static readonly Color32 Tip = new Color32(205, 112, 52, 255);

    private static Sprite blockSprite;
    private static Sprite bulletSprite;

    public static SpriteRenderer CreateBlock(Transform parent)
    {
        if (blockSprite == null)
            blockSprite = CreateSprite(true);

        return AttackVisuals.Create("Visual", parent, blockSprite, Order);
    }

    public static SpriteRenderer CreateBullet(Transform parent)
    {
        if (bulletSprite == null)
            bulletSprite = CreateSprite(false);

        return AttackVisuals.Create("Visual", parent, bulletSprite, Order);
    }

    /*
     * Pinta píxel a píxel un cuadrado de 1 x 1 unidades, con o sin caja.
     */
    private static Sprite CreateSprite(bool withBlock)
    {
        Texture2D texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++)
                texture.SetPixel(x, y, GetPixel(x, y, withBlock));

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, Pixels, Pixels), new Vector2(0.5f, 0.5f), Pixels);
    }

    private static Color32 GetPixel(int x, int y, bool withBlock)
    {
        // Distancia al centro: el casquillo es un rectángulo y la punta, medio óvalo
        float side = Mathf.Abs(x + 0.5f - (Pixels / 2f));

        if (side < 4f && y >= 7 && y < 17)
            return Case;

        float up = (y + 0.5f - 18f) / 8f;

        if (up > 0f && (side * side / 16f) + (up * up) < 1f)
            return Tip;

        if (!withBlock)
            return Clear;

        bool edge = x < 3 || y < 3 || x >= Pixels - 3 || y >= Pixels - 3;
        return edge ? Edge : Wood;
    }
}
