using Godot;
using Top.Client.Core;

namespace Top.Client.Tools.Debug.Mounts;

public class MountsFeature : DebugFeature
{
    private readonly ClientSettings _settings;

    public MountsFeature(ClientSettings settings)
    {
        _settings = settings;
        IsOn = settings.AreMountsShown;
    }

    public override string DisplayName => "Show mounts";

    public override DebugGroup Group => DebugGroup.Characters;

    public override bool IsAvailable(Node? scene)
    {
        return true;
    }

    protected override void Enable(Node? scene)
    {
        _settings.ChangeMountsShown(true);
    }

    protected override void Disable()
    {
        _settings.ChangeMountsShown(false);
    }
}
