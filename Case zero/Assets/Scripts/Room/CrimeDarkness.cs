using System.Collections.Generic;
using UnityEngine;

/*
 * CrimeDarkness
 *
 * La oscuridad de la escena del crimen. Solo se ve bien a LightRadius o menos del jugador:
 * - El suelo se oscurece con un dibujo que lo sigue, con un agujero en el centro. Va justo encima
 *   del suelo: muros, cajas, objetos y puertas se dibujan después y se siguen viendo.
 * - Los enemigos de fuera no se dibujan, ni sus barras. Siguen ahí, y sus proyectiles sí se ven.
 *
 * La crea SORoomCrimeScene, y se quita sola al completar la sala o al salir de ella.
 */
public class CrimeDarkness : MonoBehaviour
{
    public const float LightRadius = 8f;

    // El suelo está en 0. Los charcos y las balas, en 50
    private const int Order = 1;
    private const float Darkness = 0.92f;

    // Lo que tarda en oscurecerse, justo antes del límite
    private const float SoftEdge = 1f;

    // Lado del dibujo. El doble de la sala más larga: la cubre desde cualquier punto
    private const float CoverSize = 160f;
    private const int Pixels = 1024;

    private static CrimeDarkness current;
    private static Sprite holeSprite;

    private readonly List<Renderer> renderers = new();
    private RoomCombat room;
    private SORoom scene;
    private Transform player;
    private GameObject floorMask;

    public static void Create(RoomCombat room)
    {
        // Al repetir la sala desde el menú de pruebas puede quedar la anterior
        if (current != null)
            current.Remove();

        current = new GameObject("CrimeDarkness").AddComponent<CrimeDarkness>();
        current.room = room;
        current.scene = room.room;
        current.player = GameObject.FindGameObjectWithTag("Player").transform;
        current.CreateVisuals();
    }

    private void CreateVisuals()
    {
        if (holeSprite == null)
            holeSprite = CreateHoleSprite();

        Bounds area = room.area.bounds;
        SpriteRenderer cover = AttackVisuals.Create("Cover", transform, holeSprite, Order);
        cover.color = new Color(0f, 0f, 0f, Darkness);
        cover.transform.localScale = Vector3.one * CoverSize;

        // Solo se dibuja dentro de la máscara, que es el suelo: los bordes del mapa quedan fuera
        cover.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

        SpriteRenderer box = AttackVisuals.CreateBox(room.transform);
        SpriteMask mask = new GameObject("Floor").AddComponent<SpriteMask>();
        mask.sprite = box.sprite;
        mask.transform.position = area.center;
        mask.transform.localScale = new Vector3(area.size.x, area.size.y, 1f);
        Destroy(box.gameObject);

        // Hija de la sala y no de este objeto, que se mueve con el jugador
        mask.transform.SetParent(room.transform, true);
        floorMask = mask.gameObject;
        Follow();
    }

    // Después de que todos se hayan movido
    private void LateUpdate()
    {
        if (room.IsCleared || room.room != scene)
        {
            Remove();
            return;
        }

        Follow();

        foreach (EnemyCombat enemy in EnemyCombat.Alive)
            SetHidden(enemy, !IsLit(enemy.transform));
    }

    private void Follow()
    {
        transform.position = new Vector3(player.position.x, player.position.y, 0f);
    }

    // Se ve si alguna parte de su cuerpo entra en la luz
    private bool IsLit(Transform body)
    {
        return Vector2.Distance(body.position, player.position) - RoomMap.GetHalf(body) <= LightRadius;
    }

    /*
     * forceRenderingOff es aparte de enabled: los scripts del enemigo siguen encendiendo y apagando
     * sus dibujos sin enterarse. Se buscan cada vez porque las barras se crean con el primer golpe.
     */
    private void SetHidden(EnemyCombat enemy, bool isHidden)
    {
        enemy.GetComponentsInChildren(true, renderers);

        foreach (Renderer visual in renderers)
            visual.forceRenderingOff = isHidden;
    }

    private void Remove()
    {
        foreach (EnemyCombat enemy in EnemyCombat.Alive)
            SetHidden(enemy, false);

        current = null;
        Destroy(floorMask);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    // Blanco, con un círculo transparente en el centro que mide LightRadius al escalarlo
    private static Sprite CreateHoleSprite()
    {
        Texture2D texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] colors = new Color32[Pixels * Pixels];

        for (int i = 0; i < colors.Length; i++)
        {
            Vector2 point = new Vector2((i % Pixels) + 0.5f, (i / Pixels) + 0.5f) / Pixels - (Vector2.one * 0.5f);
            float part = Mathf.InverseLerp(LightRadius - SoftEdge, LightRadius, point.magnitude * CoverSize);
            colors[i] = new Color32(255, 255, 255, (byte)(part * 255f));
        }

        texture.SetPixels32(colors);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, Pixels, Pixels), Vector2.one * 0.5f, Pixels, 0, SpriteMeshType.FullRect);
    }
}
