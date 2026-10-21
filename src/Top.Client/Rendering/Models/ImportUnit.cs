using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Top.Client.Rendering.Models;

internal abstract class ImportUnit
{
    private readonly TaskCompletionSource _completion =
        new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Completion => _completion.Task;

    public ImportLevel? Level { get; set; }

    public bool IsGenerated { get; set; }

    public virtual bool IsLoaded => true;

    public List<CancellationToken> Tokens { get; } = [];

    public bool IsWanted => Tokens.Exists(token => !token.IsCancellationRequested);

    public abstract void Generate();

    public abstract void Pack();

    public abstract void Drop();

    public void Finish()
    {
        _completion.TrySetResult();
    }

    public void Cancel()
    {
        _completion.TrySetCanceled();
    }
}
