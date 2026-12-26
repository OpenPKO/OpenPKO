using Godot;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Repair;

public class RepairState
{
    private const int ConsumableTypeId = 31;

    private bool _closesBag;

    public bool IsActive { get; private set; }

    public static bool CanRepair(ItemEntry item)
    {
        return item.TypeId < ConsumableTypeId;
    }

    public static bool EndsOnPress(MouseButton button, bool isOverControl)
    {
        return button == MouseButton.Right || (button == MouseButton.Left && !isOverControl);
    }

    public void Start(bool isBagOpen)
    {
        if (!IsActive)
        {
            _closesBag = !isBagOpen;
        }

        IsActive = true;
    }

    public RepairStateEnd End()
    {
        if (!IsActive)
        {
            return new RepairStateEnd(false, false);
        }

        IsActive = false;

        return new RepairStateEnd(true, _closesBag);
    }
}
