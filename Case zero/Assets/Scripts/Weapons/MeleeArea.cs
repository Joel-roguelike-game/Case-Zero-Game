using System.Collections.Generic;
using UnityEngine;

/*
 * MeleeArea
 *
 * Aplica un golpe melee a todo lo que toca su hitbox: enemigos y bloques.
 * La usan MeleeSlash (jugador) y MeleeSlashEco (ecos de Blade), que la llaman en cada
 * frame mientras dura el golpe.
 */
public class MeleeArea
{
    private readonly BoxCollider2D box;
    private readonly PlayerStats owner;
    private readonly float damageMultiplier;

    // Ya golpeados por este ataque: cada uno recibe daño una sola vez
    private readonly HashSet<EnemyCombat> alreadyHit = new();
    private readonly SharedDamage damage = new();

    public MeleeArea(BoxCollider2D box, PlayerStats owner, float damageMultiplier = 1f)
    {
        this.box = box;
        this.owner = owner;
        this.damageMultiplier = damageMultiplier;
    }

    /*
     * Pregunta a la física qué hay dentro del rectángulo, en lugar de esperar a
     * OnTriggerEnter2D: así también cuentan los objetos quietos y sin Rigidbody2D.
     */
    public void Hit()
    {
        Vector2 center = box.transform.TransformPoint(box.offset);
        Vector2 size = Vector2.Scale(box.size, box.transform.lossyScale);

        foreach (Collider2D col in Physics2D.OverlapBoxAll(center, size, box.transform.eulerAngles.z))
        {
            if (col.TryGetComponent(out BreakableBlock block))
                block.Break(owner, AttackType.Melee);
            else if (col.TryGetComponent(out EnemyCombat enemy) && !enemy.health.isDead && alreadyHit.Add(enemy))
                PlayerAttack.HitWithWeapon(owner, enemy, AttackType.Melee, damageMultiplier, damage);
        }
    }
}
