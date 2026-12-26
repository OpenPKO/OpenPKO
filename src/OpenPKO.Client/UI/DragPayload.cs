using Godot;

namespace OpenPKO.Client.UI;

public partial class DragPayload : RefCounted
{
    public DragSource Source { get; init; }

    public int Slot { get; init; }

    public int SkillId { get; init; }

    public int ItemId { get; init; }

    public static DragPayload? From(Variant data)
    {
        return data.Obj as DragPayload;
    }
}
