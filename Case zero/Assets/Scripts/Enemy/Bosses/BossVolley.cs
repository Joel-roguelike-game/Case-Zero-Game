using System.Collections.Generic;
using UnityEngine;

/*
 * BossVolley
 *
 * Grupo de cuchillas de un jefe. Aparecen quietas, y Launch las lanza todas a la vez.
 * - Dañan desde que aparecen.
 * - Cada una desaparece al recorrer su distancia, al salir de la sala, al hacer daño o
 *   con un parry.
 * - Todo el grupo cuenta como un solo ataque para el parry.
 */
public class BossVolley : MonoBehaviour
{
    private static readonly Color BladeColor = new Color(1f, 0.25f, 0.2f);

    private class Blade
    {
        public SpriteRenderer visual;
        public Vector2 position;
        public Vector2 direction;
        public float distance;
    }

    public bool Launched { get; private set; }

    private readonly List<Blade> blades = new();
    private EnemyCombat source;
    private Bounds room;
    private Vector2 size;
    private float damage;
    private float speed;

    // size.x es el largo de cada cuchilla, y size.y, su ancho
    public static BossVolley Create(EnemyCombat source, float damage, Vector2 size, float speed)
    {
        BossVolley volley = new GameObject("BossVolley").AddComponent<BossVolley>();
        volley.source = source;
        volley.damage = damage;
        volley.size = size;
        volley.speed = speed;
        volley.room = RunManager.Instance.Combat.area.bounds;
        return volley;
    }

    // Al morir el jefe o empezar otra sala
    public static void Clear()
    {
        foreach (BossVolley volley in FindObjectsByType<BossVolley>(FindObjectsSortMode.None))
            Destroy(volley.gameObject);
    }

    // position es el centro de la cuchilla. Sin distance, llega hasta el borde de la sala
    public void Add(Vector2 position, Vector2 direction, float distance = float.PositiveInfinity)
    {
        SpriteRenderer visual = AttackVisuals.CreateBox(transform);
        visual.color = BladeColor;
        blades.Add(new Blade { visual = visual, distance = distance });
        Aim(blades.Count - 1, position, direction);
    }

    // El jugador puede haber roto alguna: entonces hay menos de las que se crearon
    public void Aim(int index, Vector2 position, Vector2 direction)
    {
        if (index >= blades.Count)
            return;

        blades[index].position = position;
        blades[index].direction = direction;
        Draw(blades[index]);
    }

    public void Launch()
    {
        Launched = true;
    }

    private void Update()
    {
        for (int i = blades.Count - 1; i >= 0; i--)
        {
            Blade blade = blades[i];

            if (Launched)
                Move(blade);

            if (blade.distance > 0f && !HitsPlayer(blade))
                continue;

            Destroy(blade.visual.gameObject);
            blades.RemoveAt(i);
        }

        if (blades.Count == 0)
            Destroy(gameObject);
    }

    private void Move(Blade blade)
    {
        float step = Mathf.Min(speed * Time.deltaTime, blade.distance);
        blade.position += blade.direction * step;
        blade.distance -= step;
        Draw(blade);

        // Junto a una pared puede aparecer fuera: solo se quita si además se aleja
        bool outside = !room.Contains(new Vector3(blade.position.x, blade.position.y, room.center.z));
        bool goingAway = Vector2.Dot(blade.direction, blade.position - (Vector2)room.center) > 0f;

        if (float.IsInfinity(blade.distance) && outside && goingAway)
            blade.distance = 0f;
    }

    // Con el dash u otra invulnerabilidad el jugador la atraviesa, y la cuchilla sigue
    private bool HitsPlayer(Blade blade)
    {
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(blade.position, size, GetAngle(blade)))
        {
            if (!hit.CompareTag("Player"))
                continue;

            PlayerHealth health = hit.GetComponent<PlayerHealth>();
            bool parried = health.IsParrying;
            return health.TakeDamage(damage, source, this) || parried;
        }

        return false;
    }

    private void Draw(Blade blade)
    {
        AttackVisuals.Place(blade.visual, blade.position, size, GetAngle(blade));
    }

    private static float GetAngle(Blade blade)
    {
        return Mathf.Atan2(blade.direction.y, blade.direction.x) * Mathf.Rad2Deg;
    }
}
