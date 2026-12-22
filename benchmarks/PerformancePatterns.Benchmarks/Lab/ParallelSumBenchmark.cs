namespace PerformancePatterns.Benchmarks.Lab;

using System.Collections.Concurrent;
using System.Numerics;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ParallelSumBenchmark
{
    private int[] values = default!;

    [Params(10_000, 100_000, 1_000_000, 10_000_000)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        values = new int[Length];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = i % 100;
        }
    }

    [Benchmark(Baseline = true)]
    public int Sequential() => Sum(values);

    [Benchmark]
    public int ParallelElement()
    {
        var source = values;
        var total = 0;
        Parallel.For(
            0,
            source.Length,
            static () => 0,
            (i, _, local) => local + source[i],
            local => Interlocked.Add(ref total, local));
        return total;
    }

    [Benchmark]
    public int ParallelChunk()
    {
        var source = values;
        var workers = Environment.ProcessorCount;
        var results = new int[workers];
        Parallel.For(0, workers, i =>
        {
            var start = (int)((long)source.Length * i / workers);
            var end = (int)((long)source.Length * (i + 1) / workers);
            results[i] = Sum(source.AsSpan(start, end - start));
        });

        return Sum(results);
    }

    [Benchmark]
    public int PlinqSum() => values.AsParallel().Sum();

    public static void Verify()
    {
        foreach (var length in new[] { 1, 1000, 100_003 })
        {
            var benchmark = new ParallelSumBenchmark { Length = length };
            benchmark.Setup();
            var expected = benchmark.values.Sum();
            if ((benchmark.Sequential() != expected) ||
                (benchmark.ParallelElement() != expected) ||
                (benchmark.ParallelChunk() != expected) ||
                (benchmark.PlinqSum() != expected))
            {
                throw new InvalidOperationException($"Verify failed. ParallelSum. length=[{length}]");
            }
        }
    }

    private static int Sum(ReadOnlySpan<int> source)
    {
        var sum = Vector<int>.Zero;
        while (source.Length >= Vector<int>.Count)
        {
            sum += new Vector<int>(source);
            source = source[Vector<int>.Count..];
        }

        var total = Vector.Sum(sum);
        foreach (var value in source)
        {
            total += value;
        }

        return total;
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ParallelComputeBenchmark
{
    private double[] values = default!;

    [Params(1_000, 10_000, 100_000)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        values = new double[Length];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = i * 0.001;
        }
    }

    [Benchmark(Baseline = true)]
    public double Sequential() => Compute(values);

    [Benchmark]
    public double ParallelElement()
    {
        var source = values;
        var sync = new Lock();
        var total = 0d;
        Parallel.For(
            0,
            source.Length,
            static () => 0d,
            (i, _, local) => local + Compute(source[i]),
            local =>
            {
                lock (sync)
                {
                    total += local;
                }
            });
        return total;
    }

    [Benchmark]
    public double ParallelRange()
    {
        var source = values;
        var sync = new Lock();
        var total = 0d;
        Parallel.ForEach(Partitioner.Create(0, source.Length), range =>
        {
            var local = Compute(source.AsSpan(range.Item1, range.Item2 - range.Item1));
            lock (sync)
            {
                total += local;
            }
        });
        return total;
    }

    [Benchmark]
    public double ParallelChunk()
    {
        var source = values;
        var workers = Environment.ProcessorCount;
        var results = new double[workers];
        Parallel.For(0, workers, i =>
        {
            var start = (int)((long)source.Length * i / workers);
            var end = (int)((long)source.Length * (i + 1) / workers);
            results[i] = Compute(source.AsSpan(start, end - start));
        });

        return results.Sum();
    }

    public static void Verify()
    {
        var benchmark = new ParallelComputeBenchmark { Length = 10_007 };
        benchmark.Setup();
        var expected = benchmark.Sequential();
        if ((Math.Abs(benchmark.ParallelElement() - expected) > 1e-6) ||
            (Math.Abs(benchmark.ParallelRange() - expected) > 1e-6) ||
            (Math.Abs(benchmark.ParallelChunk() - expected) > 1e-6))
        {
            throw new InvalidOperationException("Verify failed. ParallelCompute");
        }
    }

    private static double Compute(ReadOnlySpan<double> source)
    {
        var total = 0d;
        foreach (var value in source)
        {
            total += Compute(value);
        }

        return total;
    }

    private static double Compute(double value) => Math.Sin(value) * Math.Exp(-value);
}
