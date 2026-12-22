namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class AsyncLocalWriteBenchmark
{
    private const int N = 100;

    private readonly AsyncLocal<int> valueLocal = new();

    private readonly AsyncLocal<AmbientState?> stateLocal = new();

    private AsyncLocal<string>[] others = default!;

    private AmbientState state = default!;

    [Params(0, 4)]
    public int Others { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        others = new AsyncLocal<string>[Others];
        for (var i = 0; i < others.Length; i++)
        {
            others[i] = new AsyncLocal<string> { Value = "Other" };
        }

        state = new AmbientState();
        stateLocal.Value = state;
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public int WriteValue()
    {
        for (var i = 0; i < N; i++)
        {
            valueLocal.Value = i;
        }

        return valueLocal.Value;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int WriteSameReference()
    {
        for (var i = 0; i < N; i++)
        {
            stateLocal.Value = state;
        }

        return stateLocal.Value!.Value;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int UpdateState()
    {
        for (var i = 0; i < N; i++)
        {
            stateLocal.Value!.Value = i;
        }

        return stateLocal.Value!.Value;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int ReadState()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += stateLocal.Value!.Value;
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new AsyncLocalWriteBenchmark { Others = 4 };
        benchmark.Setup();
        if ((benchmark.WriteValue() != (N - 1)) ||
            (benchmark.UpdateState() != (N - 1)) ||
            (benchmark.ReadState() != ((N - 1) * N)) ||
            (benchmark.WriteSameReference() != (N - 1)))
        {
            throw new InvalidOperationException("Verify failed. AsyncLocalWrite");
        }
    }

    private sealed class AmbientState
    {
        public int Value { get; set; }
    }
}
