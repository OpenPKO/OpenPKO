using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Stall;
using OpenPKO.Client.Messages.Stall.Commands;

namespace OpenPKO.Client.Tests.Features.Stall;

public class StallRequestTests
{
    private const uint SellerId = 0x16;

    private static readonly Vector2 SellerPosition = new(100f, 100f);

    private StallRequest _request;

    [SetUp]
    public void CreateRequest()
    {
        _request = new StallRequest();
    }

    [Test]
    public void Start_for_a_seller_within_3_meters_asks_to_view_the_stall_at_once_and_faces_it()
    {
        var step = _request.Start(SellerId, new Vector2(100f, 103f), SellerPosition);

        Assert.That(step.Request, Is.EqualTo(new ViewStallCommand(SellerId)));
        Assert.That(step.FaceTarget, Is.EqualTo(SellerPosition));
        Assert.That(step.WalkTarget, Is.Null);
    }

    [Test]
    public void Start_for_a_seller_further_than_3_meters_walks_to_2_5_meters_from_it_on_the_side_of_the_player()
    {
        var step = _request.Start(SellerId, new Vector2(100f, 120f), SellerPosition);

        Assert.That(step.Request, Is.Null);
        Assert.That(step.WalkTarget, Is.EqualTo(new Vector2(100f, 102.5f)));
    }

    [Test]
    public void The_view_request_goes_when_the_walk_ends_within_5_meters()
    {
        _request.Start(SellerId, new Vector2(100f, 120f), SellerPosition);

        Assert.That(_request.Update(new Vector2(100f, 104.5f), true, _ => SellerPosition),
            Is.EqualTo(StallRequestStep.None));

        var step = _request.Update(new Vector2(100f, 104.5f), false, _ => SellerPosition);

        Assert.That(step.Request, Is.EqualTo(new ViewStallCommand(SellerId)));
        Assert.That(_request.Update(new Vector2(100f, 104.5f), false, _ => SellerPosition),
            Is.EqualTo(StallRequestStep.None));
    }

    [Test]
    public void A_walk_that_ends_further_than_5_meters_drops_the_request()
    {
        _request.Start(SellerId, new Vector2(100f, 120f), SellerPosition);

        Assert.That(_request.Update(new Vector2(100f, 106f), false, _ => SellerPosition),
            Is.EqualTo(StallRequestStep.None));
        Assert.That(_request.Update(new Vector2(100f, 103f), false, _ => SellerPosition),
            Is.EqualTo(StallRequestStep.None));
    }

    [Test]
    public void A_seller_that_leaves_the_view_drops_the_request()
    {
        _request.Start(SellerId, new Vector2(100f, 120f), SellerPosition);

        Assert.That(_request.Update(new Vector2(100f, 103f), false, _ => null), Is.EqualTo(StallRequestStep.None));
        Assert.That(_request.Update(new Vector2(100f, 103f), false, _ => SellerPosition),
            Is.EqualTo(StallRequestStep.None));
    }

    [Test]
    public void Cancel_drops_the_request()
    {
        _request.Start(SellerId, new Vector2(100f, 120f), SellerPosition);

        _request.Cancel();

        Assert.That(_request.Update(new Vector2(100f, 103f), false, _ => SellerPosition),
            Is.EqualTo(StallRequestStep.None));
    }
}
