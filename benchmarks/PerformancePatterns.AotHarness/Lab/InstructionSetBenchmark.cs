namespace PerformancePatterns.Benchmarks.Lab;

using System.Numerics;
using System.Text;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Toolchains.NativeAot;

[Config(typeof(InstructionSetConfig))]
public class InstructionSetBenchmark
{
    private const int Length = 4096;

    private readonly byte[] encoded = new byte[Length];

    private int[] numbers = default!;

    private byte[] first = default!;

    private byte[] second = default!;

    private string text = default!;

    [GlobalSetup]
    public void Setup()
    {
        numbers = new int[Length];
        first = new byte[Length];
        second = new byte[Length];
        for (var i = 0; i < Length; i++)
        {
            numbers[i] = i;
            first[i] = (byte)(i % 100);
            second[i] = first[i];
        }

        text = new string('a', Length);
    }

    [Benchmark]
    public int VectorSum()
    {
        var source = numbers.AsSpan();
        var sum = Vector<int>.Zero;
        while (source.Length >= Vector<int>.Count)
        {
            sum += new Vector<int>(source);
            source = source[Vector<int>.Count..];
        }

        return Vector.Sum(sum);
    }

    [Benchmark]
    public int SpanIndexOf() => first.AsSpan().IndexOf((byte)200);

    [Benchmark]
    public bool SpanSequenceEqual() => first.AsSpan().SequenceEqual(second);

    [Benchmark]
    public int Utf8Encode() => Encoding.UTF8.GetBytes(text, encoded);

    [Benchmark]
    public int LeadingZeros()
    {
        var total = 0;
        foreach (var number in numbers)
        {
            total += BitOperations.LeadingZeroCount((uint)number);
        }

        return total;
    }

    [Benchmark]
    public int PopCounts()
    {
        var total = 0;
        foreach (var number in numbers)
        {
            total += BitOperations.PopCount((uint)number);
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new InstructionSetBenchmark();
        benchmark.Setup();
        if ((benchmark.VectorSum() != (Length * (Length - 1) / 2)) ||
            (benchmark.SpanIndexOf() != -1) ||
            !benchmark.SpanSequenceEqual() ||
            (benchmark.Utf8Encode() != Length) ||
            (benchmark.LeadingZeros() != benchmark.numbers.Sum(static x => 32 - Convert.ToString(x, 2).Length + (x == 0 ? 1 : 0))) ||
            (benchmark.PopCounts() != benchmark.numbers.Sum(static x => Convert.ToString(x, 2).Count(static c => c == '1'))))
        {
            throw new InvalidOperationException("Verify failed. InstructionSet");
        }
    }
}

public class InstructionSetConfig : ManualConfig
{
    public InstructionSetConfig()
    {
        AddExporter(MarkdownExporter.GitHub);
        AddColumn(
            StatisticColumn.Mean,
            StatisticColumn.Min,
            StatisticColumn.Max,
            StatisticColumn.P90,
            StatisticColumn.Error,
            StatisticColumn.StdDev);
        AddJob(CreateJob("x86-64-v2").AsBaseline());
        AddJob(CreateJob("x86-64-v3"));
        AddJob(CreateJob("x86-64-v4"));
        AddJob(CreateJob("native"));
    }

    private static Job CreateJob(string instructionSet)
        => Job.MediumRun
            .WithToolchain(CsProjNativeAotToolchain.From(NativeAotRuntime.Net11_0, NativeAotSettings.Default with { InstructionSet = instructionSet }))
            .WithId(instructionSet);
}
