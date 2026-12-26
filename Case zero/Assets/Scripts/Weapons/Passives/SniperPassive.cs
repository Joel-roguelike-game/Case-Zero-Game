/*
 * SniperPassive (Francotirador)
 *
 * La bala atraviesa enemigos, y a partir del segundo hace más daño.
 */
public class SniperPassive : WeaponPassive
{
    public float pierceDamagePercent = 400f;

    public override string Details =>
        $"Atraviesa a los enemigos. Los que van detrás del primero reciben un {pierceDamagePercent:0.#} % de daño.";

    public override void PrepareShot(Shot shot)
    {
        shot.pierces = true;
        shot.pierceDamagePercent = pierceDamagePercent;
    }
}
