namespace PerformancePatterns.Benchmarks.Lab;

using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class SnapshotReadBenchmark
{
    private readonly LockedState locked = new();

    private readonly VersionedState versioned = new();

    private readonly ReplacedState replaced = new();

    private long next;

    [GlobalSetup]
    public void Setup()
    {
        var state = new StateValue(1, 2, 3, 4);
        locked.Write(state);
        versioned.Write(state);
        replaced.Write(state);
    }

    [Benchmark(Baseline = true)]
    public long LockRead() => locked.Read().Sum;

    [Benchmark]
    public long VersionedRead() => versioned.Read().Sum;

    [Benchmark]
    public long ReplacedRead() => replaced.Read().Sum;

    [Benchmark]
    public void LockWrite() => locked.Write(new StateValue(next++, 2, 3, 4));

    [Benchmark]
    public void VersionedWrite() => versioned.Write(new StateValue(next++, 2, 3, 4));

    [Benchmark]
    public void ReplacedWrite() => replaced.Write(new StateValue(next++, 2, 3, 4));

    public static void Verify()
    {
        var benchmark = new SnapshotReadBenchmark();
        benchmark.Setup();
        if ((benchmark.LockRead() != 10) || (benchmark.VersionedRead() != 10) || (benchmark.ReplacedRead() != 10))
        {
            throw new InvalidOperationException("Verify failed. SnapshotRead");
        }

        VerifyConsistency(new LockedState());
        VerifyConsistency(new VersionedState());
        VerifyConsistency(new ReplacedState());
    }

    private static void VerifyConsistency(ISharedState state)
    {
        var torn = 0;
        var stopping = false;
        state.Write(new StateValue(0, 0, 0, 0));
        var writer = Task.Run(() =>
        {
            for (var i = 1L; !Volatile.Read(ref stopping); i++)
            {
                state.Write(new StateValue(i, i, i, i));
            }
        });
        Parallel.For(0, 2, _ =>
        {
            for (var i = 0; i < 20_000; i++)
            {
                var value = state.Read();
                if ((value.First != value.Second) || (value.First != value.Third) || (value.First != value.Fourth))
                {
                    Interlocked.Increment(ref torn);
                }
            }
        });
        Volatile.Write(ref stopping, true);
        writer.Wait();
        if (torn != 0)
        {
            throw new InvalidOperationException($"Verify failed. SnapshotRead torn. type=[{state.GetType().Name}], count=[{torn}]");
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class SnapshotReadContendedBenchmark
{
    private const int Iterations = 1_000_000;

    private Action<int> lockWorker = default!;

    private Action<int> versionedWorker = default!;

    private Action<int> replacedWorker = default!;

    private Action<int> versionedInLambdaWorker = default!;

    private Action<int> replacedInLambdaWorker = default!;

    private Action<int> versionedLocalCopyWorker = default!;

    private Action<int> replacedLocalCopyWorker = default!;

    private long observed;

    [Params(1, 4)]
    public int Workers { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        lockWorker = CreateWorker(new LockedState());
        versionedWorker = CreateWorker(new VersionedState());
        replacedWorker = CreateWorker(new ReplacedState());
        versionedInLambdaWorker = CreateInLambdaWorker(new VersionedState());
        replacedInLambdaWorker = CreateInLambdaWorker(new ReplacedState());
        versionedLocalCopyWorker = CreateLocalCopyWorker(new VersionedState());
        replacedLocalCopyWorker = CreateLocalCopyWorker(new ReplacedState());
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Iterations)]
    public long LockRead()
    {
        Parallel.For(0, Workers, lockWorker);
        return observed;
    }

    [Benchmark(OperationsPerInvoke = Iterations)]
    public long VersionedRead()
    {
        Parallel.For(0, Workers, versionedWorker);
        return observed;
    }

    [Benchmark(OperationsPerInvoke = Iterations)]
    public long ReplacedRead()
    {
        Parallel.For(0, Workers, replacedWorker);
        return observed;
    }

    [Benchmark(OperationsPerInvoke = Iterations)]
    public long VersionedReadInLambda()
    {
        Parallel.For(0, Workers, versionedInLambdaWorker);
        return observed;
    }

    [Benchmark(OperationsPerInvoke = Iterations)]
    public long ReplacedReadInLambda()
    {
        Parallel.For(0, Workers, replacedInLambdaWorker);
        return observed;
    }

    [Benchmark(OperationsPerInvoke = Iterations)]
    public long VersionedReadLocalCopy()
    {
        Parallel.For(0, Workers, versionedLocalCopyWorker);
        return observed;
    }

    [Benchmark(OperationsPerInvoke = Iterations)]
    public long ReplacedReadLocalCopy()
    {
        Parallel.For(0, Workers, replacedLocalCopyWorker);
        return observed;
    }

    public static void Verify()
    {
        var benchmark = new SnapshotReadContendedBenchmark { Workers = 4 };
        benchmark.Setup();
        if ((benchmark.LockRead() != 10) || (benchmark.VersionedRead() != 10) || (benchmark.ReplacedRead() != 10) ||
            (benchmark.VersionedReadInLambda() != 10) || (benchmark.ReplacedReadInLambda() != 10) ||
            (benchmark.VersionedReadLocalCopy() != 10) || (benchmark.ReplacedReadLocalCopy() != 10))
        {
            throw new InvalidOperationException("Verify failed. SnapshotReadContended");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ReadLoop<TState>(TState state)
        where TState : class, ISharedState
    {
        var last = 0L;
        for (var i = 0; i < Iterations; i++)
        {
            last = state.Read().Sum;
        }

        return last;
    }

    private Action<int> CreateWorker<TState>(TState state)
        where TState : class, ISharedState
    {
        state.Write(new StateValue(1, 2, 3, 4));
        return _ => Volatile.Write(ref observed, ReadLoop(state));
    }

    private Action<int> CreateInLambdaWorker<TState>(TState state)
        where TState : class, ISharedState
    {
        state.Write(new StateValue(1, 2, 3, 4));
        return _ =>
        {
            var last = 0L;
            for (var i = 0; i < Iterations; i++)
            {
                last = state.Read().Sum;
            }

            Volatile.Write(ref observed, last);
        };
    }

    private Action<int> CreateLocalCopyWorker<TState>(TState state)
        where TState : class, ISharedState
    {
        state.Write(new StateValue(1, 2, 3, 4));
        return _ =>
        {
            var local = state;
            var last = 0L;
            for (var i = 0; i < Iterations; i++)
            {
                last = local.Read().Sum;
            }

            Volatile.Write(ref observed, last);
        };
    }
}

internal readonly record struct StateValue(long First, long Second, long Third, long Fourth)
{
    public long Sum => First + Second + Third + Fourth;
}

internal interface ISharedState
{
    StateValue Read();

    void Write(StateValue newValue);
}

internal sealed class LockedState : ISharedState
{
    private readonly Lock sync = new();

    private StateValue value;

    public StateValue Read()
    {
        lock (sync)
        {
            return value;
        }
    }

    public void Write(StateValue newValue)
    {
        lock (sync)
        {
            value = newValue;
        }
    }
}

internal sealed class VersionedState : ISharedState
{
    private readonly Lock sync = new();

    private StateValue value;

    private int version;

    public StateValue Read()
    {
        var spinner = default(SpinWait);
        while (true)
        {
            var before = Volatile.Read(ref version);
            if ((before & 1) == 0)
            {
                var copy = value;
                Volatile.ReadBarrier();
                if (version == before)
                {
                    return copy;
                }
            }

            spinner.SpinOnce();
        }
    }

    public void Write(StateValue newValue)
    {
        lock (sync)
        {
            version++;
            Volatile.WriteBarrier();
            value = newValue;
            Volatile.Write(ref version, version + 1);
        }
    }
}

internal sealed class ReplacedState : ISharedState
{
    private Snapshot current = new(default);

    public StateValue Read() => Volatile.Read(ref current).Value;

    public void Write(StateValue newValue) => Volatile.Write(ref current, new Snapshot(newValue));

    private sealed class Snapshot(StateValue value)
    {
        public StateValue Value { get; } = value;
    }
}
