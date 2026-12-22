namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class PatternFill3Benchmark
{
    private readonly Pixel3 value = new(1, 2, 3);

    private Pixel3[] target = default!;

    [Params(16, 64, 256, 4096)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup() => target = new Pixel3[Length];

    [Benchmark(Baseline = true)]
    public void SpanFill() => target.AsSpan().Fill(value);

    [Benchmark]
    public void DoublingCopy() => PatternFill.Fill(target, value);

    public static void Verify()
    {
        foreach (var length in new[] { 0, 1, 2, 3, 100, 4096 })
        {
            var benchmark = new PatternFill3Benchmark { Length = length };
            benchmark.Setup();
            benchmark.DoublingCopy();
            if (benchmark.target.Any(x => x != benchmark.value))
            {
                throw new InvalidOperationException($"Verify failed. PatternFill3. length=[{length}]");
            }
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class PatternFill24Benchmark
{
    private readonly Segment24 value = new(1, 2, 3);

    private Segment24[] target = default!;

    [Params(16, 64, 256, 4096)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup() => target = new Segment24[Length];

    [Benchmark(Baseline = true)]
    public void SpanFill() => target.AsSpan().Fill(value);

    [Benchmark]
    public void DoublingCopy() => PatternFill.Fill(target, value);

    public static void Verify()
    {
        foreach (var length in new[] { 0, 1, 2, 3, 100, 4096 })
        {
            var benchmark = new PatternFill24Benchmark { Length = length };
            benchmark.Setup();
            benchmark.DoublingCopy();
            if (benchmark.target.Any(x => x != benchmark.value))
            {
                throw new InvalidOperationException($"Verify failed. PatternFill24. length=[{length}]");
            }
        }
    }
}

internal readonly record struct Pixel3(byte Red, byte Green, byte Blue);

internal readonly record struct Segment24(double Start, double End, double Level);

internal static class PatternFill
{
    public static void Fill<T>(Span<T> target, T value)
    {
        if (target.IsEmpty)
        {
            return;
        }

        target[0] = value;
        var filled = 1;
        while (filled < target.Length)
        {
            var length = Math.Min(filled, target.Length - filled);
            target[..length].CopyTo(target[filled..]);
            filled += length;
        }
    }
}
