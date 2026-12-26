using UnityEngine;

/*
 * ItemLongBreak (Fatiga al contacto)
 *
 * La estabilidad rota tarda más en recuperarse.
 */
[CreateAssetMenu(fileName = "Item", menuName = "Items/Long break")]
public class ItemLongBreak : SOItem
{
    [Header("Pasiva")]
    public float extraSeconds = 2.5f;

    public override string PassiveText => $"La estabilidad de los enemigos sigue rota {extraSeconds:0.#} s más.";

    public override float ExtraBrokenTime => extraSeconds;
}
