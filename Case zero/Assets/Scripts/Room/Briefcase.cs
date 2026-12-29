using UnityEngine;

/*
 * Briefcase (maletín)
 *
 * El cofre del juego. Al abrirlo da oro y deja un objeto a su lado, con la rareza según el
 * piso. RoomCombat lo crea al completar las salas que lo tienen.
 */
public class Briefcase : Interactable
{
    private static readonly Vector2 Size = new Vector2(1.8f, 1.2f);
    private static readonly Vector2 ItemOffset = new Vector2(2.6f, 0f);
    private static readonly Color ClosedColor = new Color(0.5f, 0.3f, 0.15f);
    private static readonly Color OpenedColor = new Color(0.25f, 0.18f, 0.12f);

    public Vector2Int GoldRange { get; private set; }
    public bool IsOpened { get; private set; }

    protected override bool CanInteract => !IsOpened;

    // Lo que ocupan un maletín con ese centro y el objeto que deja a su lado al abrirlo
    public static Rect GetArea(Vector2 center) => new Rect(center - (Size / 2f), Size + ItemOffset);

    public static Briefcase Create(Vector2 position, Vector2Int goldRange)
    {
        Briefcase briefcase = Create<Briefcase>(position, Size, ClosedColor, () => Texts.Get("place.case"));
        briefcase.GoldRange = goldRange;
        return briefcase;
    }

    protected override void Interact()
    {
        Open();
    }

    public void Open()
    {
        if (IsOpened)
            return;

        IsOpened = true;
        int gold = Random.Range(GoldRange.x, GoldRange.y + 1);
        player.GainGold(gold);

        SOItem item = SOItem.Roll(player.Items, RunManager.Instance.Floor);

        // null si ya lleva todos los que existen
        if (item != null)
            ItemPickup.Create(item, (Vector2)transform.position + ItemOffset);

        SetLook(() => "", OpenedColor);
        ShowMessage(Texts.Get("place.caseGold", gold));
        CombatDebug.CaseOpened(this, gold, item);
    }
}
