namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class StructChainBenchmark
{
    private const int N = 256;

    private StageChain<AddStage, StageChain<ScaleStage, StageChain<AddStage, StageChain<ScaleStage, StageEnd>>>> structChain;

    private Func<int, int> delegateChain = default!;

    private IStage[] stages = default!;

    [GlobalSetup]
    public void Setup()
    {
        structChain = new(new AddStage(1), new(new ScaleStage(3), new(new AddStage(5), new(new ScaleStage(7), default))));
        stages = [new AddStage(1), new ScaleStage(3), new AddStage(5), new ScaleStage(7)];

        Func<int, int> next = static x => x;
        for (var i = stages.Length - 1; i >= 0; i--)
        {
            var stage = stages[i];
            var following = next;
            next = x => following(stage.Apply(x));
        }

        delegateChain = next;
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public int HandWritten()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += (((i + 1) * 3) + 5) * 7;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int DelegateChain()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += delegateChain(i);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int InterfaceArray()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            var value = i;
            foreach (var stage in stages)
            {
                value = stage.Apply(value);
            }

            total += value;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int StructChain()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += structChain.Apply(i);
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new StructChainBenchmark();
        benchmark.Setup();
        var expected = benchmark.HandWritten();
        if ((benchmark.DelegateChain() != expected) || (benchmark.InterfaceArray() != expected) || (benchmark.StructChain() != expected))
        {
            throw new InvalidOperationException("Verify failed. StructChain");
        }
    }
}

internal interface IStage
{
    int Apply(int value);
}

internal readonly struct AddStage(int amount) : IStage
{
    public int Apply(int value) => value + amount;
}

internal readonly struct ScaleStage(int factor) : IStage
{
    public int Apply(int value) => value * factor;
}

internal readonly struct StageEnd : IStage
{
    public int Apply(int value) => value;
}

internal struct StageChain<TStage, TNext>(TStage stage, TNext next) : IStage
    where TStage : struct, IStage
    where TNext : struct, IStage
{
    public int Apply(int value) => next.Apply(stage.Apply(value));
}
