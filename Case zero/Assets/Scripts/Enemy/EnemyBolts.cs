using System.Collections.Generic;
using UnityEngine;

/*
 * EnemyBolts
 *
 * Virotes de la Destrozadora clavados en este enemigo. Cada uno dura por su cuenta. Con
 * el máximo clavado, uno nuevo sustituye al más antiguo.
 */
public class EnemyBolts : MonoBehaviour
{
    private static readonly Color BoltColor = new Color(0.75f, 0.45f, 0.2f);

    private class Bolt
    {
        public float expiry;
        public SpriteRenderer visual;
    }

    private readonly List<Bolt> bolts = new();
    private EnemyStats stats;
    private EnemyCombat combat;
    private float slowPerBolt;
    private float damageTakenPerBolt;

    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
        combat = GetComponent<EnemyCombat>();
    }

    public void Add(int max, float duration, float slow, float damageTaken)
    {
        slowPerBolt = slow;
        damageTakenPerBolt = damageTaken;

        if (bolts.Count >= max)
            RemoveOldest();

        bolts.Add(new Bolt { expiry = Time.time + duration, visual = CreateVisual() });
        ApplyEffects();
    }

    // Todos duran lo mismo: el primero de la lista es siempre el que antes caduca
    private void Update()
    {
        while (bolts.Count > 0 && Time.time >= bolts[0].expiry)
        {
            RemoveOldest();
            ApplyEffects();
        }
    }

    // Al morir, EnemyHealth desactiva este script
    private void OnDisable()
    {
        while (bolts.Count > 0)
            RemoveOldest();

        ApplyEffects();
    }

    private void RemoveOldest()
    {
        if (bolts[0].visual != null)
            Destroy(bolts[0].visual.gameObject);

        bolts.RemoveAt(0);
    }

    private void ApplyEffects()
    {
        if (bolts.Count > 0)
        {
            stats.SetSlow(this, slowPerBolt * bolts.Count);
            combat.AddDamageTakenModifier(this, damageTakenPerBolt * bolts.Count);
        }
        else
        {
            stats.RemoveSlow(this);
            combat.RemoveDamageTakenModifier(this);
        }
    }

    private SpriteRenderer CreateVisual()
    {
        SpriteRenderer visual = AttackVisuals.CreateBox(transform);
        Vector2 position = (Vector2)transform.position + (Random.insideUnitCircle * 0.3f);
        AttackVisuals.Place(visual, position, new Vector2(0.7f, 0.12f), Random.Range(0f, 360f));
        visual.color = BoltColor;
        return visual;
    }
}
