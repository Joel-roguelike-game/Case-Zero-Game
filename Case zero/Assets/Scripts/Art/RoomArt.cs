using System.Collections.Generic;
using UnityEngine;

/*
 * RoomArt
 *
 * Dibuja la sala con piezas que se repiten (Resources/Art/Room): el suelo, la pared que la rodea y
 * los muros de dentro. Sirve para cualquier tamaño sin estirar los píxeles. Lo usa RoomMap, que es
 * quien sabe dónde está cada muro: aquí solo se dibuja.
 *
 * La cámara mira un poco desde el sur: de cada muro se ve la parte de arriba (WallTop) y, si no
 * tiene otro pegado debajo, su cara (WallFace).
 */
public class RoomArt
{
    private const string Folder = "Art/Room/";
    private const float Pixel = 1f / SOCharacterArt.PixelsPerUnit;

    // Por debajo de CrimeDarkness (1), que oscurece el suelo
    private const int OutsideOrder = -3;
    private const int FloorOrder = -2;
    private const int TorchOrder = -1;
    private const int GlowOrder = 0;

    private const float FaceHeight = 2f;
    private const float TopWidth = 1f;
    private const float OutsideSize = 200f;

    // Un muro bajo reparte su grosor: algo más de la mitad es cara
    private const float FacePart = 0.55f;
    private const float MaxInnerFace = 1f;

    // Menos que esto entre dos muros es que se tocan
    private const float TouchGap = 0.05f;

    // Separación de cada antorcha al centro de su pared, a los dos lados. Las de arriba caen entre las puertas
    private static readonly float[] TopTorches = { 3.3f, 13.2f, 22f };
    private static readonly float[] SideTorches = { 4.5f, 13.5f, 22.5f };
    private static readonly float[] EntranceTorches = { 3.3f };

    // Lo que entra cada una en su pared, desde el borde del suelo
    private const float TopTorchDepth = 1.1f;
    private const float EdgeTorchDepth = 0.5f;

    // Hueco mínimo entre una antorcha y la esquina
    private const float TorchMargin = 1f;

    private static readonly Color OutsideColor = new Color(0.04f, 0.035f, 0.047f);
    private static readonly Color OutlineColor = new Color(0.09f, 0.07f, 0.11f);

    private readonly Texture2D floor = Resources.Load<Texture2D>(Folder + "Floor");
    private readonly Texture2D wallTop = Resources.Load<Texture2D>(Folder + "WallTop");
    private readonly Texture2D wallFace = Resources.Load<Texture2D>(Folder + "WallFace");

    private readonly Material material;

    // Uno por textura y alto, en píxeles
    private readonly Dictionary<(Texture2D, int), Sprite> sprites = new();

    // Oculta el dibujo de la escena y aprovecha su material, que recibe la luz de la sala
    public RoomArt(Transform scenery)
    {
        SpriteRenderer old = scenery.GetComponentInChildren<SpriteRenderer>();
        material = old.sharedMaterial;
        old.enabled = false;
    }

    // =========================
    // SALA
    // =========================

    // El suelo ocupa justo lo que se puede pisar, y las paredes van por fuera
    public void DrawRoom(Transform parent, Bounds area)
    {
        Rect room = new Rect(area.min, area.size);
        float faceTop = room.yMax + FaceHeight;

        DrawBox(parent, room.center, Vector2.one * OutsideSize, OutsideColor, OutsideOrder);
        DrawTiles(parent, floor, room, FloorOrder);
        DrawTiles(parent, wallFace, new Rect(room.xMin, room.yMax, room.width, FaceHeight), FloorOrder);

        float outerWidth = room.width + (TopWidth * 2f);
        float sideHeight = faceTop - room.yMin;
        DrawTiles(parent, wallTop, new Rect(room.xMin - TopWidth, faceTop, outerWidth, TopWidth), FloorOrder);
        DrawTiles(parent, wallTop, new Rect(room.xMin - TopWidth, room.yMin - TopWidth, outerWidth, TopWidth), FloorOrder);
        DrawTiles(parent, wallTop, new Rect(room.xMin - TopWidth, room.yMin, TopWidth, sideHeight), FloorOrder);
        DrawTiles(parent, wallTop, new Rect(room.xMax, room.yMin, TopWidth, sideHeight), FloorOrder);

        // El jugador entra por el centro de abajo: allí solo hay una antorcha a cada lado
        DrawTorches(parent, room, Vector2.up, TopTorchDepth, TopTorches);
        DrawTorches(parent, room, Vector2.left, EdgeTorchDepth, SideTorches);
        DrawTorches(parent, room, Vector2.right, EdgeTorchDepth, SideTorches);
        DrawTorches(parent, room, Vector2.down, EdgeTorchDepth, EntranceTorches);
    }

