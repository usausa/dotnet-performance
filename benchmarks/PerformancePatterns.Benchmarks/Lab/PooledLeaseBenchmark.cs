namespace PerformancePatterns.Benchmarks.Lab;

using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class PooledLeaseBenchmark
{
    private readonly LeasePool pool = new();

    [Benchmark(Baseline = true)]
    public int ClassLease()
    {
        using (RentClass(pool))
        {
        }

        return pool.Returned;
    }

    [Benchmark]
    public int PlainStructLease()
    {
        using (RentPlain(pool))
        {
        }

        return pool.Returned;
    }

    [Benchmark]
    public int GenerationLease()
    {
        using (RentGeneration(pool))
        {
        }

        return pool.Returned;
    }

    [Benchmark]
    public int InterlockedGenerationLease()
    {
        using (RentInterlockedGeneration(pool))
        {
        }

        return pool.Returned;
    }

    [Benchmark]
    public async Task<int> ClassLeaseAsync()
    {
        using (RentClass(pool))
        {
            await Task.CompletedTask.ConfigureAwait(false);
        }

        return pool.Returned;
    }

    [Benchmark]
    public async Task<int> GenerationLeaseAsync()
    {
        using (RentGeneration(pool))
        {
            await Task.CompletedTask.ConfigureAwait(false);
        }

        return pool.Returned;
    }

    public static void Verify()
    {
        var plainPool = new LeasePool();
        var plain = RentPlain(plainPool);
        plain.Dispose();
        plain.Dispose();
        if (plainPool.Returned != 2)
        {
            throw new InvalidOperationException("Verify failed. PooledLease plain");
        }

        var generationPool = new LeasePool();
        var first = RentGeneration(generationPool);
        var copy = first;
        first.Dispose();
        copy.Dispose();
        using (RentGeneration(generationPool))
        {
            copy.Dispose();
            if (generationPool.Returned != 1)
            {
                throw new InvalidOperationException("Verify failed. PooledLease generation");
            }
        }

        var interlockedPool = new LeasePool();
        var interlocked = RentInterlockedGeneration(interlockedPool);
        interlocked.Dispose();
        interlocked.Dispose();
        var classPool = new LeasePool();
        var instance = RentClass(classPool);
        instance.Dispose();
        instance.Dispose();
        if ((generationPool.Returned != 2) || (interlockedPool.Returned != 1) || (classPool.Returned != 1))
        {
            throw new InvalidOperationException("Verify failed. PooledLease returned");
        }

        var benchmark = new PooledLeaseBenchmark();
        benchmark.ClassLease();
        benchmark.PlainStructLease();
        benchmark.GenerationLease();
        benchmark.InterlockedGenerationLease();
        benchmark.ClassLeaseAsync().GetAwaiter().GetResult();
        if (benchmark.GenerationLeaseAsync().GetAwaiter().GetResult() != 6)
        {
            throw new InvalidOperationException("Verify failed. PooledLease count");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ClassLease RentClass(LeasePool pool) => new(pool, pool.Take());

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static PlainLease RentPlain(LeasePool pool) => new(pool, pool.Take());

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static GenerationLease RentGeneration(LeasePool pool) => new(pool, pool.Take());

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static InterlockedGenerationLease RentInterlockedGeneration(LeasePool pool) => new(pool, pool.Take());
}

internal sealed class LeaseItem
{
    private int generation;

    public int Generation => generation;

    public bool TryAdvance(int expected)
    {
        if (generation != expected)
        {
            return false;
        }

        generation = expected + 1;
        return true;
    }

    public bool TryAdvanceInterlocked(int expected) => Interlocked.CompareExchange(ref generation, expected + 1, expected) == expected;
}

internal sealed class LeasePool
{
    private LeaseItem? cached;

    public int Returned { get; private set; }

    public LeaseItem Take()
    {
        var item = cached;
        if (item is null)
        {
            return new LeaseItem();
        }

        cached = null;
        return item;
    }

    public void Return(LeaseItem item)
    {
        Returned++;
        cached = item;
    }
}

internal sealed class ClassLease(LeasePool pool, LeaseItem item) : IDisposable
{
    private LeaseItem? current = item;

    public void Dispose()
    {
        var target = current;
        if (target is null)
        {
            return;
        }

        current = null;
        pool.Return(target);
    }
}

internal readonly struct PlainLease(LeasePool pool, LeaseItem item) : IDisposable
{
    public void Dispose() => pool.Return(item);
}

internal readonly struct GenerationLease(LeasePool pool, LeaseItem item) : IDisposable
{
    private readonly int generation = item.Generation;

    public void Dispose()
    {
        if (item.TryAdvance(generation))
        {
            pool.Return(item);
        }
    }
}

internal readonly struct InterlockedGenerationLease(LeasePool pool, LeaseItem item) : IDisposable
{
    private readonly int generation = item.Generation;

    public void Dispose()
    {
        if (item.TryAdvanceInterlocked(generation))
        {
            pool.Return(item);
        }
    }
}
