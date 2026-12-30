using System.Collections.Generic;
using UnityEngine;

/*
 * SOCharacterArt
 *
 * El dibujo de un personaje o un enemigo: una sola imagen con todas sus animaciones. Cada fila es
 * una acción y cada columna, un dibujo, mirando siempre a la derecha. Las filas están en
 * CharacterAnimator, PlayerAnimator y EnemyAnimator.
 *
 * Para cambiar el arte basta con poner otra imagen y ajustar estos valores: ningún script conoce el
 * tamaño de los dibujos.
 */
[CreateAssetMenu(fileName = "Art_", menuName = "Art/Character")]
public class SOCharacterArt : ScriptableObject
{
    // Píxeles del dibujo en una unidad del mundo. A 1080p, cada uno ocupa 3 de la pantalla
    public const float PixelsPerUnit = 18f;

    public Texture2D sheet;
    [Tooltip("Ancho y alto de cada dibujo, en píxeles.")]
    public Vector2Int frameSize = new Vector2Int(48, 36);
    [Tooltip("Píxeles desde abajo del dibujo hasta el centro de su collider.")]
    public float centerHeight = 11f;
    [Tooltip("Cuántos dibujos tiene cada fila, de arriba abajo.")]
    public int[] frameCounts;

    // Un sprite por dibujo, según la escala de quien lo usa
    private readonly Dictionary<(int row, int frame, float scale), Sprite> sprites = new();

    /*
     * Recorta un dibujo de la imagen. Dividir entre la escala deja los píxeles del mismo tamaño en
     * un enemigo grande y en uno pequeño.
     */
    public Sprite GetFrame(int row, int frame, float scale)
    {
        // Los sprites se destruyen al salir de Play, pero el asset sigue en memoria con sus claves
        if (sprites.TryGetValue((row, frame, scale), out Sprite sprite) && sprite != null)
            return sprite;

        // Las texturas se miden desde abajo, y las filas se cuentan desde arriba
        Rect rect = new Rect(frame * frameSize.x, sheet.height - ((row + 1) * frameSize.y), frameSize.x, frameSize.y);
        Vector2 pivot = new Vector2(0.5f, centerHeight / frameSize.y);
        sprite = Sprite.Create(sheet, rect, pivot, PixelsPerUnit * scale, 0, SpriteMeshType.FullRect);
        sprites[(row, frame, scale)] = sprite;
        return sprite;
    }
}
