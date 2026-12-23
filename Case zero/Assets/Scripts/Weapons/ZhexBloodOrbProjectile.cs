using UnityEngine;

public class ZhexBloodOrbProjectile : Projectile
{
    protected override void HitEnemy(EnemyCombat enemy)
    {
        // Ejecutamos el comportamiento normal del proyectil
        base.HitEnemy(enemy);

        if (owner == null) return;

        EnemyDotController dots = enemy.GetComponent<EnemyDotController>();
        if (!dots) return;

        float dotDamage =
            (owner.weaponRanged.damagePercent / 3f) *
            owner.distDmg.Current;

        dots.AddDot(new ZhexBloodDot(owner, dotDamage, 8f));
    }
}