namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class AsyncWrapperBenchmark
{
    private const int N = 100;

    private static readonly Task<int> Completed = Task.FromResult(42);

    private int cleanups;

    [Params(false, true)]
    public bool Suspend { get; set; }

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public async Task<int> AlwaysAsync()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += await WrapAlwaysAsync().ConfigureAwait(false);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public async Task<int> ForwardWhenCompleted()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += await WrapForward().ConfigureAwait(false);
        }

        return total;
    }

    public static void Verify()
    {
        foreach (var suspend in new[] { false, true })
        {
            var benchmark = new AsyncWrapperBenchmark { Suspend = suspend };
            if ((benchmark.AlwaysAsync().Result != N * 42) || (benchmark.cleanups != N) ||
                (benchmark.ForwardWhenCompleted().Result != N * 42) || (benchmark.cleanups != N * 2))
            {
                throw new InvalidOperationException($"Verify failed. AsyncWrapper {suspend}");
            }
        }
    }

    private async Task<int> WrapAlwaysAsync()
    {
        try
        {
            return await InnerAsync().ConfigureAwait(false);
        }
        finally
        {
            cleanups++;
        }
    }

    private Task<int> WrapForward()
    {
        var task = InnerAsync();
        if (task.IsCompletedSuccessfully)
        {
            cleanups++;
            return task;
        }

        return AwaitAndCleanupAsync(task);
    }

    private async Task<int> AwaitAndCleanupAsync(Task<int> task)
    {
        try
        {
            return await task.ConfigureAwait(false);
        }
        finally
        {
            cleanups++;
        }
    }

    private static async Task<int> YieldAsync()
    {
        await Task.Yield();
        return 42;
    }

    private Task<int> InnerAsync() => Suspend ? YieldAsync() : Completed;
}
