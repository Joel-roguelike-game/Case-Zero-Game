using UnityEngine;

/*
 * ItemRoomFocus (Chapa de detective polvorienta)
 *
 * Focus al empezar cada sala.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Room focus")]
public class ItemRoomFocus : SOItem
{
    [Header("Pasiva")]
    public float focusPercent = 15f;

    public override string PassiveText => $"Al empezar cada sala, recuperas un {focusPercent:0.#} % de tu focus máximo.";

    public override void OnRoomStarted()
    {
        owner.RestoreFocus(owner.maxFocus.Current * focusPercent / 100f);
    }
}
