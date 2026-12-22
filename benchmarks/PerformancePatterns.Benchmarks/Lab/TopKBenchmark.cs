namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class TopKBenchmark
{
    private ScoredItem[] items = default!;

    [Params(1_000, 100_000)]
    public int Length { get; set; }

    [Params(10, 100)]
    public int Take { get; set; }

    [Params(ScoreOrder.Shuffled, ScoreOrder.Ascending)]
    public ScoreOrder Order { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        items = new ScoredItem[Length];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = new ScoredItem(i, i);
        }

        if (Order == ScoreOrder.Shuffled)
        {
            var random = new PseudoSequence(42);
            for (var i = items.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }

    [Benchmark(Baseline = true)]
    public ScoredItem[] OrderByTake() => [.. items.OrderByDescending(static x => x.Score).Take(Take)];

    [Benchmark]
    public ScoredItem[] SortCopy()
    {
        var copy = items.AsSpan().ToArray();
        copy.AsSpan().Sort(static (x, y) => y.Score.CompareTo(x.Score));
        return copy[..Take];
    }

    [Benchmark]
    public ScoredItem[] BoundedPriorityQueue()
    {
        var queue = new PriorityQueue<ScoredItem, double>(Take);
        foreach (var item in items)
        {
            if (queue.Count < Take)
            {
                queue.Enqueue(item, item.Score);
            }
            else if (queue.TryPeek(out _, out var lowest) && (item.Score > lowest))
            {
                queue.DequeueEnqueue(item, item.Score);
            }
        }

        var result = new ScoredItem[queue.Count];
        for (var i = result.Length - 1; i >= 0; i--)
        {
            result[i] = queue.Dequeue();
        }

        return result;
    }

    [Benchmark]
    public ScoredItem[] BoundedHeap()
    {
        var heap = new ScoredItem[Math.Min(Take, items.Length)];
        items.AsSpan(0, heap.Length).CopyTo(heap);
        for (var i = (heap.Length / 2) - 1; i >= 0; i--)
        {
            SiftDown(heap, i);
        }

        foreach (var item in items.AsSpan(heap.Length))
        {
            if (item.Score > heap[0].Score)
            {
                heap[0] = item;
                SiftDown(heap, 0);
            }
        }

        for (var end = heap.Length - 1; end > 0; end--)
        {
            (heap[0], heap[end]) = (heap[end], heap[0]);
            SiftDown(heap.AsSpan(0, end), 0);
        }

        return heap;
    }

    public static void Verify()
    {
        foreach (var order in Enum.GetValues<ScoreOrder>())
        {
            foreach (var take in new[] { 1, 10, 100, 1000 })
            {
                var benchmark = new TopKBenchmark { Length = 1000, Take = take, Order = order };
                benchmark.Setup();
                var expected = benchmark.OrderByTake().Select(static x => x.Id).ToArray();
                if (!expected.SequenceEqual(benchmark.SortCopy().Select(static x => x.Id)) ||
                    !expected.SequenceEqual(benchmark.BoundedPriorityQueue().Select(static x => x.Id)) ||
                    !expected.SequenceEqual(benchmark.BoundedHeap().Select(static x => x.Id)))
                {
                    throw new InvalidOperationException($"Verify failed. TopK. order=[{order}], take=[{take}]");
                }
            }
        }
    }

    private static void SiftDown(Span<ScoredItem> heap, int root)
    {
        var item = heap[root];
        while (true)
        {
            var child = (root * 2) + 1;
            if (child >= heap.Length)
            {
                break;
            }

            if ((child + 1 < heap.Length) && (heap[child + 1].Score < heap[child].Score))
            {
                child++;
            }

            if (item.Score <= heap[child].Score)
            {
                break;
            }

            heap[root] = heap[child];
            root = child;
        }

        heap[root] = item;
    }
}

public enum ScoreOrder
{
    Shuffled,
    Ascending
}

public sealed record ScoredItem(int Id, double Score);
