namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class AwaitCanceledBenchmark
{
    private static readonly Task CanceledTask = Task.FromCanceled(new CancellationToken(true));

    private static readonly ConfigureAwaitOptions SuppressOption = Enum.Parse<ConfigureAwaitOptions>(nameof(ConfigureAwaitOptions.SuppressThrowing));

    [Benchmark(Baseline = true)]
    public async Task<bool> CompletedTryCatch()
    {
        try
        {
            await CanceledTask.ConfigureAwait(false);
            return false;
        }
        catch (OperationCanceledException)
        {
            return true;
        }
    }

    [Benchmark]
    public async Task<bool> CompletedSuppressThrowing()
    {
        var task = CanceledTask;
        await task.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return task.IsCanceled;
    }

    [Benchmark]
    public async Task<bool> PendingTryCatch()
    {
        using var source = new CancellationTokenSource();
        var task = Task.Delay(Timeout.Infinite, source.Token);
        await source.CancelAsync().ConfigureAwait(false);
        try
        {
            await task.ConfigureAwait(false);
            return false;
        }
        catch (OperationCanceledException)
        {
            return true;
        }
    }

    [Benchmark]
    public async Task<bool> PendingSuppressThrowing()
    {
        using var source = new CancellationTokenSource();
        var task = Task.Delay(Timeout.Infinite, source.Token);
        await source.CancelAsync().ConfigureAwait(false);
        await task.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return task.IsCanceled;
    }

    public static void Verify()
    {
        var benchmark = new AwaitCanceledBenchmark();
        if (!benchmark.CompletedTryCatch().Result ||
            !benchmark.CompletedSuppressThrowing().Result ||
            !benchmark.PendingTryCatch().Result ||
            !benchmark.PendingSuppressThrowing().Result)
        {
            throw new InvalidOperationException("Verify failed. AwaitCanceled");
        }

        try
        {
            _ = Task.FromResult(1).ConfigureAwait(SuppressOption);
        }
        catch (ArgumentOutOfRangeException)
        {
            return;
        }

        throw new InvalidOperationException("Verify failed. AwaitCanceled Task<int>");
    }
}
