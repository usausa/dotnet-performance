namespace PerformancePatterns.Benchmarks.Lab;

using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class MetricsGateBenchmark : IDisposable
{
    private const string Operation = "read";

    private Meter meter = default!;

    private Histogram<double> histogram = default!;

    private MeterListener? listener;

    private long recorded;

    [Params(false, true)]
    public bool Listening { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        meter = new Meter("PerformancePatterns.Benchmarks.MetricsGate");
        histogram = meter.CreateHistogram<double>("operation.duration", "ms");
        if (Listening)
        {
            listener = new MeterListener();
            listener.SetMeasurementEventCallback<double>((_, _, _, _) => recorded++);
            listener.EnableMeasurementEvents(histogram);
        }
    }

    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            listener?.Dispose();
            meter?.Dispose();
        }
    }

    [Benchmark(Baseline = true)]
    public int AlwaysMeasure()
    {
        var start = Stopwatch.GetTimestamp();
        var result = Work(1);
        histogram.Record(Stopwatch.GetElapsedTime(start).TotalMilliseconds, new KeyValuePair<string, object?>("operation", Operation));
        return result;
    }

    [Benchmark]
    public int MeasureWhenEnabled()
    {
        var start = histogram.Enabled ? Stopwatch.GetTimestamp() : 0;
        var result = Work(1);
        if (start != 0)
        {
            histogram.Record(Stopwatch.GetElapsedTime(start).TotalMilliseconds, new KeyValuePair<string, object?>("operation", Operation));
        }

        return result;
    }

    [Benchmark]
    public int WorkOnly() => Work(1);

    public static void Verify()
    {
        foreach (var listening in new[] { false, true })
        {
            using var benchmark = new MetricsGateBenchmark { Listening = listening };
            benchmark.Setup();
            if ((benchmark.AlwaysMeasure() != 2) || (benchmark.MeasureWhenEnabled() != 2) || (benchmark.WorkOnly() != 2) ||
                (benchmark.recorded != (listening ? 2 : 0)))
            {
                throw new InvalidOperationException($"Verify failed. MetricsGate. listening=[{listening}]");
            }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Work(int value) => value + 1;
}
