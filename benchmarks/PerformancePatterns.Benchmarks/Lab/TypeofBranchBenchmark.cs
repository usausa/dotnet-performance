namespace PerformancePatterns.Benchmarks.Lab;

using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

// JIT-03 study: does the JIT fold a typeof(T) branch inside a generic down to zero cost
[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class TypeofBranchBenchmark
{
    private int[] values = default!;

    [GlobalSetup]
    public void Setup()
    {
        values = new int[1024];
        for (var i = 0; i < 1024; i++)
        {
            values[i] = i;
        }
    }

    [Benchmark(Baseline = true)]
    public long HandwrittenIntSum()
    {
        var total = 0L;
        foreach (var value in values)
        {
            total += value;
        }

        return total;
    }

    [Benchmark]
    public long GenericWithTypeofBranch() => SumSpecialized(values);

    private static long SumSpecialized<T>(T[] source)
        where T : struct
    {
        // The JIT turns the typeof(T) comparison into a constant per instantiation and removes the dead branch
        if (typeof(T) == typeof(int))
        {
            var ints = Unsafe.As<T[], int[]>(ref source);
            var total = 0L;
            foreach (var value in ints)
            {
                total += value;
            }

            return total;
        }

        // Fallback (anything other than int)
        return source.Length;
    }

    // For Verify: checks the fallback path
    public static long SumFallback(long[] source) => SumSpecialized(source);
}

// JIT-03 follow-up: the same typeof(T) branches with a reference type T, which runs in shared code
[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class TypeofReferenceBranchBenchmark
{
    private const int N = 1024;

    private readonly int value = 1;

    private readonly BranchTarget target = new();

    [Benchmark(Baseline = true)]
    public int ValueOneBranch()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += OneBranch(value);
        }

        return total;
    }

    [Benchmark]
    public int ValueTenBranches()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += TenBranches(value);
        }

        return total;
    }

    [Benchmark]
    public int ReferenceOneBranch()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += OneBranch(target);
        }

        return total;
    }

    [Benchmark]
    public int ReferenceTenBranches()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += TenBranches(target);
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new TypeofReferenceBranchBenchmark();
        if ((benchmark.ValueOneBranch() != N) ||
            (benchmark.ValueTenBranches() != N * 10) ||
            (benchmark.ReferenceOneBranch() != N) ||
            (benchmark.ReferenceTenBranches() != N * 10) ||
            (OneBranch("x") != 0) ||
            (TenBranches("x") != 0))
        {
            throw new InvalidOperationException("Verify failed. TypeofReferenceBranch");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int OneBranch<T>(T item)
    {
        if ((typeof(T) == typeof(int)) || (typeof(T) == typeof(BranchTarget)))
        {
            return 1;
        }

        return item is null ? -1 : 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int TenBranches<T>(T item)
    {
        if ((typeof(T) == typeof(BranchDummy0)) || (typeof(T) == typeof(BranchValue0)))
        {
            return 1;
        }

        if ((typeof(T) == typeof(BranchDummy1)) || (typeof(T) == typeof(BranchValue1)))
        {
            return 2;
        }

        if ((typeof(T) == typeof(BranchDummy2)) || (typeof(T) == typeof(BranchValue2)))
        {
            return 3;
        }

        if ((typeof(T) == typeof(BranchDummy3)) || (typeof(T) == typeof(BranchValue3)))
        {
            return 4;
        }

        if ((typeof(T) == typeof(BranchDummy4)) || (typeof(T) == typeof(BranchValue4)))
        {
            return 5;
        }

        if ((typeof(T) == typeof(BranchDummy5)) || (typeof(T) == typeof(BranchValue5)))
        {
            return 6;
        }

        if ((typeof(T) == typeof(BranchDummy6)) || (typeof(T) == typeof(BranchValue6)))
        {
            return 7;
        }

        if ((typeof(T) == typeof(BranchDummy7)) || (typeof(T) == typeof(BranchValue7)))
        {
            return 8;
        }

        if ((typeof(T) == typeof(BranchDummy8)) || (typeof(T) == typeof(BranchValue8)))
        {
            return 9;
        }

        if ((typeof(T) == typeof(int)) || (typeof(T) == typeof(BranchTarget)))
        {
            return 10;
        }

        return item is null ? -1 : 0;
    }
}

public sealed class BranchTarget
{
}

public sealed class BranchDummy0
{
}

public sealed class BranchDummy1
{
}

public sealed class BranchDummy2
{
}

public sealed class BranchDummy3
{
}

public sealed class BranchDummy4
{
}

public sealed class BranchDummy5
{
}

public sealed class BranchDummy6
{
}

public sealed class BranchDummy7
{
}

public sealed class BranchDummy8
{
}

public readonly struct BranchValue0
{
}

public readonly struct BranchValue1
{
}

public readonly struct BranchValue2
{
}

public readonly struct BranchValue3
{
}

public readonly struct BranchValue4
{
}

public readonly struct BranchValue5
{
}

public readonly struct BranchValue6
{
}

public readonly struct BranchValue7
{
}

public readonly struct BranchValue8
{
}
