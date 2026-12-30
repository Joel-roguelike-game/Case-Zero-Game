/*
 * AbominationAnimator
 *
 * Abomination: se encoge antes de embestir. Para el golpe en área levanta los puños y los deja caer.
 */
public class AbominationAnimator : EnemyAnimator
{
    private const int RaiseFists = 6;
    private const int Slam = 7;
    private const float DashSpeed = 6f;

    private EnemyAbominationAI abomination;

    protected override void Awake()
    {
        base.Awake();
        abomination = GetComponent<EnemyAbominationAI>();
        abomination.Slammed += OnSlammed;
    }

    protected override bool ChooseAction()
    {
        switch (abomination.Current)
        {
            case EnemyAbominationAI.Move.Charge:
                return Prepare(Windup, abomination.chargeTime, PlayerSide);
            case EnemyAbominationAI.Move.Dash:
                return Repeat(Attack, DashSpeed);
            case EnemyAbominationAI.Move.Area:
                return Prepare(RaiseFists, abomination.chargeTime, PlayerSide);
            default:
                return false;
        }
    }

    private void OnSlammed()
    {
        Strike(Slam, PlayerSide);
    }
}
