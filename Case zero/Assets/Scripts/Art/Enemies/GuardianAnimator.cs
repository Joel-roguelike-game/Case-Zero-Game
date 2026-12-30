/*
 * GuardianAnimator
 *
 * Fallen Guardian: planta la lanza mientras protege y la baja para las dos estocadas. La barrera la
 * dibuja él mismo, que sabe hacia dónde mira.
 */
public class GuardianAnimator : EnemyAnimator
{
    private const int Protect = 6;
    private const float ProtectSpeed = 3f;

    private EnemyGuardianAI guardian;

    protected override void Awake()
    {
        base.Awake();
        guardian = GetComponent<EnemyGuardianAI>();
        guardian.Struck += OnStruck;
    }

    protected override bool ChooseAction()
    {
        // Antes que proteger: la de respuesta sale con la barrera puesta. thrustWarning y no
        // counterDelay, porque hay un solo dibujo de aviso y dura lo mismo
        if (guardian.IsThrusting)
            return Prepare(Windup, guardian.thrustWarning, guardian.ThrustSide);

        if (!guardian.IsProtecting || IsPlayingOnce && IsShowing(Attack))
            return false;

        Face(guardian.ShieldSide);
        return Repeat(Protect, ProtectSpeed);
    }

    private void OnStruck()
    {
        Strike(Attack, guardian.ThrustSide);
    }
}
