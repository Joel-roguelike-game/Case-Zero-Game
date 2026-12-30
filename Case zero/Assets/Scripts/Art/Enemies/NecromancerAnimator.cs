/*
 * NecromancerAnimator
 *
 * Necromancer: levanta el báculo justo antes de que aparezcan los invocados. El resto de la
 * invocación, que dura mucho más, está quieto. De cerca golpea como los demás.
 */
public class NecromancerAnimator : EnemyAnimator
{
    private const int Summon = 6;
    private const float SummonTime = 1.5f;

    private EnemyNecromancerAI necromancer;

    protected override void Awake()
    {
        base.Awake();
        necromancer = GetComponent<EnemyNecromancerAI>();
    }

    protected override bool ChooseAction()
    {
        if (necromancer.SummonLeft <= SummonTime)
            return Prepare(Summon, SummonTime, PlayerSide);

        return base.ChooseAction();
    }
}
