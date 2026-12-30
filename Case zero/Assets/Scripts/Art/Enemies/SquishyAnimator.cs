/*
 * SquishyAnimator
 *
 * Squishy: pliega las alas para embestir y, si falla, cae al suelo hasta que se recupera.
 */
public class SquishyAnimator : EnemyAnimator
{
    private const int Down = 6;
    private const float DashSpeed = 10f;
    private const float DownSpeed = 2.5f;

    private EnemySquishyAI squishy;

    protected override void Awake()
    {
        base.Awake();
        squishy = GetComponent<EnemySquishyAI>();
    }

    protected override bool ChooseAction()
    {
        if (squishy.IsDashing)
            return Repeat(Attack, DashSpeed);

        if (squishy.IsCharging)
            return Prepare(Windup, squishy.chargeTime, PlayerSide);

        return squishy.IsDown && Repeat(Down, DownSpeed);
    }
}
