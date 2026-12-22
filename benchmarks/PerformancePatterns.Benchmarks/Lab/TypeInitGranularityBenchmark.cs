namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[SimpleJob(RunStrategy.ColdStart, RuntimeMoniker.Net11_0, launchCount: 30, iterationCount: 1, invocationCount: 1)]
public class TypeInitGranularityBenchmark
{
    [Benchmark(Baseline = true)]
    public int MetadataInFactory()
    {
        var factories = new List<IMemberFactory>();
        AddRow<MarkerA>(factories);
        AddRow<MarkerB>(factories);
        AddRow<MarkerC>(factories);
        AddRow<MarkerD>(factories);
        AddRow<MarkerE>(factories);
        AddRow<MarkerF>(factories);
        return factories.Count;

        static void AddRow<T>(List<IMemberFactory> factories)
            where T : struct
        {
            factories.Add(EagerMemberFactory<MarkerPair<T, MarkerA>>.Instance);
            factories.Add(EagerMemberFactory<MarkerPair<T, MarkerB>>.Instance);
            factories.Add(EagerMemberFactory<MarkerPair<T, MarkerC>>.Instance);
            factories.Add(EagerMemberFactory<MarkerPair<T, MarkerD>>.Instance);
            factories.Add(EagerMemberFactory<MarkerPair<T, MarkerE>>.Instance);
            factories.Add(EagerMemberFactory<MarkerPair<T, MarkerF>>.Instance);
        }
    }

    [Benchmark]
    public int MetadataInHolder()
    {
        var factories = new List<IMemberFactory>();
        AddRow<MarkerA>(factories);
        AddRow<MarkerB>(factories);
        AddRow<MarkerC>(factories);
        AddRow<MarkerD>(factories);
        AddRow<MarkerE>(factories);
        AddRow<MarkerF>(factories);
        return factories.Count;

        static void AddRow<T>(List<IMemberFactory> factories)
            where T : struct
        {
            factories.Add(HolderMemberFactory<MarkerPair<T, MarkerA>>.Instance);
            factories.Add(HolderMemberFactory<MarkerPair<T, MarkerB>>.Instance);
            factories.Add(HolderMemberFactory<MarkerPair<T, MarkerC>>.Instance);
            factories.Add(HolderMemberFactory<MarkerPair<T, MarkerD>>.Instance);
            factories.Add(HolderMemberFactory<MarkerPair<T, MarkerE>>.Instance);
            factories.Add(HolderMemberFactory<MarkerPair<T, MarkerF>>.Instance);
        }
    }

    public static void Verify()
    {
        var benchmark = new TypeInitGranularityBenchmark();
        if ((benchmark.MetadataInFactory() != 36) || (benchmark.MetadataInHolder() != 36) ||
            !EagerMemberFactory<MarkerA>.Instance.Members.SequenceEqual(HolderMemberFactory<MarkerA>.Instance.Members))
        {
            throw new InvalidOperationException("Verify failed. TypeInitGranularity");
        }
    }
}

internal interface IMemberFactory
{
    IReadOnlyList<MemberMetadata> Members { get; }
}

internal sealed record MemberMetadata(string Name, Type Type, bool CanRead, bool CanWrite);

internal sealed class EagerMemberFactory<T> : IMemberFactory
    where T : struct
{
    public static readonly EagerMemberFactory<T> Instance = new();

    private static readonly MemberMetadata[] MemberTable =
    [
        new("Id", typeof(int), true, true),
        new("Name", typeof(string), true, true),
        new("Amount", typeof(long), true, true),
        new("Status", typeof(int), true, true),
        new("Active", typeof(bool), true, true),
        new("Quantity", typeof(int), true, true),
        new("CreatedAt", typeof(DateTime), true, true),
        new("UpdatedAt", typeof(DateTime), true, true)
    ];

    public IReadOnlyList<MemberMetadata> Members => MemberTable;
}

internal sealed class HolderMemberFactory<T> : IMemberFactory
    where T : struct
{
    public static readonly HolderMemberFactory<T> Instance = new();

    public IReadOnlyList<MemberMetadata> Members => Holder.MemberTable;

    private static class Holder
    {
        public static readonly MemberMetadata[] MemberTable =
        [
            new("Id", typeof(int), true, true),
            new("Name", typeof(string), true, true),
            new("Amount", typeof(long), true, true),
            new("Status", typeof(int), true, true),
            new("Active", typeof(bool), true, true),
            new("Quantity", typeof(int), true, true),
            new("CreatedAt", typeof(DateTime), true, true),
            new("UpdatedAt", typeof(DateTime), true, true)
        ];
    }
}

internal readonly struct MarkerA;

internal readonly struct MarkerB;

internal readonly struct MarkerC;

internal readonly struct MarkerD;

internal readonly struct MarkerE;

internal readonly struct MarkerF;

internal readonly struct MarkerPair<TFirst, TSecond>
    where TFirst : struct
    where TSecond : struct;
