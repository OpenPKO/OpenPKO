using System;
using System.Diagnostics;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Messages.Chat.Commands;

namespace OpenPKO.Client.Cli.Features.Chat;

public class ChatState(TimeSpan sayInterval)
{
    public static readonly TimeSpan DefaultSayInterval = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan NetworkMargin = TimeSpan.FromSeconds(0.1);

    private readonly Stopwatch _sinceLastSay = new();

    private TimeSpan TimeUntilNextSay
    {
        get
        {
            if (!_sinceLastSay.IsRunning)
            {
                return TimeSpan.Zero;
            }

            var left = sayInterval + NetworkMargin - _sinceLastSay.Elapsed;

            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public TimeSpan SayAfterInterval(ScenarioSession session, string text)
    {
        if (session == null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        var wait = TimeUntilNextSay;

        session.DrainFor(wait, "the wait for the say interval");
        session.Send(new SendLocalMessageCommand(text));
        _sinceLastSay.Restart();

        return wait;
    }
}
