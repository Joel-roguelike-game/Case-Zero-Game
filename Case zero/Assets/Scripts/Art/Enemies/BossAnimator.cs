/*
 * BossAnimator
 *
 * Lo común a los jefes. Cada uno dice con CurrentAttack y Step qué está haciendo, y su clase hija
 * solo tiene que decir qué fila toca.
 *
 * No tienen animación de recibir daño. Esa fila es la de aturdido: en cada umbral, al romperse su
 * estabilidad y cuando se aturden solos.
 */
public abstract class BossAnimator : EnemyAnimator
{
    private const float ActionSpeed = 8f;
    private const float StunSpeed = 3f;

    private Boss boss;
    private EnemyCombat combat;

    protected override void Awake()
    {
        base.Awake();
        boss = GetComponent<Boss>();
        combat = GetComponent<EnemyCombat>();
        boss.Struck += OnBossStruck;
    }

    protected override bool ShowsHurt => false;

    // La fila de un ataque mientras carga, embiste o dura
    protected abstract int GetRow(string attack, Boss.AttackStep step);

    // La del instante en que golpea
    protected virtual int GetStrikeRow(string attack) => Attack;

    protected override bool ChooseAction()
    {
        if (combat.IsParalyzed)
            return Repeat(Hurt, StunSpeed);

        if (boss.Step == Boss.AttackStep.None)
            return false;

        // En la embestida mira hacia donde va, y de eso se encarga EnemyAnimator
        if (boss.Step != Boss.AttackStep.Dash)
        {
            // Con varios golpes seguidos, cada uno se ve entero antes de cargar el siguiente
            if (IsPlayingOnce)
                return true;

            Face(PlayerSide);
        }

        return Repeat(GetRow(boss.CurrentAttack, boss.Step), ActionSpeed);
    }

    private void OnBossStruck()
    {
        Strike(GetStrikeRow(boss.LastAttack), PlayerSide);
    }
}
