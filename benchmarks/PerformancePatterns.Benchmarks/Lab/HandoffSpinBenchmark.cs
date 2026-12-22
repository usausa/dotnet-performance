namespace PerformancePatterns.Benchmarks.Lab;

using System.Diagnostics;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class HandoffSpinBenchmark : IDisposable
{
    private const int N = 200;

    private HandoffPair pair = default!;

    [Params(HandoffKind.KernelEvent, HandoffKind.Semaphore, HandoffKind.SlimNoSpin, HandoffKind.SlimDefault, HandoffKind.SlimLongSpin, HandoffKind.BurstSpin)]
    public HandoffKind Kind { get; set; }

    [Params(0, 2, 20)]
    public int ReplyDelayMicroseconds { get; set; }

    [GlobalSetup]
    public void Setup() => pair = new HandoffPair(Kind, ReplyDelayMicroseconds);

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
            pair?.Dispose();
        }
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int RoundTrip()
    {
        for (var i = 0; i < N; i++)
        {
            pair.Exchange();
        }

        return pair.Replies;
    }

    public static void Verify()
    {
        foreach (var kind in Enum.GetValues<HandoffKind>())
        {
            using var benchmark = new HandoffSpinBenchmark { Kind = kind, ReplyDelayMicroseconds = 0 };
            benchmark.Setup();
            if (benchmark.RoundTrip() != N)
            {
                throw new InvalidOperationException($"Verify failed. HandoffSpin. kind=[{kind}]");
            }
        }
    }
}

public enum HandoffKind
{
    KernelEvent,
    Semaphore,
    SlimNoSpin,
    SlimDefault,
    SlimLongSpin,
    BurstSpin
}

internal sealed class HandoffPair : IDisposable
{
    private readonly IHandoffSignal request;

    private readonly IHandoffSignal reply;

    private readonly long delayTicks;

    private readonly Thread thread;

    private volatile bool stopping;

    public HandoffPair(HandoffKind kind, int delayMicroseconds)
    {
        request = CreateSignal(kind);
        reply = CreateSignal(kind);
        delayTicks = Stopwatch.Frequency * delayMicroseconds / 1_000_000;
        thread = new Thread(Run) { IsBackground = true };
        thread.Start();
    }

    public int Replies { get; private set; }

    public void Exchange()
    {
        request.Set();
        reply.Wait();
    }

    public void Dispose()
    {
        stopping = true;
        request.Set();
        thread.Join();
        request.Dispose();
        reply.Dispose();
    }

    private static IHandoffSignal CreateSignal(HandoffKind kind) => kind switch
    {
        HandoffKind.KernelEvent => new KernelSignal(),
        HandoffKind.Semaphore => new SemaphoreSignal(),
        HandoffKind.SlimNoSpin => new SlimSignal(0),
        HandoffKind.SlimDefault => new SlimSignal(null),
        HandoffKind.SlimLongSpin => new SlimSignal(2047),
        _ => new BurstSignal(),
    };

    private void Run()
    {
        while (true)
        {
            request.Wait();
            if (stopping)
            {
                return;
            }

            if (delayTicks > 0)
            {
                var start = Stopwatch.GetTimestamp();
                while (Stopwatch.GetTimestamp() - start < delayTicks)
                {
                    Thread.SpinWait(4);
                }
            }

            Replies++;
            reply.Set();
        }
    }
}

internal interface IHandoffSignal : IDisposable
{
    void Set();

    void Wait();
}

internal sealed class KernelSignal : IHandoffSignal
{
    private readonly AutoResetEvent handle = new(false);

    public void Set() => handle.Set();

    public void Wait() => handle.WaitOne();

    public void Dispose() => handle.Dispose();
}

internal sealed class SemaphoreSignal : IHandoffSignal
{
    private readonly SemaphoreSlim semaphore = new(0);

    public void Set() => semaphore.Release();

    public void Wait() => semaphore.Wait();

    public void Dispose() => semaphore.Dispose();
}

internal sealed class SlimSignal(int? spinCount) : IHandoffSignal
{
    private readonly ManualResetEventSlim handle = spinCount is { } count ? new ManualResetEventSlim(false, count) : new ManualResetEventSlim(false);

    public void Set() => handle.Set();

    public void Wait()
    {
        handle.Wait();
        handle.Reset();
    }

    public void Dispose() => handle.Dispose();
}

internal sealed class BurstSignal : IHandoffSignal
{
    private const int Empty = 0;

    private const int Signaled = 1;

    private const int Parked = 2;

    private static readonly long BurstTicks = Stopwatch.Frequency * 50 / 1_000_000;

    private static readonly long SpinTicks = Stopwatch.Frequency * 25 / 1_000_000;

    private readonly AutoResetEvent handle = new(false);

    private int state;

    private long lastWait;

    public void Set()
    {
        if (Interlocked.Exchange(ref state, Signaled) == Parked)
        {
            handle.Set();
        }
    }

    public void Wait()
    {
        var start = Stopwatch.GetTimestamp();
        if ((start - lastWait) < BurstTicks)
        {
            do
            {
                if (Volatile.Read(ref state) == Signaled)
                {
                    break;
                }

                Thread.SpinWait(4);
            }
            while ((Stopwatch.GetTimestamp() - start) < SpinTicks);
        }

        if (Interlocked.CompareExchange(ref state, Parked, Empty) == Empty)
        {
            handle.WaitOne();
        }

        Volatile.Write(ref state, Empty);
        lastWait = Stopwatch.GetTimestamp();
    }

    public void Dispose() => handle.Dispose();
}
