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

    public override string PassiveText => Texts.Get("itemPassive.RoomFocus", focusPercent);

    public override void OnRoomStarted()
    {
        owner.RestoreFocus(owner.maxFocus.Current * focusPercent / 100f);
    }
}
