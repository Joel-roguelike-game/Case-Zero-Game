using System.Collections.Generic;
using UnityEngine;

/*
 * BossNeedles
 *
 * Agujas de un jefe. Salen tres hacia el jugador, lo atraviesan y llegan hasta el borde. Donde
 * llega la central aparecen otras, en arco hacia dentro de la sala.
 * - No dañan hasta que salen, y cada una golpea una sola vez.
 * - Un parry rompe cualquiera menos la central, que vuelve hacia el jefe: no le hace daño, pasa
 *   de largo y el arco sale del borde que tiene detrás.
 * - Todas cuentan como un solo ataque para el parry.
 */
public class BossNeedles : MonoBehaviour
{
    private static readonly Color NeedleColor = new Color(1f, 0.25f, 0.2f);
    private static readonly Color ArcColor = new Color(1f, 0.55f, 0.15f);
    private static readonly Color ReturnedColor = new Color(0.5f, 0.9f, 1f);

    private class Needle
    {
        public SpriteRenderer visual;
        public Vector2 position;
        public Vector2 direction;
        public float launchAt;
        public bool isCentral;

        // Ya ha golpeado, o la ha devuelto un parry
        public bool harmless;
    }

    public bool Launched => Time.time >= firstLaunch;

    // De dónde ha salido el arco. null mientras no sale
    public Vector2? ArcOrigin { get; private set; }

    private readonly List<Needle> needles = new();
    private EnemyCombat source;
    private Vector2 size;
    private float damage;
    private float speed;
    private float firstLaunch;
    private int arcCount;
    private float arcSpread;
    private float arcDelay;

    // size.x es el largo de cada aguja, y size.y, su ancho
    public static BossNeedles Create(EnemyCombat source, float damage, Vector2 size, float speed, float charge)
    {
        BossNeedles group = new GameObject("BossNeedles").AddComponent<BossNeedles>();
        group.source = source;
        group.damage = damage;
        group.size = size;
        group.speed = speed;
        group.firstLaunch = Time.time + charge;
        return group;
    }

    public static void Clear()
    {
        foreach (BossNeedles group in FindObjectsByType<BossNeedles>(FindObjectsSortMode.None))
            Destroy(group.gameObject);
    }

    // Lo que sale cuando la central llega al borde
    public void SetArc(int count, float spread, float delay)
    {
        arcCount = count;
        arcSpread = spread;
        arcDelay = delay;
    }

    public void Add(Vector2 position, Vector2 direction, bool isCentral)
    {
        Add(RunManager.Instance.Combat.ClampInside(position, 0f), direction, firstLaunch, isCentral, NeedleColor);
    }

    private void Add(Vector2 position, Vector2 direction, float launchAt, bool isCentral, Color color)
    {
        SpriteRenderer visual = AttackVisuals.CreateBox(transform);
        visual.color = color;
        Needle needle = new Needle { visual = visual, position = position, direction = direction, launchAt = launchAt, isCentral = isCentral };
        needles.Add(needle);
        Draw(needle);
    }

    private void Update()
    {
        // Hacia atrás: se quitan mientras se recorren, y las del arco se añaden al final
        for (int i = needles.Count - 1; i >= 0; i--)
        {
            Needle needle = needles[i];

            if (Time.time < needle.launchAt)
                continue;

            Vector2 next = needle.position + (needle.direction * (speed * Time.deltaTime));
            Vector2 inside = RunManager.Instance.Combat.ClampInside(next, 0f);
            needle.position = inside;
            Draw(needle);
            bool parried = !needle.harmless && HitPlayer(needle);

            if (parried && needle.isCentral)
            {
                SendBack(needle);
                continue;
            }

            if (!parried && inside == next)
                continue;

            if (needle.isCentral)
                CreateArc(inside, inside - next);

            Destroy(needle.visual.gameObject);
            needles.RemoveAt(i);
        }

        if (needles.Count == 0)
            Destroy(gameObject);
    }

    // Devuelve si el jugador la ha parado con un parry. Con el dash la atraviesa sin gastarla
    private bool HitPlayer(Needle needle)
    {
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(needle.position, size, GetAngle(needle.direction)))
        {
            if (!hit.CompareTag("Player"))
                continue;

            PlayerHealth health = hit.GetComponent<PlayerHealth>();
            bool parried = health.IsParrying;
            needle.harmless = health.TakeDamage(damage, source, this);
            return parried;
        }

        return false;
    }

    private void SendBack(Needle needle)
    {
        Vector2 back = (Vector2)source.transform.position - needle.position;
        needle.direction = back == Vector2.zero ? -needle.direction : back.normalized;
        needle.harmless = true;
        needle.visual.color = ReturnedColor;
        Draw(needle);
    }

    /*
     * push es lo que la pared ha empujado a la aguja hacia dentro: dice qué pared es. El arco mira
     * al centro de la sala, sin girar tanto que las de los extremos salgan contra esa pared.
     */
    private void CreateArc(Vector2 point, Vector2 push)
    {
        ArcOrigin = point;
        Vector2 normal = Mathf.Abs(push.x) > Mathf.Abs(push.y) ? new Vector2(Mathf.Sign(push.x), 0f) : new Vector2(0f, Mathf.Sign(push.y));
        Vector2 toCenter = (Vector2)RunManager.Instance.Combat.area.bounds.center - point;
        float maxTurn = Mathf.Max(0f, 85f - (arcSpread / 2f));
        float turn = Mathf.Clamp(Mathf.DeltaAngle(GetAngle(normal), GetAngle(toCenter)), -maxTurn, maxTurn);
        float firstAngle = GetAngle(normal) + turn - (arcSpread / 2f);

        for (int i = 0; i < arcCount; i++)
        {
            float angle = (firstAngle + (arcSpread * i / (arcCount - 1))) * Mathf.Deg2Rad;
            Add(point, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), Time.time + arcDelay, false, ArcColor);
        }
    }

    private void Draw(Needle needle)
    {
        AttackVisuals.Place(needle.visual, needle.position, size, GetAngle(needle.direction));
    }

    private static float GetAngle(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }
}
