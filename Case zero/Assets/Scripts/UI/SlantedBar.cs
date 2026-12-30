using UnityEngine;
using UnityEngine.UI;

/*
 * SlantedBar
 *
 * Barra de interfaz con los lados inclinados o en punta, en escalera como el resto de la
 * interfaz. Unity solo trae un rectángulo por imagen: esta dibuja uno por fila de píxeles.
 *
 * offsets dice cuánto se desplaza la barra hacia la derecha a cada altura, de abajo arriba
 * y con separaciones iguales:
 * - { 0, 0 }: rectángulo.
 * - { 0, 22 }: inclinada.
 * - { 0, 30, 0 }: en flecha.
 *
 * Todas las alturas miden lo mismo de largo. Por eso la parte rellena conserva la forma, y
 * su superficie es justo la fracción pedida.
 *
 * Sin CanvasRenderer, Unity no dibuja nada y no avisa. Image y los textos ya lo exigen;
 * una forma propia tiene que pedirlo.
 */
[RequireComponent(typeof(CanvasRenderer))]
public class SlantedBar : MaskableGraphic
{
    private float[] offsets = { 0f, 0f };

    // 0: rellena. Más: solo dibuja un reborde de ese grosor, por fuera
    private float border;
    private float ratio = 1f;

    // Parte rellena desde la izquierda, de 0 a 1
    public float Ratio
    {
        get => ratio;
        set
        {
            // Volver a dibujar cuesta: solo si ha cambiado
            if (ratio == value)
                return;

            ratio = value;
            SetVerticesDirty();
        }
    }

    public void SetShape(float[] newOffsets, float newBorder)
    {
        offsets = newOffsets;
        border = newBorder;
        SetVerticesDirty();
    }

    // Unity la llama cuando hay que redibujar
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();

        if (border > 0f)
            DrawBorder(mesh);
        else
            DrawFill(mesh);
    }

    // Un rectángulo por fila de píxeles
    private void DrawFill(VertexHelper mesh)
    {
        for (int row = 0; row < Rows; row++)
            AddBlock(mesh, row, GetLeft(row), GetLeft(row) + (Length * ratio));
    }

    /*
     * El reborde sale un píxel por fuera. En cada fila va desde el borde de la barra hasta donde
     * llegue la fila vecina que más sobresale: así no quedan huecos en los escalones. Encima y
     * debajo, una fila entera.
     */
    private void DrawBorder(VertexHelper mesh)
    {
        int last = Rows - 1;

        for (int row = 0; row <= last; row++)
        {
            float left = GetLeft(row);
            float below = GetLeft(Mathf.Max(row - 1, 0));
            float above = GetLeft(Mathf.Min(row + 1, last));
            AddBlock(mesh, row, Mathf.Min(left - border, below, above), left);
            AddBlock(mesh, row, left + Length, Mathf.Max(left + border, below, above) + Length);
        }

        AddBlock(mesh, -1, GetLeft(0), GetLeft(0) + Length);
        AddBlock(mesh, Rows, GetLeft(last), GetLeft(last) + Length);
    }

    private int Rows => Mathf.Max(1, Mathf.RoundToInt(rectTransform.rect.height / UIBuilder.PixelSize));

    /*
     * Borde izquierdo de una fila, contando desde abajo. Busca su sitio entre dos alturas de
     * offsets y lo redondea a píxeles enteros: de ahí salen los escalones.
     */
    private float GetLeft(int row)
    {
        float place = (row + 0.5f) / Rows * (offsets.Length - 1);
        int index = Mathf.Min((int)place, offsets.Length - 2);
        float offset = Mathf.Lerp(offsets[index], offsets[index + 1], place - index);
        return rectTransform.rect.xMin + (Mathf.Round(offset / UIBuilder.PixelSize) * UIBuilder.PixelSize);
    }

    private float Length => rectTransform.rect.width - Mathf.Max(offsets);

    private void AddBlock(VertexHelper mesh, int row, float left, float right)
    {
        Rect rect = rectTransform.rect;
        float height = rect.height / Rows;
        float bottom = rect.yMin + (height * row);
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(left, bottom), color, Vector4.zero);
        mesh.AddVert(new Vector3(left, bottom + height), color, Vector4.zero);
        mesh.AddVert(new Vector3(right, bottom + height), color, Vector4.zero);
        mesh.AddVert(new Vector3(right, bottom), color, Vector4.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
