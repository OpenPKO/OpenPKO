using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace OpenPKO.Client.Rendering.Effects;

public class EffectWorkerPool(int workerCount) : IDisposable
{
    private readonly SemaphoreSlim _start = new SemaphoreSlim(0);

    private readonly SemaphoreSlim _done = new SemaphoreSlim(0);

    private int _running;

    private bool _isStarted;

    private volatile bool _isDisposed;

    private Action<int> _work = _ => { };

    private int _count;

    private int _next;

    private ExceptionDispatchInfo? _exception;

    public void Run(int count, Action<int> work)
    {
        if (workerCount <= 0 || count <= 1 || _isDisposed)
        {
            for (var i = 0; i < count; i++)
            {
                work(i);
            }

            return;
        }

        Start();

        _work = work;
        _count = count;
        _next = 0;
        _exception = null;
        _running = workerCount;
        _start.Release(workerCount);

        try
        {
            Drain();
        }
        finally
        {
            _done.Wait();
        }

        _exception?.Throw();
    }

    public void Dispose()
    {
        _isDisposed = true;

        if (_isStarted)
        {
            _start.Release(workerCount);
        }
    }

    private void Start()
    {
        if (_isStarted)
        {
            return;
        }

        _isStarted = true;

        for (var worker = 0; worker < workerCount; worker++)
        {
            new Thread(Work) { IsBackground = true, Name = $"Effect worker {worker}" }.Start();
        }
    }

    private void Work()
    {
        while (true)
        {
            _start.Wait();

            if (_isDisposed)
            {
                return;
            }

            try
            {
                Drain();
            }
            catch (Exception exception)
            {
                Interlocked.CompareExchange(ref _exception, ExceptionDispatchInfo.Capture(exception), null);
            }
            finally
            {
                if (Interlocked.Decrement(ref _running) == 0)
                {
                    _done.Release();
                }
            }
        }
    }

    private void Drain()
    {
        for (var index = Interlocked.Increment(ref _next) - 1; index < _count;
             index = Interlocked.Increment(ref _next) - 1)
        {
            _work(index);
        }
    }
}
