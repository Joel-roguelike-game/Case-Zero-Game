using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * Shot
 *
 * Datos de un disparo. Los comparten todos sus perdigones. Empieza con los valores del
 * arma, y la pasiva de una evolución puede cambiarlos sin tocar el arma.
 */
public class Shot
{
    public float damagePercent;
    public float spread;
    public bool forceCrit;
    public float extraCritDamage;

    // Atraviesa enemigos. Del segundo en adelante hace pierceDamagePercent
    public bool pierces;
    public float pierceDamagePercent;

    // Sin valor, la bala conserva el color de su prefab
    public Color? color;

    public WeaponPassive passive;

    // Para efectos de la clase: una vez por enemigo, aunque reciba varios perdigones
    public Action<EnemyCombat> onFirstHit;

    // Sustituye al primer impacto del disparo entero, como el disparo definitivo de Levee
    public Action<EnemyCombat> firstImpact;
    public readonly SharedDamage damage = new();

    // Perdigones que ha recibido cada enemigo
    public readonly Dictionary<EnemyCombat, int> hits = new();

    public Shot(SOWeapon weapon, float spread, WeaponPassive passive)
    {
        damagePercent = weapon.damagePercent;
        this.spread = spread;
        this.passive = passive;
    }

    public void CountHit(EnemyCombat enemy)
    {
        hits.TryGetValue(enemy, out int count);
        hits[enemy] = count + 1;

        if (count == 0)
            onFirstHit?.Invoke(enemy);

        // El jugador puede haber cambiado de arma con la bala en el aire
        if (passive != null)
            passive.OnShotHit(this, enemy);
    }
}
