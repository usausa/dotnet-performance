namespace PerformancePatterns.Benchmarks.Lab;

using System.Numerics;
using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

using PerformancePatterns.Col;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class SampledHashSkewBenchmark
{
    private static readonly string[] BusinessNames =
    [
        "CustomerId", "CustomerName", "Address1", "Address2", "PostalCode", "PhoneNumber", "Email", "OrderId",
        "OrderDate", "ShipDate", "Quantity", "UnitPrice", "Discount", "TaxRate", "Amount", "Currency",
        "Status", "Remarks", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy", "DeletedAt", "Version",
        "CategoryId", "CategoryName", "ProductId", "ProductName", "Maker", "Stock", "Location", "Barcode"
    ];

    private string[] hits = default!;

    private string[] misses = default!;

    private Dictionary<string, int> dictionary = default!;

    private SampledTable<MaskIndexer> masked = default!;

    private SampledTable<MultiplyShiftIndexer> multiplied = default!;

    [Params(SampledNameSet.Column32, SampledNameSet.Column64, SampledNameSet.Column128, SampledNameSet.Business32)]
    public SampledNameSet Names { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var names = CreateNames(Names);
        hits = Copy(names);
        misses = Copy(CreateMissingNames(Names));
        dictionary = [];
        for (var i = 0; i < names.Length; i++)
        {
            dictionary.Add(names[i], i);
        }

        masked = new SampledTable<MaskIndexer>(names);
        multiplied = new SampledTable<MultiplyShiftIndexer>(names);
    }

    [Benchmark(Baseline = true)]
    public int DictionaryHit()
    {
        var total = 0;
        foreach (var name in hits)
        {
            if (dictionary.TryGetValue(name, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    [Benchmark]
    public int MaskHit()
    {
        var total = 0;
        foreach (var name in hits)
        {
            if (masked.TryGetValue(name, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    [Benchmark]
    public int MultiplyShiftHit()
    {
        var total = 0;
        foreach (var name in hits)
        {
            if (multiplied.TryGetValue(name, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    [Benchmark]
    public int DictionaryMiss()
    {
        var total = 0;
        foreach (var name in misses)
        {
            if (dictionary.TryGetValue(name, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    [Benchmark]
    public int MaskMiss()
    {
        var total = 0;
        foreach (var name in misses)
        {
            if (masked.TryGetValue(name, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    [Benchmark]
    public int MultiplyShiftMiss()
    {
        var total = 0;
        foreach (var name in misses)
        {
            if (multiplied.TryGetValue(name, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    public static void Verify()
    {
        foreach (var set in Enum.GetValues<SampledNameSet>())
        {
            var benchmark = new SampledHashSkewBenchmark { Names = set };
            benchmark.Setup();
            var count = benchmark.hits.Length;
            var expected = count * (count - 1) / 2;
            if ((benchmark.DictionaryHit() != expected) ||
                (benchmark.MaskHit() != expected) ||
                (benchmark.MultiplyShiftHit() != expected) ||
                (benchmark.DictionaryMiss() != 0) ||
                (benchmark.MaskMiss() != 0) ||
                (benchmark.MultiplyShiftMiss() != 0) ||
                (benchmark.masked.UsedBuckets >= benchmark.multiplied.UsedBuckets))
            {
                throw new InvalidOperationException($"Verify failed. SampledHashSkew. names=[{set}]");
            }
        }
    }

    private static string[] CreateNames(SampledNameSet set) => set switch
    {
        SampledNameSet.Column32 => CreateColumns(0, 32),
        SampledNameSet.Column64 => CreateColumns(0, 64),
        SampledNameSet.Column128 => CreateColumns(0, 128),
        _ => BusinessNames,
    };

    private static string[] CreateMissingNames(SampledNameSet set) => set switch
    {
        SampledNameSet.Column32 => CreateColumns(32, 32),
        SampledNameSet.Column64 => CreateColumns(64, 64),
        SampledNameSet.Column128 => CreateColumns(128, 128),
        _ => [.. BusinessNames.Select(static x => x + "Text")],
    };

    private static string[] CreateColumns(int start, int count)
    {
        var names = new string[count];
        for (var i = 0; i < names.Length; i++)
        {
            names[i] = $"Column{start + i}";
        }

        return names;
    }

    private static string[] Copy(string[] source)
    {
        var copy = new string[source.Length];
        for (var i = 0; i < copy.Length; i++)
        {
            copy[i] = new string(source[i].AsSpan());
        }

        return copy;
    }
}

public enum SampledNameSet
{
    Column32,
    Column64,
    Column128,
    Business32
}

internal interface IBucketIndexer
{
    static abstract int GetIndex(int hash, int mask, int shift);
}

internal readonly struct MaskIndexer : IBucketIndexer
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetIndex(int hash, int mask, int shift) => hash & mask;
}

internal readonly struct MultiplyShiftIndexer : IBucketIndexer
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetIndex(int hash, int mask, int shift) => (int)(((uint)hash * 0x9E3779B1u) >> shift);
}

internal sealed class SampledTable<TIndexer>
    where TIndexer : struct, IBucketIndexer
{
    private readonly SampledBucket[] buckets;

    private readonly int mask;

    private readonly int shift;

    public SampledTable(string[] names)
    {
        var size = (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(names.Length * 2, 4));
        mask = size - 1;
        shift = 32 - BitOperations.Log2((uint)size);

        var work = new List<int>?[size];
        for (var i = 0; i < names.Length; i++)
        {
            var index = TIndexer.GetIndex(SampledNameTable<int>.CalculateHash(names[i]), mask, shift);
            (work[index] ??= []).Add(i);
        }

        buckets = new SampledBucket[size];
        for (var i = 0; i < size; i++)
        {
            var items = work[i];
            if (items is null)
            {
                buckets[i] = new SampledBucket([], []);
                continue;
            }

            UsedBuckets++;
            buckets[i] = new SampledBucket([.. items.Select(x => names[x])], [.. items]);
        }
    }

    public int UsedBuckets { get; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(ReadOnlySpan<char> key, out int value)
    {
        ref var bucket = ref buckets[TIndexer.GetIndex(SampledNameTable<int>.CalculateHash(key), mask, shift)];
        var keys = bucket.Keys;
        for (var i = 0; i < keys.Length; i++)
        {
            if (key.SequenceEqual(keys[i]))
            {
                value = bucket.Values[i];
                return true;
            }
        }

        value = 0;
        return false;
    }
}

internal readonly struct SampledBucket(string[] keys, int[] values)
{
    public string[] Keys { get; } = keys;

    public int[] Values { get; } = values;
}
