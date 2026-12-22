namespace PerformancePatterns.Benchmarks.Lab;

using System.Collections;
using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class EmptyEnumeratorBenchmark
{
    private const int MixedCount = 16;

    private readonly NewEnumeratorList newEmpty = new([]);

    private readonly SharedEnumeratorList sharedEmpty = new([]);

    private readonly NewEnumeratorList newThree = new([1, 2, 3]);

    private readonly SharedEnumeratorList sharedThree = new([1, 2, 3]);

    private IEnumerable<int>[] newMixed = default!;

    private IEnumerable<int>[] sharedMixed = default!;

    [GlobalSetup]
    public void Setup()
    {
        newMixed = CreateMixed(newEmpty);
        sharedMixed = CreateMixed(sharedEmpty);
    }

    [Benchmark(Baseline = true)]
    public int NewWhenEmpty() => SumNew(newEmpty);

    [Benchmark]
    public int SharedWhenEmpty() => SumShared(sharedEmpty);

    [Benchmark]
    public int NewWithThree() => SumNew(newThree);

    [Benchmark]
    public int SharedWithThree() => SumShared(sharedThree);

    [Benchmark(OperationsPerInvoke = MixedCount)]
    public int NewMixed()
    {
        var total = 0;
        foreach (var source in newMixed)
        {
            total += SumNew(source);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = MixedCount)]
    public int SharedMixed()
    {
        var total = 0;
        foreach (var source in sharedMixed)
        {
            total += SumShared(source);
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new EmptyEnumeratorBenchmark();
        benchmark.Setup();
        using var first = benchmark.sharedEmpty.GetEnumerator();
        using var second = benchmark.sharedEmpty.GetEnumerator();
        if ((benchmark.NewWhenEmpty() != 0) ||
            (benchmark.SharedWhenEmpty() != 0) ||
            (benchmark.NewWithThree() != 6) ||
            (benchmark.SharedWithThree() != 6) ||
            (benchmark.NewMixed() != 48) ||
            (benchmark.SharedMixed() != 48) ||
            !ReferenceEquals(first, second))
        {
            throw new InvalidOperationException("Verify failed. EmptyEnumerator");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int SumNew(IEnumerable<int> source)
    {
        var total = 0;
        foreach (var value in source)
        {
            total += value;
        }

        return total;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int SumShared(IEnumerable<int> source)
    {
        var total = 0;
        foreach (var value in source)
        {
            total += value;
        }

        return total;
    }

    private static IEnumerable<int>[] CreateMixed(IEnumerable<int> empty)
    {
        IEnumerable<int>[] others = [new List<int> { 1, 2, 3 }, new Queue<int>([1, 2, 3]), new HashSet<int> { 1, 2, 3 }, new LinkedList<int>([1, 2, 3])];
        var sources = new IEnumerable<int>[MixedCount];
        for (var i = 0; i < sources.Length; i++)
        {
            sources[i] = (i & 1) == 0 ? empty : others[(i >> 1) % others.Length];
        }

        return sources;
    }
}

internal sealed class NewEnumeratorList(int[] items) : IEnumerable<int>
{
    public IEnumerator<int> GetEnumerator() => new ItemEnumerator(items);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

internal sealed class SharedEnumeratorList(int[] items) : IEnumerable<int>
{
    public IEnumerator<int> GetEnumerator() => items.Length == 0 ? ((IEnumerable<int>)[]).GetEnumerator() : new ItemEnumerator(items);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

internal sealed class ItemEnumerator(int[] items) : IEnumerator<int>
{
    private int index = -1;

    public int Current => items[index];

    object IEnumerator.Current => Current;

    public bool MoveNext() => ++index < items.Length;

    public void Reset() => index = -1;

    public void Dispose()
    {
    }
}
