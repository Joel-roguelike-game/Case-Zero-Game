using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * CaelaActive (La vigilante de Ephidra)
 *
 * Gasta todo el Ímpetu y entra en Represalia, que bloquea como un parry:
 * - Si un enemigo la golpea, le devuelve un golpe con el multiplicador de parry, que además
 *   explota, y termina. Recupera parte del Ímpetu.
 * - Si nadie la golpea, recupera menos Ímpetu y parte del focus.
 *
 * Las cargas las lleva CaelaPassive, y su efecto dura hasta que acaba Represalia.
 */
[CreateAssetMenu(menuName = "Classes/Actives/CaelaActive")]
public class CaelaActive : SOClassActive
{
    private static readonly Color ExplosionColor = new Color(1f, 0.15f, 0.1f, 0.6f);

    [Tooltip("Cargas de Ímpetu necesarias.")]
    public int minCharges = 3;
    [Tooltip("Segundos que dura Represalia.")]
    public float duration = 1f;

    [Header("Contraataque")]
    [Tooltip("Sobre el mayor de los dos daños.")]
    public float counterPercent = 500f;
    [Tooltip("A los demás enemigos cercanos, sin el multiplicador de parry.")]
    public float explosionPercent = 200f;
    public float explosionRadius = 3f;
    [Tooltip("Segundos sin recibir daño después de contraatacar.")]
    public float safeTime = 0.3f;

    [Header("Lo que recupera")]
    public int chargesOnCounter = 2;
    public int chargesOnMiss = 1;
    [Tooltip("Parte del coste, de 0 a 1, si nadie la golpea.")]
    public float focusOnMiss = 0.5f;

    private readonly HashSet<PlayerStats> retaliating = new();

    public override string GetDetails(SOPlayerClass c)
    {
        return $"Solo puedes usarla con {minCharges} cargas de Ímpetu o más. Las gastas todas y entras en Represalia durante {duration:0.#} s, sin perder su efecto hasta que acabe.\n" +
               "Represalia bloquea los ataques como un parry.\n" +
               $"Al primer enemigo que te golpee le devuelves un {counterPercent:0.#} % de tu daño más alto, cuerpo a cuerpo o a distancia, con el multiplicador de parry. El golpe explota y hace un {explosionPercent:0.#} % a los demás enemigos a {explosionRadius:0.#} m o menos.\n" +
               $"Al devolver el golpe termina Represalia, recuperas {chargesOnCounter} cargas y no recibes daño durante {safeTime:0.#} s.\n" +
               $"Si nadie te golpea, recuperas {chargesOnMiss} carga y {focusCost * focusOnMiss:0.#} de focus.";
    }

    public override string GetMissing(PlayerStats stats)
    {
        return stats.classPassive is CaelaPassive passive && passive.GetCharges(stats) < minCharges ? "Ímpetu" : null;
    }

    public override void Activar(PlayerStats stats)
    {
        if (!stats.IsActiveReady(this) || retaliating.Contains(stats) || GetMissing(stats) != null || !stats.ConsumeFocus(focusCost))
            return;

        stats.SetActiveCooldown(this, cooldown);
        stats.StartCoroutine(Run(stats));
    }

    private IEnumerator Run(PlayerStats stats)
    {
        CaelaPassive passive = (CaelaPassive)stats.classPassive;
        PlayerHealth health = stats.GetComponent<PlayerHealth>();

        // Un parry a medias termina aquí: Represalia empieza de cero
        health.EndParryInvulnerability();
        health.StartParryInvulnerability(duration);
        passive.StartRetaliation(stats);
        stats.Effects.Add(this, StatType.ParryMultiplier, duration);
        retaliating.Add(stats);
        CombatEvents.OnParrySuccess += OnParrySuccess;

        yield return new WaitForSeconds(duration);

        // Ya ha contraatacado
        if (!Stop(stats))
            yield break;

        passive.EndRetaliation(stats, chargesOnMiss);
        stats.RestoreFocus(focusCost * focusOnMiss);
    }

    private void OnParrySuccess(PlayerStats stats, EnemyCombat enemy)
    {
        if (!Stop(stats))
            return;

        PlayerHealth health = stats.GetComponent<PlayerHealth>();
        health.EndParryInvulnerability();
        health.StartSkillInvulnerability(safeTime);

        // Hit gasta la marca que acaba de dejar el parry: el enemigo no queda marcado
        float highest = Mathf.Max(stats.caCDmg.Current, stats.distDmg.Current);
        PlayerAttack.Hit(stats, enemy, 0f, counterPercent, highest, 0f);
        PlayerAttack.Explode(stats, enemy.transform.position, explosionRadius, highest * explosionPercent / 100f, ExplosionColor, enemy);

        // Al final: los dos golpes llevan el efecto del Ímpetu gastado
        ((CaelaPassive)stats.classPassive).EndRetaliation(stats, chargesOnCounter);
    }

    // Devuelve si estaba en Represalia
    private bool Stop(PlayerStats stats)
    {
        if (!retaliating.Remove(stats))
            return false;

        CombatEvents.OnParrySuccess -= OnParrySuccess;
        stats.Effects.Remove(this);
        return true;
    }

    public override void Deactivate(PlayerStats stats)
    {
        if (Stop(stats))
            stats.GetComponent<PlayerHealth>().EndParryInvulnerability();
    }
}
