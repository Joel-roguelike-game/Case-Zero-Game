using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * LeveeActive (Hiperconcentración)
 *
 * - Llena la barra de deducción.
 * - Marca al enemigo más cercano al cursor: recibe más daño, y los demás enemigos reciben una
 *   parte del que recibe él.
 * - Si muere marcado, Levee se salta la espera para volver a llenar la barra.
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

    // Enemigo marcado por cada jugador
    private readonly Dictionary<PlayerStats, EnemyCombat> targets = new();

    public EnemyCombat GetTarget(PlayerStats stats) => targets.TryGetValue(stats, out EnemyCombat target) ? target : null;

    public override string GetDetails(SOPlayerClass c)
    {
        return "Obtienes el máximo de deducción al momento, esto se salta la espera.\n" +
               $"Después, marca durante {duration:0.#} s al enemigo más cercano al cursor. Sin enemigos vivos no se puede usar.\n" +
               $"El enemigo marcado recibe un {damageBonus * 100f:0.#} % más de daño, y los demás enemigos, un {sharedPart * 100f:0.#} % del que reciba él.\n" +
               "Si muere el enemigo marcado, se salta la espera para volver a ganar deducción.";
    }

    public override void Deactivate(PlayerStats stats)
    {
        if (targets.ContainsKey(stats))
            Unmark(stats);
    }

    public override void Activar(PlayerStats stats)
    {
        if (!stats.IsActiveReady(this))
            return;

        EnemyCombat target = FindEnemyNearCursor();

        if (target == null || !stats.ConsumeFocus(focusCost))
            return;

        stats.SetActiveCooldown(this, cooldown);
        CombatDebug.LeveeMarked(target);
        ((LeveePassive)stats.classPassive).Fill(stats);
        stats.StartCoroutine(Run(stats, target));
    }

    private IEnumerator Run(PlayerStats stats, EnemyCombat target)
    {
        targets[stats] = target;
        target.AddDamageTakenModifier(this, damageBonus);
        CombatEvents.OnDamageDealt += OnDamageDealt;
        float end = Time.time + duration;

        while (Time.time < end && target && !target.health.isDead)
            yield return null;

        // Si lo mata la sala o desaparece con ella, no hay recompensa
        if (target && target.health.isDead && !target.health.KilledByRoom)
            ((LeveePassive)stats.classPassive).SkipWait(stats);

        Unmark(stats);
    }

    private void Unmark(PlayerStats stats)
    {
        CombatEvents.OnDamageDealt -= OnDamageDealt;

        if (targets[stats])
            targets[stats].RemoveDamageTakenModifier(this);

        targets.Remove(stats);
    }

    /*
     * Lo que reciben los demás también lanza OnDamageDealt, pero ninguno es el marcado: no se
     * repite sin fin. isFinal: ese daño ya llevaba los aumentos del jugador.
     */
    private void OnDamageDealt(PlayerStats stats, DamageContext ctx)
    {
        EnemyCombat target = GetTarget(stats);

        if (target == null || ctx.target != target)
            return;

        foreach (EnemyCombat other in new List<EnemyCombat>(EnemyCombat.Alive))
            if (other != target)
                PlayerAttack.HitDirect(stats, other, ctx.damage * sharedPart, true);
    }

    /*
     * Enemigo vivo más cercano al cursor. Recorre la lista de enemigos en vez de preguntar a
     * la física, que podía devolver otro collider, como el de los límites de la sala.
     */
    private static EnemyCombat FindEnemyNearCursor()
    {
        Vector2 cursor = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        EnemyCombat nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (EnemyCombat enemy in EnemyCombat.Alive)
        {
            // Hasta su borde: con el cursor encima, la distancia es 0
            Vector2 edge = enemy.GetComponent<Collider2D>().bounds.ClosestPoint(cursor);
            float distance = Vector2.Distance(cursor, edge);

            if (distance >= nearestDistance)
                continue;

            nearest = enemy;
            nearestDistance = distance;
        }

        return nearest;
    }
}
