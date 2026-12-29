using UnityEngine;

/*
 * ItemPureHeart (Corazón puro)
 *
 * Una cura de emergencia por piso. No evita un golpe mortal.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Pure heart")]
public class ItemPureHeart : SOItem
{
    [Header("Pasiva")]
    public float triggerPercent = 25f;
    public float healToPercent = 50f;

    private int usedFloor;

    public override string PassiveText =>
        Texts.Get("itemPassive.PureHeart", triggerPercent, healToPercent);

    public override void OnDamaged()
    {
        int floor = RunManager.Instance.Floor;
        float max = owner.maxHP.Current;

        if (usedFloor == floor || owner.currentHp >= max * triggerPercent / 100f)
            return;

        usedFloor = floor;
        owner.currentHp = max * healToPercent / 100f;
    }
}
