namespace PerformancePatterns.Benchmarks.Lab;

using System.Collections.Frozen;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

// COL-02 study: the build cost of FrozenDictionary (the denominator of the adoption trade-off)
[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class FrozenBuildBenchmark
{
    private KeyValuePair<string, int>[] pairs = default!;

    // 1024: R-08 revival check - does the lookup side start to win at larger sizes?
    [Params(16, 256, 1024)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        pairs = new KeyValuePair<string, int>[Count];
        for (var i = 0; i < Count; i++)
        {
            pairs[i] = new KeyValuePair<string, int>("Key" + i, i);
        }
    }

    [Benchmark(Baseline = true)]
    public int BuildDictionary()
    {
        var dictionary = new Dictionary<string, int>(Count, StringComparer.Ordinal);
        foreach (var pair in pairs)
        {
            dictionary[pair.Key] = pair.Value;
        }

        return dictionary.Count;
    }

    [Benchmark]
    public int BuildFrozen()
    {
        var frozen = pairs.ToFrozenDictionary(static p => p.Key, static p => p.Value, StringComparer.Ordinal);
        return frozen.Count;
    }
}

// COL-02 study: the lookup cost (the numerator of the adoption trade-off) — a full scan with non-interned keys
[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class FrozenLookupBenchmark
{
    private Dictionary<string, int> dictionary = default!;

    private FrozenDictionary<string, int> frozen = default!;

    private string[] probes = default!;

    // 1024: R-08 revival check - does the lookup side start to win at larger sizes?
    [Params(16, 256, 1024)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var pairs = new Dictionary<string, int>(StringComparer.Ordinal);
        probes = new string[Count];
        for (var i = 0; i < Count; i++)
        {
            var key = "Key" + i;
            pairs[key] = i;
            probes[i] = new string(key.AsSpan());   // Non-interned runtime key
        }

        dictionary = pairs;
        frozen = pairs.ToFrozenDictionary(StringComparer.Ordinal);
    }

    [Benchmark(Baseline = true)]
    public int LookupDictionary()
    {
        var total = 0;
        foreach (var probe in probes)
        {
            dictionary.TryGetValue(probe, out var value);
            total += value;
        }

        return total;
    }

    [Benchmark]
    public int LookupFrozen()
    {
        var total = 0;
        foreach (var probe in probes)
        {
            frozen.TryGetValue(probe, out var value);
            total += value;
        }

        return total;
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class FrozenBuildSourceBenchmark
{
    private KeyValuePair<string, int>[] pairs = default!;

    private Dictionary<string, int> dictionary = default!;

    [Params(256, 4096)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        pairs = new KeyValuePair<string, int>[Count];
        for (var i = 0; i < Count; i++)
        {
            pairs[i] = new KeyValuePair<string, int>("Key" + i, i);
        }

        dictionary = new Dictionary<string, int>(pairs, StringComparer.Ordinal);
    }

    [Benchmark(Baseline = true)]
    public int ArrayWithSelectors() => pairs.ToFrozenDictionary(static p => p.Key, static p => p.Value, StringComparer.Ordinal).Count;

    [Benchmark]
    public int ArrayOfPairs() => pairs.ToFrozenDictionary(StringComparer.Ordinal).Count;

    [Benchmark]
    public int IteratorWithSelectors() => Iterate(pairs).ToFrozenDictionary(static p => p.Key, static p => p.Value, StringComparer.Ordinal).Count;

    [Benchmark]
    public int IteratorOfPairs() => Iterate(pairs).ToFrozenDictionary(StringComparer.Ordinal).Count;

    [Benchmark]
    public int FromDictionary() => dictionary.ToFrozenDictionary(StringComparer.Ordinal).Count;

    public static void Verify()
    {
        var benchmark = new FrozenBuildSourceBenchmark { Count = 64 };
        benchmark.Setup();
        var expected = benchmark.pairs.ToFrozenDictionary(StringComparer.Ordinal);
        foreach (var built in new[]
        {
            benchmark.pairs.ToFrozenDictionary(static p => p.Key, static p => p.Value, StringComparer.Ordinal),
            Iterate(benchmark.pairs).ToFrozenDictionary(static p => p.Key, static p => p.Value, StringComparer.Ordinal),
            Iterate(benchmark.pairs).ToFrozenDictionary(StringComparer.Ordinal),
            benchmark.dictionary.ToFrozenDictionary(StringComparer.Ordinal),
        })
        {
            if ((built.Count != expected.Count) || built.Any(x => !expected.TryGetValue(x.Key, out var value) || (value != x.Value)))
            {
                throw new InvalidOperationException("Verify failed. FrozenBuildSource");
            }
        }

        if ((benchmark.ArrayWithSelectors() != 64) ||
            (benchmark.ArrayOfPairs() != 64) ||
            (benchmark.IteratorWithSelectors() != 64) ||
            (benchmark.IteratorOfPairs() != 64) ||
            (benchmark.FromDictionary() != 64))
        {
            throw new InvalidOperationException("Verify failed. FrozenBuildSource count");
        }
    }

    private static IEnumerable<KeyValuePair<string, int>> Iterate(KeyValuePair<string, int>[] source)
    {
        foreach (var pair in source)
        {
            yield return pair;
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class FrozenIntKeyBenchmark
{
    private KeyValuePair<int, int>[] pairs = default!;

    private Dictionary<int, int> dictionary = default!;

    private FrozenDictionary<int, int> frozen = default!;

    private int[] probes = default!;

    [Params(16, 256, 1024)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        pairs = new KeyValuePair<int, int>[Count];
        probes = new int[Count];
        for (var i = 0; i < Count; i++)
        {
            pairs[i] = new KeyValuePair<int, int>((i * 7919) + 13, i);
            probes[i] = pairs[i].Key;
        }

        dictionary = new Dictionary<int, int>(pairs);
        frozen = pairs.ToFrozenDictionary();
    }

    [Benchmark(Baseline = true)]
    public int LookupDictionary()
    {
        var total = 0;
        foreach (var probe in probes)
        {
            dictionary.TryGetValue(probe, out var value);
            total += value;
        }

        return total;
    }

    [Benchmark]
    public int LookupFrozen()
    {
        var total = 0;
        foreach (var probe in probes)
        {
            frozen.TryGetValue(probe, out var value);
            total += value;
        }

        return total;
    }

    [Benchmark]
    public int BuildDictionary() => new Dictionary<int, int>(pairs).Count;

    [Benchmark]
    public int BuildFrozen() => pairs.ToFrozenDictionary().Count;

    public static void Verify()
    {
        var benchmark = new FrozenIntKeyBenchmark { Count = 256 };
        benchmark.Setup();
        var expected = 256 * 255 / 2;
        if ((benchmark.LookupDictionary() != expected) ||
            (benchmark.LookupFrozen() != expected) ||
            (benchmark.BuildDictionary() != 256) ||
            (benchmark.BuildFrozen() != 256))
        {
            throw new InvalidOperationException("Verify failed. FrozenIntKey");
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class FrozenKeyTypeBenchmark
{
    private const int Probes = 1024;

    private FrozenLookupCase lookup = default!;

    [ParamsAllValues]
    public FrozenKeyKind Key { get; set; }

    [Params(4, 8, 32, 256)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        lookup = Key switch
        {
            FrozenKeyKind.IntSequential => FrozenLookupCase.Create(Count, static i => i),
            FrozenKeyKind.IntSparse => FrozenLookupCase.Create(Count, static i => (i * 7919) + 13),
            _ => Count switch
            {
                4 => FrozenLookupCase.Create(Count, static i => (FrozenKey4)i),
                8 => FrozenLookupCase.Create(Count, static i => (FrozenKey8)i),
                32 => FrozenLookupCase.Create(Count, static i => (FrozenKey32)i),
                _ => FrozenLookupCase.Create(Count, static i => (FrozenKey256)i),
            },
        };
    }

    [Benchmark(Baseline = true)]
    public int LookupDictionary() => lookup.LookupDictionary();

    [Benchmark]
    public int LookupFrozen() => lookup.LookupFrozen();

    [Benchmark]
    public int BuildDictionary() => lookup.BuildDictionary();

    [Benchmark]
    public int BuildFrozen() => lookup.BuildFrozen();

    public static void Verify()
    {
        foreach (var key in Enum.GetValues<FrozenKeyKind>())
        {
            foreach (var count in new[] { 4, 8, 32, 256 })
            {
                var benchmark = new FrozenKeyTypeBenchmark { Key = key, Count = count };
                benchmark.Setup();
                var expected = benchmark.LookupDictionary();
                if ((expected <= Probes) ||
                    (benchmark.LookupFrozen() != expected) ||
                    (benchmark.BuildDictionary() != count) ||
                    (benchmark.BuildFrozen() != count))
                {
                    throw new InvalidOperationException($"Verify failed. FrozenKeyType {key} {count}");
                }
            }
        }
    }

    internal static TKey[] PickProbes<TKey>(TKey[] keys)
    {
        var state = 42u;
        var probes = new TKey[Probes];
        for (var i = 0; i < probes.Length; i++)
        {
            state = (state * 1664525u) + 1013904223u;
            probes[i] = keys[(int)((state >> 16) % (uint)keys.Length)];
        }

        return probes;
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class FrozenCompositeKeyBenchmark
{
    private static readonly Type[] Types =
    [
        typeof(int), typeof(long), typeof(short), typeof(byte), typeof(bool),
        typeof(char), typeof(double), typeof(float), typeof(decimal), typeof(string),
        typeof(object), typeof(Guid), typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan),
        typeof(Uri), typeof(Version), typeof(Type), typeof(Exception), typeof(StringComparer),
    ];

    private FrozenLookupCase lookup = default!;

    [ParamsAllValues]
    public FrozenCompositeKind Key { get; set; }

    [Params(4, 16, 64)]
    public int Count { get; set; }

    [Params(true, false)]
    public bool Hit { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        lookup = Key == FrozenCompositeKind.TypePair
            ? FrozenLookupCase.Create(Count, TypePair, Hit)
            : FrozenLookupCase.Create(Count, static i => (i, (i * 7) + 3), Hit);
    }

    [Benchmark(Baseline = true)]
    public int LookupDictionary() => lookup.LookupDictionary();

    [Benchmark]
    public int LookupFrozen() => lookup.LookupFrozen();

    [Benchmark]
    public int BuildDictionary() => lookup.BuildDictionary();

    [Benchmark]
    public int BuildFrozen() => lookup.BuildFrozen();

    public static void Verify()
    {
        foreach (var key in Enum.GetValues<FrozenCompositeKind>())
        {
            foreach (var count in new[] { 4, 16, 64 })
            {
                foreach (var hit in new[] { true, false })
                {
                    var benchmark = new FrozenCompositeKeyBenchmark { Key = key, Count = count, Hit = hit };
                    benchmark.Setup();
                    var expected = benchmark.LookupDictionary();
                    if ((hit ? (expected <= 1024) : (expected != 0)) ||
                        (benchmark.LookupFrozen() != expected) ||
                        (benchmark.BuildDictionary() != count) ||
                        (benchmark.BuildFrozen() != count))
                    {
                        throw new InvalidOperationException($"Verify failed. FrozenCompositeKey {key} {count} {hit}");
                    }
                }
            }
        }
    }

    private static (Type Service, Type? Implementation) TypePair(int index) =>
        index < Types.Length
            ? (Types[index], null)
            : (Types[index % Types.Length], Types[((index / Types.Length) + (index % Types.Length)) % Types.Length]);
}

public abstract class FrozenLookupCase
{
    public abstract int LookupDictionary();

    public abstract int LookupFrozen();

    public abstract int BuildDictionary();

    public abstract int BuildFrozen();

    public static FrozenLookupCase Create<TKey>(int count, Func<int, TKey> key)
        where TKey : notnull
    {
        var pairs = new KeyValuePair<TKey, int>[count];
        var keys = new TKey[count];
        for (var i = 0; i < count; i++)
        {
            keys[i] = key(i);
            pairs[i] = new KeyValuePair<TKey, int>(keys[i], i);
        }

        return new FrozenLookupCase<TKey>(pairs, FrozenKeyTypeBenchmark.PickProbes(keys));
    }

    public static FrozenLookupCase Create<TKey>(int count, Func<int, TKey> key, bool hit)
        where TKey : notnull
    {
        if (hit)
        {
            return Create(count, key);
        }

        var pairs = new KeyValuePair<TKey, int>[count];
        for (var i = 0; i < count; i++)
        {
            pairs[i] = new KeyValuePair<TKey, int>(key(i), i);
        }

        var misses = new TKey[64];
        for (var i = 0; i < misses.Length; i++)
        {
            misses[i] = key(count + i);
        }

        return new FrozenLookupCase<TKey>(pairs, FrozenKeyTypeBenchmark.PickProbes(misses));
    }
}

public sealed class FrozenLookupCase<TKey> : FrozenLookupCase
    where TKey : notnull
{
    private readonly KeyValuePair<TKey, int>[] pairs;

    private readonly Dictionary<TKey, int> dictionary;

    private readonly FrozenDictionary<TKey, int> frozen;

    private readonly TKey[] probes;

    public FrozenLookupCase(KeyValuePair<TKey, int>[] pairs, TKey[] probes)
    {
        this.pairs = pairs;
        this.probes = probes;
        dictionary = new Dictionary<TKey, int>(pairs);
        frozen = pairs.ToFrozenDictionary();
    }

    public override int LookupDictionary()
    {
        var total = 0;
        foreach (var probe in probes)
        {
            if (dictionary.TryGetValue(probe, out var value))
            {
                total += value + 1;
            }
        }

        return total;
    }

    public override int LookupFrozen()
    {
        var total = 0;
        foreach (var probe in probes)
        {
            if (frozen.TryGetValue(probe, out var value))
            {
                total += value + 1;
            }
        }

        return total;
    }

    public override int BuildDictionary() => new Dictionary<TKey, int>(pairs).Count;

    public override int BuildFrozen() => pairs.ToFrozenDictionary().Count;
}

public enum FrozenKeyKind
{
    IntSequential,
    IntSparse,
    Enum,
}

public enum FrozenCompositeKind
{
    TypePair,
    IntPair,
}

public enum FrozenKey4
{
    V0,
    V1,
    V2,
    V3,
}

public enum FrozenKey8
{
    V0,
    V1,
    V2,
    V3,
    V4,
    V5,
    V6,
    V7,
}

public enum FrozenKey32
{
    V0,
    V1,
    V2,
    V3,
    V4,
    V5,
    V6,
    V7,
    V8,
    V9,
    V10,
    V11,
    V12,
    V13,
    V14,
    V15,
    V16,
    V17,
    V18,
    V19,
    V20,
    V21,
    V22,
    V23,
    V24,
    V25,
    V26,
    V27,
    V28,
    V29,
    V30,
    V31,
}

public enum FrozenKey256
{
    V0,
    V1,
    V2,
    V3,
    V4,
    V5,
    V6,
    V7,
    V8,
    V9,
    V10,
    V11,
    V12,
    V13,
    V14,
    V15,
    V16,
    V17,
    V18,
    V19,
    V20,
    V21,
    V22,
    V23,
    V24,
    V25,
    V26,
    V27,
    V28,
    V29,
    V30,
    V31,
    V32,
    V33,
    V34,
    V35,
    V36,
    V37,
    V38,
    V39,
    V40,
    V41,
    V42,
    V43,
    V44,
    V45,
    V46,
    V47,
    V48,
    V49,
    V50,
    V51,
    V52,
    V53,
    V54,
    V55,
    V56,
    V57,
    V58,
    V59,
    V60,
    V61,
    V62,
    V63,
    V64,
    V65,
    V66,
    V67,
    V68,
    V69,
    V70,
    V71,
    V72,
    V73,
    V74,
    V75,
    V76,
    V77,
    V78,
    V79,
    V80,
    V81,
    V82,
    V83,
    V84,
    V85,
    V86,
    V87,
    V88,
    V89,
    V90,
    V91,
    V92,
    V93,
    V94,
    V95,
    V96,
    V97,
    V98,
    V99,
    V100,
    V101,
    V102,
    V103,
    V104,
    V105,
    V106,
    V107,
    V108,
    V109,
    V110,
    V111,
    V112,
    V113,
    V114,
    V115,
    V116,
    V117,
    V118,
    V119,
    V120,
    V121,
    V122,
    V123,
    V124,
    V125,
    V126,
    V127,
    V128,
    V129,
    V130,
    V131,
    V132,
    V133,
    V134,
    V135,
    V136,
    V137,
    V138,
    V139,
    V140,
    V141,
    V142,
    V143,
    V144,
    V145,
    V146,
    V147,
    V148,
    V149,
    V150,
    V151,
    V152,
    V153,
    V154,
    V155,
    V156,
    V157,
    V158,
    V159,
    V160,
    V161,
    V162,
    V163,
    V164,
    V165,
    V166,
    V167,
    V168,
    V169,
    V170,
    V171,
    V172,
    V173,
    V174,
    V175,
    V176,
    V177,
    V178,
    V179,
    V180,
    V181,
    V182,
    V183,
    V184,
    V185,
    V186,
    V187,
    V188,
    V189,
    V190,
    V191,
    V192,
    V193,
    V194,
    V195,
    V196,
    V197,
    V198,
    V199,
    V200,
    V201,
    V202,
    V203,
    V204,
    V205,
    V206,
    V207,
    V208,
    V209,
    V210,
    V211,
    V212,
    V213,
    V214,
    V215,
    V216,
    V217,
    V218,
    V219,
    V220,
    V221,
    V222,
    V223,
    V224,
    V225,
    V226,
    V227,
    V228,
    V229,
    V230,
    V231,
    V232,
    V233,
    V234,
    V235,
    V236,
    V237,
    V238,
    V239,
    V240,
    V241,
    V242,
    V243,
    V244,
    V245,
    V246,
    V247,
    V248,
    V249,
    V250,
    V251,
    V252,
    V253,
    V254,
    V255,
}
