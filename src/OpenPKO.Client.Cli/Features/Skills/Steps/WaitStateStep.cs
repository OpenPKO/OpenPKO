using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Features.Skills.Steps;

public class WaitStateStep(int stateId, bool isOn, TimeSpan timeLimit) : IParsableStep<WaitStateStep>
{
    private const string On = "on";

    private const string Off = "off";

    public static string Usage => "wait-state <state id> <on|off> [timeout]";

    public static string Description =>
        "wait for a state list of the own character with or without the state";

    public static WaitStateStep Parse(StepArguments arguments)
    {
        var stateId = arguments.ReadNumber(0, byte.MaxValue, "state id");

        return arguments.ReadText(1) switch
        {
            On => new WaitStateStep(stateId, true, arguments.ReadTimeLimit(2)),
            Off => new WaitStateStep(stateId, false, arguments.ReadTimeLimit(2)),
            var word => throw new StepFailedException($"'{word}' is not {On} or {Off}"),
        };
    }

    public StepResult Run(ScenarioSession session)
    {
        var character = session.GetState<PlayState>().RequireCharacter();
        var condition = isOn ? "with" : "without";
        IServerEvent? arrived = null;

        session.WaitUntil(timeLimit, $"state list of {character.Name} {condition} state {stateId}", () =>
            (arrived = session.Events.TakeWithOlder(serverEvent =>
                FindStateList(serverEvent, character.WorldId) is { } states
                && states.Any(state => state.Id == stateId) == isOn)) != null);

        return StepResult.Done($"state {stateId} is {(isOn ? On : Off)}, {ValueText.FromEvent(arrived!)} arrived");
    }

    private static IReadOnlyList<CharacterSkillState>? FindStateList(IServerEvent serverEvent, uint worldId)
    {
        return serverEvent switch
        {
            SkillStatesChangedEvent changed when changed.WorldId == worldId => changed.States,
            MapEnteredEvent entered when entered.Character.WorldId == worldId => entered.SkillStates,
            CharacterAppearedEvent appeared when appeared.Character.WorldId == worldId => appeared.SkillStates,
            CharacterHitEvent { Target.SkillStates: { Count: > 0 } states } hit when hit.WorldId == worldId => states,
            _ => null,
        };
    }
}
