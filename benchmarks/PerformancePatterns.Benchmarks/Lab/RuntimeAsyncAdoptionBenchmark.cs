#if NET11_0_OR_GREATER
namespace PerformancePatterns.Benchmarks.Lab;

using System.Diagnostics.CodeAnalysis;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

using PerformancePatterns.RuntimeAsync.CalleeOff;

using CalleeOff = PerformancePatterns.RuntimeAsync.CalleeOff.AsyncShapes;
using CalleeOn = PerformancePatterns.RuntimeAsync.CalleeOn.AsyncShapes;
using CallerOff = PerformancePatterns.RuntimeAsync.CallerOff.Driver;
using CallerOn = PerformancePatterns.RuntimeAsync.CallerOn.Driver;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class RuntimeAsyncAdoptionBenchmark
{
    private readonly IAsyncShapes calleeOff = new CalleeOff();

    private readonly IAsyncShapes calleeOn = new CalleeOn();

    [ParamsAllValues]
    public AsyncCombination Combination { get; set; }

    [Params(false, true)]
    public bool Suspend { get; set; }

    private bool CallerIsOn => Combination is AsyncCombination.OnToOff or AsyncCombination.OnToOn;

    private IAsyncShapes Callee => Combination is AsyncCombination.OffToOn or AsyncCombination.OnToOn ? calleeOn : calleeOff;

    [Benchmark]
    public Task<int> StreamForward() => CallerIsOn ? CallerOn.ReadStreamAsync(Callee, false, Suspend) : CallerOff.ReadStreamAsync(Callee, false, Suspend);

    [Benchmark]
    public Task<int> StreamAwait() => CallerIsOn ? CallerOn.ReadStreamAsync(Callee, true, Suspend) : CallerOff.ReadStreamAsync(Callee, true, Suspend);

    [Benchmark]
    public Task<int> ResultChain() => CallerIsOn ? CallerOn.ResultChainAsync(Callee, Suspend) : CallerOff.ResultChainAsync(Callee, Suspend);

    [Benchmark]
    public Task<int> CleanupAwait() => CallerIsOn ? CallerOn.CleanupAsync(Callee, false, Suspend) : CallerOff.CleanupAsync(Callee, false, Suspend);

    [Benchmark]
    public Task<int> CleanupForward() => CallerIsOn ? CallerOn.CleanupAsync(Callee, true, Suspend) : CallerOff.CleanupAsync(Callee, true, Suspend);

    [Benchmark]
    public Task<int> Instrumented() => CallerIsOn ? CallerOn.InstrumentedAsync(Callee, false, Suspend) : CallerOff.InstrumentedAsync(Callee, false, Suspend);

    [Benchmark]
    public Task<int> InstrumentedAsyncLocal() => CallerIsOn ? CallerOn.InstrumentedAsync(Callee, true, Suspend) : CallerOff.InstrumentedAsync(Callee, true, Suspend);

    [Benchmark]
    public Task<int> WriteForward() => CallerIsOn ? CallerOn.WriteManyAsync(Callee, Suspend) : CallerOff.WriteManyAsync(Callee, Suspend);

    [Benchmark]
    public Task<int> SendForward() => CallerIsOn ? CallerOn.SendAsync(Callee, Suspend) : CallerOff.SendAsync(Callee, Suspend);

    [Benchmark]
    public Task<int> Chain1() => CallerIsOn ? CallerOn.ChainAsync(Callee, 1, Suspend) : CallerOff.ChainAsync(Callee, 1, Suspend);

    [Benchmark]
    public Task<int> Chain5() => CallerIsOn ? CallerOn.ChainAsync(Callee, 5, Suspend) : CallerOff.ChainAsync(Callee, 5, Suspend);

    [Benchmark]
    public Task<int> Chain10() => CallerIsOn ? CallerOn.ChainAsync(Callee, 10, Suspend) : CallerOff.ChainAsync(Callee, 10, Suspend);

    [Benchmark]
    public Task<int> CanceledChain5() => CallerIsOn ? CallerOn.CanceledChainAsync(Callee, 5, Suspend) : CallerOff.CanceledChainAsync(Callee, 5, Suspend);

    public static void Verify()
    {
        foreach (var combination in Enum.GetValues<AsyncCombination>())
        {
            foreach (var suspend in new[] { false, true })
            {
                var benchmark = new RuntimeAsyncAdoptionBenchmark { Combination = combination, Suspend = suspend };
                var callee = benchmark.Callee;
                var cleanups = callee.Cleanups;
                var written = callee.Written;
                if ((benchmark.StreamForward().Result != CallerOff.Reads) ||
                    (benchmark.StreamAwait().Result != CallerOff.Reads) ||
                    (benchmark.ResultChain().Result != 4) ||
                    (benchmark.CleanupAwait().Result != 1) ||
                    (benchmark.CleanupForward().Result != 1) ||
                    (callee.Cleanups != cleanups + 2) ||
                    (benchmark.Instrumented().Result != 1) ||
                    (benchmark.InstrumentedAsyncLocal().Result != 1) ||
                    (benchmark.WriteForward().Result != CallerOff.Writes) ||
                    (callee.Written != written + CallerOff.Writes) ||
                    (benchmark.SendForward().Result != 1) ||
                    (benchmark.Chain1().Result != 2) ||
                    (benchmark.Chain5().Result != 6) ||
                    (benchmark.Chain10().Result != 11) ||
                    (benchmark.CanceledChain5().Result != -1))
                {
                    throw new InvalidOperationException($"Verify failed. RuntimeAsyncAdoption {combination} {suspend}");
                }
            }
        }

        if (!IsRuntimeAsync(typeof(CalleeOn), nameof(CalleeOn.ChainAsync)) ||
            IsRuntimeAsync(typeof(CalleeOff), nameof(CalleeOff.ChainAsync)) ||
            !IsRuntimeAsync(typeof(CallerOn), nameof(CallerOn.ChainAsync)) ||
            IsRuntimeAsync(typeof(CallerOff), nameof(CallerOff.ChainAsync)))
        {
            throw new InvalidOperationException("Verify failed. RuntimeAsyncAdoption flags");
        }
    }

    private static bool IsRuntimeAsync([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type type, string name) =>
        (type.GetMethod(name)!.MethodImplementationFlags & (System.Reflection.MethodImplAttributes)0x2000) != 0;
}

public enum AsyncCombination
{
    OffToOff,
    OffToOn,
    OnToOff,
    OnToOn,
}
#endif
