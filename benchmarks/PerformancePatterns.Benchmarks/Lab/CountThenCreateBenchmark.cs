namespace PerformancePatterns.Benchmarks.Lab;

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class CountThenCreateBenchmark
{
    private const int StackLength = 128;

    private NamedNumber[] items = default!;

    [Params(4, 32)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        items = new NamedNumber[Count];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = new NamedNumber($"Name{i}", i * 7919);
        }
    }

    [Benchmark(Baseline = true)]
    public string Builder()
    {
        var builder = new StringBuilder(StackLength);
        foreach (var item in items)
        {
            builder.Append(item.Name).Append('=').Append(item.Value).Append(';');
        }

        return builder.ToString();
    }

    [Benchmark]
    public string PooledGrow()
    {
        var handler = new DefaultInterpolatedStringHandler(0, 0, CultureInfo.InvariantCulture, stackalloc char[StackLength]);
        foreach (var item in items)
        {
            handler.AppendLiteral(item.Name);
            handler.AppendLiteral("=");
            handler.AppendFormatted(item.Value);
            handler.AppendLiteral(";");
        }

        return handler.ToStringAndClear();
    }

    [Benchmark]
    public string CountThenCreate()
    {
        Span<char> buffer = stackalloc char[StackLength];
        var length = Write(items, buffer);
        return length <= buffer.Length
            ? new string(buffer[..length])
            : string.Create(length, items, static (span, state) => Write(state, span));
    }

    public static void Verify()
    {
        foreach (var count in new[] { 0, 1, 4, 11, 12, 32, 200 })
        {
            var benchmark = new CountThenCreateBenchmark { Count = count };
            benchmark.Setup();
            var expected = benchmark.Builder();
            if ((benchmark.PooledGrow() != expected) || (benchmark.CountThenCreate() != expected))
            {
                throw new InvalidOperationException($"Verify failed. CountThenCreate. count=[{count}]");
            }
        }
    }

    private static int Write(NamedNumber[] items, Span<char> destination)
    {
        var writer = new CountingWriter(destination);
        foreach (var item in items)
        {
            writer.Append(item.Name);
            writer.Append('=');
            writer.Append(item.Value);
            writer.Append(';');
        }

        return writer.Length;
    }

    private ref struct CountingWriter(Span<char> destination)
    {
        private readonly Span<char> destination = destination;

        public int Length { get; private set; }

        public void Append(char value)
        {
            if ((uint)Length < (uint)destination.Length)
            {
                destination[Length] = value;
            }

            Length++;
        }

        public void Append(string value)
        {
            if ((uint)Length <= (uint)destination.Length)
            {
                value.TryCopyTo(destination[Length..]);
            }

            Length += value.Length;
        }

        public void Append(int value)
        {
            if (((uint)Length <= (uint)destination.Length) &&
                value.TryFormat(destination[Length..], out var written, default, CultureInfo.InvariantCulture))
            {
                Length += written;
                return;
            }

            Span<char> buffer = stackalloc char[11];
            value.TryFormat(buffer, out written, default, CultureInfo.InvariantCulture);
            Length += written;
        }
    }
}

public sealed record NamedNumber(string Name, int Value);
