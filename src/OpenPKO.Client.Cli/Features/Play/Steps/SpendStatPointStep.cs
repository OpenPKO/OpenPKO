using System;
using System.Collections.Generic;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Cli.Features.Play.Steps;

public class SpendStatPointStep(string name, CharacterStat stat, TimeSpan timeLimit)
    : IParsableStep<SpendStatPointStep>
{
    private static readonly Dictionary<string, CharacterStat> Stats = new()
    {
        ["str"] = CharacterStat.Strength,
        ["agi"] = CharacterStat.Agility,
        ["con"] = CharacterStat.Constitution,
        ["spr"] = CharacterStat.Spirit,
        ["acc"] = CharacterStat.Accuracy,
    };

    public static string Usage => "spend-stat-point <str|agi|con|spr|acc> [timeout]";

    public static string Description => "spend one stat point on the base stat and wait for the reassign sync";

    public static SpendStatPointStep Parse(StepArguments arguments)
    {
        var name = arguments.ReadText(0);

        return Stats.TryGetValue(name, out var stat)
            ? new SpendStatPointStep(name, stat, arguments.ReadTimeLimit(1))
            : throw new StepFailedException($"'{name}' is not str, agi, con, spr or acc");
    }

    public StepResult Run(ScenarioSession session)
    {
        var worldId = session.GetState<PlayState>().RequireCharacter().WorldId;

        session.Events.RemoveAll(serverEvent => IsReassignReply(serverEvent, worldId));
        session.Send(new SpendStatPointCommand(stat));

        IServerEvent? reply = null;

        session.WaitUntil(timeLimit, "stat point reassign sync",
            () => (reply = session.Events.Take(serverEvent => IsReassignReply(serverEvent, worldId))) != null);

        var attributes = ((CharacterAttributesChangedEvent)reply!).Attributes;

        return StepResult.Done($"base {name} is {attributes.BaseStats![stat]}, {attributes.StatPoints} stat points left");
    }

    private bool IsReassignReply(IServerEvent serverEvent, uint worldId)
    {
        return serverEvent is CharacterAttributesChangedEvent changed && changed.WorldId == worldId &&
               changed.Reason == AttributeChangeReason.PointReassign && changed.Attributes.StatPoints != null &&
               changed.Attributes.BaseStats?.ContainsKey(stat) == true;
    }
}