    /*
     * Reparte antorchas por una pared, por parejas desde su centro. wall es hacia dónde está la
     * pared: con (0, 1), la de arriba. Así las cuatro usan el mismo código.
     */
    private static void DrawTorches(Transform parent, Rect room, Vector2 wall, float depth, float[] sides)
    {
        Vector2 half = room.size / 2f;
        Vector2 center = room.center + Vector2.Scale(wall, half + (Vector2.one * depth));

        // A lo largo de la pared: el eje que wall no usa
        Vector2 along = new Vector2(Mathf.Abs(wall.y), Mathf.Abs(wall.x));
        float halfLength = Vector2.Dot(along, half);

        foreach (float side in sides)
        {
            // En una pared corta, las de los extremos no caben
            if (side > halfLength - TorchMargin)
                break;

            Torch.Create(parent, center - (along * side), TorchOrder, GlowOrder);
            Torch.Create(parent, center + (along * side), TorchOrder, GlowOrder);
        }
    }

    // =========================
    // MUROS DE DENTRO
    // =========================

    /*
     * Todo cabe dentro del rectángulo del muro, que es lo que para al jugador y a las balas: lo que
     * se ve es lo que choca. order es el de la cara. Debajo van la parte de arriba y el contorno,
     * para que dos muros que se tocan parezcan uno solo.
     */
    public void DrawWall(Transform parent, Rect wall, IReadOnlyList<Rect> allWalls, int order)
    {
        DrawBox(parent, wall.center, wall.size + (Vector2.one * (Pixel * 2f)), OutlineColor, order - 2);
        DrawTiles(parent, wallTop, wall, order - 1);

        // En píxeles enteros, para no cortar uno por la mitad
        float height = Mathf.Min(wall.height * FacePart, MaxInnerFace);
        height = Mathf.Max(1, Mathf.RoundToInt(height / Pixel)) * Pixel;

        foreach (Vector2 part in GetOpenBottom(wall, allWalls))
            DrawTiles(parent, wallFace, new Rect(part.x, wall.yMin, part.y - part.x, height), order);
    }

    /*
     * Los tramos del borde de abajo que no tapa otro muro, cada uno de x a y. Empieza con el borde
     * entero, y cada muro pegado por debajo le quita su parte: puede dejar un trozo a cada lado.
     */
    private static List<Vector2> GetOpenBottom(Rect wall, IReadOnlyList<Rect> allWalls)
    {
        List<Vector2> open = new() { new Vector2(wall.xMin, wall.xMax) };

        foreach (Rect other in allWalls)
        {
            bool isBelow = other.yMin < wall.yMin - TouchGap && other.yMax > wall.yMin - TouchGap;

            if (!isBelow)
                continue;

            List<Vector2> left = new();

            foreach (Vector2 part in open)
            {
                AddPart(left, part.x, Mathf.Min(part.y, other.xMin));
                AddPart(left, Mathf.Max(part.x, other.xMax), part.y);
            }

            open = left;
        }

        return open;
    }

    private static void AddPart(List<Vector2> parts, float from, float to)
    {
        if (to - from > TouchGap)
            parts.Add(new Vector2(from, to));
    }

    // =========================
    // PIEZAS
    // =========================

    // Repite una textura dentro de un rectángulo. Si es más bajo que ella, usa solo su parte de arriba
    private void DrawTiles(Transform parent, Texture2D texture, Rect rect, int order)
    {
        int height = Mathf.Min(texture.height, Mathf.RoundToInt(rect.height / Pixel));
        SpriteRenderer visual = new GameObject("Art").AddComponent<SpriteRenderer>();
        visual.transform.SetParent(parent, false);
        visual.transform.position = rect.center;
        visual.sprite = GetSprite(texture, height);
        visual.sharedMaterial = material;
        visual.drawMode = SpriteDrawMode.Tiled;
        visual.size = rect.size;
        visual.sortingOrder = order;
    }

    private static void DrawBox(Transform parent, Vector2 center, Vector2 size, Color color, int order)
    {
        SpriteRenderer visual = AttackVisuals.CreateBox(parent);
        AttackVisuals.Place(visual, center, size, 0f);
        visual.color = color;
        visual.sortingOrder = order;
    }

    // Repetir un sprite necesita FullRect: con la forma ajustada, Unity avisa de que quedan huecos
    private Sprite GetSprite(Texture2D texture, int height)
    {
        if (sprites.TryGetValue((texture, height), out Sprite sprite))
            return sprite;

        Rect rect = new Rect(0f, texture.height - height, texture.width, height);
        sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), SOCharacterArt.PixelsPerUnit, 0, SpriteMeshType.FullRect);
        sprites[(texture, height)] = sprite;
        return sprite;
    }
}
