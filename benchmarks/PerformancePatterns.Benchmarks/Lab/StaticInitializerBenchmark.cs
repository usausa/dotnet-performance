namespace PerformancePatterns.Benchmarks.Lab;

using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class StaticInitializerBenchmark
{
    private const int N = 256;

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public int ComputedTable()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += ComputedAtPublish.Read(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int RunTimeTable()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += InitializedAtRunTime.Read(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int TableBesideNames()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += BesideNames.Read(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int TableWithNamesHolder()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += WithNamesHolder.Read(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int SpanLiteral()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += FromSpanLiteral.Read(i & 15);
        }

        return total;
    }

    public static void Verify()
    {
        for (var i = 0; i < N; i++)
        {
            var expected = (byte)(i * 7);
            if ((ComputedAtPublish.Read(i) != expected) ||
                (InitializedAtRunTime.Read(i) != expected) ||
                (BesideNames.Read(i) != expected) ||
                (WithNamesHolder.Read(i) != expected) ||
                (FromSpanLiteral.Read(i & 15) != (byte)((i & 15) * 7)))
            {
                throw new InvalidOperationException($"Verify failed. StaticInitializer. index=[{i}]");
            }
        }

        if ((BesideNames.Name(1) != "One") || (WithNamesHolder.Name(1) != "One"))
        {
            throw new InvalidOperationException("Verify failed. StaticInitializer name");
        }
    }

    private static class ComputedAtPublish
    {
        private static readonly byte[] Table = Create();

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static byte Read(int index) => Table[index];

        private static byte[] Create()
        {
            var table = new byte[N];
            for (var i = 0; i < table.Length; i++)
            {
                table[i] = (byte)(i * 7);
            }

            return table;
        }
    }

    private static class InitializedAtRunTime
    {
        private static readonly byte[] Table = Create();

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static byte Read(int index) => Table[index];

        private static byte[] Create()
        {
            var table = new byte[N];
            for (var i = 0; i < table.Length; i++)
            {
                var masked = (i * 7) ^ 0x55;
                table[i] = (byte)(masked ^ 0x55);
            }

            return table;
        }
    }

    private static class BesideNames
    {
        private static readonly byte[] Table = Create();

        private static readonly string[] Names = ["Zero", "One", "Two", "Three"];

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static byte Read(int index) => Table[index];

        public static string Name(int index) => Names[index];

        private static byte[] Create()
        {
            var table = new byte[N];
            for (var i = 0; i < table.Length; i++)
            {
                table[i] = (byte)(i * 7);
            }

            return table;
        }
    }

    private static class WithNamesHolder
    {
        private static readonly byte[] Table = Create();

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static byte Read(int index) => Table[index];

        public static string Name(int index) => NameHolder.Names[index];

        private static byte[] Create()
        {
            var table = new byte[N];
            for (var i = 0; i < table.Length; i++)
            {
                table[i] = (byte)(i * 7);
            }

            return table;
        }

        private static class NameHolder
        {
            public static readonly string[] Names = ["Zero", "One", "Two", "Three"];
        }
    }

    private static class FromSpanLiteral
    {
        private static ReadOnlySpan<byte> Table => [0, 7, 14, 21, 28, 35, 42, 49, 56, 63, 70, 77, 84, 91, 98, 105];

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static byte Read(int index) => Table[index];
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ThreadStaticHolderBenchmark
{
    private const int N = 256;

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public int SeparateValue()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += SeparateCounter.Increment();
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int BesideValue()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += BesideCounter.Increment();
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int SeparateReference()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += SeparateCells.Increment();
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int BesideReference()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += BesideCells.Increment();
        }

        return total;
    }

    public static void Verify()
    {
        Func<int>[] increments = [SeparateCounter.Increment, BesideCounter.Increment, SeparateCells.Increment, BesideCells.Increment];
        foreach (var increment in increments)
        {
            var before = increment();
            if (increment() != (before + 1))
            {
                throw new InvalidOperationException("Verify failed. ThreadStaticHolder");
            }
        }

        if ((SeparateCounter.NameCount != 4) || (BesideCounter.NameCount != 4) || (SeparateCells.NameCount != 4) || (BesideCells.NameCount != 4))
        {
            throw new InvalidOperationException("Verify failed. ThreadStaticHolder name");
        }
    }

    private static class SeparateCounter
    {
        [ThreadStatic]
        private static int counter;

        public static int NameCount => NameHolder.Names.Length;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static int Increment() => ++counter;

        private static class NameHolder
        {
            public static readonly string[] Names = ["Zero", "One", "Two", "Three"];
        }
    }

    private static class BesideCounter
    {
        private static readonly string[] Names = ["Zero", "One", "Two", "Three"];

        [ThreadStatic]
        private static int counter;

        public static int NameCount => Names.Length;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static int Increment() => ++counter;
    }

    private static class SeparateCells
    {
        [ThreadStatic]
        private static int[]? cells;

        public static int NameCount => NameHolder.Names.Length;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static int Increment() => ++(cells ??= new int[1])[0];

        private static class NameHolder
        {
            public static readonly string[] Names = ["Zero", "One", "Two", "Three"];
        }
    }

    private static class BesideCells
    {
        private static readonly string[] Names = ["Zero", "One", "Two", "Three"];

        [ThreadStatic]
        private static int[]? cells;

        public static int NameCount => Names.Length;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static int Increment() => ++(cells ??= new int[1])[0];
    }
}
