using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

/*
 * PixelFont
 *
 * Las letras del juego, las dos de píxeles: Jersey 15 para los textos y Jersey 10, más gruesa,
 * para los números de daño. TextMeshPro no usa el .ttf: necesita una fuente propia, que se crea
 * aquí la primera vez que se pide. Son libres (Resources/Fonts/Jersey-OFL.txt).
 */
public static class PixelFont
{
    private const string TextFont = "Fonts/Jersey15-Regular";
    private const string DamageFont = "Fonts/Jersey10-Regular";
    private const int SamplingSize = 90;
    private const int Padding = 9;
    private const int AtlasSize = 1024;

    // Son más pequeñas que la letra de antes a igual tamaño. Con esto miden lo mismo, y los
    // tamaños de todas las pantallas siguen valiendo
    private const float Scale = 1.25f;

    // Alturas respecto al tamaño: hasta la tilde de una mayúscula, hasta el rabo de la g y de
    // una línea a la siguiente. Las del archivo dejan demasiado aire
    private const float Ascent = 0.73f;
    private const float Descent = -0.19f;
    private const float LineHeight = 0.92f;

    private const float OutlineWidth = 0.1f;
    private const float DamageOutlineWidth = 0.2f;

    private static readonly Dictionary<string, TMP_FontAsset> fonts = new();
    private static readonly Dictionary<string, Material> materials = new();

    public static void Apply(TMP_Text text) => Apply(text, TextFont, OutlineWidth);

    public static void ApplyDamage(TMP_Text text) => Apply(text, DamageFont, DamageOutlineWidth);

    // Con contorno negro: se lee sobre cualquier color de fondo
    private static void Apply(TMP_Text text, string path, float outline)
    {
        // Unity destruye las creadas al parar el juego en el editor, y la lista puede seguir
        if (!fonts.TryGetValue(path, out TMP_FontAsset font) || font == null)
        {
            font = CreateFont(path);

            // Sin el archivo se queda la letra de siempre
            if (font == null)
                return;

            fonts[path] = font;
            materials[path] = CreateOutline(font.material, outline);
        }

        text.font = font;
        text.fontSharedMaterial = materials[path];
    }

    private static TMP_FontAsset CreateFont(string path)
    {
        Font source = Resources.Load<Font>(path);
        TMP_FontAsset font = source != null
            ? TMP_FontAsset.CreateFontAsset(source, SamplingSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize)
            : null;

        if (font == null)
        {
            Debug.LogWarning($"[PixelFont] No se puede usar la letra {path}");
            return null;
        }

        FaceInfo face = font.faceInfo;
        face.scale = Scale;
        face.ascentLine = SamplingSize * Ascent;
        face.descentLine = SamplingSize * Descent;
        face.lineHeight = SamplingSize * LineHeight;
        font.faceInfo = face;

        // Un carácter que no tenga sale con la letra de antes
        font.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
        return font;
    }

    private static Material CreateOutline(Material original, float width)
    {
        Material material = new Material(original);
        material.EnableKeyword(ShaderUtilities.Keyword_Outline);
        material.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
        material.SetFloat(ShaderUtilities.ID_OutlineWidth, width);

        // El contorno se come parte de la letra: engordarla lo mismo la deja como estaba
        material.SetFloat(ShaderUtilities.ID_FaceDilate, width);
        return material;
    }
}
