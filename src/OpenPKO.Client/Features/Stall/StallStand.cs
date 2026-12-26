using System.Threading;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Stall;

public partial class StallStand : Node3D
{
    private const int SetStallStateId = 99;

    public const int HighestLevel = 3;

    private const int SeatAction = 30;

    private const int WaitingAction = 1;

    private Character _character = null!;

    private ModelFactory _modelFactory = null!;

    private Node3D? _model;

    private int? _level;

    private bool _isShown = true;

    public string? ModelPath { get; private set; }

    public static StallStand Create(Character character, ModelFactory modelFactory)
    {
        var stand = new StallStand
        {
            Name = nameof(StallStand),
            _character = character,
            _modelFactory = modelFactory,
        };

        character.SkillStates.Changed += stand.FollowStates;

        return stand;
    }

    public static int? FindLevel(SkillStateList states)
    {
        return states.Find(SetStallStateId)?.Level;
    }

    public static string ModelPathOf(int level)
    {
        return level switch
        {
            1 => "models/item/baitan1.glb",
            HighestLevel => "models/item/baitan3.glb",
            _ => "models/item/baitan2.glb",
        };
    }

    public void StandUp()
    {
        _character.PlayAction(WaitingAction, PlayMode.Loop, _character.Motion.Crossfade);
    }

    public void ChangeShown(bool isShown)
    {
        _isShown = isShown;

        ChangeModel();
    }

    private void FollowStates(SkillStateChange change)
    {
        var level = FindLevel(_character.SkillStates);

        if (level == _level)
        {
            return;
        }

        var wasSeated = _level == HighestLevel;

        _level = level;

        ChangeModel();

        if (level == HighestLevel)
        {
            _character.PlayAction(SeatAction, PlayMode.Loop, _character.Motion.Crossfade);
        }
        else if (wasSeated)
        {
            _character.PlayAction(WaitingAction, PlayMode.Loop, _character.Motion.Crossfade);
        }
    }

    private void ChangeModel()
    {
        var modelPath = _level is { } level && _isShown ? ModelPathOf(level) : null;

        if (modelPath == ModelPath)
        {
            return;
        }

        ModelPath = modelPath;
        _model?.QueueFree();
        _model = null;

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
            Log.Warning($"the stall model {modelPath} of {_character.State.Name} did not load");

            return;
        }

        _model = model;
        AddChild(model);
    }
}
