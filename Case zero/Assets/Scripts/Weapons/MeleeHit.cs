public enum MeleeShape
{
    Cone,
    Thrust
}

/*
 * MeleeHit
 *
 * Medidas y daño de un golpe melee. Empieza con los valores del arma, y la pasiva de una
 * evolución puede cambiarlos sin tocar el arma.
 */
public class MeleeHit
{
    public MeleeShape shape;
    public float angle;
    public float width;
    public float reach;
    public float damagePercent;

    // Solo golpea al enemigo más cercano
    public bool singleTarget;

    // Parte del alcance donde empieza el borde exterior. Con 1 no hay borde
    public float outerStart = 1f;
    public float outerDamagePercent;

    public MeleeHit(PlayerStats owner)
    {
        SOWeapon weapon = owner.weaponMelee;
        shape = weapon.meleeShape;
        angle = weapon.meleeAngle;
        width = weapon.meleeWidth;
        reach = weapon.meleeReach * owner.caCRange.Current;
        damagePercent = weapon.damagePercent;
    }
}
