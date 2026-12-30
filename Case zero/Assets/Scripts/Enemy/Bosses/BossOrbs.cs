using System.Collections.Generic;
using UnityEngine;

/*
 * BossOrbs
 *
 * Orbes que dispara un jefe, en línea recta y hasta el borde de la sala. Puede haber más de cien a
 * la vez, así que un solo script los mueve todos, compara distancias en lugar de preguntar a la
 * física por cada uno, y vuelve a usar los dibujos de los que ya no están.
 * Todos cuentan como un solo ataque para el parry, que rompe los que lo tocan.
 */
public class BossOrbs : MonoBehaviour
{
    private static readonly Color OrbColor = new Color(1f, 0.3f, 0.35f);

    private class Orb
    {
        public SpriteRenderer visual;
        public Vector2 position;
        public Vector2 direction;
    }

    public int Count => orbs.Count;

    private readonly List<Orb> orbs = new();
    private readonly Stack<Orb> unused = new();
    private EnemyCombat source;
    private Collider2D player;
    private Bounds room;
    private float damage;
    private float radius;
    private float speed;
    private bool finished;

    public static BossOrbs Create(EnemyCombat source, float damage, float radius, float speed)
    {
        BossOrbs group = new GameObject("BossOrbs").AddComponent<BossOrbs>();
        group.source = source;
        group.damage = damage;
        group.radius = radius;
        group.speed = speed * (1f + DangerInfo.Current.projectileSpeed);
        group.room = RunManager.Instance.Combat.area.bounds;
        group.player = GameObject.FindGameObjectWithTag("Player").GetComponent<Collider2D>();
        return group;
    }

    public static void Clear()
    {
        foreach (BossOrbs group in FindObjectsByType<BossOrbs>(FindObjectsSortMode.None))
            Destroy(group.gameObject);
    }

    // age: segundos que hace que debió salir. Aparece ya avanzado, y así la fila no tiene huecos
    public void Fire(Vector2 position, Vector2 direction, float age)
    {
        Orb orb = unused.Count > 0 ? unused.Pop() : new Orb { visual = CreateVisual() };
        orb.position = position + (direction * (speed * age));
        orb.direction = direction;
        orb.visual.enabled = true;
        orbs.Add(orb);
        Draw(orb);
    }

    // No saldrán más: se destruye cuando no quede ninguno
    public void Finish()
    {
        finished = true;
    }

    private SpriteRenderer CreateVisual()
    {
        SpriteRenderer visual = AttackVisuals.CreateSector(transform, 360f);
        visual.color = OrbColor;
        return visual;
    }

    private void Update()
    {
        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            Orb orb = orbs[i];
            orb.position += orb.direction * (speed * Time.deltaTime);
            Draw(orb);

            if (IsInside(orb.position) && !HitsPlayer(orb))
                continue;

            orb.visual.enabled = false;
            unused.Push(orb);
            orbs.RemoveAt(i);
        }

        if (finished && orbs.Count == 0)
            Destroy(gameObject);
    }

    private bool IsInside(Vector2 point)
    {
        return point.x > room.min.x && point.x < room.max.x && point.y > room.min.y && point.y < room.max.y;
    }

    // Con el dash u otra invulnerabilidad el jugador lo atraviesa, y el orbe sigue
    private bool HitsPlayer(Orb orb)
    {
        // El collider del jugador se desactiva al morir
        if (!player.enabled)
            return false;

        Bounds body = player.bounds;
        Vector2 nearest = body.ClosestPoint(new Vector3(orb.position.x, orb.position.y, body.center.z));

        if ((nearest - orb.position).sqrMagnitude > radius * radius)
            return false;

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        bool parried = health.IsParrying;
        return health.TakeDamage(damage, source, this) || parried;
    }

    private void Draw(Orb orb)
    {
        AttackVisuals.Place(orb.visual, orb.position, Vector2.one * (radius * 2f), 0f);
    }
}
