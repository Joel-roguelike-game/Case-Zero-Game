using UnityEngine;

/*
 * KatanaPassive
 *
 * Tras 2 s sin atacar cuerpo a cuerpo, el siguiente ataque es un dash corto hacia el
 * cursor que daña a todo lo que atraviesa. No se puede atacar mientras dura, y la
 * invulnerabilidad sigue un momento después: el dash deja al jugador entre enemigos.
 */
public class KatanaPassive : WeaponPassive
{
    [Tooltip("Segundos sin atacar cuerpo a cuerpo para recuperar el dash.")]
    public float restTime = 2f;
    public float dashDistance = 3f;
    public float dashDuration = 0.14f;
    [Tooltip("Segundos de invulnerabilidad después de terminar el dash.")]
    public float extraInvulnerability = 0.2f;
    public float dashDamagePercent = 300f;
    public float dashWidth = 1.5f;

    private PlayerMovement movement;
    private float lastAttackTime = -999f;

    public override string Details =>
        Texts.Get("weaponPassive.Katana", dashDistance, dashDamagePercent, restTime);

    public override bool BlocksAttacks => movement.IsLunging;

    public override bool IsSpecialAttack => isLunge;
    private bool isLunge;

    protected override void OnEquip()
    {
        movement = owner.GetComponent<PlayerMovement>();
    }

    public override bool StartAttack(Vector2 direction)
    {
        bool rested = Time.time >= lastAttackTime + restTime;
        lastAttackTime = Time.time;

        // En mitad de la esquiva no puede empezar otro dash: da un golpe normal
        isLunge = rested && !movement.isDashing;

        if (!isLunge)
            return false;

        // El golpe cubre de una vez todo el recorrido, y el cuerpo del jugador al llegar
        MeleeHit hit = handler.CreateMeleeHit();
        hit.shape = MeleeShape.Thrust;
        hit.reach = dashDistance + 1f;
        hit.width = dashWidth;
        hit.damagePercent = dashDamagePercent;
        handler.Strike(direction, hit);

        // Los 0,05 s de margen cubren el último paso de la física
        owner.GetComponent<PlayerHealth>().StartSkillInvulnerability(dashDuration + 0.05f + extraInvulnerability);
        movement.Lunge(direction, dashDistance, dashDuration);
        return true;
    }
}
