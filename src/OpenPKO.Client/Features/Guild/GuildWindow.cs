using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildWindow : WindowFrame
{
    private const string ApplicantsTabKey = "guild.tab.applicants";

    private const string NumberFormat = "N0";

    private const string UnknownGold = "—";

    private const float EditorGap = 8;

    private const int LongestMottoBytes = 49;

    private const char FullWidthSpace = (char)0x3000;

    private const string SelectMemberKey = "guild.restriction.select-member";

    private const string SelectApplicantKey = "guild.restriction.select-applicant";

    private readonly List<GuildMemberRow> _rows = [];

    private Localizer _localizer = null!;

    private GuildMemberList _members = new GuildMemberList();

    private GuildSummary? _summary;

    private IReadOnlyList<GuildApplicant> _applicants = [];

    private uint _playerId;

    private Vault? _vault;

    private CharacterInventory? _inventory;

    private bool _isVaultRequested;

    private bool _isVaultLogRequested;

    private GuildRowOrder _memberOrder = GuildRowOrder.Fixed;

    private GuildRowOrder _applicantOrder = GuildRowOrder.Fixed;

    private uint? _selectedMemberId;

    private uint? _selectedApplicantId;

    private Action? _confirmAction;

    private TextRequest? _textRequest;

    private string? _faultyText;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void MemberMenuRequestedEventHandler(string memberName, Vector2 position);

    [Signal]
    public delegate void ApproveRequestedEventHandler(uint characterId);

    [Signal]
    public delegate void RejectRequestedEventHandler(uint characterId);

    [Signal]
    public delegate void KickRequestedEventHandler(uint characterId);

    [Signal]
    public delegate void PermissionChangeRequestedEventHandler(uint characterId, GuildPermissions permission);

    [Signal]
    public delegate void MottoChangeRequestedEventHandler(string motto);

    [Signal]
    public delegate void LeaveRequestedEventHandler();

    [Signal]
    public delegate void DisbandRequestedEventHandler(string password);

    [Signal]
    public delegate void VaultRequestedEventHandler();

    [Signal]
    public delegate void VaultLogRequestedEventHandler();

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Button MembersTab { get; set; } = null!;

    [Export] public Button ApplicantsTab { get; set; } = null!;

    [Export] public Button VaultTab { get; set; } = null!;

    [Export] public Button LogsTab { get; set; } = null!;

    [Export] public Label GuildNameLabel { get; set; } = null!;

    [Export] public Label LeaderLabel { get; set; } = null!;

    [Export] public Label MemberCountLabel { get; set; } = null!;

    [Export] public Label OnlineCountLabel { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label ExperienceLabel { get; set; } = null!;

    [Export] public Control VaultGoldLine { get; set; } = null!;

    [Export] public Label VaultGoldLabel { get; set; } = null!;

    [Export] public Label MottoLabel { get; set; } = null!;

    [Export] public Button NameHeading { get; set; } = null!;

    [Export] public Button JobHeading { get; set; } = null!;

    [Export] public Button LevelHeading { get; set; } = null!;

    [Export] public GuildSortArrows NameArrows { get; set; } = null!;

    [Export] public GuildSortArrows JobArrows { get; set; } = null!;

    [Export] public GuildSortArrows LevelArrows { get; set; } = null!;

    [Export] public Control Headings { get; set; } = null!;

    [Export] public Control RowScroll { get; set; } = null!;

    [Export] public VaultView VaultView { get; set; } = null!;

    [Export] public VaultLogView VaultLogView { get; set; } = null!;

    [Export] public Container Rows { get; set; } = null!;

    [Export] public Label EmptyLabel { get; set; } = null!;

    [Export] public PackedScene RowScene { get; set; } = null!;

    [Export] public Button MottoButton { get; set; } = null!;

    [Export] public Button LeaveButton { get; set; } = null!;

    [Export] public Button DisbandButton { get; set; } = null!;

    [Export] public Button PermissionsButton { get; set; } = null!;

    [Export] public Button KickButton { get; set; } = null!;

    [Export] public Button RejectButton { get; set; } = null!;

    [Export] public Button ApproveButton { get; set; } = null!;

    [Export] public VaultGoldActions VaultGoldActions { get; set; } = null!;

    [Export] public VaultLogPager VaultLogPager { get; set; } = null!;

    [Export] public GuildPermissionEditor PermissionEditor { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public TextPopup TextPopup { get; set; } = null!;

    [Export] public MessagePopup FaultPopup { get; set; } = null!;

    public bool IsVaultOpen => VaultView.IsVisibleInTree();

    private string GuildName => _summary?.GuildName ?? string.Empty;

    private bool IsMembersTab => MembersTab.ButtonPressed;

    private bool IsApplicantsTab => ApplicantsTab.ButtonPressed;

    private bool IsVaultTab => VaultTab.ButtonPressed;

    private bool IsLogsTab => LogsTab.ButtonPressed;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        MembersTab.Pressed += ShowTab;
        ApplicantsTab.Pressed += ShowTab;
        VaultTab.Pressed += ShowTab;
        LogsTab.Pressed += ShowTab;
        NameHeading.Pressed += () => Sort(GuildSortColumn.Name);
        JobHeading.Pressed += () => Sort(GuildSortColumn.Job);
        LevelHeading.Pressed += () => Sort(GuildSortColumn.Level);
        MottoButton.Pressed += OpenMottoPopup;
        LeaveButton.Pressed += ConfirmLeave;
        DisbandButton.Pressed += OpenDisbandPopup;
        PermissionsButton.Pressed += TogglePermissionEditor;
        KickButton.Pressed += ConfirmKick;
        RejectButton.Pressed += Reject;
        ApproveButton.Pressed += Approve;
        PermissionEditor.ConfirmRequested += ChangePermission;
        ConfirmPopup.Confirmed += () => _confirmAction?.Invoke();
        TextPopup.Confirmed += ConfirmText;
        FaultPopup.PopupHide += ReopenTextPopup;
        ItemRectChanged += PlacePermissionEditor;
        PermissionEditor.ItemRectChanged += PlacePermissionEditor;
        VisibilityChanged += CloseActionsOnHide;
    }

    public void Setup(ItemTable itemTable, ItemTooltipMapper itemTooltipMapper, TextureCache textureCache,
        Localizer localizer)
    {
        _localizer = localizer;
        PermissionEditor.Setup(localizer);
        VaultView.Setup(itemTable, itemTooltipMapper, textureCache, localizer);
        VaultLogView.Setup(itemTable, localizer);
        VaultGoldActions.Setup(localizer);
    }

    public void SetPlayer(CharacterState player)
    {
        VaultView.SetPlayer(player);
        VaultGoldActions.SetPlayer(player);
    }

    public void ShowGuild(GuildSummary summary, IReadOnlyList<GuildApplicant> applicants, GuildMemberList members,
        uint playerId, Vault vault, CharacterInventory inventory)
    {
        _vault = vault;
        _inventory = inventory;
        _summary = summary;
        _applicants = applicants;
        _members = members;
        _playerId = playerId;

        Show();
        Refresh();
    }

    public void ChangeMotto(string motto)
    {
        if (_summary == null)
        {
            return;
        }

        _summary = _summary with { Motto = motto };

        if (Visible)
        {
            MottoLabel.Text = motto;
        }
    }

    public void Refresh()
    {
        if (!Visible || _summary == null)
        {
            return;
        }

        GuildNameLabel.Text = _summary.GuildName;
        LeaderLabel.Text = _summary.LeaderName;
        MemberCountLabel.Text = string.Create(CultureInfo.InvariantCulture,
            $"{_members.Members.Count} / {_summary.MemberMax}");
        OnlineCountLabel.Text = _members.OnlineCount.ToString(CultureInfo.InvariantCulture);
        LevelLabel.Text = _summary.Level.ToString(CultureInfo.InvariantCulture);
        ExperienceLabel.Text = _summary.Experience.ToString(NumberFormat, CultureInfo.InvariantCulture);
        MottoLabel.Text = _summary.Motto;
        _localizer.Bind(ApplicantsTab, Button.PropertyName.Text, new LocalizedText(ApplicantsTabKey,
            new Dictionary<string, object> { ["count"] = _applicants.Count }));

        ShowTab();
        RequestVault();
    }

    public void RefreshVault()
    {
        if (!Visible || _vault is not { } vault || _inventory is not { } inventory)
        {
            return;
        }

        VaultGoldLine.Visible = vault.HasViewPermission;
        VaultGoldLabel.Text = vault.Gold?.ToString(NumberFormat, CultureInfo.InvariantCulture) ?? UnknownGold;
        VaultGoldActions.ShowVault(vault);

        if (IsVaultOpen)
        {
            VaultView.ShowVault(vault, inventory);
        }

        VaultLogPager.Visible = IsLogsTab && vault.Log.PageCount > 0;

        if (IsLogsTab)
        {
            VaultLogView.ShowLog(vault.Log);
            VaultLogPager.ShowLog(vault.Log);
        }
    }

    private void RequestVault()
    {
        var hasPermission = _vault is { HasViewPermission: true };

        if (hasPermission && !_isVaultRequested)
        {
            EmitSignal(SignalName.VaultRequested);
        }

        _isVaultRequested = hasPermission;
    }

    private void ShowTab()
    {
        var hasVaultPermission = _vault is { HasViewPermission: true };

        VaultTab.Visible = hasVaultPermission;
        LogsTab.Visible = hasVaultPermission;

        if ((IsVaultTab || IsLogsTab) && !hasVaultPermission)
        {
            MembersTab.ButtonPressed = true;
        }

        var hasRows = IsMembersTab || IsApplicantsTab;

        Headings.Visible = hasRows;
        RowScroll.Visible = hasRows;
        VaultView.Visible = IsVaultTab;
        VaultLogView.Visible = IsLogsTab;
        VaultGoldActions.Visible = IsVaultTab;

        RefreshVault();

        if (hasRows)
        {
            ShowRows();
        }
        else
        {
            RefreshActions();
        }

        RequestVaultLog();
    }

    private void RequestVaultLog()
    {
        if (IsLogsTab && !_isVaultLogRequested)
        {
            EmitSignal(SignalName.VaultLogRequested);
        }

        _isVaultLogRequested = IsLogsTab;
    }

    private void ShowRows()
    {
        var isMembers = IsMembersTab;
        var order = isMembers ? _memberOrder : _applicantOrder;
        var rows = order.Sort(isMembers
            ? _members.Members.Select(member => GuildRow.FromMember(member, _members.IsLeader(member.CharacterId),
                member.CharacterId == _playerId))
            : _applicants.Select(GuildRow.FromApplicant));
        var selectedId = isMembers ? _selectedMemberId : _selectedApplicantId;

        while (_rows.Count < rows.Count)
        {
            _rows.Add(AddRow());
        }

        for (var index = 0; index < _rows.Count; index++)
        {
            var row = _rows[index];

            row.Visible = index < rows.Count;

            if (index < rows.Count)
            {
                row.FillRow(rows[index], isMembers);
                row.SetPressedNoSignal(rows[index].CharacterId == selectedId);
            }
        }

        EmptyLabel.Visible = !isMembers && rows.Count == 0;
        MarkSortedHeading(order);
        RefreshActions();
    }

    private void RefreshActions()
    {
        var isMembers = IsMembersTab;

        MottoButton.Visible = HasPermission(GuildPermissions.Motto);
        LeaveButton.Visible = CanLeave();
        DisbandButton.Visible = HasPermission(GuildPermissions.Disband);

        PermissionsButton.Visible = isMembers && HasPermission(GuildPermissions.Manage);
        RestrictButton(PermissionsButton, FindPermissionRestrictionKey(_selectedMemberId));
        KickButton.Visible = isMembers && HasPermission(GuildPermissions.Kick);
        RestrictButton(KickButton, FindKickRestrictionKey(_selectedMemberId));

        var applicantKey = FindSelectedApplicant() == null ? SelectApplicantKey : null;
        var canRecruit = HasPermission(GuildPermissions.Recruit);

        RejectButton.Visible = IsApplicantsTab && canRecruit;
        RestrictButton(RejectButton, applicantKey);
        ApproveButton.Visible = IsApplicantsTab && canRecruit;
        RestrictButton(ApproveButton, applicantKey);

        RefreshPermissionEditor();
    }

    private bool HasPermission(GuildPermissions permission)
    {
        return _members.HasPermission(_playerId, permission);
    }

    private bool CanLeave()
    {
        return _members.Find(_playerId) != null && !_members.IsLeader(_playerId);
    }

    private string? FindKickRestrictionKey(uint? characterId)
    {
        if (characterId is not { } id || _members.Find(id) == null)
        {
            return SelectMemberKey;
        }

        if (id == _playerId)
        {
            return "guild.restriction.own-row";
        }

        return _members.IsLeader(id) ? "guild.restriction.leader-kick" : null;
    }

    private string? FindPermissionRestrictionKey(uint? characterId)
    {
        if (characterId is not { } id || _members.Find(id) == null)
        {
            return SelectMemberKey;
        }

        return _members.IsLeader(id) ? "guild.restriction.leader-permission" : null;
    }

    private void RestrictButton(Button button, string? reasonKey)
    {
        button.Disabled = reasonKey != null;
        button.TooltipText = reasonKey != null ? _localizer.Text(reasonKey) : string.Empty;
    }

    private void RefreshPermissionEditor()
    {
        if (!PermissionEditor.Visible)
        {
            return;
        }

        if (!IsMembersTab || !HasPermission(GuildPermissions.Manage) || _selectedMemberId is not { } id
            || _members.Find(id) is not { } member)
        {
            PermissionEditor.Hide();

            return;
        }

        PermissionEditor.Refresh(member, FindPermissionRestrictionKey(id) == null);
    }

    private GuildApplicant? FindSelectedApplicant()
    {
        return _applicants.FirstOrDefault(applicant => applicant.CharacterId == _selectedApplicantId);
    }

    private void Approve()
    {
        if (HasPermission(GuildPermissions.Recruit) && FindSelectedApplicant() is { } applicant)
        {
            EmitSignal(SignalName.ApproveRequested, applicant.CharacterId);
        }
    }

    private void Reject()
    {
        if (HasPermission(GuildPermissions.Recruit) && FindSelectedApplicant() is { } applicant)
        {
            EmitSignal(SignalName.RejectRequested, applicant.CharacterId);
        }
    }

    private bool CanKick(uint? characterId)
    {
        return HasPermission(GuildPermissions.Kick) && FindKickRestrictionKey(characterId) == null;
    }

    private bool CanChangePermission(uint? characterId)
    {
        return HasPermission(GuildPermissions.Manage) && FindPermissionRestrictionKey(characterId) == null;
    }

    private void ConfirmKick()
    {
        if (!CanKick(_selectedMemberId) || _selectedMemberId is not { } characterId
            || _members.Find(characterId) is not { } member)
        {
            return;
        }

        OpenConfirm("guild.kick", new Dictionary<string, object> { ["name"] = member.Name }, () =>
        {
            if (CanKick(characterId))
            {
                EmitSignal(SignalName.KickRequested, characterId);
            }
        });
    }

    private void ConfirmLeave()
    {
        if (!CanLeave())
        {
            return;
        }

        OpenConfirm("guild.leave", new Dictionary<string, object> { ["guild"] = GuildName }, () =>
        {
            if (CanLeave())
            {
                EmitSignal(SignalName.LeaveRequested);
            }
        });
    }

    private void OpenConfirm(string keyPrefix, IReadOnlyDictionary<string, object> arguments, Action confirm)
    {
        _confirmAction = confirm;
        ConfirmPopup.Open(_localizer.Text($"{keyPrefix}.title"), _localizer.Text($"{keyPrefix}.question", arguments),
            _localizer.Text($"{keyPrefix}.confirm"), true);
    }

    private void OpenMottoPopup()
    {
        if (!HasPermission(GuildPermissions.Motto))
        {
            return;
        }

        OpenTextPopup(new TextRequest("guild.motto", LongestMottoBytes, false, FindMottoFaultKey, motto =>
        {
            if (HasPermission(GuildPermissions.Motto))
            {
                EmitSignal(SignalName.MottoChangeRequested, motto);
            }
        }), string.Empty);
    }

    private void OpenDisbandPopup()
    {
        if (!HasPermission(GuildPermissions.Disband))
        {
            return;
        }

        OpenTextPopup(new TextRequest("guild.disband", 0, true, FindDisbandPasswordFaultKey, password =>
        {
            if (HasPermission(GuildPermissions.Disband))
            {
                EmitSignal(SignalName.DisbandRequested, password);
            }
        }), string.Empty);
    }

    private void OpenTextPopup(TextRequest request, string text)
    {
        _textRequest = request;

        TextPopup.Open(_localizer.Text($"{request.KeyPrefix}.title"),
            _localizer.Text($"{request.KeyPrefix}.message", new Dictionary<string, object> { ["guild"] = GuildName }),
            _localizer.Text($"{request.KeyPrefix}.confirm"), request.MaximumLength, request.IsSecret,
            request.IsSecret, text);
    }

    private void ConfirmText(string text)
    {
        if (_textRequest is not { } request)
        {
            return;
        }

        if (request.FindFaultKey(text) is { } faultKey)
        {
            _faultyText = text;
            FaultPopup.Open(_localizer.Text($"{request.KeyPrefix}.title"), _localizer.Text(faultKey));

            return;
        }

        request.Send(text);
    }

    private void ReopenTextPopup()
    {
        if (_faultyText is not { } text || _textRequest is not { } request || !Visible)
        {
            return;
        }

        _faultyText = null;
        OpenTextPopup(request, text);
    }

    private static string? FindMottoFaultKey(string motto)
    {
        if (!motto.All(IsMottoCharacter))
        {
            return "guild.fault.motto-character";
        }

        return ServerText.CountBytes(motto) > LongestMottoBytes ? "guild.fault.motto-too-long" : null;
    }

    private static bool IsMottoCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || (!char.IsAscii(character) && character != FullWidthSpace);
    }

    private static string? FindDisbandPasswordFaultKey(string password)
    {
        if (password.Length == 0)
        {
            return "guild.fault.password-empty";
        }

        return password.Contains('\'') ? "guild.fault.password-apostrophe" : null;
    }

    private void TogglePermissionEditor()
    {
        if (PermissionEditor.Visible)
        {
            PermissionEditor.Hide();

            return;
        }

        if (!CanChangePermission(_selectedMemberId) || _selectedMemberId is not { } characterId
            || _members.Find(characterId) is not { } member)
        {
            return;
        }

        PermissionEditor.Open(member);
        PlacePermissionEditor();
    }

    private void ChangePermission(uint characterId, GuildPermissions permission)
    {
        if (CanChangePermission(characterId))
        {
            EmitSignal(SignalName.PermissionChangeRequested, characterId, Variant.From(permission));
        }
    }

    private void PlacePermissionEditor()
    {
        if (!PermissionEditor.Visible)
        {
            return;
        }

        var area = GetViewportRect().Size;
        var right = GlobalPosition.X + Size.X + EditorGap;
        var left = GlobalPosition.X - EditorGap - PermissionEditor.Size.X;
        var x = right + PermissionEditor.Size.X <= area.X ? right : left;

        PermissionEditor.GlobalPosition = new Vector2(x, GlobalPosition.Y);
    }

    private void CloseActionsOnHide()
    {
        if (Visible)
        {
            return;
        }

        _isVaultRequested = false;
        _isVaultLogRequested = false;
        PermissionEditor.Hide();
        ConfirmPopup.Hide();
        _faultyText = null;
        TextPopup.Hide();
        FaultPopup.Hide();
    }

    private void MarkSortedHeading(GuildRowOrder order)
    {
        MarkHeading(NameHeading, NameArrows, order, GuildSortColumn.Name);
        MarkHeading(JobHeading, JobArrows, order, GuildSortColumn.Job);
        MarkHeading(LevelHeading, LevelArrows, order, GuildSortColumn.Level);
    }

    private static void MarkHeading(Button heading, GuildSortArrows arrows, GuildRowOrder order,
        GuildSortColumn column)
    {
        var isSorted = order.Column == column;

        heading.ThemeTypeVariation = isSorted ? GuildWindowStyle.SortedHeading : GuildWindowStyle.Heading;
        arrows.IsDescending = isSorted ? order.IsDescending : null;
    }

    private void Sort(GuildSortColumn column)
    {
        if (IsMembersTab)
        {
            _memberOrder = _memberOrder.Toggle(column);
        }
        else
        {
            _applicantOrder = _applicantOrder.Toggle(column);
        }

        ShowRows();
    }

    private void SelectRow(GuildMemberRow row)
    {
        if (IsMembersTab)
        {
            _selectedMemberId = row.Row.CharacterId;
        }
        else
        {
            _selectedApplicantId = row.Row.CharacterId;
        }

        ShowRows();
    }

    private void RequestMemberMenu(uint characterId, Vector2 position)
    {
        if (IsMembersTab && characterId != _playerId && _members.Find(characterId) is { IsOnline: true } member)
        {
            EmitSignal(SignalName.MemberMenuRequested, member.Name, position);
        }
    }

    private GuildMemberRow AddRow()
    {
        var row = RowScene.Instantiate<GuildMemberRow>();

        row.Pressed += () => SelectRow(row);
        row.MenuRequested += RequestMemberMenu;
        Rows.AddChild(row);

        return row;
    }

    private record TextRequest(string KeyPrefix, int MaximumLength, bool IsSecret,
        Func<string, string?> FindFaultKey, Action<string> Send);
}
