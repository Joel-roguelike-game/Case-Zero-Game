using System;
using UnityEngine;

/*
 * AmmoVisuals
 *
 * Dibujos provisionales de las cajas y lo que sueltan, creados por código:
 * - Bloque: una caja con una bala dentro.
 * - Bala: la munición en el suelo.
 * - Moneda: el oro en el suelo.
 *
 * La bala y la moneda valen también para los menús, sin el espacio vacío de alrededor.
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
    private static Sprite coinSprite;
    private static Sprite bulletIcon;
    private static Sprite coinIcon;

    public static SpriteRenderer CreateBlock(Transform parent)
    {
        if (blockSprite == null)
            blockSprite = CreateSprite((x, y) => GetPixel(x, y, true));

        return AttackVisuals.Create("Visual", parent, blockSprite, Order);
    }

    public static SpriteRenderer CreateBullet(Transform parent)
    {
        return AttackVisuals.Create("Visual", parent, GetBulletSprite(), Order);
    }

    public static SpriteRenderer CreateCoin(Transform parent)
    {
        return AttackVisuals.Create("Visual", parent, GetCoinSprite(), Order);
    }

    private static Sprite GetBulletSprite()
    {
        if (bulletSprite == null)
            bulletSprite = CreateSprite((x, y) => GetPixel(x, y, false));

        return bulletSprite;
    }

    private static Sprite GetCoinSprite()
    {
        if (coinSprite == null)
            coinSprite = CreateSprite(GetCoinPixel);

        return coinSprite;
    }

    public static Sprite GetBulletIcon()
    {
        if (bulletIcon == null)
            bulletIcon = Crop(GetBulletSprite(), new Rect(12f, 7f, 8f, 19f));

        return bulletIcon;
    }

    public static Sprite GetCoinIcon()
    {
        if (coinIcon == null)
            coinIcon = Crop(GetCoinSprite(), new Rect(5f, 5f, 22f, 22f));

        return coinIcon;
    }

    // El mismo dibujo, solo con esa parte. pixels cuenta desde abajo a la izquierda
    private static Sprite Crop(Sprite sprite, Rect pixels)
    {
        return Sprite.Create(sprite.texture, pixels, new Vector2(0.5f, 0.5f), Pixels);
    }

    /*
     * Pinta un cuadrado de 1 x 1 unidades. getPixel da el color de cada píxel.
     */
    private static Sprite CreateSprite(Func<int, int, Color32> getPixel)
    {
        Texture2D texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++)
                texture.SetPixel(x, y, getPixel(x, y));

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, Pixels, Pixels), new Vector2(0.5f, 0.5f), Pixels);
    }

    // Círculo con el borde más oscuro
    private static Color32 GetCoinPixel(int x, int y)
    {
        float half = Pixels / 2f;
        float distance = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude;

        if (distance > 11f)
            return Clear;

        return distance > 8.5f ? Tip : Case;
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
