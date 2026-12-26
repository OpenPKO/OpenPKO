using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Chat;
using OpenPKO.Client.Cli.Features.Chat.Steps;
using OpenPKO.Client.Cli.Features.Combat.Steps;
using OpenPKO.Client.Cli.Features.Craft.Steps;
using OpenPKO.Client.Cli.Features.GroundItems;
using OpenPKO.Client.Cli.Features.GroundItems.Steps;
using OpenPKO.Client.Cli.Features.Guild;
using OpenPKO.Client.Cli.Features.Guild.Steps;
using OpenPKO.Client.Cli.Features.Inventory.Steps;
using OpenPKO.Client.Cli.Features.Party;
using OpenPKO.Client.Cli.Features.Party.Steps;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Cli.Features.Play.Steps;
using OpenPKO.Client.Cli.Features.Hotbars.Steps;
using OpenPKO.Client.Cli.Features.Skills.Steps;
using OpenPKO.Client.Cli.Features.Trade;
using OpenPKO.Client.Cli.Features.Trade.Steps;
using OpenPKO.Client.Cli.Features.Waits;
using OpenPKO.Client.Cli.Features.Waits.Steps;
using OpenPKO.Client.Messages;

namespace OpenPKO.Client.Cli;

public class StepExecutor : IDisposable
{
    private readonly ScenarioSession _session;

    private readonly StepRegistry _registry = CreateStepRegistry();

    public StepExecutor(IServerConnection connection, PacketLog packets, ServerAccount account, TimeSpan sayInterval,
        string contentFolder)
    {
        _session = new ScenarioSession(connection, account);

        _session.AddState(packets);
        _session.AddState(new PlayState(_session));
        _session.AddState(new SightState(_session));
        _session.AddState(new GroundItemState(_session, contentFolder));
        _session.AddState(new InviteState(_session));
        _session.AddState(new PartyState(_session));
        _session.AddState(new TradeState(_session));
        _session.AddState(new GuildState(_session));
        _session.AddState(new ChatState(sayInterval));
    }

    public event Action<IServerEvent>? EventArrived
    {
        add => _session.EventArrived += value;
        remove => _session.EventArrived -= value;
    }

    public static void WriteStepHelp(TextWriter output)
    {
        if (output == null)
        {
            throw new ArgumentNullException(nameof(output));
        }

        var defaultTimeLimit = ValueText.FromSeconds(ScenarioSession.DefaultTimeLimit);

        output.WriteLine("Steps. Positions are in meters, times in seconds. A [timeout] must be more than 0.");
        output.WriteLine($"A step with no [timeout] waits {defaultTimeLimit} at most.");
        output.WriteLine();
        CreateStepRegistry().WriteHelp(output);
    }

    public bool TryParse(string line, [NotNullWhen(true)] out IStep? step,
        [NotNullWhen(false)] out string? error)
    {
        try
        {
            step = _registry.Parse(line);
            error = null;

            return true;
        }
        catch (StepFailedException failure)
        {
            step = null;
            error = failure.Message;

            return false;
        }
    }

    public StepResult Run(IStep step)
    {
        try
        {
            _session.Drain();

            return step.Run(_session);
        }
        catch (StepFailedException failure)
        {
            return StepResult.Failed(failure.Message);
        }
    }

    public void Drain()
    {
        _session.Drain();
    }

    public void Dispose()
    {
        _session.Dispose();
    }

    private static StepRegistry CreateStepRegistry()
    {
        var registry = new StepRegistry();

        registry.Add<PlayStep>();
        registry.Add<MoveStep>();
        registry.Add<TeleportStep>();
        registry.Add<StopStep>();
        registry.Add<WaitActorStep>();
        registry.Add<WaitEventStep>();
        registry.Add<WaitPacketStep>();
        registry.Add<SleepStep>();
        registry.Add<AcceptStep>();
        registry.Add<DeclineStep>();
        registry.Add<InviteStep>();
        registry.Add<LeaveStep>();
        registry.Add<KickStep>();
        registry.Add<SayStep>();
        registry.Add<SayPartyStep>();
        registry.Add<SayGuildStep>();
        registry.Add<SayWorldStep>();
        registry.Add<SayTradeStep>();
        registry.Add<PrivateMessageStep>();
        registry.Add<UseStep>();
        registry.Add<AttackStep>();
        registry.Add<CastStep>();
        registry.Add<GatherStep>();
        registry.Add<CraftStep>();
        registry.Add<WaitHitStep>();
        registry.Add<PickUpStep>();
        registry.Add<PickUpAllStep>();
        registry.Add<FightStep>();
        registry.Add<TradeStep>();
        registry.Add<CancelTradeStep>();
        registry.Add<PutTradeItemStep>();
        registry.Add<TakeTradeItemStep>();
        registry.Add<SetTradeGoldStep>();
        registry.Add<LockTradeStep>();
        registry.Add<ConfirmTradeStep>();
        registry.Add<ApplyToGuildStep>();
        registry.Add<ApproveGuildApplicantStep>();
        registry.Add<KickGuildMemberStep>();
        registry.Add<ChangeGuildPermissionStep>();
        registry.Add<UpgradeSkillStep>();
        registry.Add<SpendStatPointStep>();
        registry.Add<WaitStateStep>();
        registry.Add<StopStateStep>();
        registry.Add<SetHotbarSlotStep>();
        registry.Add<QuitStep>();

        return registry;
    }
}
