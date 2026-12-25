using System.Collections.Generic;
using UnityEngine;

/*
 * ZhexRitualZone
 *
 * Zona del ritual de Zhex. El primer contacto de cada enemigo le planta semillas y lo
 * paraliza hasta que la zona acaba. Entonces devora a todos los que la han tocado. Si
 * uno muere antes con semillas, ZhexPassive lo da por devorado y cura igual.
 */
public class ZhexRitualZone : MonoBehaviour
{
    // En el suelo: por debajo de charcos (50) y enemigos (80)
    private const int ZoneOrder = 10;
    private static readonly Color ZoneColor = new Color(0.35f, 0f, 0.08f, 0.6f);

    private PlayerStats owner;
    private ZhexPassive passive;
    private float radius;
    private float endTime;
    private int seeds;

    private readonly HashSet<EnemyCombat> touched = new();

    private static readonly List<ZhexRitualZone> zones = new();

    public static bool HasTouched(EnemyCombat enemy) => zones.Exists(zone => zone.touched.Contains(enemy));

    private void OnEnable()
    {
        zones.Add(this);
    }

    private void OnDisable()
    {
        zones.Remove(this);
    }

    public static void Create(PlayerStats owner, ZhexPassive passive, Vector2 position, float radius, float duration, int seeds)
    {
        ZhexRitualZone zone = new GameObject("ZhexRitual").AddComponent<ZhexRitualZone>();
        zone.transform.position = position;
        zone.owner = owner;
        zone.passive = passive;
        zone.radius = radius;
        zone.endTime = Time.time + duration;
        zone.seeds = seeds;

        // Un sector de 360 grados es un círculo
        SpriteRenderer visual = AttackVisuals.CreateSector(zone.transform, 360f);
        AttackVisuals.Place(visual, position, Vector2.one * (radius * 2f), 0f);
        visual.color = ZoneColor;
        visual.sortingOrder = ZoneOrder;
    }

    // Sin devorar: al cambiar de sala, de personaje o morir
    public static void Clear()
    {
        foreach (ZhexRitualZone zone in FindObjectsByType<ZhexRitualZone>(FindObjectsSortMode.None))
            Destroy(zone.gameObject);
    }

    private void Update()
    {
        if (Time.time >= endTime)
        {
            Finish();
            return;
        }

        foreach (Collider2D col in Physics2D.OverlapCircleAll(transform.position, radius))
            if (col.TryGetComponent(out EnemyCombat enemy) && !enemy.health.isDead && touched.Add(enemy))
            {
                passive.Plant(owner, enemy, seeds);
                enemy.Paralyze(endTime - Time.time);
            }
    }

    private void Finish()
    {
        // Con una basta: el jugador puede haber devorado antes, y la plaga deja solo una
        foreach (EnemyCombat enemy in touched)
            if (enemy != null)
                passive.Devour(owner, enemy, 1);

        Destroy(gameObject);
    }
}
