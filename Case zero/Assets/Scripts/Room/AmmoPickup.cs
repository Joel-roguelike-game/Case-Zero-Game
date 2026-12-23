using TMPro;
using UnityEngine;

/*
 * AmmoPickup
 *
 * Munición en el suelo, con su cantidad debajo. El jugador la recoge al tocarla. Con la
 * munición llena se queda donde está, para poder volver a por ella.
 */
public class AmmoPickup : MonoBehaviour
{
    // Se ve un momento antes de poder recogerla, aunque caiga junto al jugador
    private const float PickupDelay = 0.3f;
    private const int LabelOrder = 61;

    private static readonly Vector2 TouchSize = new Vector2(1.4f, 1.4f);

    private PlayerStats player;
    private Collider2D playerCollider;
    private int amount;
    private float age;

    public static AmmoPickup Create(Vector2 position, PlayerStats player, int amount)
    {
        AmmoPickup pickup = new GameObject("AmmoPickup").AddComponent<AmmoPickup>();
        pickup.transform.position = position;
        pickup.player = player;
        pickup.playerCollider = player.GetComponent<Collider2D>();
        pickup.amount = amount;
        AmmoVisuals.CreateBullet(pickup.transform).transform.localScale = Vector3.one * 1.6f;
        pickup.CreateLabel();
        return pickup;
    }

    private void CreateLabel()
    {
        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(transform, false);

        // TextMeshPro cambia el Transform por un RectTransform: la posición, después
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        label.rectTransform.localPosition = Vector3.down * 0.9f;
        label.rectTransform.sizeDelta = new Vector2(4f, 1f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 5f;
        label.sortingOrder = LabelOrder;
        label.text = $"+{amount}";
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

        if (!touch.Intersects(playerCollider.bounds))
            return;

        int before = player.currentAmmo;

        if (!player.GainAmmo(amount))
            return;

        CombatDebug.AmmoPicked(player, before, amount);
        Destroy(gameObject);
    }
}
