using System.Collections.Generic;
using UnityEngine;

/*
 * AttackVisuals
 *
 * Dibujos sencillos creados por código para los ataques cuerpo a cuerpo:
 * - Rectángulo: marcas de aparición, puertas y objetos provisionales.
 * - Sector: el cono que cubre un golpe, del jugador o de un enemigo.
 * - Forma: un área irregular, como la que tapan los muros.
 * - Estrella: el destello que avisa de un golpe enemigo.
 */
public static class AttackVisuals
{
    // Por encima de los enemigos (80) y por debajo de sus barras (90)
    private const int BoxOrder = 85;
    private const int StarOrder = 94;
    private const int StarPixels = 64;
    private const int SectorPixels = 256;

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private static Sprite boxSprite;
    private static Sprite starSprite;

    // Uno por ángulo y borde: los golpes del jugador y de los enemigos se alternan
    private static readonly Dictionary<(float angle, float innerRadius), Sprite> sectorSprites = new();

    // Un material por textura: ver GetMaterial
    private static readonly Dictionary<Texture, Material> materials = new();

    public static SpriteRenderer CreateBox(Transform parent)
    {
        if (boxSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            Rect rect = new Rect(0f, 0f, texture.width, texture.height);
            boxSprite = Sprite.Create(texture, rect, Center, texture.width);
        }

        return Create("Hitbox", parent, boxSprite, BoxOrder);
    }

    /*
     * Porción de círculo de 1 de diámetro que apunta a la derecha. Su centro es la
     * punta: al girarlo o escalarlo, la punta no se mueve. Con innerRadius, solo dibuja el
     * borde: 0,75 es el último cuarto.
     */
    public static SpriteRenderer CreateSector(Transform parent, float angle, float innerRadius = 0f)
    {
        if (!sectorSprites.TryGetValue((angle, innerRadius), out Sprite sprite) || sprite == null)
        {
            sprite = CreateSectorSprite(angle, innerRadius);
            sectorSprites[(angle, innerRadius)] = sprite;
        }

        return Create("Hitbox", parent, sprite, BoxOrder);
    }

    /*
     * Forma irregular dentro de un área. El primer punto es el centro, y los demás, el borde en
     * orden: se rellena con un triángulo entre el centro y cada dos seguidos. Cada llamada crea un
     * sprite nuevo, que hay que destruir al quitar el dibujo.
     */
    public static SpriteRenderer CreateShape(Transform parent, List<Vector2> points, Bounds area)
    {
        Texture2D texture = Texture2D.whiteTexture;
        Vector2 pixels = new Vector2(texture.width, texture.height);
        Sprite sprite = Sprite.Create(texture, new Rect(Vector2.zero, pixels), Center, texture.width);
        Vector2[] vertices = new Vector2[points.Count];
        ushort[] triangles = new ushort[(points.Count - 1) * 3];

        for (int i = 0; i < points.Count; i++)
        {
            // Un sprite mide sus puntos en píxeles, desde su esquina
            Vector2 part = (points[i] - (Vector2)area.min) / (Vector2)area.size;
            vertices[i] = Vector2.Max(Vector2.zero, Vector2.Min(Vector2.one, part)) * pixels;
        }

        for (int i = 1; i < points.Count; i++)
        {
            int triangle = (i - 1) * 3;
            triangles[triangle + 1] = (ushort)i;
            triangles[triangle + 2] = (ushort)(i == points.Count - 1 ? 1 : i + 1);
        }

        sprite.OverrideGeometry(vertices, triangles);
        SpriteRenderer visual = Create("Shape", parent, sprite, BoxOrder);
        Place(visual, area.center, area.size, 0f);
        return visual;
    }

    public static SpriteRenderer CreateStar(Transform parent)
    {
        if (starSprite == null)
            starSprite = CreateStarSprite();

        return Create("Star", parent, starSprite, StarOrder);
    }

    /*
     * Coloca un dibujo con medidas del mundo, sea cual sea la escala de su padre.
     */
    public static void Place(SpriteRenderer visual, Vector2 position, Vector2 size, float angle)
    {
        Vector3 parentScale = visual.transform.parent.lossyScale;
        visual.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        visual.transform.localScale = new Vector3(size.x / parentScale.x, size.y / parentScale.y, 1f);
    }

    public static void SetAlpha(SpriteRenderer visual, float alpha)
    {
        Color color = visual.color;
        color.a = alpha;
        visual.color = color;
    }

    public static SpriteRenderer Create(string visualName, Transform parent, Sprite sprite, int order)
    {
        GameObject obj = new GameObject(visualName);
        obj.transform.SetParent(parent, false);

        SpriteRenderer visual = obj.AddComponent<SpriteRenderer>();
        visual.sprite = sprite;
        visual.sharedMaterial = GetMaterial(sprite.texture);
        visual.sortingOrder = order;
        return visual;
    }

    /*
     * Material sin iluminación: la luz de la sala no oscurece el dibujo.
     *
     * Usa el shader de URP y no el antiguo Sprites/Default. Con ese, y un material para
     * todos, Unity puede dibujar sprites distintos con la misma textura.
     *
     * Se copia de un material de Resources: buscarlo con Shader.Find falla en la build,
     * que solo incluye los shaders que usa algún asset.
     */
    public static Material GetMaterial(Texture texture)
    {
        if (materials.TryGetValue(texture, out Material material) && material != null)
            return material;

        material = new Material(Resources.Load<Material>("Materials/AttackVisual"));
        material.mainTexture = texture;
        materials[texture] = material;
        return material;
    }

    /*
     * Pinta los píxeles que están entre innerRadius y 1 del centro y dentro del ángulo.
     */
    private static Sprite CreateSectorSprite(float angle, float innerRadius)
    {
        Texture2D texture = new Texture2D(SectorPixels, SectorPixels, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int py = 0; py < SectorPixels; py++)
        {
            for (int px = 0; px < SectorPixels; px++)
            {
                Vector2 point = new Vector2(px + 0.5f, py + 0.5f) / SectorPixels * 2f - Vector2.one;
                bool inside = point.magnitude <= 1f && point.magnitude >= innerRadius && Vector2.Angle(Vector2.right, point) <= angle / 2f;
                texture.SetPixel(px, py, new Color(1f, 1f, 1f, inside ? 1f : 0f));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, SectorPixels, SectorPixels), Center, SectorPixels);
    }

    /*
     * Estrella blanca de 4 puntas y 1 x 1 unidades. Un punto está dentro si
     * raíz(|x|) + raíz(|y|) < 1, con x e y de -1 a 1 desde el centro.
     */
    private static Sprite CreateStarSprite()
    {
        Texture2D texture = new Texture2D(StarPixels, StarPixels, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int py = 0; py < StarPixels; py++)
        {
            for (int px = 0; px < StarPixels; px++)
            {
                float x = Mathf.Abs((px + 0.5f) / StarPixels * 2f - 1f);
                float y = Mathf.Abs((py + 0.5f) / StarPixels * 2f - 1f);
                float inside = 1f - Mathf.Sqrt(x) - Mathf.Sqrt(y);

                // El borde se difumina un poco
                texture.SetPixel(px, py, new Color(1f, 1f, 1f, Mathf.Clamp01(inside * 12f)));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, StarPixels, StarPixels), Center, StarPixels);
    }
}
