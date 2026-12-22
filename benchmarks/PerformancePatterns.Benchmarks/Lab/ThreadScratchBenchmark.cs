namespace PerformancePatterns.Benchmarks.Lab;

using System.Buffers;
using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ThreadScratchBenchmark
{
    [Params(256, 4096)]
    public int Size { get; set; }

    [Benchmark(Baseline = true)]
    public int ArrayPoolThree()
    {
        var first = ArrayPool<byte>.Shared.Rent(Size);
        var second = ArrayPool<byte>.Shared.Rent(Size);
        var third = ArrayPool<byte>.Shared.Rent(Size);
        var result = Use(first.AsSpan(0, Size), second.AsSpan(0, Size), third.AsSpan(0, Size));
        ArrayPool<byte>.Shared.Return(third);
        ArrayPool<byte>.Shared.Return(second);
        ArrayPool<byte>.Shared.Return(first);
        return result;
    }

    [Benchmark]
    public int ArrayPoolOne()
    {
        var buffer = ArrayPool<byte>.Shared.Rent(Size * 3);
        var result = Use(buffer.AsSpan(0, Size), buffer.AsSpan(Size, Size), buffer.AsSpan(Size * 2, Size));
        ArrayPool<byte>.Shared.Return(buffer);
        return result;
    }

    [Benchmark]
    public int ThreadScratchThree()
    {
        using var scope = ScratchScope.Enter();
        return Use(scope.Allocate(Size), scope.Allocate(Size), scope.Allocate(Size));
    }

    public static void Verify()
    {
        foreach (var size in new[] { 1, 256, 4096 })
        {
            var benchmark = new ThreadScratchBenchmark { Size = size };
            var expected = benchmark.ArrayPoolThree();
            if ((benchmark.ArrayPoolOne() != expected) || (benchmark.ThreadScratchThree() != expected))
            {
                throw new InvalidOperationException($"Verify failed. ThreadScratch. size=[{size}]");
            }
        }

        using var outer = ScratchScope.Enter();
        var first = outer.Allocate(4);
        first.Fill(1);
        using (var inner = ScratchScope.Enter())
        {
            inner.Allocate(4).Fill(2);
        }

        outer.Allocate(4).Fill(3);
        outer.Allocate(ScratchScope.InitialSize).Fill(4);
        if (first.IndexOfAnyExcept((byte)1) >= 0)
        {
            throw new InvalidOperationException("Verify failed. ThreadScratch overlap");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Use(Span<byte> first, Span<byte> second, Span<byte> third)
    {
        first[^1] = 1;
        second[^1] = 2;
        third[^1] = 3;
        return first[^1] + second[^1] + third[^1] + first.Length;
    }
}

internal readonly ref struct ScratchScope
{
    public const int InitialSize = 64 * 1024;

    [ThreadStatic]
    private static ScratchBuffer? current;

    private readonly ScratchBuffer buffer;

    private readonly int mark;

    private ScratchScope(ScratchBuffer buffer)
    {
        this.buffer = buffer;
        mark = buffer.Position;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ScratchScope Enter() => new(current ?? Create());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<byte> Allocate(int length) => buffer.Allocate(length);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => buffer.Position = mark;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ScratchBuffer Create()
    {
        current = new ScratchBuffer();
        return current;
    }

    private sealed class ScratchBuffer
    {
        private readonly byte[] memory = GC.AllocateUninitializedArray<byte>(InitialSize);

        public int Position { get; set; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Span<byte> Allocate(int length)
        {
            var start = Position;
            if ((uint)length > (uint)(memory.Length - start))
            {
                return new byte[length];
            }

            Position = start + length;
            return memory.AsSpan(start, length);
        }
    }
}
