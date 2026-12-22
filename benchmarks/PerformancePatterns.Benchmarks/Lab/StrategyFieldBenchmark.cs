namespace PerformancePatterns.Benchmarks.Lab;

using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class StrategyFieldBenchmark
{
    private const int N = 1024;

    private readonly MutableFieldHolder<InlineStrategy64> mutableInline64 = new(new InlineStrategy64(1, 2));

    private readonly ReadonlyFieldHolder<InlineStrategy64> readonlyInline64 = new(new InlineStrategy64(1, 2));

    private readonly MutableFieldHolder<CallStrategy16> mutableCall16 = new(new CallStrategy16(1, 2));

    private readonly ReadonlyFieldHolder<CallStrategy16> readonlyCall16 = new(new CallStrategy16(1, 2));

    private readonly MutableFieldHolder<CallStrategy64> mutableCall64 = new(new CallStrategy64(1, 2));

    private readonly ReadonlyFieldHolder<CallStrategy64> readonlyCall64 = new(new CallStrategy64(1, 2));

    private readonly ReadonlyFieldRefHolder<CallStrategy64> readonlyRefCall64 = new(new CallStrategy64(1, 2));

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public long MutableInline64()
    {
        var total = 0L;
        for (var i = 0; i < N; i++)
        {
            total += mutableInline64.Apply(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long ReadonlyInline64()
    {
        var total = 0L;
        for (var i = 0; i < N; i++)
        {
            total += readonlyInline64.Apply(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long MutableCall16()
    {
        var total = 0L;
        for (var i = 0; i < N; i++)
        {
            total += mutableCall16.Apply(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long ReadonlyCall16()
    {
        var total = 0L;
        for (var i = 0; i < N; i++)
        {
            total += readonlyCall16.Apply(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long MutableCall64()
    {
        var total = 0L;
        for (var i = 0; i < N; i++)
        {
            total += mutableCall64.Apply(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long ReadonlyCall64()
    {
        var total = 0L;
        for (var i = 0; i < N; i++)
        {
            total += readonlyCall64.Apply(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long ReadonlyAsRefCall64()
    {
        var total = 0L;
        for (var i = 0; i < N; i++)
        {
            total += readonlyRefCall64.Apply(i);
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new StrategyFieldBenchmark();
        var expected = benchmark.MutableInline64();
        if ((benchmark.ReadonlyInline64() != expected) ||
            (benchmark.MutableCall16() != expected) ||
            (benchmark.ReadonlyCall16() != expected) ||
            (benchmark.MutableCall64() != expected) ||
            (benchmark.ReadonlyCall64() != expected) ||
            (benchmark.ReadonlyAsRefCall64() != expected))
        {
            throw new InvalidOperationException("Verify failed. StrategyField");
        }
    }
}

internal interface IApplyStrategy
{
    long Apply(long value);
}

internal readonly struct InlineStrategy64(long offset, long scale) : IApplyStrategy
{
    private readonly StrategyPadding48 padding = new(0);

    public long Apply(long value) => (value * scale) + offset + padding[0];
}

internal readonly struct CallStrategy16(long offset, long scale) : IApplyStrategy
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public long Apply(long value) => (value * scale) + offset;
}

internal readonly struct CallStrategy64(long offset, long scale) : IApplyStrategy
{
    private readonly StrategyPadding48 padding = new(0);

    [MethodImpl(MethodImplOptions.NoInlining)]
    public long Apply(long value) => (value * scale) + offset + padding[0];
}

[InlineArray(6)]
internal struct StrategyPadding48
{
    private long element;

    public StrategyPadding48(long value)
    {
        element = value;
    }
}

internal sealed class MutableFieldHolder<TStrategy>(TStrategy strategy)
    where TStrategy : struct, IApplyStrategy
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public long Apply(long value) => strategy.Apply(value);
}

internal sealed class ReadonlyFieldHolder<TStrategy>(TStrategy strategy)
    where TStrategy : struct, IApplyStrategy
{
    private readonly TStrategy strategy = strategy;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public long Apply(long value) => strategy.Apply(value);
}

internal sealed class ReadonlyFieldRefHolder<TStrategy>(TStrategy strategy)
    where TStrategy : struct, IApplyStrategy
{
    private readonly TStrategy strategy = strategy;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public long Apply(long value) => Unsafe.AsRef(in strategy).Apply(value);
}
