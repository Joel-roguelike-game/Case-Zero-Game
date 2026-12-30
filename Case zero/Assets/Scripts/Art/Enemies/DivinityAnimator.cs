/*
 * DivinityAnimator
 *
 * Fallen Divinity: abre los brazos con cada oleada de cuchillas y al golpear en círculo. Las
 * cuchillas no están en su dibujo: son las de verdad.
 */
public class DivinityAnimator : EnemyAnimator
{
    private const int Cast = 6;

    private EnemyDivinityAI divinity;

    protected override void Awake()
    {
        base.Awake();
        divinity = GetComponent<EnemyDivinityAI>();
        divinity.Struck += OnStruck;
    }

    protected override bool ChooseAction()
    {
        // Una vuelta por oleada
        if (divinity.IsCasting)
            return Repeat(Cast, art.frameCounts[Cast] / divinity.waveInterval);

        return divinity.IsStriking && Prepare(Windup, divinity.strikeWarning, PlayerSide);
    }

    private void OnStruck()
    {
        Strike(Attack, PlayerSide);
    }
}
