using UnityEngine;

/*
 * CameraFollow
 *
 * Sigue al jugador por la sala y adapta el zoom a la forma de la ventana:
 * - En referenceAspect (16:9) usa el tamaño configurado en la cámara.
 * - En ventanas más anchas mantiene la altura; en más estrechas, el ancho.
 * - Si la vista no cabe en la sala, acerca el zoom para no enseñar el exterior.
 */
public class CameraFollow : MonoBehaviour
{
    public Transform target; // Player
    public Vector3 offset = new Vector3(0, 0, -10);

    [Header("Sala Bounds")]
    public BoxCollider2D roomCollider;
    [Header("Padding de la cámara")]
    [SerializeField] public Vector2 camPadding = new Vector2(1f, 1f);

    [Header("Adaptación a la pantalla")]
    [Tooltip("Proporción para la que está pensado el tamaño de la cámara.")]
    public float referenceAspect = 16f / 9f;

    private Camera cam;
    private float referenceSize;
    private float halfHeight;
    private float halfWidth;
    private Vector2 minBounds;
    private Vector2 maxBounds;

    /*Inicializa la camara y asigna sus limites de movimiento */
    private void Awake()
    {
        cam = GetComponent<Camera>();
        referenceSize = cam.orthographicSize;

        if (roomCollider != null)
        {
            // Zona visible: la sala más el padding
            minBounds = (Vector2)roomCollider.bounds.min - camPadding;
            maxBounds = (Vector2)roomCollider.bounds.max + camPadding;
        }
        else
        {
            Debug.LogWarning("No hay collider de sala asignado a CameraFollow");
        }
    }

    /*
     * Ajusta el zoom a la proporción actual de la ventana.
     * Se calcula en cada frame porque la ventana puede cambiar en cualquier momento.
     */
    private void FitToScreen()
    {
        float aspect = cam.aspect;
        halfHeight = referenceSize;

        // Ventana más estrecha que la de referencia: se conserva el ancho visible
        if (aspect < referenceAspect)
            halfHeight = referenceSize * referenceAspect / aspect;

        if (roomCollider != null)
        {
            Vector2 maxHalfView = (maxBounds - minBounds) / 2f;
            halfHeight = Mathf.Min(halfHeight, maxHalfView.y, maxHalfView.x / aspect);
        }

        halfWidth = halfHeight * aspect;
        cam.orthographicSize = halfHeight;
    }

    /*Actualiza la posicion */
    private void LateUpdate()
    {
        FitToScreen();

        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;

        // Clamp para que la cámara no vea más allá de la sala
        float clampedX = Mathf.Clamp(desiredPosition.x, minBounds.x + halfWidth, maxBounds.x - halfWidth);
        float clampedY = Mathf.Clamp(desiredPosition.y, minBounds.y + halfHeight, maxBounds.y - halfHeight);

        transform.position = new Vector3(clampedX, clampedY, desiredPosition.z);
    }
}