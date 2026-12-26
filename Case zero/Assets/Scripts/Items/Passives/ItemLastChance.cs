using UnityEngine;

/*
 * ItemLastChance (Corazón inquebrantable)
 *
 * Evita una muerte. Se recarga al matar a un jefe.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Last chance")]
public class ItemLastChance : SOItem
{
    [Header("Pasiva")]
    public float invulnerableTime = 4f;

    // Se conserva aunque el objeto se deje en el suelo: volver a cogerlo no lo recarga
    private bool used;

    public override string PassiveText =>
        $"Una vez, un golpe mortal te deja con 1 de vida y te hace invulnerable durante {invulnerableTime:0.#} s. Se recarga al matar a un jefe.\n" +
        $"<b>{(used ? "Gastado" : "Listo")}</b>";

    public override bool PreventDeath()
    {
        if (used)
            return false;

        used = true;
        owner.currentHp = 1f;
        owner.GetComponent<PlayerHealth>().StartSkillInvulnerability(invulnerableTime);
        return true;
    }

    public override void OnKill(EnemyCombat enemy)
    {
        if (enemy.IsBoss)
            used = false;
    }
}
