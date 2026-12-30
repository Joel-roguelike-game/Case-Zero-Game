using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/*
 * Interactable
 *
 * Algo de la sala con lo que el jugador interactúa pulsando una tecla (Espacio) cuando está cerca:
 * puertas, vendedor, cambio de personaje... Aquí está lo común: el dibujo provisional,
 * el texto y detectar al jugador. Cada tipo hereda de esta clase y dice en Interact qué
 * hace. Con varios al alcance, solo responde el más cercano.
 */
public abstract class Interactable : MonoBehaviour
{
    private const float AppearTime = 0.4f;
    private const float MessageTime = 1.5f;
    private const int LabelOrder = 86;

    // Distancia desde el borde a la que ya se puede usar, sin tener que tocarlo
    private const float Reach = 1f;

    private static readonly List<Interactable> all = new();

    // Los que hay ahora en la sala
    public static IReadOnlyList<Interactable> All => all;

    // Lo que ocupa en el suelo
    public Rect Area => new Rect((Vector2)transform.position - (size / 2f), size);

    protected PlayerStats player;

    private PlayerInputController input;
    private Collider2D playerCollider;
    private SpriteRenderer visual;
    private TextMeshPro label;
    private Vector2 size;
    private Func<string> getText;
    private string farText;
    private string nearText;
    private int textVersion = -1;
    private string message;
    private float messageUntil = -1f;
    private float age;

    protected abstract void Interact();

    // false si ya no sirve para nada, como un maletín abierto
    protected virtual bool CanInteract => true;

    private void OnEnable()
    {
        all.Add(this);
    }

    private void OnDisable()
    {
        all.Remove(this);
    }

    protected static T Create<T>(Vector2 position, Vector2 size, Color color, Func<string> getText) where T : Interactable
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        T item = new GameObject(typeof(T).Name).AddComponent<T>();
        item.transform.position = position;
        item.player = playerObject.GetComponent<PlayerStats>();
        item.input = playerObject.GetComponent<PlayerInputController>();
        item.playerCollider = playerObject.GetComponent<Collider2D>();
        item.size = size;
        item.getText = getText;
        item.Build(color);
        return item;
    }

    private void Build(Color color)
    {
        visual = AttackVisuals.CreateBox(transform);
        AttackVisuals.Place(visual, transform.position, size, 0f);
        visual.color = color;

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(transform, false);

        // TextMeshPro cambia el Transform por un RectTransform: la posición, después
        label = labelObject.AddComponent<TextMeshPro>();
        PixelFont.Apply(label);
        label.rectTransform.sizeDelta = new Vector2(10f, 2f);
        label.rectTransform.localPosition = Vector3.down * ((size.y / 2f) + 1.2f);
        label.alignment = TextAlignmentOptions.Top;
        label.fontSize = 6f;
        label.sortingOrder = LabelOrder;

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

        RefreshText();
        bool near = IsReachable && !all.Exists(IsCloser);

        if (Time.time < messageUntil)
            label.text = message;
        else
            label.text = near ? nearText : farText;

        // La tecla no responde con los controles bloqueados, como en los menús
        if (near && input.InteractPressed)
            Interact();
    }

    private bool IsReachable
    {
        get
        {
            Bounds area = new Bounds(transform.position, new Vector3(size.x + (Reach * 2f), size.y + (Reach * 2f), 100f));
            return CanInteract && playerCollider.enabled && area.Intersects(playerCollider.bounds);
        }
    }

    // Del jugador al centro
    private float Distance => Vector2.Distance(transform.position, playerCollider.transform.position);

    private bool IsCloser(Interactable other)
    {
        return other != this && other.IsReachable && other.Distance < Distance;
    }

    // El jugador puede cambiar la tecla y el idioma en plena partida, desde la pausa
    private void RefreshText()
    {
        if (textVersion == ControlBindings.Version)
            return;

        textVersion = ControlBindings.Version;
        farText = getText();
        nearText = $"{farText}\n<size=70%>[{ControlBindings.GetKeyName(GameControl.Interact)}]</size>";
    }

    // Cambia el texto un momento, para responder al jugador
    protected void ShowMessage(string text)
    {
        message = text;
        messageUntil = Time.time + MessageTime;
    }

    protected void SetLook(Func<string> newText, Color color)
    {
        getText = newText;
        textVersion = -1;
        visual.color = color;
    }

    // Cambia el rectángulo provisional por un dibujo de verdad. Lo que ocupa y su texto no cambian
    protected void SetArt(SpriteRenderer art)
    {
        Destroy(visual.gameObject);
        visual = art;
        SetAlpha(0f);
    }

    private void SetAlpha(float alpha)
    {
        AttackVisuals.SetAlpha(visual, alpha);
        label.alpha = alpha;
    }
}
