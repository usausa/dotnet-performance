namespace PerformancePatterns.Benchmarks.Lab;

using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class VectorWidthBenchmark
{
    private int[] values = default!;

    [Params(64, 4096)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        values = new int[Length];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = i % 1000;
        }
    }

    [Benchmark(Baseline = true)]
    public int VectorT()
    {
        ref var start = ref MemoryMarshal.GetArrayDataReference(values);
        var length = (nuint)values.Length;
        var sum = Vector<int>.Zero;
        nuint i = 0;
        for (; i + (nuint)Vector<int>.Count <= length; i += (nuint)Vector<int>.Count)
        {
            sum += Vector.LoadUnsafe(ref start, i);
        }

        return AddRest(Vector.Sum(sum), ref start, i, length);
    }

    [Benchmark]
    public int Fixed128()
    {
        ref var start = ref MemoryMarshal.GetArrayDataReference(values);
        var length = (nuint)values.Length;
        var sum = Vector128<int>.Zero;
        nuint i = 0;
        for (; i + (nuint)Vector128<int>.Count <= length; i += (nuint)Vector128<int>.Count)
        {
            sum += Vector128.LoadUnsafe(ref start, i);
        }

        return AddRest(Vector128.Sum(sum), ref start, i, length);
    }

    [Benchmark]
    public int Fixed256()
    {
        ref var start = ref MemoryMarshal.GetArrayDataReference(values);
        var length = (nuint)values.Length;
        var sum = Vector256<int>.Zero;
        nuint i = 0;
        for (; i + (nuint)Vector256<int>.Count <= length; i += (nuint)Vector256<int>.Count)
        {
            sum += Vector256.LoadUnsafe(ref start, i);
        }

        return AddRest(Vector256.Sum(sum), ref start, i, length);
    }

    [Benchmark]
    public int Fixed512()
    {
        ref var start = ref MemoryMarshal.GetArrayDataReference(values);
        var length = (nuint)values.Length;
        var sum = Vector512<int>.Zero;
        nuint i = 0;
        for (; i + (nuint)Vector512<int>.Count <= length; i += (nuint)Vector512<int>.Count)
        {
            sum += Vector512.LoadUnsafe(ref start, i);
        }

        return AddRest(Vector512.Sum(sum), ref start, i, length);
    }

    [Benchmark]
    public int Fixed256FourSums()
    {
        ref var start = ref MemoryMarshal.GetArrayDataReference(values);
        var length = (nuint)values.Length;
        var width = (nuint)Vector256<int>.Count;
        var sum0 = Vector256<int>.Zero;
        var sum1 = Vector256<int>.Zero;
        var sum2 = Vector256<int>.Zero;
        var sum3 = Vector256<int>.Zero;
        nuint i = 0;
        for (; i + (width * 4) <= length; i += width * 4)
        {
            sum0 += Vector256.LoadUnsafe(ref start, i);
            sum1 += Vector256.LoadUnsafe(ref start, i + width);
            sum2 += Vector256.LoadUnsafe(ref start, i + (width * 2));
            sum3 += Vector256.LoadUnsafe(ref start, i + (width * 3));
        }

        return AddRest(Vector256.Sum(sum0 + sum1 + sum2 + sum3), ref start, i, length);
    }

    [Benchmark]
    public int Fixed256Checked()
    {
        ref var start = ref MemoryMarshal.GetArrayDataReference(values);
        var length = (nuint)values.Length;
        var sum = Vector256<int>.Zero;
        var overflow = Vector256<int>.Zero;
        nuint i = 0;
        for (; i + (nuint)Vector256<int>.Count <= length; i += (nuint)Vector256<int>.Count)
        {
            var item = Vector256.LoadUnsafe(ref start, i);
            var next = sum + item;
            overflow |= (next ^ sum) & (next ^ item);
            sum = next;
        }

        if (overflow.ExtractMostSignificantBits() != 0)
        {
            ThrowOverflow();
        }

        var total = 0;
        for (var lane = 0; lane < Vector256<int>.Count; lane++)
        {
            total = checked(total + sum[lane]);
        }

        for (; i < length; i++)
        {
            total = checked(total + Unsafe.Add(ref start, i));
        }

        return total;
    }

    [Benchmark]
    public int EnumerableSum() => values.Sum();

    public static void Verify()
    {
        foreach (var length in new[] { 1, 7, 31, 64, 100, 4096 })
        {
            var benchmark = new VectorWidthBenchmark { Length = length };
            benchmark.Setup();
            var expected = benchmark.EnumerableSum();
            if ((benchmark.VectorT() != expected) ||
                (benchmark.Fixed128() != expected) ||
                (benchmark.Fixed256() != expected) ||
                (benchmark.Fixed512() != expected) ||
                (benchmark.Fixed256FourSums() != expected) ||
                (benchmark.Fixed256Checked() != expected))
            {
                throw new InvalidOperationException($"Verify failed. VectorWidth. length=[{length}]");
            }
        }

        var overflowing = new VectorWidthBenchmark { values = [int.MaxValue, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0] };
        try
        {
            overflowing.Fixed256Checked();
        }
        catch (OverflowException)
        {
            return;
        }

        throw new InvalidOperationException("Verify failed. VectorWidth overflow");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int AddRest(int total, ref int start, nuint index, nuint length)
    {
        for (; index < length; index++)
        {
            total += Unsafe.Add(ref start, index);
        }

        return total;
    }

    private static void ThrowOverflow() => throw new OverflowException();
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class FloatSumBenchmark
{
    private double[] values = default!;

    [Params(64, 4096)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        values = new double[Length];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = i % 1000;
        }
    }

    [Benchmark(Baseline = true)]
    public double ScalarOneSum()
    {
        var total = 0d;
        foreach (var value in values)
        {
            total += value;
        }

        return total;
    }

    [Benchmark]
    public double ScalarFourSums()
    {
        var span = values.AsSpan();
        var sum0 = 0d;
        var sum1 = 0d;
        var sum2 = 0d;
        var sum3 = 0d;
        while (span.Length >= 4)
        {
            sum0 += span[0];
            sum1 += span[1];
            sum2 += span[2];
            sum3 += span[3];
            span = span[4..];
        }

        var total = sum0 + sum1 + sum2 + sum3;
        foreach (var value in span)
        {
            total += value;
        }

        return total;
    }

    [Benchmark]
    public double VectorOneSum()
    {
        ref var start = ref MemoryMarshal.GetArrayDataReference(values);
        var length = (nuint)values.Length;
        var sum = Vector256<double>.Zero;
        nuint i = 0;
        for (; i + (nuint)Vector256<double>.Count <= length; i += (nuint)Vector256<double>.Count)
        {
            sum += Vector256.LoadUnsafe(ref start, i);
        }

        return AddRest(Vector256.Sum(sum), ref start, i, length);
    }

    [Benchmark]
    public double VectorFourSums()
    {
        ref var start = ref MemoryMarshal.GetArrayDataReference(values);
        var length = (nuint)values.Length;
        var width = (nuint)Vector256<double>.Count;
        var sum0 = Vector256<double>.Zero;
        var sum1 = Vector256<double>.Zero;
        var sum2 = Vector256<double>.Zero;
        var sum3 = Vector256<double>.Zero;
        nuint i = 0;
        for (; i + (width * 4) <= length; i += width * 4)
        {
            sum0 += Vector256.LoadUnsafe(ref start, i);
            sum1 += Vector256.LoadUnsafe(ref start, i + width);
            sum2 += Vector256.LoadUnsafe(ref start, i + (width * 2));
            sum3 += Vector256.LoadUnsafe(ref start, i + (width * 3));
        }

        return AddRest(Vector256.Sum(sum0 + sum1 + sum2 + sum3), ref start, i, length);
    }

    [Benchmark]
    public double EnumerableSum() => values.Sum();

    public static void Verify()
    {
        foreach (var length in new[] { 1, 7, 31, 64, 4096 })
        {
            var benchmark = new FloatSumBenchmark { Length = length };
            benchmark.Setup();
            var expected = BitConverter.DoubleToInt64Bits(benchmark.EnumerableSum());
            if ((BitConverter.DoubleToInt64Bits(benchmark.ScalarOneSum()) != expected) ||
                (BitConverter.DoubleToInt64Bits(benchmark.ScalarFourSums()) != expected) ||
                (BitConverter.DoubleToInt64Bits(benchmark.VectorOneSum()) != expected) ||
                (BitConverter.DoubleToInt64Bits(benchmark.VectorFourSums()) != expected))
            {
                throw new InvalidOperationException($"Verify failed. FloatSum. length=[{length}]");
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double AddRest(double total, ref double start, nuint index, nuint length)
    {
        for (; index < length; index++)
        {
            total += Unsafe.Add(ref start, index);
        }

        return total;
    }
}
