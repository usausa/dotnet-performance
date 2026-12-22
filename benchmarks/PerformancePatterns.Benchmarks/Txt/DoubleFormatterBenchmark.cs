namespace PerformancePatterns.Benchmarks.Txt;

using System.Globalization;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

using PerformancePatterns.Benchmarks.Lab;
using PerformancePatterns.Txt;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class DoubleFormatterBenchmark
{
    private double[] values = default!;

    private char[] buffer = default!;

    [Params(DoubleValueKind.Whole, DoubleValueKind.TwoDecimals, DoubleValueKind.Full)]
    public DoubleValueKind Kind { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        values = DoubleFormatterData.Create(Kind);
        buffer = new char[64];
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = DoubleFormatterData.Count)]
    public int Standard()
    {
        var total = 0;
        foreach (var value in values)
        {
            value.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture);
            total += written;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = DoubleFormatterData.Count)]
    public int WholeShortcut()
    {
        var total = 0;
        foreach (var value in values)
        {
            TryFormatWhole(value, buffer, out var written);
            total += written;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = DoubleFormatterData.Count)]
    public int ScaledShortcut()
    {
        var total = 0;
        foreach (var value in values)
        {
            DoubleFormatter.TryFormat(value, buffer, out var written);
            total += written;
        }

        return total;
    }

    public static void Verify()
    {
        Span<char> expected = stackalloc char[64];
        Span<char> actual = stackalloc char[64];
        foreach (var kind in Enum.GetValues<DoubleValueKind>())
        {
            foreach (var value in DoubleFormatterData.Create(kind))
            {
                value.TryFormat(expected, out var expectedLength, default, CultureInfo.InvariantCulture);
                TryFormatWhole(value, actual, out var actualLength);
                if (!expected[..expectedLength].SequenceEqual(actual[..actualLength]))
                {
                    throw new InvalidOperationException($"Verify failed. DoubleFormatter whole. value=[{value:R}]");
                }

                DoubleFormatter.TryFormat(value, actual, out actualLength);
                if (!expected[..expectedLength].SequenceEqual(actual[..actualLength]))
                {
                    throw new InvalidOperationException($"Verify failed. DoubleFormatter scaled. value=[{value:R}]");
                }
            }
        }
    }

    private static bool TryFormatWhole(double value, Span<char> destination, out int charsWritten)
    {
        if (Math.Abs(value) < 1e15)
        {
            var integer = (long)value;
            if ((integer == value) && ((integer != 0) || !double.IsNegative(value)))
            {
                return integer.TryFormat(destination, out charsWritten, default, CultureInfo.InvariantCulture);
            }
        }

        return value.TryFormat(destination, out charsWritten, default, CultureInfo.InvariantCulture);
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class DoubleTwoDecimalsBenchmark
{
    private const string Format = "0.##";

    private double[] values = default!;

    private char[] buffer = default!;

    [Params(DoubleValueKind.Whole, DoubleValueKind.TwoDecimals, DoubleValueKind.Full)]
    public DoubleValueKind Kind { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        values = DoubleFormatterData.Create(Kind);
        buffer = new char[64];
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = DoubleFormatterData.Count)]
    public int Standard()
    {
        var total = 0;
        foreach (var value in values)
        {
            value.TryFormat(buffer, out var written, Format, CultureInfo.InvariantCulture);
            total += written;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = DoubleFormatterData.Count)]
    public int ScaledShortcut()
    {
        var total = 0;
        foreach (var value in values)
        {
            DoubleFormatter.TryFormatTwoDecimals(value, buffer, out var written);
            total += written;
        }

        return total;
    }

    public static void Verify()
    {
        Span<char> expected = stackalloc char[64];
        Span<char> actual = stackalloc char[64];
        foreach (var kind in Enum.GetValues<DoubleValueKind>())
        {
            foreach (var value in DoubleFormatterData.Create(kind))
            {
                value.TryFormat(expected, out var expectedLength, Format, CultureInfo.InvariantCulture);
                DoubleFormatter.TryFormatTwoDecimals(value, actual, out var actualLength);
                if (!expected[..expectedLength].SequenceEqual(actual[..actualLength]))
                {
                    throw new InvalidOperationException($"Verify failed. DoubleTwoDecimals. value=[{value:R}]");
                }
            }
        }
    }
}

public enum DoubleValueKind
{
    Whole,
    TwoDecimals,
    Full
}

internal static class DoubleFormatterData
{
    public const int Count = 1000;

    public static double[] Create(DoubleValueKind kind)
    {
        var random = new PseudoSequence(42);
        var values = new double[Count];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = kind switch
            {
                DoubleValueKind.Whole => random.Next(2000),
                DoubleValueKind.TwoDecimals => random.Next(200_000) / 100.0,
                _ => random.NextDouble() * 2000,
            };
        }

        return values;
    }
}
