using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Cli.Features.Hotbars.Steps;

public class SetHotbarSlotStep(int index, HotbarSlotType type, int gridId) : IParsableStep<SetHotbarSlotStep>
{
    public static string Usage => "set-hotbar-slot <index> <type> <grid id>";

    public static string Description => "put a skill or an item on a hotbar slot. The server sends no reply";

    public static SetHotbarSlotStep Parse(StepArguments arguments)
    {
        return new SetHotbarSlotStep(arguments.ReadNumber(0, SetHotbarSlotCommand.SlotCount - 1, "slot index"),
            (HotbarSlotType)arguments.ReadNumber(1, (int)HotbarSlotType.SailSkill, "slot type"),
            arguments.ReadNumber(2, short.MaxValue, "grid id"));
    }

    public StepResult Run(ScenarioSession session)
    {
        var worldId = session.GetState<PlayState>().RequireCharacter().WorldId;

        session.Send(new SetHotbarSlotCommand(worldId, index, new HotbarSlot(type, gridId)));

        return StepResult.Done($"slot {index} holds type {(int)type} with grid id {gridId}");
    }
}
