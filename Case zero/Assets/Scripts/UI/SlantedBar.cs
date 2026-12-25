using UnityEngine;
using UnityEngine.UI;

/*
 * SlantedBar
 *
 * Barra de interfaz con los lados inclinados o en punta. Unity solo trae rectángulos: esta
 * dibuja sus propios triángulos.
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

    // Una fila de dos vértices por altura, unida a la anterior con dos triángulos
    private void DrawFill(VertexHelper mesh)
    {
        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2 left = GetLeft(i);
            mesh.AddVert(left, color, Vector4.zero);
            mesh.AddVert(left + (Vector2.right * (Length * ratio)), color, Vector4.zero);

            if (i > 0)
                AddQuad(mesh, (i - 1) * 2, ((i - 1) * 2) + 1, (i * 2) + 1, i * 2);
        }
    }

    /*
     * Recorre el contorno en el sentido del reloj. Cada esquina tiene un vértice en su
     * sitio y otro hacia fuera.
     */
    private void DrawBorder(VertexHelper mesh)
    {
        int count = offsets.Length * 2;

        for (int i = 0; i < count; i++)
        {
            Vector2 corner = GetCorner(i);
            mesh.AddVert(corner, color, Vector4.zero);
            mesh.AddVert(corner + GetOutward(i, count), color, Vector4.zero);

            int next = (i + 1) % count;
            AddQuad(mesh, i * 2, (i * 2) + 1, (next * 2) + 1, next * 2);
        }
    }

    /*
     * Hacia dónde sale el reborde en una esquina: entre las perpendiculares de sus dos
     * lados. En las puntas sale más, para que el grosor se vea igual en los lados.
     */
    private Vector2 GetOutward(int index, int count)
    {
        Vector2 corner = GetCorner(index);
        Vector2 before = Outside(corner - GetCorner((index + count - 1) % count));
        Vector2 after = Outside(GetCorner((index + 1) % count) - corner);
        return (before + after) * (border / (1f + Vector2.Dot(before, after)));
    }

    // Perpendicular a un lado, hacia fuera
    private static Vector2 Outside(Vector2 side)
    {
        return new Vector2(-side.y, side.x).normalized;
    }

    // Primero el lado izquierdo, subiendo, y después el derecho, bajando
    private Vector2 GetCorner(int index)
    {
        if (index < offsets.Length)
            return GetLeft(index);

        return GetLeft((offsets.Length * 2) - 1 - index) + (Vector2.right * Length);
    }

    private Vector2 GetLeft(int row)
    {
        Rect rect = rectTransform.rect;
        float height = (float)row / (offsets.Length - 1);
        return new Vector2(rect.xMin + offsets[row], Mathf.Lerp(rect.yMin, rect.yMax, height));
    }

    private float Length => rectTransform.rect.width - Mathf.Max(offsets);

    private static void AddQuad(VertexHelper mesh, int a, int b, int c, int d)
    {
        mesh.AddTriangle(a, b, c);
        mesh.AddTriangle(a, c, d);
    }
}
