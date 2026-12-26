using UnityEngine;

/*
 * ShredderPassive (Destrozadora)
 *
 * Cada disparo que acierta clava un virote. EnemyBolts ralentiza y debilita al enemigo
 * según los que tenga.
 */
public class ShredderPassive : WeaponPassive
{
    public int maxBolts = 3;
    public float boltDuration = 6f;
    [Range(0f, 1f)] public float slowPerBolt = 0.1f;
    [Range(0f, 1f)] public float damageTakenPerBolt = 0.05f;

    public override string Details =>
        $"Cada disparo que acierta clava un virote, hasta {maxBolts}, durante {boltDuration:0.#} s. " +
        $"Cada uno frena al enemigo un {slowPerBolt * 100f:0.#} % y le hace recibir un {damageTakenPerBolt * 100f:0.#} % más de daño.";

    public override void OnShotHit(Shot shot, EnemyCombat enemy)
    {
        if (enemy.health.isDead)
            return;

        if (!enemy.TryGetComponent(out EnemyBolts bolts))
            bolts = enemy.gameObject.AddComponent<EnemyBolts>();

        bolts.Add(maxBolts, boltDuration, slowPerBolt, damageTakenPerBolt);
    }
}
