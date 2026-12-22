namespace PerformancePatterns.Benchmarks.Lab;

using System.Runtime.CompilerServices;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ShapeVisitorBenchmark
{
    private const int N = 256;

    private readonly ChecksumMemberVisitor<byte> sharedVisitor = new();

    private readonly ChecksumMemberVisitorBase[] visitors =
    [
        new ChecksumMemberVisitor<byte>(),
        new ChecksumMemberVisitor<short>(),
        new ChecksumMemberVisitor<int>(),
        new ChecksumMemberVisitor<long>()
    ];

    private ShapeOrder[] orders = default!;

    [GlobalSetup]
    public void Setup()
    {
        orders = new ShapeOrder[N];
        for (var i = 0; i < orders.Length; i++)
        {
            orders[i] = new ShapeOrder(i, $"Name{i}", i * 100L, i % 3, (i & 1) == 0, i * 7);
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = N)]
    public long HandWritten()
    {
        var total = 0L;
        foreach (var order in orders)
        {
            total += ComputeHandWritten(order);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long StructShapeStructVisitor()
    {
        var total = 0L;
        foreach (var order in orders)
        {
            total += ComputeShape(new ShapeOrderShape(order));
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long InterfaceVisitor()
    {
        var total = 0L;
        foreach (var order in orders)
        {
            sharedVisitor.Reset();
            AcceptInterface(order, sharedVisitor);
            total += sharedVisitor.Checksum;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long InterfaceVisitorFourKinds()
    {
        var total = 0L;
        for (var i = 0; i < orders.Length; i++)
        {
            var visitor = visitors[i & 3];
            visitor.Reset();
            AcceptInterface(orders[i], visitor);
            total += visitor.Checksum;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public long GetterTable()
    {
        var total = 0L;
        foreach (var order in orders)
        {
            total += ComputeGetterTable(order);
        }

        return total;
    }

    public static void Verify()
    {
        var benchmark = new ShapeVisitorBenchmark();
        benchmark.Setup();
        var expected = benchmark.HandWritten();
        if ((benchmark.StructShapeStructVisitor() != expected) ||
            (benchmark.InterfaceVisitor() != expected) ||
            (benchmark.InterfaceVisitorFourKinds() != expected) ||
            (benchmark.GetterTable() != expected))
        {
            throw new InvalidOperationException("Verify failed. ShapeVisitor");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void AcceptInterface(ShapeOrder order, IMemberVisitor visitor)
    {
        visitor.Visit(order.Id);
        visitor.Visit(order.Name);
        visitor.Visit(order.Amount);
        visitor.Visit(order.Status);
        visitor.Visit(order.Active);
        visitor.Visit(order.Quantity);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ComputeHandWritten(ShapeOrder order)
    {
        var checksum = 17L;
        checksum = (checksum * 31) + order.Id;
        checksum = (checksum * 31) + order.Name.Length;
        checksum = (checksum * 31) + order.Amount;
        checksum = (checksum * 31) + order.Status;
        checksum = (checksum * 31) + (order.Active ? 1 : 0);
        checksum = (checksum * 31) + order.Quantity;
        return checksum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ComputeShape<TShape>(TShape shape)
        where TShape : struct, IMemberShape
    {
        var visitor = new ChecksumStructVisitor(17);
        shape.Accept(ref visitor);
        return visitor.Checksum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ComputeGetterTable(ShapeOrder order)
    {
        var checksum = 17L;
        foreach (var getter in ShapeOrderGetters.All)
        {
            var value = getter(order) switch
            {
                int x => x,
                long x => x,
                string x => x.Length,
                bool x => x ? 1 : 0,
                _ => 0,
            };
            checksum = (checksum * 31) + value;
        }

        return checksum;
    }
}

public sealed record ShapeOrder(int Id, string Name, long Amount, int Status, bool Active, int Quantity);

public interface IMemberVisitor
{
    void Visit(int value);

    void Visit(long value);

    void Visit(string value);

    void Visit(bool value);
}

internal interface IMemberShape
{
    void Accept<TVisitor>(ref TVisitor visitor)
        where TVisitor : struct, IMemberVisitor;
}

internal readonly struct ShapeOrderShape(ShapeOrder order) : IMemberShape
{
    public void Accept<TVisitor>(ref TVisitor visitor)
        where TVisitor : struct, IMemberVisitor
    {
        visitor.Visit(order.Id);
        visitor.Visit(order.Name);
        visitor.Visit(order.Amount);
        visitor.Visit(order.Status);
        visitor.Visit(order.Active);
        visitor.Visit(order.Quantity);
    }
}

internal struct ChecksumStructVisitor(long seed) : IMemberVisitor
{
    public long Checksum { get; private set; } = seed;

    public void Visit(int value) => Checksum = (Checksum * 31) + value;

    public void Visit(long value) => Checksum = (Checksum * 31) + value;

    public void Visit(string value) => Checksum = (Checksum * 31) + value.Length;

    public void Visit(bool value) => Checksum = (Checksum * 31) + (value ? 1 : 0);
}

internal abstract class ChecksumMemberVisitorBase : IMemberVisitor
{
    public long Checksum { get; protected set; } = 17;

    public void Reset() => Checksum = 17;

    public abstract void Visit(int value);

    public abstract void Visit(long value);

    public abstract void Visit(string value);

    public abstract void Visit(bool value);
}

internal sealed class ChecksumMemberVisitor<TKind> : ChecksumMemberVisitorBase
    where TKind : struct
{
    public override void Visit(int value) => Checksum = (Checksum * 31) + value;

    public override void Visit(long value) => Checksum = (Checksum * 31) + value;

    public override void Visit(string value) => Checksum = (Checksum * 31) + value.Length;

    public override void Visit(bool value) => Checksum = (Checksum * 31) + (value ? 1 : 0);
}

internal static class ShapeOrderGetters
{
    public static readonly Func<ShapeOrder, object>[] All =
    [
        static x => x.Id,
        static x => x.Name,
        static x => x.Amount,
        static x => x.Status,
        static x => x.Active,
        static x => x.Quantity
    ];
}
