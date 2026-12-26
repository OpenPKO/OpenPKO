using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Characters;

public partial class NameplateLayer : CanvasLayer
{
    private const float ZStepsPerMeter = 100f;

    private const int NearestZIndex = (int)RenderingServer.CanvasItemZMax;

    private const int FarthestZIndex = (int)RenderingServer.CanvasItemZMin;

    private readonly List<Nameplate> _nameplates = [];

    private FollowCamera _camera = null!;

    private InputGate _inputGate = null!;

    private Localizer? _localizer;

    private CharacterState? _player;

    private Character? _mainCharacter;

    private bool _isShowAllNamesHeld;

    private bool _isShowTeamNamesHeld;

    private Character? _hovered;

    private Nameplate? _hoveredStallSign;

    private Character? _attacked;

    private Character[] _marked = [];

    private HashSet<uint> _markedIds = [];

    [Export] public PackedScene NameplateScene { get; set; } = null!;

    [Export] public float NearScale { get; set; } = 1.5f;

    public void Setup(FollowCamera camera, InputGate inputGate, Localizer localizer)
    {
        _camera = camera;
        _inputGate = inputGate;

        if (localizer == _localizer)
        {
            return;
        }

        UnsubscribeLanguageChanged();

        _localizer = localizer;
        _localizer.LanguageChanged += UpdateNameTexts;
    }

    public override void _ExitTree()
    {
        UnsubscribeLanguageChanged();
    }

    public override void _Process(double delta)
    {
        if (_player == null)
        {
            return;
        }

        ReadNameActions();
        MoveNameplates();
    }

    public uint? FindStallSign(Vector2 point)
    {
        return FindStallSignNameplate(point)?.CharacterId;
    }

    public Nameplate Add(Node3D target, float height, CharacterState character, CharacterState player)
    {
        var nameplate = NameplateScene.Instantiate<Nameplate>();

        if (!ReferenceEquals(player, _player))
        {
            ChangePlayer(player);
        }

        nameplate.Setup(target, height, character, player, _localizer!);
        ShowView(nameplate);

        AddChild(nameplate);
        _nameplates.Add(nameplate);

        return nameplate;
    }

    public void Add(Nameplate nameplate)
    {
        AddChild(nameplate);
        _nameplates.Add(nameplate);

        ShowView(nameplate);
    }

    public void Remove(Nameplate nameplate)
    {
        if (!_nameplates.Remove(nameplate))
        {
            return;
        }

        RemoveChild(nameplate);
    }

    public void ChangePlayer(CharacterState player)
    {
        _player = player;

        ChangePlayers();
    }

    public void ChangeMainCharacter(Character mainCharacter)
    {
        _mainCharacter = mainCharacter;

        ChangePlayers();
    }

    public void ChangePicked(Character? hovered, Character? attacked, IReadOnlyList<Character> marked)
    {
        if (hovered == _hovered && attacked == _attacked && marked.SequenceEqual(_marked))
        {
            return;
        }

        Character?[] changed = [_hovered, _attacked, hovered, attacked, .. _marked, .. marked];

        _hovered = hovered;
        _attacked = attacked;
        _marked = [.. marked];
        _markedIds = [.. marked.Select(character => character.State.WorldId)];

        foreach (var character in changed)
        {
            if (character != null && IsInstanceValid(character) && IsInstanceValid(character.Nameplate))
            {
                ShowPick(character.Nameplate);
            }
        }
    }

    public void Move(Nameplate nameplate)
    {
        var view = _camera.GlobalTransform;

        Move(nameplate, view, -view.Basis.Z, _camera.Near, MeasureScale());
    }

    private float MeasureScale()
    {
        return Mathf.Lerp(NearScale, 1f, _camera.Zoom);
    }

    private static int ToZIndex(float depth)
    {
        return Mathf.Clamp(NearestZIndex - Mathf.RoundToInt(depth * ZStepsPerMeter), FarthestZIndex, NearestZIndex);
    }

    private void ReadNameActions()
    {
        var hasTextFieldFocus = GetViewport().HasTextFieldFocus();
        var isShowAllNamesHeld = !hasTextFieldFocus && _inputGate.IsActionPressed(InputActionName.ShowAllNames);
        var isShowTeamNamesHeld = !hasTextFieldFocus && _inputGate.IsActionPressed(InputActionName.ShowTeamNames);

        if (isShowAllNamesHeld == _isShowAllNamesHeld && isShowTeamNamesHeld == _isShowTeamNamesHeld)
        {
            return;
        }

        _isShowAllNamesHeld = isShowAllNamesHeld;
        _isShowTeamNamesHeld = isShowTeamNamesHeld;

        foreach (var nameplate in _nameplates)
        {
            nameplate.ChangeNameKeys(isShowAllNamesHeld, isShowTeamNamesHeld);
        }
    }

    private Nameplate? FindStallSignNameplate(Vector2 point)
    {
        Nameplate? found = null;

        foreach (var nameplate in _nameplates)
        {
            if (nameplate.HasStallSignAt(point) && (found == null || nameplate.ZIndex > found.ZIndex))
            {
                found = nameplate;
            }
        }

        return found;
    }

    public void ChangeHoveredStallSign(uint? sellerId)
    {
        var hovered = sellerId is { } id
            ? _nameplates.FirstOrDefault(nameplate => nameplate.CharacterId == id && nameplate.HasStallSign)
            : null;

        if (hovered == _hoveredStallSign)
        {
            return;
        }

        if (_hoveredStallSign != null && IsInstanceValid(_hoveredStallSign))
        {
            _hoveredStallSign.ChangeStallSignHovered(false);
        }

        _hoveredStallSign = hovered;
        hovered?.ChangeStallSignHovered(true);
    }

    private void UnsubscribeLanguageChanged()
    {
        if (_localizer != null)
        {
            _localizer.LanguageChanged -= UpdateNameTexts;
        }

        _localizer = null;
    }

    private void UpdateNameTexts()
    {
        foreach (var nameplate in _nameplates)
        {
            nameplate.UpdateNameText();
        }
    }

    private void ChangePlayers()
    {
        foreach (var nameplate in _nameplates)
        {
            nameplate.ChangePlayer(_player!, _mainCharacter?.State);
        }
    }

    private void ShowView(Nameplate nameplate)
    {
        nameplate.ChangePlayer(_player!, _mainCharacter?.State);
        nameplate.ChangeNameKeys(_isShowAllNamesHeld, _isShowTeamNamesHeld);
        ShowPick(nameplate);
    }

    private void ShowPick(Nameplate nameplate)
    {
        var characterId = nameplate.CharacterId;

        nameplate.ChangePick(characterId == _hovered?.State.WorldId || characterId == _attacked?.State.WorldId,
            _markedIds.Contains(characterId));
    }

    private void MoveNameplates()
    {
        var view = _camera.GlobalTransform;
        var forward = -view.Basis.Z;
        var near = _camera.Near;
        var scale = MeasureScale();

        foreach (var nameplate in _nameplates)
        {
            Move(nameplate, view, forward, near, scale);
        }
    }

    private void Move(Nameplate nameplate, Transform3D view, Vector3 forward, float near, float scale)
    {
        if (!nameplate.HasParts)
        {
            return;
        }

        var head = nameplate.HeadPosition;
        var depth = forward.Dot(head - view.Origin);

        if (depth < near)
        {
            nameplate.HideOffScreen();

            return;
        }

        nameplate.MoveTo(_camera.UnprojectPosition(head), ToZIndex(depth), scale);
    }
}
