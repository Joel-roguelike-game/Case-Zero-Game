using System.Collections.Generic;
using UnityEngine;

/*
 * ZhexRitualZone
 *
 * Zona del ritual de Zhex. El primer contacto de cada enemigo le abre una herida y da
 * Hambre. Mientras está dentro va más lento y su herida no se pausa. Los números están en
 * ZhexActive.
 */
public class ZhexRitualZone : MonoBehaviour
{
    // En el suelo: por debajo de charcos (50) y enemigos (80)
    private const int ZoneOrder = 10;
    private static readonly Color ZoneColor = new Color(0.35f, 0f, 0.08f, 0.6f);

    // Se renueva en cada frame. El margen cubre un frame lento
    private const float KeepActiveTime = 0.2f;

    private PlayerStats owner;
    private ZhexPassive passive;
    private ZhexActive rules;
    private float endTime;
    private float hungerGiven;

    private readonly HashSet<EnemyCombat> touched = new();
    private HashSet<EnemyCombat> inside = new();

    public static void Create(PlayerStats owner, ZhexActive rules, Vector2 position)
    {
        ZhexRitualZone zone = new GameObject("ZhexRitual").AddComponent<ZhexRitualZone>();
        zone.transform.position = position;
        zone.owner = owner;
        zone.passive = (ZhexPassive)owner.classPassive;
        zone.rules = rules;
        zone.endTime = Time.time + rules.duration;

        // Un sector de 360 grados es un círculo
        SpriteRenderer visual = AttackVisuals.CreateSector(zone.transform, 360f);
        AttackVisuals.Place(visual, position, Vector2.one * (rules.radius * 2f), 0f);
        visual.color = ZoneColor;
        visual.sortingOrder = ZoneOrder;
    }

    // Al cambiar de sala, de personaje o morir
    public static void Clear()
    {
        foreach (ZhexRitualZone zone in FindObjectsByType<ZhexRitualZone>(FindObjectsSortMode.None))
            Destroy(zone.gameObject);
    }

    private void Update()
    {
        if (Time.time >= endTime)
        {
            if (owner.ActiveUpgrades >= 4)
                passive.Bite(owner, touched);

            Destroy(gameObject);
            return;
        }

        HashSet<EnemyCombat> now = new();

        foreach (Collider2D col in Physics2D.OverlapCircleAll(transform.position, rules.radius))
            if (col.TryGetComponent(out EnemyCombat enemy) && !enemy.health.isDead)
                now.Add(enemy);

        foreach (EnemyCombat enemy in inside)
            if (!now.Contains(enemy))
                RemoveSlow(enemy);

        foreach (EnemyCombat enemy in now)
        {
            if (touched.Add(enemy))
                Touch(enemy);

            EnemyDotController.GetWound(enemy)?.KeepActive(KeepActiveTime);
            enemy.GetComponent<EnemyStats>().SetSlow(this, enemy.IsBoss ? rules.bossSlow : rules.slow);
        }

        inside = now;
    }

    // Una vez por enemigo, aunque salga y vuelva a entrar
    private void Touch(EnemyCombat enemy)
    {
        passive.AddWound(owner, enemy, (owner.caCDmg.Current + owner.distDmg.Current) * (owner.ActiveUpgrades >= 2 ? rules.upgradedWound : rules.woundPercent) / 100f);

        float hunger = Mathf.Min(rules.hungerPerEnemy, rules.maxHunger - hungerGiven);
        hungerGiven += hunger;
        passive.GainHunger(owner, hunger);
    }

    // Al terminar o quitarla, es como si salieran los que siguen dentro
    private void OnDisable()
    {
        foreach (EnemyCombat enemy in inside)
            RemoveSlow(enemy);
    }

    private void RemoveSlow(EnemyCombat enemy)
    {
        if (enemy == null)
            return;

        EnemyStats stats = enemy.GetComponent<EnemyStats>();

        if (owner != null && owner.ActiveUpgrades >= 3)
            stats.RemoveSlowAfter(this, rules.slowAfterLeaving);
        else
            stats.RemoveSlow(this);
    }
}
