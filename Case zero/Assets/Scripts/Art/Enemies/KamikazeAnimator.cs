/*
 * KamikazeAnimator
 *
 * Kamikaze: parpadea en rojo mientras huye, corre en rojo y se hincha antes de explotar. El rojo es
 * otro dibujo y no un tinte: teñido, su cuerpo negro seguiría siendo negro.
 */
public class KamikazeAnimator : EnemyAnimator
{
    // En la imagen, los dibujos rojos y los negros se alternan: cada uno dura BlinkTime
    private const int Flee = 5;
    private const int Swell = 6;
    private const float BlinkTime = 0.15f;
    private const float RunSpeed = 12f;

    private EnemyKamikazeAI kamikaze;

    protected override void Awake()
    {
        base.Awake();
        kamikaze = GetComponent<EnemyKamikazeAI>();
    }

    protected override bool ChooseAction()
    {
        switch (kamikaze.Current)
        {
            case EnemyKamikazeAI.Phase.Flee:
                return Repeat(Flee, 1f / BlinkTime);
            case EnemyKamikazeAI.Phase.Run:
                return Repeat(Attack, RunSpeed);
            case EnemyKamikazeAI.Phase.Lit:
                return Prepare(Swell, kamikaze.fuseTime, PlayerSide);
            default:
                return false;
        }
    }

    /*
     * Si muere en rojo también explota, y entonces se hincha en lugar de caer. Run cuenta: su muerte
     * puede avisar a este script antes que a EnemyKamikazeAI.
     */
    protected override void ShowDeath()
    {
        bool isRed = kamikaze.Current == EnemyKamikazeAI.Phase.Run || kamikaze.Current == EnemyKamikazeAI.Phase.Lit;

        if (isRed && !health.KilledByRoom)
            PlayOnce(Swell, kamikaze.fuseTime);
        else
            base.ShowDeath();
    }
}
