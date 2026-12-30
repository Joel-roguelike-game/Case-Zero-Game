/*
 * WhusAnimator
 *
 * Whus: anda con los ojos cerrados. Los abre al cargar, y además la boca al atacar.
 */
public class WhusAnimator : BossAnimator
{
    private const int Summon = 6;
    private const int Beam = 7;
    private const int Hunt = 8;

    protected override int GetRow(string attack, Boss.AttackStep step)
    {
        if (step == Boss.AttackStep.Dash)
            return Hunt;

        if (step == Boss.AttackStep.Channel)
            return Beam;

        return attack == WhusAI.Summon ? Summon : Windup;
    }
}
