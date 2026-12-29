using UnityEngine;

/*
 * ItemParryStamina (Espejo agrietado)
 *
 * Un parry acertado devuelve energía, una vez aunque bloquee varios ataques.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Parry stamina")]
public class ItemParryStamina : SOItem
{
    [Header("Pasiva")]
    public float staminaPercent = 20f;

    private bool used;

    public override string PassiveText =>
        Texts.Get("itemPassive.ParryStamina", staminaPercent);

    public override void OnParry()
    {
        used = false;
    }

    // La Represalia de Caela también cuenta como un parry
    public override void OnActiveUsed(float focus)
    {
        used = false;
    }

    public override void OnParrySuccess()
    {
        if (used)
            return;

        used = true;
        float max = owner.maxStamina.Current;
        owner.currentStamina = Mathf.Min(owner.currentStamina + (max * staminaPercent / 100f), max);
    }
}
