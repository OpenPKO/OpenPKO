using System.Threading;
using Godot;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Gltf;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Characters;

public partial class HeadMark : Node3D
{
    private const float AnimationSpeed = 1f;

    private const float MarkOffset = 0.6f;

    private const float FlightHeightScale = 1.3f;

    private const int LowestEventGmLevel = 21;

    private const int HighestEventGmLevel = 30;

    private const string GmModelPath = "models/item/gm.glb";

    private const string EventGmModelPath = "models/item/hd.glb";

    private const string ReadyModelPath = "models/item/sighyellow.glb";

    private const string NewModelPath = "models/item/sighgreen.glb";

    private const string InProgressModelPath = "models/item/sighgray.glb";

    private Character _character = null!;

    private ModelFactory _modelFactory = null!;

    private Node3D? _model;

    public string? ModelPath { get; private set; }

    public static HeadMark Create(Character character, ModelFactory modelFactory)
    {
        var mark = new HeadMark
        {
            Name = nameof(HeadMark),
            Position = Vector3.Up * MeasureHeight(character.Entry.Size.Height, isFlying: false),
            _character = character,
            _modelFactory = modelFactory,
        };

        mark.SetProcess(false);
        character.StateChanged += mark.FollowState;
        mark.FollowState(character);

        return mark;
    }

    public static float MeasureHeight(float characterHeight, bool isFlying)
    {
        return (characterHeight * (isFlying ? FlightHeightScale : 1f)) + MarkOffset;
    }

    public static GmMark ToGmMark(int gmLevel)
    {
        return gmLevel switch
        {
            0 => GmMark.None,
            >= LowestEventGmLevel and <= HighestEventGmLevel => GmMark.EventGm,
            _ => GmMark.Gm,
        };
    }

    public static string? ModelPathOf(CharacterState character)
    {
        return ToGmMark(character.GmLevel) switch
        {
            GmMark.Gm => GmModelPath,
            GmMark.EventGm => EventGmModelPath,
            _ => character.QuestMark switch
            {
                NpcQuestMark.Ready => ReadyModelPath,
                NpcQuestMark.New => NewModelPath,
                NpcQuestMark.InProgress => InProgressModelPath,
                _ => null,
            },
        };
    }

    public void ChangeFlight(bool isFlying)
    {
        Position = Vector3.Up * MeasureHeight(_character.Entry.Size.Height, isFlying);
    }

    public override void _Process(double delta)
    {
        GlobalBasis = Basis.Identity;
    }

    private void FollowState(Character character)
    {
        var modelPath = ModelPathOf(character.State);

        if (modelPath == ModelPath)
        {
            return;
        }

        ModelPath = modelPath;
        _model?.QueueFree();
        _model = null;
        SetProcess(false);

        if (modelPath != null)
        {
            LoadModel(modelPath);
        }
    }

    private async void LoadModel(string modelPath)
    {
        await _modelFactory.Import(modelPath, ImportLevel.Needed, CancellationToken.None);

        if (!IsInstanceValid(this) || ModelPath != modelPath)
        {
            return;
        }

        if (_modelFactory.Instantiate(modelPath) is not { } model)
        {
            Log.Warning($"the head mark model {modelPath} of {_character.State.Name} did not load");

            return;
        }

        if (model.GetNodeOrNull<AnimationPlayer>(TopAnimationExtension.AnimationPlayerName) is { } player)
        {
            player.SpeedScale = AnimationSpeed;
        }

        _model = model;
        AddChild(model);
        SetProcess(true);
    }
}
