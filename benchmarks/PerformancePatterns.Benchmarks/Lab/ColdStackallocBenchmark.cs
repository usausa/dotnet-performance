namespace PerformancePatterns.Benchmarks.Lab;

using System.Globalization;
using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ColdStackallocBenchmark
{
    private const int N = 1024;

    private int[] values = default!;

    private char[] target = default!;

    [GlobalSetup]
    public void Setup()
    {
        values = new int[N];
        target = new char[N * 11];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = i % 10;
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public int StackallocInHotMethod()
    {
        var position = 0;
        foreach (var value in values)
        {
            position += WriteWithStackalloc(value, target.AsSpan(position));
        }

        return position;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int StackallocInColdMethod()
    {
        var position = 0;
        foreach (var value in values)
        {
            position += WriteWithColdMethod(value, target.AsSpan(position));
        }

        return position;
    }

    public static void Verify()
    {
        var benchmark = new ColdStackallocBenchmark();
        benchmark.Setup();
        if ((benchmark.StackallocInHotMethod() != N) || (benchmark.StackallocInColdMethod() != N))
        {
            throw new InvalidOperationException("Verify failed. ColdStackalloc");
        }

        Span<char> expected = stackalloc char[16];
        Span<char> actual = stackalloc char[16];
        foreach (var value in new[] { 0, 9, 10, 12345, int.MaxValue })
        {
            var expectedLength = WriteWithStackalloc(value, expected);
            var actualLength = WriteWithColdMethod(value, actual);
            if (!expected[..expectedLength].SequenceEqual(actual[..actualLength]) ||
                !expected[..expectedLength].SequenceEqual(value.ToString(CultureInfo.InvariantCulture)))
            {
                throw new InvalidOperationException($"Verify failed. ColdStackalloc. value=[{value}]");
            }
        }
    }

    private static int WriteWithStackalloc(int value, Span<char> destination)
    {
        if ((uint)value < 10)
        {
            destination[0] = (char)('0' + value);
            return 1;
        }

        Span<char> buffer = stackalloc char[64];
        value.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture);
        buffer[..written].CopyTo(destination);
        return written;
    }

    private static int WriteWithColdMethod(int value, Span<char> destination)
    {
        if ((uint)value < 10)
        {
            destination[0] = (char)('0' + value);
            return 1;
        }

        return WriteCold(value, destination);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int WriteCold(int value, Span<char> destination)
    {
        Span<char> buffer = stackalloc char[64];
        value.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture);
        buffer[..written].CopyTo(destination);
        return written;
    }
}
