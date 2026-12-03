namespace PerformancePatterns.Benchmarks;

using BenchmarkDotNet.Running;

using PerformancePatterns.Benchmarks.Lab;

public static class Program
{
    public static void Main(string[] args)
    {
        // Verify all variants agree before measuring (benchmark-methodology.md)
        NullableBoxingBenchmark.Verify();
        GenericEnumEqualsBenchmark.Verify();
        ComparerDevirtBenchmark.Verify();
        GenericVirtualDevirtBenchmark.Verify();
        ArrayCovarianceBenchmark.Verify();
        BitCastStructVectorBenchmark.Verify();
        SpanSortComparerBenchmark.Verify();
        ReflectionConstructBenchmark.Verify();
        ReflectionAccessorBenchmark.Verify();
        ReflectionGetterBenchmark.Verify();
        ReflectionCreateBenchmark.Verify();
        ReflectionMethodBenchmark.Verify();
        ReflectionVoidMethodBenchmark.Verify();
        StaticAbstractCallBenchmark.Verify();
        TypeHashSourceBenchmark.Verify();
        TypeKeyBenchmark.Verify();
        TypeKeyDispatchBenchmark.Verify();
        TypeKeyDispatchSweepBenchmark.Verify();
        ThrowInliningBenchmark.Verify();
        TypeofReferenceBranchBenchmark.Verify();
        TypeDispatchBenchmark.Verify();
        RuntimeAsyncAdoptionBenchmark.Verify();
        SmallArrayEscapeBenchmark.Verify();
        EnumerableEscapeBenchmark.Verify();
        BoxingCacheBenchmark.Verify();
        EnumToStringBenchmark.Verify();
        AwaitCanceledBenchmark.Verify();
        AsyncWrapperBenchmark.Verify();
        FrozenKeyTypeBenchmark.Verify();
        FrozenCompositeKeyBenchmark.Verify();

        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
