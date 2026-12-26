using System.Collections.Generic;

namespace OpenPKO.Client.Features.Chat;

public class ScrollTextQueue
{
    private const int WaitingLimit = 5;

    private readonly Queue<WaitingText> _waiting = new();

    private int _passesLeft;

    public string? Current { get; private set; }

    public void Add(string text, int count)
    {
        if (count < 1 || text.Length == 0)
        {
            return;
        }

        if (Current == null)
        {
            Start(new WaitingText(text, count));
        }
        else if (_waiting.Count < WaitingLimit)
        {
            _waiting.Enqueue(new WaitingText(text, count));
        }
    }

    public void EndPass()
    {
        _passesLeft--;

        if (_passesLeft > 0)
        {
            return;
        }

        Current = null;

        if (_waiting.TryDequeue(out var next))
        {
            Start(next);
        }
    }

    public void Clear()
    {
        _waiting.Clear();
        Current = null;
        _passesLeft = 0;
    }

    private void Start(WaitingText waitingText)
    {
        Current = waitingText.Text;
        _passesLeft = waitingText.Count;
    }

    private record WaitingText(string Text, int Count);
}
