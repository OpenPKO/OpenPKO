using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Characters.Portrait;

public partial class CharacterPortrait : SubViewportContainer
{
    private const int WaitingAction = 1;

    private const float FacingYaw = 180f;

    private const float EyeHeight = 0.4f;

    private const float PlayerFieldOfView = Mathf.Pi * 0.12f;

    private const float MonsterFieldOfView = Mathf.Pi * 0.14f;

    private const float DeadBrightness = 0.6f;

    private static readonly Vector3 DefaultSunDirection = MapSpace.ToWorld(1f, 1f, -1f);

    private static readonly PortraitCamera FallbackCamera =
        new PortraitCamera { Angle = 30, Distance = 3f, Height = 0.6f };

    private static readonly StringName SaturationParameter = "saturation";

    private static readonly StringName BrightnessParameter = "brightness";

    private CharacterTable _characterTable = null!;

    private ModelFactory _modelFactory = null!;

    private RigTable _rigTable = null!;

    private ItemTable _itemTable = null!;

    private TextureCache _textureCache = null!;

    private RefineEffectTable _refineEffectTable = null!;

    private GemTable _gemTable = null!;

    private EffectRenderer? _effectRenderer;

    private ItemEffectPlayer? _itemEffectPlayer;

    private CharacterBody? _body;

    private int? _typeId;

    private CharacterLook? _look;

    private float _yaw;

    [Export] public Camera3D Camera { get; set; } = null!;

    [Export] public DirectionalLight3D Light { get; set; } = null!;

    [Export] public Node3D Stage { get; set; } = null!;

    [Export] public bool HoldsItems { get; set; }

    public float Yaw
    {
        get => _yaw;
        set
        {
            _yaw = value;

            if (_body != null)
            {
                Face(_body);
            }
        }
    }

    public override void _Ready()
    {
        Light.Basis = Basis.LookingAt(DefaultSunDirection);
        VisibilityChanged += UpdateEffectProcessing;
        UpdateEffectProcessing();
    }

    public override void _ExitTree()
    {
        _itemEffectPlayer?.Stop();
    }

    public void Setup(CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable,
        ItemTable itemTable)
    {
        _characterTable = characterTable;
        _modelFactory = modelFactory;
        _rigTable = rigTable;
        _itemTable = itemTable;
    }

    public void SetupItemEffects(TextureCache textureCache, EffectLibrary effectLibrary, TableReader tableReader,
        RefineEffectTable refineEffectTable, GemTable gemTable)
    {
        _textureCache = textureCache;
        _refineEffectTable = refineEffectTable;
        _gemTable = gemTable;

        _effectRenderer = new EffectRenderer();
        _effectRenderer.Setup(textureCache, _modelFactory, effectLibrary, tableReader);
        Stage.AddChild(_effectRenderer);

        UpdateEffectProcessing();
    }

    public void ShowCharacter(int typeId, CharacterLook? look, PortraitCamera? framing = null)
    {
        if (typeId == _typeId)
        {
            ChangeLook(look);

            return;
        }

        RemoveBody();

        _typeId = typeId;

        if (!_characterTable.TryGetById(typeId, out var entry))
        {
            Log.Warning($"the character table has no row {typeId}, the portrait shows no character");

            return;
        }

        framing ??= entry.Portrait ?? FallbackCamera;
        var body = CharacterBody.Load(entry, look, _modelFactory, _rigTable, _itemTable, HoldsItems);

        body.Root.Position = Vector3.Up * (framing.Height - entry.Size.Height);
        Face(body);

        Stage.AddChild(body.Root);

        body.PlayAction(WaitingAction, PlayMode.Loop);

        PlaceCamera(framing, entry.Body?.Kind);

        _body = body;
        _look = look;

        if (_effectRenderer != null)
        {
            _itemEffectPlayer = new ItemEffectPlayer(_effectRenderer, body, body, entry.Id, _itemTable,
                _refineEffectTable, _gemTable, _textureCache);
            _itemEffectPlayer.Play(look);
        }
    }

    public void SetDead(bool isDead)
    {
        var material = (ShaderMaterial)Material;

        material.SetShaderParameter(SaturationParameter, isDead ? 0f : 1f);
        material.SetShaderParameter(BrightnessParameter, isDead ? DeadBrightness : 1f);
    }

    private void Face(CharacterBody body)
    {
        body.Root.Rotation = new Vector3(0f, MapSpace.ToWorldYaw(FacingYaw + _yaw), 0f);
    }

    private void ChangeLook(CharacterLook? look)
    {
        if (_body == null || look == null || look == _look)
        {
            return;
        }

        if (!IsShowing(look))
        {
            _body.ChangeLook(look);
        }

        _itemEffectPlayer?.Play(look);
        _look = look;
    }

    private void UpdateEffectProcessing()
    {
        if (_effectRenderer != null)
        {
            _effectRenderer.ProcessMode = IsVisibleInTree() ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        }
    }

    private bool IsShowing(CharacterLook look)
    {
        return _look != null && _look.HairId == look.HairId && _look.EquipmentIds.SequenceEqual(look.EquipmentIds);
    }

    private void RemoveBody()
    {
        if (_body == null)
        {
            return;
        }

        _itemEffectPlayer?.Stop();
        _itemEffectPlayer = null;

        Stage.RemoveChild(_body.Root);
        _body.Root.QueueFree();

        _body = null;
        _look = null;
    }

    private void PlaceCamera(PortraitCamera framing, CharacterKind? kind)
    {
        var angle = Mathf.DegToRad(framing.Angle);
        var eye = MapSpace.ToWorld(-Mathf.Sin(angle) * framing.Distance, Mathf.Cos(angle) * framing.Distance,
            EyeHeight);

        Camera.Transform = new Transform3D(Basis.LookingAt(-eye), eye);
        Camera.Fov = Mathf.RadToDeg(kind == CharacterKind.Player
            ? PlayerFieldOfView
            : MonsterFieldOfView);
    }
}
