/*
 * PhelAnimator
 *
 * Phel: golpea y barre con el brazo negro, y con él invoca. Lo levanta para cargar y lo clava en el
 * suelo con cada onda, cada tanda de raíces y al llamar a los árboles. El Juicio y las Astas salen
 * de su cornamenta.
 */
public class PhelAnimator : BossAnimator
{
    private const int AimCharge = 6;
    private const int Dash = 7;
    private const int RaiseArm = 8;
    private const int SlamArm = 9;
    private const int Judge = 10;
    private const int AimAntlers = 11;
    private const int ThrowAntlers = 12;

    protected override int GetRow(string attack, Boss.AttackStep step)
    {
        if (step == Boss.AttackStep.Dash)
            return Dash;

        return attack switch
        {
            PhelAI.Judgment => Judge,
            PhelAI.Antlers => AimAntlers,

            // Tras la embestida, el aviso del Barrido
            PhelAI.Charge => step == Boss.AttackStep.Windup ? AimCharge : Windup,
            PhelAI.Sweep => Windup,
            _ => RaiseArm
        };
    }

    protected override int GetStrikeRow(string attack)
    {
        return attack switch
        {
            PhelAI.Antlers => ThrowAntlers,
            PhelAI.Charge or PhelAI.Sweep => Attack,
            _ => SlamArm
        };
    }
}
