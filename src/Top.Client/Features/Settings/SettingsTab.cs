using Godot;

namespace Top.Client.Features.Settings;

public abstract partial class SettingsTab : VBoxContainer
{
    public abstract void ResetToDefaults();
}
