using System.Collections.Generic;
using UnityEngine;

/*
 * SpriteStrip
 *
 * Recorta una imagen de Resources en dibujos iguales, uno al lado de otro. Para cosas sencillas,
 * como una puerta o un portal. Los personajes, con varias filas, usan SOCharacterArt.
 */
public static class SpriteStrip
{
    private static readonly Dictionary<string, Sprite[]> strips = new();

    public static Sprite[] Load(string path, int frameWidth)
    {
        // Los sprites se destruyen al salir de Play, y la lista puede seguir en memoria
        if (strips.TryGetValue(path, out Sprite[] sprites) && sprites[0] != null)
            return sprites;

        Texture2D texture = Resources.Load<Texture2D>(path);
        sprites = new Sprite[texture.width / frameWidth];

        for (int i = 0; i < sprites.Length; i++)
        {
            Rect rect = new Rect(i * frameWidth, 0f, frameWidth, texture.height);
            sprites[i] = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), SOCharacterArt.PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        strips[path] = sprites;
        return sprites;
    }
}
