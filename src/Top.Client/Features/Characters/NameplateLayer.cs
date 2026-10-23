using System.Collections.Generic;
using Godot;
using Top.Client.Core;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Characters;

public partial class NameplateLayer : CanvasLayer
{
    private const float ZStepsPerMeter = 100f;

    private const int NearestZIndex = (int)RenderingServer.CanvasItemZMax;

    private const int FarthestZIndex = (int)RenderingServer.CanvasItemZMin;

    private readonly List<Nameplate> _nameplates = [];

    private Camera3D _camera = null!;

    private InputGate _inputGate = null!;

    private CharacterState? _player;

    private bool _isShowAllNamesHeld;

    private bool _isShowTeamNamesHeld;

    [Export] public PackedScene NameplateScene { get; set; } = null!;

    private NameplateRule Rule => new NameplateRule(_player!, _isShowAllNamesHeld, _isShowTeamNamesHeld);

    public void Setup(Camera3D camera, InputGate inputGate)
    {
        _camera = camera;
        _inputGate = inputGate;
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

    public Nameplate Add(Node3D target, float height, CharacterState character, CharacterState player)
    {
        var nameplate = NameplateScene.Instantiate<Nameplate>();

        if (!ReferenceEquals(player, _player))
        {
            ChangePlayer(player);
        }

        nameplate.Setup(target, height, character, Rule);

        AddChild(nameplate);
        _nameplates.Add(nameplate);

        return nameplate;
    }

    public void Add(Nameplate nameplate)
    {
        AddChild(nameplate);
        _nameplates.Add(nameplate);

        nameplate.ChangeRule(Rule);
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

        ChangeRule();
    }

    public void Move(Nameplate nameplate)
    {
        var view = _camera.GlobalTransform;

        Move(nameplate, view, -view.Basis.Z, _camera.Near);
    }

    private static int ToZIndex(float depth)
    {
        return Mathf.Clamp(NearestZIndex - Mathf.RoundToInt(depth * ZStepsPerMeter), FarthestZIndex, NearestZIndex);
    }

    private void ReadNameActions()
    {
        var isShowAllNamesHeld = _inputGate.IsActionPressed(InputActionName.ShowAllNames);
        var isShowTeamNamesHeld = _inputGate.IsActionPressed(InputActionName.ShowTeamNames);

        if (isShowAllNamesHeld == _isShowAllNamesHeld && isShowTeamNamesHeld == _isShowTeamNamesHeld)
        {
            return;
        }

        _isShowAllNamesHeld = isShowAllNamesHeld;
        _isShowTeamNamesHeld = isShowTeamNamesHeld;

        ChangeRule();
    }

    private void ChangeRule()
    {
        var rule = Rule;

        foreach (var nameplate in _nameplates)
        {
            nameplate.ChangeRule(rule);
        }
    }

    private void MoveNameplates()
    {
        var view = _camera.GlobalTransform;
        var forward = -view.Basis.Z;
        var near = _camera.Near;

        foreach (var nameplate in _nameplates)
        {
            Move(nameplate, view, forward, near);
        }
    }

    private void Move(Nameplate nameplate, Transform3D view, Vector3 forward, float near)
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

        nameplate.MoveTo(_camera.UnprojectPosition(head).Round(), ToZIndex(depth));
    }
}
