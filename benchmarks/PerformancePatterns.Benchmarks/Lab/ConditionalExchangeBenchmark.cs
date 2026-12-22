namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ConditionalExchangeBenchmark
{
    private const int N = 1000;

    private int failures;

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public int AlwaysExchange()
    {
        for (var i = 0; i < N; i++)
        {
            Interlocked.Exchange(ref failures, 0);
        }

        return failures;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int ReadBeforeExchange()
    {
        for (var i = 0; i < N; i++)
        {
            if (Volatile.Read(ref failures) != 0)
            {
                Interlocked.Exchange(ref failures, 0);
            }
        }

        return failures;
    }

    public static void Verify()
    {
        var benchmark = new ConditionalExchangeBenchmark { failures = 1 };
        if (benchmark.AlwaysExchange() != 0)
        {
            throw new InvalidOperationException("Verify failed. ConditionalExchange always");
        }

        benchmark.failures = 1;
        if (benchmark.ReadBeforeExchange() != 0)
        {
            throw new InvalidOperationException("Verify failed. ConditionalExchange read");
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ConditionalExchangeContendedBenchmark
{
    private const int Iterations = 50_000;

    private Action<int> alwaysWorker = default!;

    private Action<int> readWorker = default!;

    private int failures;

    [Params(4)]
    public int Workers { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        alwaysWorker = _ =>
        {
            for (var i = 0; i < Iterations; i++)
            {
                Interlocked.Exchange(ref failures, 0);
            }
        };
        readWorker = _ =>
        {
            for (var i = 0; i < Iterations; i++)
            {
                if (Volatile.Read(ref failures) != 0)
                {
                    Interlocked.Exchange(ref failures, 0);
                }
            }
        };
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Iterations)]
    public int AlwaysExchange()
    {
        Parallel.For(0, Workers, alwaysWorker);
        return failures;
    }

    [Benchmark(OperationsPerInvoke = Iterations)]
    public int ReadBeforeExchange()
    {
        Parallel.For(0, Workers, readWorker);
        return failures;
    }

    public static void Verify()
    {
        var benchmark = new ConditionalExchangeContendedBenchmark { Workers = 4, failures = 1 };
        benchmark.Setup();
        if (benchmark.AlwaysExchange() != 0)
        {
            throw new InvalidOperationException("Verify failed. ConditionalExchangeContended always");
        }

        benchmark.failures = 1;
        if (benchmark.ReadBeforeExchange() != 0)
        {
            throw new InvalidOperationException("Verify failed. ConditionalExchangeContended read");
        }
    }
}
