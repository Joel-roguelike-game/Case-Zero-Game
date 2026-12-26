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
    public float dashDamagePercent = 270f;
    public float dashWidth = 1.5f;

    private PlayerMovement movement;
    private float lastAttackTime = -999f;

    public override string Details =>
        $"El primer ataque es un dash de {dashDistance:0.#} m hacia el cursor que daña a todos los que atraviesa un {dashDamagePercent:0.#} %, sin recibir daño. " +
        $"Vuelve a estar listo tras {restTime:0.#} s sin atacar cuerpo a cuerpo.";

    public override bool BlocksAttacks => movement.IsLunging;

    protected override void OnEquip()
    {
        movement = owner.GetComponent<PlayerMovement>();
    }

    public override bool StartAttack(Vector2 direction)
    {
        bool rested = Time.time >= lastAttackTime + restTime;
        lastAttackTime = Time.time;

        // En mitad de la esquiva no puede empezar otro dash: da un golpe normal
        if (!rested || movement.isDashing)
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
