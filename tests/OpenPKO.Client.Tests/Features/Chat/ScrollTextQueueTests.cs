using System.Collections.Generic;
using NUnit.Framework;
using OpenPKO.Client.Features.Chat;

namespace OpenPKO.Client.Tests.Features.Chat;

public class ScrollTextQueueTests
{
    private ScrollTextQueue _queue;

    [SetUp]
    public void CreateQueue()
    {
        _queue = new ScrollTextQueue();
    }

    [Test]
    public void A_new_text_waits_until_the_text_in_motion_completes_its_count()
    {
        _queue.Add("guild founded", 2);
        _queue.Add("cloak obtained", 1);

        Assert.That(TakePasses(), Is.EqualTo(new[] { "guild founded", "guild founded", "cloak obtained" }));
    }

    [Test]
    public void The_line_holds_5_texts_that_wait_and_drops_the_sixth()
    {
        for (var number = 0; number <= 6; number++)
        {
            _queue.Add($"text {number}", 1);
        }

        Assert.That(TakePasses(),
            Is.EqualTo(new[] { "text 0", "text 1", "text 2", "text 3", "text 4", "text 5" }));
    }

    [Test]
    public void A_clear_stops_the_text_in_motion_and_drops_the_texts_that_wait()
    {
        _queue.Add("text 0", 2);
        _queue.Add("text 1", 1);

        _queue.Clear();

        Assert.That(_queue.Current, Is.Null);

        _queue.Add("text 2", 1);

        Assert.That(TakePasses(), Is.EqualTo(new[] { "text 2" }));
    }

    [Test]
    public void A_text_with_a_count_of_0_does_not_move()
    {
        _queue.Add("text 0", 0);

        Assert.That(_queue.Current, Is.Null);
    }

    private List<string> TakePasses()
    {
        var passes = new List<string>();

        while (_queue.Current is { } text)
        {
            passes.Add(text);
            _queue.EndPass();
        }

        return passes;
    }
}
