/*
 * BaseDotInstance
 *
 * Un daño con el tiempo sobre un enemigo. Lo guarda y lo hace avanzar EnemyDotController.
 */
public abstract class BaseDotInstance
{
    protected float tickTimer;

    // Pausado sigue en el enemigo, pero no le hace daño
    public virtual bool IsPaused => false;
    public abstract bool IsFinished { get; }

    public abstract void Tick(EnemyCombat enemy);
}
