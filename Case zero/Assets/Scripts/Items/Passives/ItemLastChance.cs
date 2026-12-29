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
        Texts.Get("itemPassive.LastChance", invulnerableTime) + "\n" +
        $"<b>{Texts.Get(used ? "itemPassive.LastChance.used" : "itemPassive.LastChance.ready")}</b>";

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
