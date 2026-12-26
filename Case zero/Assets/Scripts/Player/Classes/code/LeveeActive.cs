using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Classes/Actives/LeveeActive")]
public class LeveeActive : SOClassActive
{
    [Header("Active Settings")]
    public float duration = 8f;

    [Tooltip("20% base damage taken")]
    public float baseDamageBonus = 0.20f;

    [Tooltip("Extra % based on current move speed (relative)")]
    public float moveSpeedScaling = 0.20f;

    [Tooltip("Distancia máxima entre el cursor y el enemigo que se marca.")]
    public float cursorRadius = 2.5f;

    [Header("Kill Reward")]
    public float focusOnKill = 125f;
    public float critChanceOnKill = 20f;
    public float critBuffDuration = 10f;

    private class State
    {
        // Enemigo marcado mientras la activa está en marcha
        public EnemyCombat target;
        public bool running;

        // 🔹 Control del buff de crítico para que no se acumule
        public Coroutine critBuffRoutine;
    }

    private readonly Dictionary<PlayerStats, State> states = new();

    public bool IsRunning(PlayerStats stats)
        => states.TryGetValue(stats, out State state) && state.running;

    public override string GetDetails(SOPlayerClass c)
    {
        return $"- Marca durante {duration:0.#} s al enemigo más cercano al cursor, a {cursorRadius:0.#} m o menos.\n" +
               $"- El marcado recibe un {baseDamageBonus * 100f:0.#} % más de daño, y otro {moveSpeedScaling * 10f:0.#} % por cada 10 % de velocidad extra de Levee.\n" +
               $"- Si muere marcado: {focusOnKill:0.#} de focus, salvo los invocados, y +{critChanceOnKill:0.#} % de probabilidad de crítico durante {critBuffDuration:0.#} s.";
    }

    public override void Deactivate(PlayerStats stats)
    {
        if (!states.TryGetValue(stats, out State state))
            return;

        if (state.target)
            state.target.RemoveDamageTakenModifier(this);

        stats.critChance.RemoveModifiers(this);
        states.Remove(stats);
    }

    public override void Activar(PlayerStats stats)
    {
        Debug.Log($"[LeveeActive] Try activate | Focus:{stats.currentFocus}");

        if (!stats.IsActiveReady(this))
        {
            Debug.Log("[LeveeActive] ❌ En cooldown interno");
            return;
        }


        EnemyCombat target = FindEnemyNearCursor();
        if (!target)
        {
            Debug.Log("[LeveeActive] ❌ Sin objetivo");
            return;
        }

        if (!stats.ConsumeFocus(focusCost))
        {
            Debug.Log("[LeveeActive] ❌ Focus insuficiente");
            return;
        }
        
        stats.SetActiveCooldown(this, cooldown);
        CombatDebug.LeveeMarked(target);

        if (!states.TryGetValue(stats, out State state))
            states[stats] = state = new State();

        stats.StartCoroutine(Run(stats, state, target));
    }

    private IEnumerator Run(PlayerStats stats, State state, EnemyCombat target)
    {
        state.target = target;
        state.running = true;
        Debug.Log("[LeveeActive] ACTIVA RUNNING");

        float currentBonus = CalculateBonus(stats);
        target.AddDamageTakenModifier(this, currentBonus);

        Debug.Log($"[LeveeActive] Vulnerability +{currentBonus * 100f:F1}%");

        // Se guarda ahora: al terminar, el enemigo puede haber desaparecido
        bool givesRewards = target.givesRewards;
        float end = Time.time + duration;
        bool killed = false;

        while (Time.time < end)
        {
            if (!target || target.health.isDead)
            {
                // Si lo mata la sala o desaparece con ella, no hay recompensa
                killed = target && !target.health.KilledByRoom;
                break;
            }

            // 🔁 Recalcular vulnerabilidad si cambia la MS
            float newBonus = CalculateBonus(stats);
            target.AddDamageTakenModifier(this, newBonus);

            yield return null;
        }

        if (target)
            target.RemoveDamageTakenModifier(this);

        state.target = null;
        state.running = false;
        Debug.Log("[LeveeActive] ACTIVA END");

        if (killed)
        {
            if (givesRewards)
            {
                stats.GainFocus(focusOnKill);
                Debug.Log($"[LeveeActive] Kill bonus → +{focusOnKill} Focus");
            }

            // ✅ Aplicar / refrescar buff de crítico
            ApplyCritBuff(stats, state);
        }
    }

    private float CalculateBonus(PlayerStats stats)
    {
        float baseMS = stats.moveSpeed.Base;
        float currentMS = stats.moveSpeed.Current;

        float relativeSpeed =
            baseMS > 0f ? (currentMS / baseMS) - 1f : 0f;

        float bonus =
            baseDamageBonus +
            (relativeSpeed * moveSpeedScaling);

        return Mathf.Max(0f, bonus);
    }

    // 🔹 Buff de crítico NO acumulable, refrescable
    private void ApplyCritBuff(PlayerStats stats, State state)
    {
        // Si ya había un buff activo → reiniciar su duración
        if (state.critBuffRoutine != null)
        {
            stats.StopCoroutine(state.critBuffRoutine);
            Debug.Log("[LeveeActive] Crit buff refrescado");
        }

        state.critBuffRoutine = stats.StartCoroutine(CritBuff(stats, state));
    }

    private IEnumerator CritBuff(PlayerStats stats, State state)
    {
        Debug.Log($"[LeveeActive] +{critChanceOnKill}% crit for {critBuffDuration}s");

        stats.critChance.SetFlat(this, critChanceOnKill);
        stats.Effects.Add(this, StatType.CritChance, critBuffDuration);

        yield return new WaitForSeconds(critBuffDuration);

        stats.critChance.RemoveModifiers(this);
        state.critBuffRoutine = null;

        Debug.Log("[LeveeActive] Crit buff ended");
    }

    /*
     * Enemigo vivo más cercano al cursor, hasta cursorRadius. Recorre la lista de
     * enemigos en vez de preguntar a la física, que podía devolver otro collider, como
     * el de los límites de la sala.
     */
    private EnemyCombat FindEnemyNearCursor()
    {
        Vector3 m = Mouse.current.position.ReadValue();
        Vector2 cursor = Camera.main.ScreenToWorldPoint(
            new Vector3(m.x, m.y, 10f)
        );

        EnemyCombat nearest = null;
        float nearestDistance = cursorRadius;

        foreach (EnemyCombat enemy in EnemyCombat.Alive)
        {
            // Hasta su borde: con el cursor encima, la distancia es 0
            Vector2 edge = enemy.GetComponent<Collider2D>().bounds.ClosestPoint(cursor);
            float distance = Vector2.Distance(cursor, edge);

            if (distance > nearestDistance)
                continue;

            nearest = enemy;
            nearestDistance = distance;
        }

        return nearest;
    }
}
