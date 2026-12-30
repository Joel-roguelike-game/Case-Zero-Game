/*
 * NhoiAnimator
 *
 * Nhoi: echa la guja atrás antes de golpear o embestir, y la clava en el suelo para invocar las
 * cuchillas de la Jaula y del Arco.
 */
public class NhoiAnimator : BossAnimator
{
    private const int Dash = 6;
    private const int Conjure = 7;
    private const int Release = 8;

    protected override int GetRow(string attack, Boss.AttackStep step)
    {
        if (step == Boss.AttackStep.Dash)
            return Dash;

        return UsesBlades(attack) ? Conjure : Windup;
    }

    protected override int GetStrikeRow(string attack) => UsesBlades(attack) ? Release : Attack;

    private static bool UsesBlades(string attack) => attack == NhoiAI.Cage || attack == NhoiAI.Arc;
}
