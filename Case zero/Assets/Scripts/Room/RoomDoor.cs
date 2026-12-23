using System;
using TMPro;
using UnityEngine;

/*
 * RoomDoor
 *
 * Puerta de la pared superior. Muestra a qué sala lleva y avisa cuando el jugador la toca.
 */
public class RoomDoor : MonoBehaviour
{
    private const float AppearTime = 0.4f;
    private const float LabelOffset = 1.7f;
    private const int LabelOrder = 86;

    private static readonly Vector2 Size = new Vector2(3f, 2.4f);

    public SORoomWaves Room { get; private set; }

    private Collider2D player;
    private Action<RoomDoor> onEnter;
    private SpriteRenderer visual;
    private TextMeshPro label;
    private float age;

    // Si aparece encima del jugador, espera a que salga: así no elige sin querer
    private bool armed;

    public static RoomDoor Create(SORoomWaves room, Vector2 position, Collider2D player, Action<RoomDoor> onEnter)
    {
        RoomDoor door = new GameObject("Door " + room.roomName).AddComponent<RoomDoor>();
        door.transform.position = position;
        door.Room = room;
        door.player = player;
        door.onEnter = onEnter;
        door.Build();
        return door;
    }

    private void Build()
    {
        visual = AttackVisuals.CreateBox(transform);
        AttackVisuals.Place(visual, transform.position, Size, 0f);
        visual.color = Room.doorColor;

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(transform, false);

        // TextMeshPro cambia el Transform por un RectTransform: la posición, después
        label = labelObject.AddComponent<TextMeshPro>();
        label.rectTransform.localPosition = Vector3.down * LabelOffset;
        label.rectTransform.sizeDelta = new Vector2(8f, 1f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 6f;
        label.sortingOrder = LabelOrder;
        label.text = Room.roomName;

        SetAlpha(0f);
    }

    /*
     * Compara rectángulos en lugar de usar un collider: un collider más en la sala
     * podría interferir con los proyectiles o con apuntar a un enemigo.
     */
    private void Update()
    {
        age += Time.deltaTime;
        SetAlpha(Mathf.Clamp01(age / AppearTime));

        Bounds door = new Bounds(transform.position, new Vector3(Size.x, Size.y, 100f));
        bool touching = player.enabled && door.Intersects(player.bounds);

        if (!touching)
            armed = true;
        else if (armed)
            onEnter(this);
    }

    private void SetAlpha(float alpha)
    {
        AttackVisuals.SetAlpha(visual, alpha);
        label.alpha = alpha;
    }
}
