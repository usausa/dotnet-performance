namespace PerformancePatterns.Benchmarks.Lab;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ThrowInliningBenchmark
{
    private const int N = 1024;

    private ValueHolder[] holders = default!;

    [GlobalSetup]
    public void Setup()
    {
        holders = new ValueHolder[N];
        for (var i = 0; i < holders.Length; i++)
        {
            holders[i] = new ValueHolder(i);
        }
    }

    [Benchmark(Baseline = true)]
    public long ConditionalThrow()
    {
        var total = 0L;
        var source = holders;
        for (var i = 0; i < source.Length; i++)
        {
            total += source[i].ValueOrThrow;
        }

        return total;
    }

    [Benchmark]
    public long ConditionalHelper()
    {
        var total = 0L;
        var source = holders;
        for (var i = 0; i < source.Length; i++)
        {
            total += source[i].ValueOrHelper;
        }

        return total;
    }

    [Benchmark]
    public long GuardHelper()
    {
        var total = 0L;
        var source = holders;
        for (var i = 0; i < source.Length; i++)
        {
            total += source[i].ValueGuarded;
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new ThrowInliningBenchmark();
        benchmark.Setup();
        const long expected = (long)N * (N - 1) / 2;
        if ((benchmark.ConditionalThrow() != expected) ||
            (benchmark.ConditionalHelper() != expected) ||
            (benchmark.GuardHelper() != expected))
        {
            throw new InvalidOperationException("Verify failed. ThrowInlining");
        }

        var empty = default(ValueHolder);
        ExpectInvalidOperation(() => empty.ValueOrThrow);
        ExpectInvalidOperation(() => empty.ValueOrHelper);
        ExpectInvalidOperation(() => empty.ValueGuarded);
    }

    private static void ExpectInvalidOperation(Func<int> read)
    {
        try
        {
            read();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("Verify failed. ThrowInlining exception");
    }
}

public readonly struct ValueHolder
{
    private readonly int value;

    private readonly bool hasValue;

    public ValueHolder(int value)
    {
        this.value = value;
        hasValue = true;
    }

    public int ValueOrThrow => hasValue ? value : throw new InvalidOperationException("No value.");

    public int ValueOrHelper => hasValue ? value : NoValue();

    public int ValueGuarded
    {
        get
        {
            if (!hasValue)
            {
                ThrowNoValue();
            }

            return value;
        }
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNoValue() => throw new InvalidOperationException("No value.");

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int NoValue() => throw new InvalidOperationException("No value.");
}
