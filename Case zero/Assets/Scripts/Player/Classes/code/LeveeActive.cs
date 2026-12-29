using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * LeveeActive (Hiperconcentración)
 *
 * - Llena la barra de deducción.
 * - Marca al enemigo más cercano al cursor: recibe más daño, y los demás enemigos reciben una
 *   parte del que recibe él. Con sus pistas clave marca hasta a 3.
 * - Si muere uno marcado, Levee se salta la espera para volver a llenar la barra.
 */
[CreateAssetMenu(menuName = "Classes/Actives/LeveeActive")]
public class LeveeActive : SOClassActive
{
    [Header("Marca")]
    public float duration = 5f;
    [Tooltip("Daño de más que recibe el marcado: 0.5 es un 50 %.")]
    public float damageBonus = 0.5f;
    [Tooltip("Parte del daño del marcado que reciben los demás.")]
    public float sharedPart = 0.1f;

    [Header("Pistas clave, en orden")]
    [Tooltip("1: sustituye a sharedPart.")]
    public float upgradedSharedPart = 0.15f;
    [Tooltip("2: enemigos marcados a la vez.")]
    public int upgradedTargets = 2;
    [Tooltip("3: sustituye a damageBonus.")]
    public float upgradedDamageBonus = 0.65f;
    [Tooltip("4: enemigos marcados a la vez.")]
    public int maxTargets = 3;

    // Enemigos marcados por cada jugador. Al morir salen de la lista
    private readonly Dictionary<PlayerStats, List<EnemyCombat>> targets = new();

    // Mientras se reparte el daño de un marcado
    private bool sharing;

    // El primero que marcó, o null
    public EnemyCombat GetTarget(PlayerStats stats) => targets.TryGetValue(stats, out List<EnemyCombat> marked) && marked.Count > 0 ? marked[0] : null;

    public override string GetDetails(SOPlayerClass c)
    {
        return Texts.Get("LeveeActive.details", duration, damageBonus * 100f, sharedPart * 100f);
    }

    public override string[] GetUpgrades() => new[]
    {
        Texts.Get("LeveeActive.upgrade1", upgradedSharedPart * 100f, sharedPart * 100f),
        Texts.Get("LeveeActive.upgrade2", upgradedTargets),
        Texts.Get("LeveeActive.upgrade3", upgradedDamageBonus * 100f, damageBonus * 100f),
        Texts.Get("LeveeActive.upgrade4", maxTargets)
    };

    public override void Deactivate(PlayerStats stats)
    {
        if (targets.ContainsKey(stats))
            Unmark(stats);
    }

    public override void Activar(PlayerStats stats)
    {
        if (!stats.IsActiveReady(this))
            return;

        int count = stats.ActiveUpgrades >= 4 ? maxTargets : stats.ActiveUpgrades >= 2 ? upgradedTargets : 1;
        List<EnemyCombat> marked = FindEnemiesNearCursor(count);

        if (marked.Count == 0 || !stats.ConsumeFocus(focusCost))
            return;

        stats.SetActiveCooldown(this, cooldown);
        ((LeveePassive)stats.classPassive).Fill(stats);
        stats.StartCoroutine(Run(stats, marked));
    }

    private IEnumerator Run(PlayerStats stats, List<EnemyCombat> marked)
    {
        targets[stats] = marked;

        foreach (EnemyCombat enemy in marked)
        {
            enemy.AddDamageTakenModifier(this, stats.ActiveUpgrades >= 3 ? upgradedDamageBonus : damageBonus);
            CombatDebug.LeveeMarked(enemy);
        }

        CombatEvents.OnDamageDealt += OnDamageDealt;
        float end = Time.time + duration;

        while (Time.time < end && marked.Count > 0)
        {
            yield return null;
            RemoveDead(stats, marked);
        }

        Unmark(stats);
    }

    // Basta con que muera uno. Si lo mata la sala o desaparece con ella, no hay recompensa
    private static void RemoveDead(PlayerStats stats, List<EnemyCombat> marked)
    {
        for (int i = marked.Count - 1; i >= 0; i--)
        {
            EnemyCombat enemy = marked[i];

            if (enemy && !enemy.health.isDead)
                continue;

            marked.RemoveAt(i);

            if (enemy && !enemy.health.KilledByRoom)
                ((LeveePassive)stats.classPassive).SkipWait(stats);
        }
    }

    private void Unmark(PlayerStats stats)
    {
        CombatEvents.OnDamageDealt -= OnDamageDealt;

        foreach (EnemyCombat enemy in targets[stats])
            if (enemy)
                enemy.RemoveDamageTakenModifier(this);

        targets.Remove(stats);
    }

    /*
     * Lo que reciben los demás también lanza OnDamageDealt, y entre ellos puede haber otro
     * marcado. sharing evita que se lo devuelvan sin fin. A los dormidos no les llega. isFinal: ese daño ya llevaba los
     * aumentos del jugador.
     */
    private void OnDamageDealt(PlayerStats stats, DamageContext ctx)
    {
        if (sharing || !targets.TryGetValue(stats, out List<EnemyCombat> marked) || !marked.Contains(ctx.target))
            return;

        float part = stats.ActiveUpgrades >= 1 ? upgradedSharedPart : sharedPart;
        sharing = true;

        foreach (EnemyCombat other in new List<EnemyCombat>(EnemyCombat.Alive))
            if (other != ctx.target && !other.IsAsleep)
                PlayerAttack.HitDirect(stats, other, ctx.damage * part, true);

        sharing = false;
    }

    /*
     * Los count enemigos vivos más cercanos al cursor, del más cercano al más lejano. Recorre la lista de enemigos en vez de preguntar a
     * la física, que podía devolver otro collider, como el de los límites de la sala.
     */
    private static List<EnemyCombat> FindEnemiesNearCursor(int count)
    {
        Vector2 cursor = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        return EnemyCombat.Alive.OrderBy(GetDistance).Take(count).ToList();

        // Hasta su borde: con el cursor encima, la distancia es 0
        float GetDistance(EnemyCombat enemy)
        {
            return Vector2.Distance(cursor, enemy.GetComponent<Collider2D>().bounds.ClosestPoint(cursor));
        }
    }
}
