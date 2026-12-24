using UnityEngine;

public class DamageContext
{
    public float damage;
    public bool isCrit;

    public PlayerStats source;
    public SOClassActive activeSource;

    // Enemigo golpeado. Lo rellena EnemyCombat al aplicar el golpe.
    public EnemyCombat target;

    // false en el daño generado por una pasiva que no debe activar OnPlayerHit
    public bool triggersOnHit = true;

    // Daño con el tiempo: su número sale aparte, con este color
    public Color? textColor;

    /*
     * Copia del golpe con el daño final y el enemigo que lo recibe.
     */
    public DamageContext ResolveFor(EnemyCombat enemy, float finalDamage)
    {
        DamageContext copy = (DamageContext)MemberwiseClone();
        copy.target = enemy;
        copy.damage = finalDamage;
        return copy;
    }
}