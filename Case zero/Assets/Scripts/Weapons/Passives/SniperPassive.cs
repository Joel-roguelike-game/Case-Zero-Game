/*
 * SniperPassive (Francotirador)
 *
 * La bala atraviesa enemigos, y a partir del segundo hace más daño.
 */
public class SniperPassive : WeaponPassive
{
    public float pierceDamagePercent = 400f;

    public override string Details =>
        Texts.Get("weaponPassive.Sniper", pierceDamagePercent);

    public override void PrepareShot(Shot shot)
    {
        shot.pierces = true;
        shot.pierceDamagePercent = pierceDamagePercent;
    }
}
