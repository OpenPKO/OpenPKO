using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Materials;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.GroundItems;

public partial class GroundItem : Node3D, IFollowedObject
{
    private const float ArcHeight = 5f;

    private const float ArcAngleSpeed = 3.5f;

    private const float ArcEndShare = 0.9f;

    private const float NameGap = 4f;

    private const string CountKey = "ground-items.count";

    private static readonly StringName Highlight = "highlight";

    private static readonly Vector3 HighlightBrightness = new Vector3(0.3f, 0.3f, 0.3f);

    private ModelFactory _modelFactory = null!;

    private EffectRenderer _effectRenderer = null!;

    private Character? _source;

    private Vector3 _groundPoint;

    private Vector3 _arcStart;

    private float _arcTime;

    private bool _isHighlighted;

    [Export] public BodyRoot Body { get; set; } = null!;

    [Export] public Control NameBox { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label CountLabel { get; set; } = null!;

    public uint WorldId { get; private set; }

    public int Handle { get; private set; }

    public ItemEntry Entry { get; private set; } = null!;

    public int Count { get; private set; }

    public Vector2 MapPosition { get; private set; }

    public bool IsWaiting => _source != null;

    public bool IsFiltered { get; private set; }

    public bool IsPickable => !IsWaiting && !IsFiltered && Entry.CanPickUp;

    public Aabb? Bounds { get; private set; }

    public void Setup(GroundItemAppearedEvent appeared, ItemEntry entry, Vector3 groundPoint, Character? source,
        bool isFiltered, ModelFactory modelFactory, EffectRenderer effectRenderer, Localizer localizer)
    {
        IsFiltered = isFiltered;
        WorldId = appeared.WorldId;
        Handle = appeared.Handle;
        Entry = entry;
        Count = appeared.Count;
        MapPosition = new Vector2(appeared.Position.X, appeared.Position.Y);
        _groundPoint = groundPoint;
        _modelFactory = modelFactory;
        _effectRenderer = effectRenderer;

        Position = groundPoint;
        Rotation = new Vector3(0f, MapSpace.ToWorldYaw(appeared.Angle), 0f);
        SetProcess(false);
        FillNameBox(localizer);
        LoadModel(entry.GroundModelPath!);

        if (source == null || appeared.AppearType == GroundItemAppearType.Natural)
        {
            Appear();
        }
        else if (appeared.AppearType == GroundItemAppearType.Monster && !source.State.IsResource && !source.IsDead)
        {
            WaitForDeath(source);
        }
        else
        {
            Fly(source);
        }
    }

    public void SetFiltered(bool isFiltered)
    {
        if (isFiltered == IsFiltered)
        {
            return;
        }

        IsFiltered = isFiltered;

        if (IsWaiting)
        {
            return;
        }

        if (isFiltered)
        {
            Visible = false;
            _effectRenderer.Manager.Stop(this);
        }
        else
        {
            Appear();
        }
    }

    public void SetHighlighted(bool isHighlighted)
    {
        if (isHighlighted == _isHighlighted)
        {
            return;
        }

        _isHighlighted = isHighlighted;

        ApplyHighlight();
    }

    public void ShowName(bool isShown, Camera3D camera)
    {
        var top = ToGlobal(Bounds is { } bounds
            ? new Vector3(bounds.GetCenter().X, bounds.End.Y, bounds.GetCenter().Z)
            : Vector3.Zero);

        NameBox.Visible = isShown && Visible && !camera.IsPositionBehind(top);

        if (NameBox.Visible)
        {
            NameBox.Position = camera.UnprojectPosition(top)
                               - new Vector2(NameBox.Size.X / 2f, NameBox.Size.Y + NameGap);
        }
    }

    public Transform3D GetBodyTransform()
    {
        return Body.CachedGlobalTransform;
    }

    public Transform3D? GetDummyTransform(uint dummyId)
    {
        return null;
    }

    public override void _Process(double delta)
    {
        _arcTime += (float)delta;

        var angle = ArcAngleSpeed * _arcTime;
        var share = (1f - Mathf.Cos(angle)) / 2f;

        if (share >= ArcEndShare)
        {
            Position = _groundPoint;
            SetProcess(false);

            return;
        }

        var flat = _arcStart.Lerp(_groundPoint, share);

        Position = new Vector3(flat.X, _arcStart.Y + (ArcHeight * Mathf.Sin(angle)), flat.Z);
    }

    public override void _ExitTree()
    {
        StopWaiting();
        _effectRenderer.Manager.Stop(this);
    }

    private void FillNameBox(Localizer localizer)
    {
        NameLabel.Text = Entry.Name;
        NameLabel.ThemeTypeVariation = Entry.IsQuestItem
            ? GroundItemStyle.QuestName
            : GroundItemStyle.RarityNames[ItemRarityColors.KeyOf(Entry.Rarity)];
        CountLabel.Visible = Count > 1;
        CountLabel.Text = localizer.Text(CountKey, new Dictionary<string, object> { ["count"] = Count });
    }

    private void ApplyHighlight()
    {
        var highlight = _isHighlighted ? HighlightBrightness : Vector3.Zero;

        foreach (var mesh in Body.FindChildren("*", nameof(GeometryInstance3D), owned: false)
                     .Cast<GeometryInstance3D>())
        {
            mesh.SetInstanceShaderParameter(Highlight, highlight);
        }
    }

    private static void UseHighlightShaders(Node model)
    {
        foreach (var mesh in model.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>())
        {
            for (var surface = 0; surface < mesh.GetSurfaceOverrideMaterialCount(); surface++)
            {
                if (mesh.GetActiveMaterial(surface) is ShaderMaterial material
                    && ModelShaderBuilder.ResolveHighlightShader(material.Shader) is { } shader)
                {
                    var highlighted = (ShaderMaterial)material.Duplicate();

                    highlighted.Shader = shader;
                    mesh.SetSurfaceOverrideMaterial(surface, highlighted);
                }
            }
        }
    }

    private void WaitForDeath(Character source)
    {
        Visible = false;
        _source = source;
        source.StateChanged += FollowSourceState;
        source.TreeExiting += FlyFromSource;
    }

    private void FollowSourceState(Character source)
    {
        if (source.IsDead)
        {
            FlyFromSource();
        }
    }

    private void FlyFromSource()
    {
        var source = _source!;

        StopWaiting();
        Fly(source);
    }

    private void StopWaiting()
    {
        if (_source is not { } source)
        {
            return;
        }

        _source = null;
        source.StateChanged -= FollowSourceState;
        source.TreeExiting -= FlyFromSource;
    }

    private void Fly(Character source)
    {
        _arcStart = GetParent<Node3D>().ToLocal(source.GlobalPosition);
        _arcTime = 0f;
        Position = _arcStart;
        SetProcess(true);
        Appear();
    }

    private void Appear()
    {
        Visible = !IsFiltered;

        if (Visible)
        {
            PlayGroundEffect();
        }
    }

    private async void PlayGroundEffect()
    {
        if (Entry.Effects.FirstOrDefault(effect => effect.Trigger == ItemEffectTrigger.Ground) is not { } ground
            || await _effectRenderer.FindEntry(ground.EffectId) is not { } effect
            || !IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        if (await _effectRenderer.Start(effect, this, FollowMode.Follow, 0, loops: true) is { } id
            && (!IsInstanceValid(this) || !IsInsideTree()))
        {
            _effectRenderer.Manager.Stop(id);
        }
    }

    private async void LoadModel(string modelPath)
    {
        await _modelFactory.Import(modelPath, ImportLevel.Needed, CancellationToken.None);

        if (!IsInstanceValid(this))
        {
            return;
        }

        if (_modelFactory.Instantiate(modelPath) is not { } model)
        {
            Log.Warning($"the ground model {modelPath} of item {Entry.Id} '{Entry.Name}' did not load");

            return;
        }

        UseHighlightShaders(model);
        Body.AddChild(model);
        Bounds = NodeBounds.Measure(Body, Body.Transform);
        ApplyHighlight();
    }
}
