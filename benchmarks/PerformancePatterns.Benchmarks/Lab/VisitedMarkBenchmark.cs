namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class VisitedMarkBenchmark
{
    private const int Touches = 16;

    private readonly HashSet<int> visitedSet = new(Touches);

    private int[] touched = default!;

    private bool[] flags = default!;

    private int[] marks = default!;

    private int generation;

    [Params(256, 16384)]
    public int Size { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        flags = new bool[Size];
        marks = new int[Size];
        generation = 0;

        var random = new PseudoSequence(42);
        touched = new int[Touches];
        for (var i = 0; i < touched.Length; i++)
        {
            touched[i] = random.Next(Size);
        }
    }

    [Benchmark(Baseline = true)]
    public int ClearAll()
    {
        Array.Clear(flags);
        var count = 0;
        foreach (var index in touched)
        {
            if (!flags[index])
            {
                flags[index] = true;
                count++;
            }
        }

        return count;
    }

    [Benchmark]
    public int ClearTouched()
    {
        var count = 0;
        foreach (var index in touched)
        {
            if (!flags[index])
            {
                flags[index] = true;
                count++;
            }
        }

        foreach (var index in touched)
        {
            flags[index] = false;
        }

        return count;
    }

    [Benchmark]
    public int Generation()
    {
        if (generation == int.MaxValue)
        {
            Array.Clear(marks);
            generation = 0;
        }

        var current = ++generation;
        var count = 0;
        foreach (var index in touched)
        {
            if (marks[index] != current)
            {
                marks[index] = current;
                count++;
            }
        }

        return count;
    }

    [Benchmark]
    public int HashSet()
    {
        visitedSet.Clear();
        var count = 0;
        foreach (var index in touched)
        {
            if (visitedSet.Add(index))
            {
                count++;
            }
        }

        return count;
    }

    public static void Verify()
    {
        var benchmark = new VisitedMarkBenchmark { Size = 256 };
        benchmark.Setup();
        benchmark.touched[3] = benchmark.touched[0];
        var expected = benchmark.touched.Distinct().Count();
        for (var i = 0; i < 3; i++)
        {
            Array.Clear(benchmark.flags);
            if ((benchmark.ClearTouched() != expected) ||
                (benchmark.ClearAll() != expected) ||
                (benchmark.Generation() != expected) ||
                (benchmark.HashSet() != expected))
            {
                throw new InvalidOperationException("Verify failed. VisitedMark");
            }
        }

        benchmark.generation = int.MaxValue;
        if ((benchmark.Generation() != expected) || (benchmark.generation != 1))
        {
            throw new InvalidOperationException("Verify failed. VisitedMark generation");
        }
    }
}
