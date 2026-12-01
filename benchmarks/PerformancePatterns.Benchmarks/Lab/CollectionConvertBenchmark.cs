namespace PerformancePatterns.Benchmarks.Lab;

using System.Collections;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

// COL-06 study: ways to build an ImmutableArray (MoveToImmutable vs ToImmutable vs ToImmutableArray)
[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ImmutableBuildBenchmark
{
    private int[] source = default!;

    [Params(16, 256)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        source = new int[Count];
        for (var i = 0; i < Count; i++)
        {
            source[i] = i;
        }
    }

    [Benchmark(Baseline = true)]
    public int ToImmutableArrayExtension() => source.ToImmutableArray().Length;

    [Benchmark]
    public int BuilderToImmutable()
    {
        var builder = ImmutableArray.CreateBuilder<int>(Count);
        for (var i = 0; i < source.Length; i++)
        {
            builder.Add(source[i]);
        }

        return builder.ToImmutable().Length;
    }

    [Benchmark]
    public int BuilderMoveToImmutable()
    {
        var builder = ImmutableArray.CreateBuilder<int>(Count);
        for (var i = 0; i < source.Length; i++)
        {
            builder.Add(source[i]);
        }

        // When capacity and count match, the array can be finalized without a copy
        return builder.MoveToImmutable().Length;
    }
}

// COL-06 study: ways to allocate the destination List (new every time vs a preset capacity vs reuse with Clear + EnsureCapacity)
[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ListReuseBenchmark
{
    private int[] source = default!;

    private List<int> reused = default!;

    [Params(16, 256)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        source = new int[Count];
        for (var i = 0; i < Count; i++)
        {
            source[i] = i;
        }

        reused = [];
        reused.EnsureCapacity(Count);
    }

    [Benchmark(Baseline = true)]
    public int NewListNoCapacity()
    {
        var list = new List<int>();
        for (var i = 0; i < source.Length; i++)
        {
            list.Add(source[i]);
        }

        return list.Count;
    }

    [Benchmark]
    public int NewListWithCapacity()
    {
        var list = new List<int>(Count);
        for (var i = 0; i < source.Length; i++)
        {
            list.Add(source[i]);
        }

        return list.Count;
    }

    [Benchmark]
    public int ReuseWithClear()
    {
        reused.Clear();
        reused.EnsureCapacity(Count);
        for (var i = 0; i < source.Length; i++)
        {
            reused.Add(source[i]);
        }

        return reused.Count;
    }

    [Benchmark]
    public int ReuseWithSetCountSpan()
    {
        reused.Clear();
        CollectionsMarshal.SetCount(reused, Count);
        var span = CollectionsMarshal.AsSpan(reused);
        for (var i = 0; i < span.Length; i++)
        {
            span[i] = source[i];
        }

        return reused.Count;
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class NonGenericCopyToBenchmark
{
    private List<int> list = default!;

    private Array destination = default!;

    [Params(4, 16, 256)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        list = Enumerable.Range(0, Count).ToList();
        destination = new int[Count + 1];
    }

    // ❌ Copies the list into a temporary array first
    [Benchmark(Baseline = true)]
    public Array CopyThroughToArray()
    {
        CopyThroughToArray(list, destination, 1);
        return destination;
    }

    // ✅ Hands the copy to List<T>'s ICollection.CopyTo
    [Benchmark]
    public Array CopyThroughICollection()
    {
        CopyThroughICollection(list, destination, 1);
        return destination;
    }

    public static void Verify()
    {
        var benchmark = new NonGenericCopyToBenchmark { Count = 16 };
        benchmark.Setup();
        var before = (int[])benchmark.CopyThroughToArray().Clone();
        Array.Clear(benchmark.destination);
        var after = (int[])benchmark.CopyThroughICollection();
        if (!before.AsSpan().SequenceEqual(after) || (after[0] != 0) || (after[16] != 15))
        {
            throw new InvalidOperationException("Verify failed. NonGenericCopyTo");
        }

        var source = benchmark.list;
        Expect<RankException>(() => CopyThroughToArray(source, Array.CreateInstance(typeof(int), 4, 4), 0));
        Expect<ArgumentException>(() => CopyThroughICollection(source, Array.CreateInstance(typeof(int), 4, 4), 0));
        Expect<ArrayTypeMismatchException>(() => CopyThroughToArray(source, new string[16], 0));
        Expect<ArgumentException>(() => CopyThroughICollection(source, new string[16], 0));
    }

    private static void CopyThroughToArray(List<int> source, Array array, int index) =>
        Array.Copy(source.ToArray(), 0, array, index, source.Count);

    private static void CopyThroughICollection(List<int> source, Array array, int index) =>
        ((ICollection)source).CopyTo(array, index);

    private static void Expect<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex.GetType() == typeof(TException))
        {
            return;
        }

        throw new InvalidOperationException($"Verify failed. NonGenericCopyTo {typeof(TException).Name}");
    }
}
