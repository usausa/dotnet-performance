namespace PerformancePatterns.Benchmarks.Lab;

using System.Threading.Tasks.Sources;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class SchedulerWaitBenchmark : IDisposable
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromHours(1);

    private CancellationTokenSource source = default!;

    private SemaphoreSlim semaphore = default!;

    private WakeSource wake = default!;

    [GlobalSetup]
    public void Setup()
    {
        source = new CancellationTokenSource();
        semaphore = new SemaphoreSlim(0);
        wake = new WakeSource();
    }

    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            source?.Dispose();
            semaphore?.Dispose();
            wake?.Dispose();
        }
    }

    [Benchmark(Baseline = true)]
    public async Task<bool> WhenAnyDelay()
    {
        var signal = new TaskCompletionSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(source.Token);
        var wait = Task.WhenAny(signal.Task, Task.Delay(MaxWait, linked.Token));
        signal.SetResult();
        var completed = await wait.ConfigureAwait(false);
        await linked.CancelAsync().ConfigureAwait(false);
        return completed == signal.Task;
    }

    [Benchmark]
    public async Task<bool> WaitAsync()
    {
        var signal = new TaskCompletionSource();
        var wait = signal.Task.WaitAsync(MaxWait, source.Token);
        signal.SetResult();
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return wait.IsCompletedSuccessfully;
    }

    [Benchmark]
    public async Task<bool> SemaphoreWait()
    {
        var wait = semaphore.WaitAsync(MaxWait, source.Token);
        semaphore.Release();
        return await wait.ConfigureAwait(false);
    }

    [Benchmark]
    public async Task<bool> ReusedTimer()
    {
        var wait = wake.WaitAsync(MaxWait);
        wake.Set();
        return await wait.ConfigureAwait(false);
    }

    public static void Verify()
    {
        using var benchmark = new SchedulerWaitBenchmark();
        benchmark.Setup();
        for (var i = 0; i < 100; i++)
        {
            if (!benchmark.WhenAnyDelay().GetAwaiter().GetResult() ||
                !benchmark.WaitAsync().GetAwaiter().GetResult() ||
                !benchmark.SemaphoreWait().GetAwaiter().GetResult() ||
                !benchmark.ReusedTimer().GetAwaiter().GetResult())
            {
                throw new InvalidOperationException("Verify failed. SchedulerWait");
            }
        }

        using var source = new WakeSource();
        source.Set();
        if (!source.WaitAsync(MaxWait).AsTask().GetAwaiter().GetResult())
        {
            throw new InvalidOperationException("Verify failed. SchedulerWait signaled before wait");
        }

        if (source.WaitAsync(TimeSpan.FromMilliseconds(1)).AsTask().GetAwaiter().GetResult())
        {
            throw new InvalidOperationException("Verify failed. SchedulerWait timeout");
        }
    }
}

internal sealed class WakeSource : IValueTaskSource<bool>, IDisposable
{
    private readonly Lock sync = new();

    private readonly Timer timer;

    private ManualResetValueTaskSourceCore<bool> core = new() { RunContinuationsAsynchronously = true };

    private bool waiting;

    private bool signaled;

    public WakeSource()
    {
        timer = new Timer(static x => ((WakeSource)x!).Complete(false), this, Timeout.Infinite, Timeout.Infinite);
    }

    public ValueTask<bool> WaitAsync(TimeSpan timeout)
    {
        lock (sync)
        {
            if (signaled)
            {
                signaled = false;
                return new ValueTask<bool>(true);
            }

            core.Reset();
            waiting = true;
            timer.Change(timeout, Timeout.InfiniteTimeSpan);
            return new ValueTask<bool>(this, core.Version);
        }
    }

    public void Set() => Complete(true);

    public void Dispose() => timer.Dispose();

    bool IValueTaskSource<bool>.GetResult(short token) => core.GetResult(token);

    ValueTaskSourceStatus IValueTaskSource<bool>.GetStatus(short token) => core.GetStatus(token);

    void IValueTaskSource<bool>.OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
        => core.OnCompleted(continuation, state, token, flags);

    private void Complete(bool result)
    {
        lock (sync)
        {
            if (!waiting)
            {
                signaled |= result;
                return;
            }

            waiting = false;
            if (result)
            {
                timer.Change(Timeout.Infinite, Timeout.Infinite);
            }
        }

        core.SetResult(result);
    }
}
