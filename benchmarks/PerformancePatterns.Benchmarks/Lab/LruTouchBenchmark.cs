namespace PerformancePatterns.Benchmarks.Lab;

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class LruHitBenchmark
{
    private const int Capacity = 1024;

    private const int Operations = 1024;

    private int[] order = default!;

    private LinkedLru linked = default!;

    private StampedLru stamped = default!;

    [GlobalSetup]
    public void Setup()
    {
        linked = new LinkedLru(Capacity);
        stamped = new StampedLru(Capacity);
        for (var i = 0; i < Capacity; i++)
        {
            linked.Set(i, i);
            stamped.SetByScan(i, i);
        }

        var random = new PseudoSequence(42);
        order = new int[Operations];
        for (var i = 0; i < order.Length; i++)
        {
            order[i] = random.Next(Capacity);
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
    public long LinkedList()
    {
        var total = 0L;
        foreach (var key in order)
        {
            if (linked.TryGet(key, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public long Stamp()
    {
        var total = 0L;
        foreach (var key in order)
        {
            if (stamped.TryGet(key, out var value))
            {
                total += value;
            }
        }

        return total;
    }

    public static void Verify()
    {
        var linkedCache = new LinkedLru(3);
        var stampedCache = new StampedLru(3);
        for (var i = 0; i < 3; i++)
        {
            linkedCache.Set(i, i);
            stampedCache.SetByScan(i, i);
        }

        linkedCache.TryGet(0, out _);
        stampedCache.TryGet(0, out _);
        linkedCache.Set(3, 3);
        stampedCache.SetByScan(3, 3);
        for (var i = 0; i < 4; i++)
        {
            if ((linkedCache.TryGet(i, out var linkedValue) != (i != 1)) ||
                (stampedCache.TryGet(i, out var stampedValue) != (i != 1)) ||
                (linkedValue != stampedValue))
            {
                throw new InvalidOperationException($"Verify failed. LruHit. key=[{i}]");
            }
        }

        var benchmark = new LruHitBenchmark();
        benchmark.Setup();
        if (benchmark.LinkedList() != benchmark.Stamp())
        {
            throw new InvalidOperationException("Verify failed. LruHit");
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class LruInsertBenchmark
{
    private const int Operations = 64;

    private LinkedLru linked = default!;

    private StampedLru scanned = default!;

    private StampedLru sampled = default!;

    private int nextKey;

    [Params(128, 1024)]
    public int Capacity { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        linked = new LinkedLru(Capacity);
        scanned = new StampedLru(Capacity);
        sampled = new StampedLru(Capacity);
        for (nextKey = 0; nextKey < Capacity; nextKey++)
        {
            linked.Set(nextKey, nextKey);
            scanned.SetByScan(nextKey, nextKey);
            sampled.SetBySample(nextKey, nextKey);
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
    public int LinkedList()
    {
        for (var i = 0; i < Operations; i++)
        {
            linked.Set(nextKey, nextKey);
            nextKey++;
        }

        return linked.Count;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int StampScan()
    {
        for (var i = 0; i < Operations; i++)
        {
            scanned.SetByScan(nextKey, nextKey);
            nextKey++;
        }

        return scanned.Count;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int StampSample()
    {
        for (var i = 0; i < Operations; i++)
        {
            sampled.SetBySample(nextKey, nextKey);
            nextKey++;
        }

        return sampled.Count;
    }

    public static void Verify()
    {
        var benchmark = new LruInsertBenchmark { Capacity = 128 };
        benchmark.Setup();
        if ((benchmark.LinkedList() != benchmark.Capacity) ||
            (benchmark.StampScan() != benchmark.Capacity) ||
            (benchmark.StampSample() != benchmark.Capacity))
        {
            throw new InvalidOperationException("Verify failed. LruInsert");
        }
    }
}

internal sealed class LinkedLru(int capacity)
{
    private readonly Dictionary<int, LinkedListNode<KeyValuePair<int, int>>> map = new(capacity);

    private readonly LinkedList<KeyValuePair<int, int>> list = new();

    public int Count => map.Count;

    public bool TryGet(int key, out int value)
    {
        if (map.TryGetValue(key, out var node))
        {
            list.Remove(node);
            list.AddFirst(node);
            value = node.Value.Value;
            return true;
        }

        value = 0;
        return false;
    }

    public void Set(int key, int value)
    {
        if (map.Count == capacity)
        {
            var last = list.Last!;
            list.RemoveLast();
            map.Remove(last.Value.Key);
        }

        map.Add(key, list.AddFirst(new KeyValuePair<int, int>(key, value)));
    }
}

internal sealed class StampedLru(int capacity)
{
    private const int SampleCount = 8;

    private readonly Dictionary<int, int> map = new(capacity);

    private readonly int[] keys = new int[capacity];

    private readonly int[] values = new int[capacity];

    private readonly long[] stamps = new long[capacity];

    private PseudoSequence random = new(42);

    private long clock;

    public int Count => map.Count;

    public bool TryGet(int key, out int value)
    {
        ref var index = ref CollectionsMarshal.GetValueRefOrNullRef(map, key);
        if (Unsafe.IsNullRef(ref index))
        {
            value = 0;
            return false;
        }

        stamps[index] = ++clock;
        value = values[index];
        return true;
    }

    public void SetByScan(int key, int value)
    {
        var index = map.Count;
        if (index == capacity)
        {
            index = 0;
            var span = stamps.AsSpan();
            var oldest = span[0];
            for (var i = 1; i < span.Length; i++)
            {
                if (span[i] < oldest)
                {
                    oldest = span[i];
                    index = i;
                }
            }

            map.Remove(keys[index]);
        }

        Store(index, key, value);
    }

    public void SetBySample(int key, int value)
    {
        var index = map.Count;
        if (index == capacity)
        {
            index = random.Next(capacity);
            for (var i = 1; i < SampleCount; i++)
            {
                var candidate = random.Next(capacity);
                if (stamps[candidate] < stamps[index])
                {
                    index = candidate;
                }
            }

            map.Remove(keys[index]);
        }

        Store(index, key, value);
    }

    private void Store(int index, int key, int value)
    {
        keys[index] = key;
        values[index] = value;
        stamps[index] = ++clock;
        map.Add(key, index);
    }
}
