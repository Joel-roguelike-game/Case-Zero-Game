/*
 * ShooterAnimator
 *
 * Shooter: tensa el arco mientras apunta y lo suelta al disparar. De cerca golpea como los demás.
 */
public class ShooterAnimator : EnemyAnimator
{
    private const int Aim = 6;
    private const int Release = 7;

    private EnemyShooterAI shooter;

    protected override void Awake()
    {
        base.Awake();
        shooter = GetComponent<EnemyShooterAI>();
        shooter.Shot += OnShot;
    }

    protected override bool ChooseAction()
    {
        if (shooter.IsAiming)
            return Prepare(Aim, shooter.warningTime, PlayerSide);

        return base.ChooseAction();
    }

    private void OnShot()
    {
        Strike(Release, PlayerSide);
    }
}
