using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildPermissionEditor : WindowFrame
{
    private static readonly IReadOnlyList<PermissionToggle> Toggles =
    [
        new(GuildPermissions.Speak, "guild.permission.speak"),
        new(GuildPermissions.Manage, "guild.permission.manage"),
        new(GuildPermissions.ViewVault, "guild.permission.view-vault"),
        new(GuildPermissions.Deposit, "guild.permission.deposit"),
        new(GuildPermissions.Take, "guild.permission.take"),
        new(GuildPermissions.Recruit, "guild.permission.recruit"),
        new(GuildPermissions.Kick, "guild.permission.kick"),
        new(GuildPermissions.Motto, "guild.permission.motto"),
        new(GuildPermissions.Disband, "guild.permission.disband"),
        new(GuildPermissions.LeaderMark, "guild.permission.leader-mark"),
    ];

    private static readonly GuildPermissions ToggledBits =
        Toggles.Aggregate(GuildPermissions.None, (bits, toggle) => bits | toggle.Bit);

    private readonly Dictionary<GuildPermissions, CheckBox> _checkBoxes = [];

    private GuildMember? _member;

    private bool _canChange;

    [Signal]
    public delegate void ConfirmRequestedEventHandler(uint characterId, GuildPermissions permission);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Label MemberNameLabel { get; set; } = null!;

    [Export] public Container ToggleRows { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Hide;
        ConfirmButton.Pressed += Confirm;
    }

    public void Setup(Localizer localizer)
    {
        foreach (var toggle in Toggles)
        {
            var checkBox = new CheckBox { FocusMode = FocusModeEnum.None };

            localizer.Bind(checkBox, Button.PropertyName.Text, new LocalizedText(toggle.TextKey));
            checkBox.Toggled += _ => EnableConfirmButton();
            ToggleRows.AddChild(checkBox);
            _checkBoxes[toggle.Bit] = checkBox;
        }
    }

    public void Open(GuildMember member)
    {
        LoadMember(member, true);
        Show();
    }

    public void Refresh(GuildMember member, bool canChange)
    {
        if (_member?.CharacterId == member.CharacterId && _member.Permission == member.Permission)
        {
            _canChange = canChange;
            EnableCheckBoxes();

            return;
        }

        LoadMember(member, canChange);
    }

    private void LoadMember(GuildMember member, bool canChange)
    {
        _member = member;
        _canChange = canChange;
        MemberNameLabel.Text = member.Name;

        foreach (var (bit, checkBox) in _checkBoxes)
        {
            checkBox.SetPressedNoSignal((member.Permission & bit) == bit);
        }

        EnableCheckBoxes();
    }

    private void EnableCheckBoxes()
    {
        foreach (var checkBox in _checkBoxes.Values)
        {
            checkBox.Disabled = !_canChange;
        }

        EnableConfirmButton();
    }

    private void EnableConfirmButton()
    {
        ConfirmButton.Disabled = !_canChange || _member == null || ReadPermission(_member) == _member.Permission;
    }

    private GuildPermissions ReadPermission(GuildMember member)
    {
        var toggled = _checkBoxes.Where(pair => pair.Value.ButtonPressed)
            .Aggregate(GuildPermissions.None, (bits, pair) => bits | pair.Key);

        return (member.Permission & ~ToggledBits) | toggled;
    }

    private void Confirm()
    {
        if (_canChange && _member != null)
        {
            EmitSignal(SignalName.ConfirmRequested, _member.CharacterId, Variant.From(ReadPermission(_member)));
        }
    }

    private record PermissionToggle(GuildPermissions Bit, string TextKey);
}
