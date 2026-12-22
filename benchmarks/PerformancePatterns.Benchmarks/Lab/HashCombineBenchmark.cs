namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class HashCombineBenchmark
{
    private const int Side = 32;

    private const int N = Side * Side;

    private CombineKey[] combineKeys = default!;

    private MultiplyKey[] multiplyKeys = default!;

    private MixedKey[] mixedKeys = default!;

    private RecordKey[] recordKeys = default!;

    [GlobalSetup]
    public void Setup()
    {
        combineKeys = PointKeys.Create(Side, static (x, y) => new CombineKey(x, y));
        multiplyKeys = PointKeys.Create(Side, static (x, y) => new MultiplyKey(x, y));
        mixedKeys = PointKeys.Create(Side, static (x, y) => new MixedKey(x, y));
        recordKeys = PointKeys.Create(Side, static (x, y) => new RecordKey(x, y));
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public int HashCodeCombine()
    {
        var total = 0;
        foreach (var key in combineKeys)
        {
            total += key.GetHashCode();
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int MultiplyXor()
    {
        var total = 0;
        foreach (var key in multiplyKeys)
        {
            total += key.GetHashCode();
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int MultiplyShift()
    {
        var total = 0;
        foreach (var key in mixedKeys)
        {
            total += key.GetHashCode();
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int RecordStruct()
    {
        var total = 0;
        foreach (var key in recordKeys)
        {
            total += key.GetHashCode();
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new HashCombineBenchmark();
        benchmark.Setup();
        benchmark.HashCodeCombine();
        benchmark.MultiplyXor();
        benchmark.MultiplyShift();
        benchmark.RecordStruct();
        if ((benchmark.combineKeys.Distinct().Count() != N) ||
            (benchmark.multiplyKeys.Distinct().Count() != N) ||
            (benchmark.mixedKeys.Distinct().Count() != N) ||
            (benchmark.recordKeys.Distinct().Count() != N))
        {
            throw new InvalidOperationException("Verify failed. HashCombine");
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class HashCombineLookupBenchmark
{
    private const int N = 1024;

    private int[] order = default!;

    private CombineKey[] combineKeys = default!;

    private MultiplyKey[] multiplyKeys = default!;

    private MixedKey[] mixedKeys = default!;

    private RecordKey[] recordKeys = default!;

    private Dictionary<CombineKey, int> combineMap = default!;

    private Dictionary<MultiplyKey, int> multiplyMap = default!;

    private Dictionary<MixedKey, int> mixedMap = default!;

    private Dictionary<RecordKey, int> recordMap = default!;

    [Params(8, 64)]
    public int Side { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        combineKeys = PointKeys.Create(Side, static (x, y) => new CombineKey(x, y));
        multiplyKeys = PointKeys.Create(Side, static (x, y) => new MultiplyKey(x, y));
        mixedKeys = PointKeys.Create(Side, static (x, y) => new MixedKey(x, y));
        recordKeys = PointKeys.Create(Side, static (x, y) => new RecordKey(x, y));
        combineMap = PointKeys.CreateMap(combineKeys);
        multiplyMap = PointKeys.CreateMap(multiplyKeys);
        mixedMap = PointKeys.CreateMap(mixedKeys);
        recordMap = PointKeys.CreateMap(recordKeys);

        var random = new PseudoSequence(42);
        order = new int[N];
        for (var i = 0; i < order.Length; i++)
        {
            order[i] = random.Next(Side * Side);
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public int HashCodeCombine() => Find(combineMap, combineKeys);

    [Benchmark(OperationsPerInvoke = N)]
    public int MultiplyXor() => Find(multiplyMap, multiplyKeys);

    [Benchmark(OperationsPerInvoke = N)]
    public int MultiplyShift() => Find(mixedMap, mixedKeys);

    [Benchmark(OperationsPerInvoke = N)]
    public int RecordStruct() => Find(recordMap, recordKeys);

    public static void Verify()
    {
        var benchmark = new HashCombineLookupBenchmark { Side = 64 };
        benchmark.Setup();
        var expected = benchmark.order.Sum();
        if ((benchmark.HashCodeCombine() != expected) ||
            (benchmark.MultiplyXor() != expected) ||
            (benchmark.MultiplyShift() != expected) ||
            (benchmark.RecordStruct() != expected))
        {
            throw new InvalidOperationException("Verify failed. HashCombineLookup");
        }
    }

    private int Find<TKey>(Dictionary<TKey, int> map, TKey[] keys)
        where TKey : struct
    {
        var total = 0;
        foreach (var index in order)
        {
            if (map.TryGetValue(keys[index], out var value))
            {
                total += value;
            }
        }

        return total;
    }
}

internal static class PointKeys
{
    public static TKey[] Create<TKey>(int side, Func<int, int, TKey> factory)
    {
        var keys = new TKey[side * side];
        for (var i = 0; i < keys.Length; i++)
        {
            keys[i] = factory(i / side, i % side);
        }

        return keys;
    }

    public static Dictionary<TKey, int> CreateMap<TKey>(TKey[] keys)
        where TKey : struct
    {
        var map = new Dictionary<TKey, int>(keys.Length);
        for (var i = 0; i < keys.Length; i++)
        {
            map.Add(keys[i], i);
        }

        return map;
    }
}

internal readonly record struct RecordKey(int X, int Y);

internal readonly struct CombineKey(int x, int y) : IEquatable<CombineKey>
{
    private readonly int x = x;

    private readonly int y = y;

    public bool Equals(CombineKey other) => (x == other.x) && (y == other.y);

    public override bool Equals(object? obj) => (obj is CombineKey other) && Equals(other);

    public override int GetHashCode() => HashCode.Combine(x, y);
}

internal readonly struct MultiplyKey(int x, int y) : IEquatable<MultiplyKey>
{
    private readonly int x = x;

    private readonly int y = y;

    public bool Equals(MultiplyKey other) => (x == other.x) && (y == other.y);

    public override bool Equals(object? obj) => (obj is MultiplyKey other) && Equals(other);

    public override int GetHashCode() => unchecked((x * 397) ^ y);
}

internal readonly struct MixedKey(int x, int y) : IEquatable<MixedKey>
{
    private readonly int x = x;

    private readonly int y = y;

    public bool Equals(MixedKey other) => (x == other.x) && (y == other.y);

    public override bool Equals(object? obj) => (obj is MixedKey other) && Equals(other);

    public override int GetHashCode() => unchecked((int)(((((ulong)(uint)x << 32) | (uint)y) * 0x9E3779B97F4A7C15) >> 32));
}
