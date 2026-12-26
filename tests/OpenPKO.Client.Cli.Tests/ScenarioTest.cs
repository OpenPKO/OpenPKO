using System;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Client.Messages.Account.Data;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Tests;

public abstract class ScenarioTest
{
    protected const uint PlayerId = 40;

    protected static readonly TimeSpan SayInterval = TimeSpan.FromSeconds(0.3);

    private static readonly ServerAccount Account = new("127.0.0.1", 1973, "godot", "secret");

    protected FakeServerConnection Connection { get; private set; }

    protected PacketLog Packets { get; private set; }

    protected StringWriter Output { get; private set; }

    protected string ContentFolder { get; private set; }

    [SetUp]
    public void CreateConnection()
    {
        Connection = new FakeServerConnection();
        Packets = new PacketLog();
        Output = new StringWriter();
        ContentFolder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    }

    [TearDown]
    public void DeleteContentFolder()
    {
        if (Directory.Exists(ContentFolder))
        {
            Directory.Delete(ContentFolder, recursive: true);
        }
    }

    protected int Run(params string[] lines)
    {
        using var executor = CreateExecutor();

        return ScenarioRunner.Run(string.Join("\n", lines), executor, Output);
    }

    protected StepExecutor CreateExecutor()
    {
        return new StepExecutor(Connection, Packets, Account, SayInterval, ContentFolder);
    }

    protected void ReplyToLogIn(params string[] characterNames)
    {
        var characters = characterNames
            .Select(name => new CharacterSlot(name, "Newbie", 1, 1, new CharacterLook(0, [])));

        Connection.ReplyTo<LogInCommand>(_ => [new LoginSucceededEvent(characters, 3, hasSecurityCode: false)]);
        Connection.ReplyTo<BeginPlayCommand>(command =>
            [CreateEnteredMap(characterNames[command.CharacterIndex], new Vector2(2100f, 2780f))]);
    }

    protected static MapEnteredEvent CreateEnteredMap(string name, Vector2 position)
    {
        return new MapEnteredEvent("garner", EnterType.Edge, CreateCharacter(PlayerId, name, position),
            new BagSync(null, []), isBagLocked: false, [], [], PlayerId)
        {
            SkillBag = new SkillBagChangedEvent(PlayerId, SkillBagSyncType.Initial, 28, []),
        };
    }

    protected static CharacterAppearedEvent Appear(uint worldId, string name)
    {
        return new CharacterAppearedEvent(CreateCharacter(worldId, name, new Vector2(2134f, 2786f)), SeeType.New,
            null);
    }

    private static CharacterState CreateCharacter(uint worldId, string name, Vector2 position)
    {
        return new CharacterState(worldId, CharacterControlType.Player, 1, name, position, 0, 0, 0, 0, string.Empty,
            string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null, worldId, name);
    }
}
