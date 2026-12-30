/*
 * RhakAnimator
 *
 * Rhak: el pecho se le abre y brilla en todos sus ataques.
 */
public class RhakAnimator : BossAnimator
{
    private const int Dash = 6;
    private const int Chains = 7;
    private const int Radiate = 8;
    private const int CurlUp = 9;
    private const int AimNeedles = 10;
    private const int ThrowNeedles = 11;

    protected override int GetRow(string attack, Boss.AttackStep step)
    {
        if (step == Boss.AttackStep.Dash)
            return Dash;

        // La Explosión es la única que vuelve a cargar después de embestir
        if (step == Boss.AttackStep.Channel)
            return attack == RhakAI.Burst ? CurlUp : Radiate;

        return attack switch
        {
            RhakAI.Chains => Chains,
            RhakAI.Needles => AimNeedles,
            _ => Windup
        };
    }

    protected override int GetStrikeRow(string attack) => attack == RhakAI.Needles ? ThrowNeedles : Attack;
}
