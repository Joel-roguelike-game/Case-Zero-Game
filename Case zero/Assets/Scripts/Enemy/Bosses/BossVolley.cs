using System.Collections.Generic;
using UnityEngine;

/*
 * BossVolley
 *
 * Grupo de cuchillas de un jefe o de la Fallen Divinity. Aparecen quietas, y Launch las lanza
 * todas a la vez. Con LaunchAfter avanzan despacio un momento y se lanzan solas.
 * - Dañan desde que aparecen.
 * - Cada una desaparece al recorrer su distancia, al salir de la sala, al hacer daño o
 *   con un parry.
 * - Todo el grupo cuenta como un solo ataque para el parry.
 * - Con ReturnTo, al final de su recorrido se frenan y vuelven a un punto.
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

        // Solo con ReturnTo. 0 mientras no ha llegado al final
        public float slowUntil;
        public bool returning;
    }

    // Mientras se frenan van a esta parte de su velocidad
    private const float SlowPart = 0.1f;

    public bool Launched { get; private set; }

    private readonly List<Blade> blades = new();
    private EnemyCombat source;
    private Bounds room;
    private Vector2 size;
    private float damage;
    private float speed;
    private Vector2? returnPoint;
    private float returnPause;

    // Solo con LaunchAfter
    private float launchAt = float.PositiveInfinity;
    private float slowSpeed;

    // Las salas de los jefes que las usan no tienen muros
    [HideInInspector] public bool stopsAtWalls;

    // size.x es el largo de cada cuchilla, y size.y, su ancho
    public static BossVolley Create(EnemyCombat source, float damage, Vector2 size, float speed)
    {
        BossVolley volley = new GameObject("BossVolley").AddComponent<BossVolley>();
        volley.source = source;
        volley.damage = damage;
        volley.size = size;
        volley.speed = speed * (1f + DangerInfo.Current.projectileSpeed);
        volley.room = RunManager.Instance.Combat.area.bounds;
        return volley;
    }

    // Al morir el jefe o empezar otra sala
    public static void Clear()
    {
        foreach (BossVolley volley in FindObjectsByType<BossVolley>(FindObjectsSortMode.None))
            Destroy(volley.gameObject);
    }

    // Al llegar al final, o a una pared, se frenan pause segundos y vuelven a point
    public void ReturnTo(Vector2 point, float pause)
    {
        returnPoint = point;
        returnPause = pause;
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

    public void LaunchAfter(float seconds, float speedBefore)
    {
        launchAt = Time.time + seconds;
        slowSpeed = speedBefore;
    }

    public void Launch()
    {
        Launched = true;
    }

    private void Update()
    {
        if (!Launched && Time.time >= launchAt)
            Launch();

        for (int i = blades.Count - 1; i >= 0; i--)
        {
            Blade blade = blades[i];

            if (Launched)
                Move(blade, speed);
            else if (slowSpeed > 0f)
                Move(blade, slowSpeed);

            if (blade.distance > 0f && !HitsPlayer(blade))
                continue;

            Destroy(blade.visual.gameObject);
            blades.RemoveAt(i);
        }

        if (blades.Count == 0)
            Destroy(gameObject);
    }

    private void Move(Blade blade, float currentSpeed)
    {
        if (returnPoint.HasValue && !blade.returning)
        {
            MoveAway(blade);
            return;
        }

        float step = Mathf.Min(currentSpeed * Time.deltaTime, blade.distance);

        if (stopsAtWalls && RoomMap.Current.GetFreeDistance(blade.position, blade.direction, step, 0f) < step)
        {
            blade.distance = 0f;
            return;
        }

        blade.position += blade.direction * step;
        blade.distance -= step;
        Draw(blade);

        // Junto a una pared puede aparecer fuera: solo se quita si además se aleja
        bool outside = !room.Contains(new Vector3(blade.position.x, blade.position.y, room.center.z));
        bool goingAway = Vector2.Dot(blade.direction, blade.position - (Vector2)room.center) > 0f;

        if (float.IsInfinity(blade.distance) && outside && goingAway)
            blade.distance = 0f;
    }

    // La ida de las que vuelven
    private void MoveAway(Blade blade)
    {
        bool slowed = blade.slowUntil > 0f;
        float step = slowed ? speed * SlowPart * Time.deltaTime : Mathf.Min(speed * Time.deltaTime, blade.distance);
        Vector2 next = blade.position + (blade.direction * step);
        Vector2 inside = RunManager.Instance.Combat.ClampInside(next, 0f);
        blade.position = inside;

        if (!slowed)
        {
            blade.distance -= step;

            if (blade.distance <= 0f || inside != next)
            {
                blade.slowUntil = Time.time + returnPause;

                // Con 0 desaparecería
                blade.distance = float.PositiveInfinity;
            }
        }
        else if (Time.time >= blade.slowUntil)
        {
            Vector2 back = returnPoint.Value - blade.position;
            blade.returning = true;
            blade.direction = back.normalized;
            blade.distance = back.magnitude;
        }

        Draw(blade);
    }

    // Con el dash u otra invulnerabilidad el jugador la atraviesa, y la cuchilla sigue
    private bool HitsPlayer(Blade blade)
    {
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(blade.position, size, GetAngle(blade)))
        {
            if (!hit.CompareTag("Player") || (stopsAtWalls && !RoomMap.Current.CanReach(blade.position, hit.bounds)))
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
