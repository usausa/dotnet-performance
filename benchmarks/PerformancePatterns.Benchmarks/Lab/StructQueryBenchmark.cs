namespace PerformancePatterns.Benchmarks.Lab;

using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class StructQueryBenchmark
{
    private int[] values = default!;

    [Params(16, 1024)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var random = new PseudoSequence(42);
        values = new int[Length];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = random.Next(1000);
        }
    }

    [Benchmark(Baseline = true)]
    public int Loop()
    {
        var total = 0;
        foreach (var value in values)
        {
            if (value >= 500)
            {
                total += value * 3;
            }
        }

        return total;
    }

    [Benchmark]
    public int Linq() => values.Where(static x => x >= 500).Sum(static x => x * 3);

    [Benchmark]
    public int DelegateOperators()
    {
        var query = new SelectDelegate<WhereDelegate<ArrayQuery>>(
            new WhereDelegate<ArrayQuery>(new ArrayQuery(values), static x => x >= 500),
            static x => x * 3);
        return Sum(ref query);
    }

    [Benchmark]
    public int StructOperators()
    {
        var query = new SelectStruct<WhereStruct<ArrayQuery, AtLeast500>, TimesThree>(
            new WhereStruct<ArrayQuery, AtLeast500>(new ArrayQuery(values)));
        return Sum(ref query);
    }

    public static void Verify()
    {
        var benchmark = new StructQueryBenchmark { Length = 1000 };
        benchmark.Setup();
        var expected = benchmark.Loop();
        if ((benchmark.Linq() != expected) || (benchmark.DelegateOperators() != expected) || (benchmark.StructOperators() != expected))
        {
            throw new InvalidOperationException("Verify failed. StructQuery");
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Sum<TQuery>(ref TQuery query)
        where TQuery : struct, IIntQuery
    {
        var total = 0;
        while (query.TryNext(out var value))
        {
            total += value;
        }

        return total;
    }
}

internal interface IIntQuery
{
    bool TryNext(out int value);
}

internal interface IIntPredicate
{
    static abstract bool Test(int value);
}

internal interface IIntSelector
{
    static abstract int Select(int value);
}

internal readonly struct AtLeast500 : IIntPredicate
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Test(int value) => value >= 500;
}

internal readonly struct TimesThree : IIntSelector
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Select(int value) => value * 3;
}

internal struct ArrayQuery(int[] source) : IIntQuery
{
    private int index;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryNext(out int value)
    {
        if ((uint)index < (uint)source.Length)
        {
            value = source[index++];
            return true;
        }

        value = 0;
        return false;
    }
}

internal struct WhereDelegate<TSource>(TSource source, Func<int, bool> predicate) : IIntQuery
    where TSource : struct, IIntQuery
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryNext(out int value)
    {
        while (source.TryNext(out value))
        {
            if (predicate(value))
            {
                return true;
            }
        }

        return false;
    }
}

internal struct SelectDelegate<TSource>(TSource source, Func<int, int> selector) : IIntQuery
    where TSource : struct, IIntQuery
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryNext(out int value)
    {
        if (source.TryNext(out value))
        {
            value = selector(value);
            return true;
        }

        return false;
    }
}

internal struct WhereStruct<TSource, TPredicate>(TSource source) : IIntQuery
    where TSource : struct, IIntQuery
    where TPredicate : struct, IIntPredicate
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryNext(out int value)
    {
        while (source.TryNext(out value))
        {
            if (TPredicate.Test(value))
            {
                return true;
            }
        }

        return false;
    }
}

internal struct SelectStruct<TSource, TSelector>(TSource source) : IIntQuery
    where TSource : struct, IIntQuery
    where TSelector : struct, IIntSelector
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryNext(out int value)
    {
        if (source.TryNext(out value))
        {
            value = TSelector.Select(value);
            return true;
        }

        return false;
    }
}
