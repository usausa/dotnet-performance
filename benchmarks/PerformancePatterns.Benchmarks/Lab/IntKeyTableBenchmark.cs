namespace PerformancePatterns.Benchmarks.Lab;

using System.Collections.Frozen;
using System.Numerics;
using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class IntKeyTableBenchmark
{
    private const int N = 1024;

    private int[] hits = default!;

    private int[] misses = default!;

    private Dictionary<int, int> dictionary = default!;

    private FrozenDictionary<int, int> frozen = default!;

    private LinearProbeTable probe = default!;

    [Params(16, 256, 4096)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var random = new PseudoSequence(42);
        dictionary = [];
        while (dictionary.Count < Count)
        {
            dictionary.TryAdd((int)random.Next(), dictionary.Count);
        }

        frozen = dictionary.ToFrozenDictionary();
        probe = new LinearProbeTable(dictionary);

        var keys = dictionary.Keys.ToArray();
        hits = new int[N];
        misses = new int[N];
        for (var i = 0; i < N; i++)
        {
            hits[i] = keys[random.Next(keys.Length)];
            var miss = (int)random.Next();
            while (dictionary.ContainsKey(miss))
            {
                miss = (int)random.Next();
            }

            misses[i] = miss;
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public int DictionaryHit() => FindDictionary(hits);

    [Benchmark(OperationsPerInvoke = N)]
    public int FrozenHit() => FindFrozen(hits);

    [Benchmark(OperationsPerInvoke = N)]
    public int LinearProbeHit() => FindProbe(hits);

    [Benchmark(OperationsPerInvoke = N)]
    public int DictionaryMiss() => FindDictionary(misses);

    [Benchmark(OperationsPerInvoke = N)]
    public int FrozenMiss() => FindFrozen(misses);

    [Benchmark(OperationsPerInvoke = N)]
    public int LinearProbeMiss() => FindProbe(misses);

    public static void Verify()
    {
        foreach (var count in new[] { 1, 16, 4096 })
        {
            var benchmark = new IntKeyTableBenchmark { Count = count };
            benchmark.Setup();
            var expected = benchmark.DictionaryHit();
            if ((benchmark.FrozenHit() != expected) ||
                (benchmark.LinearProbeHit() != expected) ||
                (benchmark.DictionaryMiss() != 0) ||
                (benchmark.FrozenMiss() != 0) ||
                (benchmark.LinearProbeMiss() != 0) ||
                benchmark.dictionary.Any(x => !benchmark.probe.TryGetValue(x.Key, out var value) || (value != x.Value)))
            {
                throw new InvalidOperationException($"Verify failed. IntKeyTable. count=[{count}]");
            }
        }
    }

    private int FindDictionary(int[] keys)
    {
        var total = 0;
        foreach (var key in keys)
        {
            if (dictionary.TryGetValue(key, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    private int FindFrozen(int[] keys)
    {
        var total = 0;
        foreach (var key in keys)
        {
            if (frozen.TryGetValue(key, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    private int FindProbe(int[] keys)
    {
        var total = 0;
        foreach (var key in keys)
        {
            if (probe.TryGetValue(key, out var value))
            {
                total += value;
            }
        }

        return total;
    }
}

internal sealed class LinearProbeTable
{
    private readonly ProbeEntry[] entries;

    private readonly int shift;

    public LinearProbeTable(Dictionary<int, int> source)
    {
        var size = (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(source.Count * 2, 4));
        shift = 32 - BitOperations.Log2((uint)size);
        entries = new ProbeEntry[size];
        foreach (var pair in source)
        {
            var index = GetIndex(pair.Key);
            while (entries[index].Used)
            {
                index = (index + 1) & (size - 1);
            }

            entries[index] = new ProbeEntry(pair.Key, pair.Value, true);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(int key, out int value)
    {
        var table = entries;
        var index = GetIndex(key);
        while (true)
        {
            ref readonly var entry = ref table[index];
            if (!entry.Used)
            {
                value = 0;
                return false;
            }

            if (entry.Key == key)
            {
                value = entry.Value;
                return true;
            }

            index = (index + 1) & (table.Length - 1);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetIndex(int key) => (int)(((uint)key * 0x9E3779B1u) >> shift);

    private readonly record struct ProbeEntry(int Key, int Value, bool Used);
}
