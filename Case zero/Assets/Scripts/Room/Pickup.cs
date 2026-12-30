using TMPro;
using UnityEngine;

/*
 * Pickup
 *
 * Algo en el suelo que el jugador recoge al tocarlo, con su cantidad debajo. Aquí está
 * lo común; cada tipo hereda de esta clase y dice en Collect qué da.
 */
public abstract class Pickup : MonoBehaviour
{
    // Se ve un momento antes de poder recogerlo, aunque caiga junto al jugador
    private const float PickupDelay = 0.3f;
    private const int LabelOrder = 61;

    // Separación con las paredes: el jugador no podría coger lo que cae fuera
    private const float WallMargin = 1f;

    private static readonly Vector2 TouchSize = new Vector2(1.4f, 1.4f);

    public int Amount { get; private set; }

    // Lo que ocupa en el suelo
    public Rect Area => new Rect((Vector2)transform.position - (TouchSize / 2f), TouchSize);

    protected PlayerStats player;

    private Collider2D playerCollider;
    private float age;

    /*
     * Da la cantidad al jugador. Devuelve false si no la puede coger: se queda en el suelo.
     */
    protected abstract bool Collect();

    protected static T Create<T>(Vector2 position, PlayerStats player, int amount) where T : Pickup
    {
        T pickup = new GameObject(typeof(T).Name).AddComponent<T>();
        pickup.transform.position = RoomMap.Current.PushOut(RunManager.Instance.Combat.ClampInside(position, WallMargin), WallMargin);
        pickup.player = player;
        pickup.playerCollider = player.GetComponent<Collider2D>();
        pickup.Amount = amount;
        pickup.CreateLabel();
        return pickup;
    }

    private void CreateLabel()
    {
        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(transform, false);

        // TextMeshPro cambia el Transform por un RectTransform: la posición, después
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        PixelFont.Apply(label);
        label.rectTransform.localPosition = Vector3.down * 0.9f;
        label.rectTransform.sizeDelta = new Vector2(4f, 1f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 5f;
        label.sortingOrder = LabelOrder;
        label.text = $"+{Amount}";
    }

    /*
     * Compara rectángulos, como RoomDoor: no hace falta otro collider en la sala.
     */
    private void Update()
    {
        age += Time.deltaTime;

        if (age < PickupDelay || player == null || !playerCollider.enabled)
            return;

        Bounds touch = new Bounds(transform.position, new Vector3(TouchSize.x, TouchSize.y, 100f));

        if (touch.Intersects(playerCollider.bounds) && Collect())
            Destroy(gameObject);
    }
}
