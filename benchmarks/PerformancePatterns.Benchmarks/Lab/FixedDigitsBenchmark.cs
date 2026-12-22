namespace PerformancePatterns.Benchmarks.Lab;

using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class FixedDigitsBenchmark
{
    private const int Count = 256;

    private const int Width = 8;

    private byte[] source = default!;

    [GlobalSetup]
    public void Setup()
    {
        var random = new PseudoSequence(42);
        source = new byte[Count * Width];
        for (var i = 0; i < Count; i++)
        {
            random.Next(100_000_000).TryFormat(source.AsSpan(i * Width, Width), out _, "D8", CultureInfo.InvariantCulture);
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Count)]
    public int BclTryParse()
    {
        var total = 0;
        for (var i = 0; i < Count; i++)
        {
            if (TryParseBcl(source.AsSpan(i * Width, Width), out var value))
            {
                total ^= value;
            }
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int EarlyExit()
    {
        var total = 0;
        for (var i = 0; i < Count; i++)
        {
            if (TryParseEarlyExit(source.AsSpan(i * Width, Width), out var value))
            {
                total ^= value;
            }
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int CollectedFailure()
    {
        var total = 0;
        for (var i = 0; i < Count; i++)
        {
            if (TryParseCollected(source.AsSpan(i * Width, Width), out var value))
            {
                total ^= value;
            }
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = Count)]
    public int EightAtOnce()
    {
        var total = 0;
        for (var i = 0; i < Count; i++)
        {
            if (TryParseEightAtOnce(source.AsSpan(i * Width, Width), out var value))
            {
                total ^= value;
            }
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new FixedDigitsBenchmark();
        benchmark.Setup();
        var expected = benchmark.BclTryParse();
        if ((benchmark.EarlyExit() != expected) || (benchmark.CollectedFailure() != expected) || (benchmark.EightAtOnce() != expected))
        {
            throw new InvalidOperationException("Verify failed. FixedDigits");
        }

        var text = "12345678"u8.ToArray();
        for (var i = 0; i < Width; i++)
        {
            var original = text[i];
            for (var c = 0; c < 256; c++)
            {
                text[i] = (byte)c;
                var valid = (c >= '0') && (c <= '9');
                var trailingNull = (c == 0) && (i == (Width - 1));
                if ((TryParseBcl(text, out var bcl) != (valid || trailingNull)) ||
                    (TryParseEarlyExit(text, out var early) != valid) ||
                    (TryParseCollected(text, out var collected) != valid) ||
                    (TryParseEightAtOnce(text, out var eight) != valid) ||
                    (valid && ((early != bcl) || (collected != bcl) || (eight != bcl))))
                {
                    throw new InvalidOperationException($"Verify failed. FixedDigits. index=[{i}], char=[{c}]");
                }
            }

            text[i] = original;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool TryParseBcl(ReadOnlySpan<byte> text, out int value)
        => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool TryParseEarlyExit(ReadOnlySpan<byte> text, out int value)
    {
        var total = 0u;
        foreach (var c in text)
        {
            var digit = (uint)(c - '0');
            if (digit > 9)
            {
                value = 0;
                return false;
            }

            total = (total * 10) + digit;
        }

        value = (int)total;
        return true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool TryParseCollected(ReadOnlySpan<byte> text, out int value)
    {
        var total = 0;
        var bad = 0;
        foreach (var c in text)
        {
            var digit = c - '0';
            bad |= digit | (9 - digit);
            total = (total * 10) + digit;
        }

        value = total;
        return bad >= 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool TryParseEightAtOnce(ReadOnlySpan<byte> text, out int value)
    {
        var digits = BinaryPrimitives.ReadUInt64LittleEndian(text);
        var valid = (((digits + 0x4646464646464646) | (digits - 0x3030303030303030)) & 0x8080808080808080) == 0;
        digits -= 0x3030303030303030;
        digits = (digits * 10) + (digits >> 8);
        value = (int)((((digits & 0x000000FF000000FF) * 0x000F424000000064) + (((digits >> 16) & 0x000000FF000000FF) * 0x0000271000000001)) >> 32);
        return valid;
    }
}
