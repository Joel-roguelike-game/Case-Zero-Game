/*
 * GladiatorAnimator
 *
 * Fallen Gladiator: echa la espada atrás mientras carga, la lleva por delante en la estocada y la
 * levanta antes de lanzar las tres balas.
 */
public class GladiatorAnimator : EnemyAnimator
{
    private const int Aim = 6;
    private const int Throw = 7;
    private const float LungeSpeed = 10f;

    private EnemyGladiatorAI gladiator;

    protected override void Awake()
    {
        base.Awake();
        gladiator = GetComponent<EnemyGladiatorAI>();
        gladiator.Shot += OnShot;
    }

    protected override bool ChooseAction()
    {
        if (gladiator.IsLunging)
            return Repeat(Attack, LungeSpeed);

        if (gladiator.IsCharging)
            return Prepare(Windup, gladiator.chargeTime, PlayerSide);

        return gladiator.IsAiming && Prepare(Aim, gladiator.shootWarning, PlayerSide);
    }

    private void OnShot()
    {
        Strike(Throw, PlayerSide);
    }
}
