using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.NpcDialogs;

namespace OpenPKO.Client.Tests.Features.NpcDialogs;

public class NpcDialogRequestTests
{
    private const uint AnneId = 42;

    private const uint MaryId = 43;

    private static readonly Vector2 AnnePosition = new(100f, 100f);

    private static readonly Vector2 MaryPosition = new(120f, 100f);

    private NpcDialogRequest _request;

    [SetUp]
    public void CreateRequest()
    {
        _request = new NpcDialogRequest();
    }

    [Test]
    public void Start_for_an_npc_within_3_meters_asks_for_its_dialog_and_turns_to_it()
    {
        var step = _request.Start(AnneId, new Vector2(103f, 100f), AnnePosition);

        Assert.That(step.Request?.NpcId, Is.EqualTo(AnneId));
        Assert.That(step.FaceTarget, Is.EqualTo(AnnePosition));
        Assert.That(step.WalkTarget, Is.Null);
    }

    [Test]
    public void Start_for_an_npc_further_than_3_meters_walks_to_2_meters_from_it_on_the_side_of_the_player()
    {
        var step = _request.Start(AnneId, new Vector2(100f, 110f), AnnePosition);

        Assert.That(step.Request, Is.Null);
        Assert.That(step.FaceTarget, Is.Null);
        Assert.That(step.WalkTarget, Is.EqualTo(new Vector2(100f, 102f)));
    }

    [Test]
    public void A_walk_to_an_npc_asks_for_nothing_while_the_player_is_further_than_3_meters()
    {
        WalkToAnne();

        var step = _request.Update(new Vector2(100f, 106f), true, FindAnne);

        Assert.That(step, Is.EqualTo(NpcDialogRequestStep.None));
    }

    [Test]
    public void A_walk_to_an_npc_asks_for_its_dialog_and_turns_to_it_when_the_player_comes_within_3_meters()
    {
        WalkToAnne();

        var step = _request.Update(new Vector2(100f, 103f), true, FindAnne);

        Assert.That(step.Request?.NpcId, Is.EqualTo(AnneId));
        Assert.That(step.FaceTarget, Is.EqualTo(AnnePosition));
    }

    [Test]
    public void A_walk_to_an_npc_asks_for_its_dialog_only_once()
    {
        WalkToAnne();
        _request.Update(new Vector2(100f, 103f), true, FindAnne);

        var step = _request.Update(new Vector2(100f, 102f), true, FindAnne);

        Assert.That(step.Request, Is.Null);
    }

    [Test]
    public void Cancel_during_the_walk_cancels_the_dialog_request()
    {
        WalkToAnne();

        _request.Cancel();
        var step = _request.Update(new Vector2(100f, 103f), true, FindAnne);

        Assert.That(step.Request, Is.Null);
    }

    [Test]
    public void Start_for_another_npc_during_the_walk_changes_the_target()
    {
        WalkToAnne();

        _request.Start(MaryId, new Vector2(100f, 110f), MaryPosition);
        var nearAnne = _request.Update(new Vector2(100f, 103f), true, FindNpc);
        var nearMary = _request.Update(new Vector2(120f, 103f), true, FindNpc);

        Assert.That(nearAnne.Request, Is.Null);
        Assert.That(nearMary.Request?.NpcId, Is.EqualTo(MaryId));
    }

    [Test]
    public void Start_for_an_npc_in_range_during_the_walk_ends_the_walk_to_the_other_npc()
    {
        WalkToAnne();

        _request.Start(MaryId, new Vector2(120f, 103f), MaryPosition);
        var step = _request.Update(new Vector2(100f, 103f), true, FindNpc);

        Assert.That(step.Request, Is.Null);
    }

    [Test]
    public void A_walk_that_stops_further_than_3_meters_from_the_npc_cancels_the_dialog_request()
    {
        WalkToAnne();

        _request.Update(new Vector2(100f, 106f), false, FindAnne);
        var step = _request.Update(new Vector2(100f, 103f), true, FindAnne);

        Assert.That(step.Request, Is.Null);
    }

    [Test]
    public void A_walk_to_an_npc_that_left_the_view_cancels_the_dialog_request()
    {
        WalkToAnne();

        _request.Update(new Vector2(100f, 106f), true, _ => null);
        var step = _request.Update(new Vector2(100f, 103f), true, FindAnne);

        Assert.That(step.Request, Is.Null);
    }

    private static Vector2? FindAnne(uint npcId)
    {
        return npcId == AnneId ? AnnePosition : null;
    }

    private static Vector2? FindNpc(uint npcId)
    {
        return npcId switch
        {
            AnneId => AnnePosition,
            MaryId => MaryPosition,
            _ => null
        };
    }

    private void WalkToAnne()
    {
        _request.Start(AnneId, new Vector2(100f, 110f), AnnePosition);
    }
}
