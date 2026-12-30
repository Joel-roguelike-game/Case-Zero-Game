using System.Collections.Generic;
using UnityEngine;

/*
 * BossAntlers
 *
 * Agujas de las astas de un jefe. Rebotan en las paredes y en los muros hasta que se acaba su
 * tiempo, y siguen aunque se interrumpa el ataque. Tocarlas daña, y no se gastan: solo un parry
 * las rompe. Todas cuentan como un solo ataque para el parry.
 */
public class BossAntlers : MonoBehaviour
{
    private static readonly Color AntlerColor = new Color(1f, 0.25f, 0.2f);

    // Segundos que tardan en apagarse al final
    private const float FadeTime = 0.3f;

    private class Antler
    {
        public SpriteRenderer visual;
        public Vector2 position;
        public Vector2 direction;
    }

    public bool Launched => Time.time >= launchAt;
    public int Count => antlers.Count;

    private readonly List<Antler> antlers = new();
    private EnemyCombat source;
    private Collider2D player;
    private Vector2 size;
    private float damage;
    private float speed;
    private float launchAt;
    private float endsAt;

    // size.x es el largo de cada una, y size.y, su ancho. charge es lo que esperan quietas
    public static BossAntlers Create(EnemyCombat source, float damage, Vector2 size, float speed, float charge, float seconds)
    {
        BossAntlers group = new GameObject("BossAntlers").AddComponent<BossAntlers>();
        group.source = source;
        group.damage = damage;
        group.size = size;
        group.speed = speed * (1f + DangerInfo.Current.projectileSpeed);
        group.launchAt = Time.time + charge;
        group.endsAt = group.launchAt + seconds;
        group.player = GameObject.FindGameObjectWithTag("Player").GetComponent<Collider2D>();
        return group;
    }

    public static bool AnyLeft => FindFirstObjectByType<BossAntlers>() != null;

    public static void Clear()
    {
        foreach (BossAntlers group in FindObjectsByType<BossAntlers>(FindObjectsSortMode.None))
            Destroy(group.gameObject);
    }

    // Para las pruebas
    public Vector2 GetPosition(int index) => antlers[index].position;

    /*
     * Sale a distance del centro del jefe. Si allí hay un muro o se sale de la sala, sale del centro.
     */
    public void Add(Vector2 center, Vector2 direction, float distance)
    {
        Vector2 position = center + (direction * distance);
        bool isFree = RunManager.Instance.Combat.ClampInside(position, size.y) == position && !RoomMap.Current.Blocks(center, position);
        SpriteRenderer visual = AttackVisuals.CreateBox(transform);
        visual.color = AntlerColor;
        Antler antler = new Antler { visual = visual, position = isFree ? position : center, direction = direction };
        antlers.Add(antler);
        Draw(antler);
    }

    private void Update()
    {
        if (!Launched)
            return;

        if (Time.time >= endsAt)
        {
            Destroy(gameObject);
            return;
        }

        // Hacia atrás: se quitan mientras se recorren
        for (int i = antlers.Count - 1; i >= 0; i--)
        {
            Antler antler = antlers[i];
            RoomMap.Current.Bounce(ref antler.position, ref antler.direction, speed * Time.deltaTime, size.y / 2f);
            Draw(antler);

            if (!HitPlayer(antler))
                continue;

            Destroy(antler.visual.gameObject);
            antlers.RemoveAt(i);
        }

        if (antlers.Count == 0)
            Destroy(gameObject);
    }

    // Devuelve si el jugador la ha parado con un parry. No daña con la parte que asoma tras un muro
    private bool HitPlayer(Antler antler)
    {
        if (!player.enabled || !RoomMap.Current.CanReach(antler.position, player.bounds))
            return false;

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(antler.position, size, GetAngle(antler.direction)))
        {
            if (hit != player)
                continue;

            PlayerHealth health = hit.GetComponent<PlayerHealth>();
            bool parried = health.IsParrying;
            health.TakeDamage(damage, source, this);
            return parried;
        }

        return false;
    }

    private void Draw(Antler antler)
    {
        AttackVisuals.Place(antler.visual, antler.position, size, GetAngle(antler.direction));
        AttackVisuals.SetAlpha(antler.visual, Launched ? Mathf.Clamp01((endsAt - Time.time) / FadeTime) : 0.5f);
    }

    private static float GetAngle(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }
}
