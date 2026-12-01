namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class EnumToStringBenchmark
{
    private readonly char[] buffer = new char[64];

    private EnumColor color;

    private EnumAccess access;

    [ParamsAllValues]
    public EnumValueCase Case { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        color = Case == EnumValueCase.Undefined ? (EnumColor)42 : EnumColor.Green;
        access = EnumAccess.Read | EnumAccess.Write;
    }

    [Benchmark(Baseline = true)]
    public string? CallToString() => Case == EnumValueCase.FlagsCombination ? access.ToString() : color.ToString();

    [Benchmark]
    public string? CallGetName() => Case == EnumValueCase.FlagsCombination ? Enum.GetName(access) : Enum.GetName(color);

    [Benchmark]
    public int CallTryFormat()
    {
        if (Case == EnumValueCase.FlagsCombination)
        {
            return Enum.TryFormat(access, buffer, out var flagsWritten) ? flagsWritten : -1;
        }

        return Enum.TryFormat(color, buffer, out var written) ? written : -1;
    }

    [Benchmark]
    public string GeneratedSwitch() => Case == EnumValueCase.FlagsCombination ? Name(access) : Name(color);

    public static void Verify()
    {
        foreach (var valueCase in Enum.GetValues<EnumValueCase>())
        {
            var benchmark = new EnumToStringBenchmark { Case = valueCase };
            benchmark.Setup();
            var expected = benchmark.CallToString()!;
            var name = benchmark.CallGetName();
            if ((benchmark.GeneratedSwitch() != expected) ||
                (benchmark.CallTryFormat() != expected.Length) ||
                ((valueCase == EnumValueCase.Defined) && (name != expected)) ||
                ((valueCase != EnumValueCase.Defined) && (name is not null)))
            {
                throw new InvalidOperationException($"Verify failed. EnumToString {valueCase}");
            }
        }
    }

    private static string Name(EnumColor value) => value switch
    {
        EnumColor.Red => "Red",
        EnumColor.Green => "Green",
        EnumColor.Blue => "Blue",
        _ => value.ToString(),
    };

    private static string Name(EnumAccess value) => value switch
    {
        EnumAccess.None => "None",
        EnumAccess.Read => "Read",
        EnumAccess.Write => "Write",
        EnumAccess.Read | EnumAccess.Write => "Read, Write",
        _ => value.ToString(),
    };
}

public enum EnumValueCase
{
    Defined,
    Undefined,
    FlagsCombination,
}

public enum EnumColor
{
    Red,
    Green,
    Blue,
}

[Flags]
public enum EnumAccess
{
    None = 0,
    Read = 1,
    Write = 2,
}
