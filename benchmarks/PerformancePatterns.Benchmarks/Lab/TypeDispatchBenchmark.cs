namespace PerformancePatterns.Benchmarks.Lab;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class TypeDispatchBenchmark
{
    private static readonly Dictionary<RuntimeTypeHandle, int> Handles = CreateHandles();

    private Type type = default!;

    private object sealedValue = default!;

    private object openValue = default!;

    [Params(4, 16, 64)]
    public int Count { get; set; }

    [ParamsAllValues]
    public DispatchPosition Position { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var index = Position switch
        {
            DispatchPosition.First => 0,
            DispatchPosition.Last => Count - 1,
            _ => -1,
        };
        sealedValue = index < 0 ? new DispatchOther() : CreateSealed(index);
        openValue = index < 0 ? new DispatchOther() : CreateOpen(index);
        type = sealedValue.GetType();
    }

    [Benchmark(Baseline = true)]
    public int TypeEqualsChain() => Count switch
    {
        4 => EqualsChain4(type),
        16 => EqualsChain16(type),
        _ => EqualsChain64(type),
    };

    [Benchmark]
    public int SwitchSealed() => Count switch
    {
        4 => SwitchSealed4(sealedValue),
        16 => SwitchSealed16(sealedValue),
        _ => SwitchSealed64(sealedValue),
    };

    [Benchmark]
    public int SwitchOpen() => Count switch
    {
        4 => SwitchOpen4(openValue),
        16 => SwitchOpen16(openValue),
        _ => SwitchOpen64(openValue),
    };

    [Benchmark]
    public int HandleDictionary() => Handles.TryGetValue(type.TypeHandle, out var index) && (index < Count) ? index : -1;

    public static void Verify()
    {
        foreach (var count in new[] { 4, 16, 64 })
        {
            foreach (var position in Enum.GetValues<DispatchPosition>())
            {
                var benchmark = new TypeDispatchBenchmark { Count = count, Position = position };
                benchmark.Setup();
                var expected = position switch
                {
                    DispatchPosition.First => 0,
                    DispatchPosition.Last => count - 1,
                    _ => -1,
                };
                if ((benchmark.TypeEqualsChain() != expected) ||
                    (benchmark.SwitchSealed() != expected) ||
                    (benchmark.SwitchOpen() != expected) ||
                    (benchmark.HandleDictionary() != expected))
                {
                    throw new InvalidOperationException($"Verify failed. TypeDispatch {count} {position}");
                }
            }
        }
    }

    private static Dictionary<RuntimeTypeHandle, int> CreateHandles()
    {
        var handles = new Dictionary<RuntimeTypeHandle, int>(64);
        for (var i = 0; i < 64; i++)
        {
            handles.Add(CreateSealed(i).GetType().TypeHandle, i);
        }

        return handles;
    }

    private static object CreateSealed(int index) => index switch
    {
        0 => new DispatchSealed0(),
        1 => new DispatchSealed1(),
        2 => new DispatchSealed2(),
        3 => new DispatchSealed3(),
        4 => new DispatchSealed4(),
        5 => new DispatchSealed5(),
        6 => new DispatchSealed6(),
        7 => new DispatchSealed7(),
        8 => new DispatchSealed8(),
        9 => new DispatchSealed9(),
        10 => new DispatchSealed10(),
        11 => new DispatchSealed11(),
        12 => new DispatchSealed12(),
        13 => new DispatchSealed13(),
        14 => new DispatchSealed14(),
        15 => new DispatchSealed15(),
        16 => new DispatchSealed16(),
        17 => new DispatchSealed17(),
        18 => new DispatchSealed18(),
        19 => new DispatchSealed19(),
        20 => new DispatchSealed20(),
        21 => new DispatchSealed21(),
        22 => new DispatchSealed22(),
        23 => new DispatchSealed23(),
        24 => new DispatchSealed24(),
        25 => new DispatchSealed25(),
        26 => new DispatchSealed26(),
        27 => new DispatchSealed27(),
        28 => new DispatchSealed28(),
        29 => new DispatchSealed29(),
        30 => new DispatchSealed30(),
        31 => new DispatchSealed31(),
        32 => new DispatchSealed32(),
        33 => new DispatchSealed33(),
        34 => new DispatchSealed34(),
        35 => new DispatchSealed35(),
        36 => new DispatchSealed36(),
        37 => new DispatchSealed37(),
        38 => new DispatchSealed38(),
        39 => new DispatchSealed39(),
        40 => new DispatchSealed40(),
        41 => new DispatchSealed41(),
        42 => new DispatchSealed42(),
        43 => new DispatchSealed43(),
        44 => new DispatchSealed44(),
        45 => new DispatchSealed45(),
        46 => new DispatchSealed46(),
        47 => new DispatchSealed47(),
        48 => new DispatchSealed48(),
        49 => new DispatchSealed49(),
        50 => new DispatchSealed50(),
        51 => new DispatchSealed51(),
        52 => new DispatchSealed52(),
        53 => new DispatchSealed53(),
        54 => new DispatchSealed54(),
        55 => new DispatchSealed55(),
        56 => new DispatchSealed56(),
        57 => new DispatchSealed57(),
        58 => new DispatchSealed58(),
        59 => new DispatchSealed59(),
        60 => new DispatchSealed60(),
        61 => new DispatchSealed61(),
        62 => new DispatchSealed62(),
        _ => new DispatchSealed63(),
    };

    private static object CreateOpen(int index) => index switch
    {
        0 => new DispatchOpen0(),
        1 => new DispatchOpen1(),
        2 => new DispatchOpen2(),
        3 => new DispatchOpen3(),
        4 => new DispatchOpen4(),
        5 => new DispatchOpen5(),
        6 => new DispatchOpen6(),
        7 => new DispatchOpen7(),
        8 => new DispatchOpen8(),
        9 => new DispatchOpen9(),
        10 => new DispatchOpen10(),
        11 => new DispatchOpen11(),
        12 => new DispatchOpen12(),
        13 => new DispatchOpen13(),
        14 => new DispatchOpen14(),
        15 => new DispatchOpen15(),
        16 => new DispatchOpen16(),
        17 => new DispatchOpen17(),
        18 => new DispatchOpen18(),
        19 => new DispatchOpen19(),
        20 => new DispatchOpen20(),
        21 => new DispatchOpen21(),
        22 => new DispatchOpen22(),
        23 => new DispatchOpen23(),
        24 => new DispatchOpen24(),
        25 => new DispatchOpen25(),
        26 => new DispatchOpen26(),
        27 => new DispatchOpen27(),
        28 => new DispatchOpen28(),
        29 => new DispatchOpen29(),
        30 => new DispatchOpen30(),
        31 => new DispatchOpen31(),
        32 => new DispatchOpen32(),
        33 => new DispatchOpen33(),
        34 => new DispatchOpen34(),
        35 => new DispatchOpen35(),
        36 => new DispatchOpen36(),
        37 => new DispatchOpen37(),
        38 => new DispatchOpen38(),
        39 => new DispatchOpen39(),
        40 => new DispatchOpen40(),
        41 => new DispatchOpen41(),
        42 => new DispatchOpen42(),
        43 => new DispatchOpen43(),
        44 => new DispatchOpen44(),
        45 => new DispatchOpen45(),
        46 => new DispatchOpen46(),
        47 => new DispatchOpen47(),
        48 => new DispatchOpen48(),
        49 => new DispatchOpen49(),
        50 => new DispatchOpen50(),
        51 => new DispatchOpen51(),
        52 => new DispatchOpen52(),
        53 => new DispatchOpen53(),
        54 => new DispatchOpen54(),
        55 => new DispatchOpen55(),
        56 => new DispatchOpen56(),
        57 => new DispatchOpen57(),
        58 => new DispatchOpen58(),
        59 => new DispatchOpen59(),
        60 => new DispatchOpen60(),
        61 => new DispatchOpen61(),
        62 => new DispatchOpen62(),
        _ => new DispatchOpen63(),
    };

    private static int EqualsChain4(Type type)
    {
        if (type == typeof(DispatchSealed0))
        {
            return 0;
        }

        if (type == typeof(DispatchSealed1))
        {
            return 1;
        }

        if (type == typeof(DispatchSealed2))
        {
            return 2;
        }

        if (type == typeof(DispatchSealed3))
        {
            return 3;
        }

        return -1;
    }

    private static int EqualsChain16(Type type)
    {
        if (type == typeof(DispatchSealed0))
        {
            return 0;
        }

        if (type == typeof(DispatchSealed1))
        {
            return 1;
        }

        if (type == typeof(DispatchSealed2))
        {
            return 2;
        }

        if (type == typeof(DispatchSealed3))
        {
            return 3;
        }

        if (type == typeof(DispatchSealed4))
        {
            return 4;
        }

        if (type == typeof(DispatchSealed5))
        {
            return 5;
        }

        if (type == typeof(DispatchSealed6))
        {
            return 6;
        }

        if (type == typeof(DispatchSealed7))
        {
            return 7;
        }

        if (type == typeof(DispatchSealed8))
        {
            return 8;
        }

        if (type == typeof(DispatchSealed9))
        {
            return 9;
        }

        if (type == typeof(DispatchSealed10))
        {
            return 10;
        }

        if (type == typeof(DispatchSealed11))
        {
            return 11;
        }

        if (type == typeof(DispatchSealed12))
        {
            return 12;
        }

        if (type == typeof(DispatchSealed13))
        {
            return 13;
        }

        if (type == typeof(DispatchSealed14))
        {
            return 14;
        }

        if (type == typeof(DispatchSealed15))
        {
            return 15;
        }

        return -1;
    }

    private static int EqualsChain64(Type type)
    {
        if (type == typeof(DispatchSealed0))
        {
            return 0;
        }

        if (type == typeof(DispatchSealed1))
        {
            return 1;
        }

        if (type == typeof(DispatchSealed2))
        {
            return 2;
        }

        if (type == typeof(DispatchSealed3))
        {
            return 3;
        }

        if (type == typeof(DispatchSealed4))
        {
            return 4;
        }

        if (type == typeof(DispatchSealed5))
        {
            return 5;
        }

        if (type == typeof(DispatchSealed6))
        {
            return 6;
        }

        if (type == typeof(DispatchSealed7))
        {
            return 7;
        }

        if (type == typeof(DispatchSealed8))
        {
            return 8;
        }

        if (type == typeof(DispatchSealed9))
        {
            return 9;
        }

        if (type == typeof(DispatchSealed10))
        {
            return 10;
        }

        if (type == typeof(DispatchSealed11))
        {
            return 11;
        }

        if (type == typeof(DispatchSealed12))
        {
            return 12;
        }

        if (type == typeof(DispatchSealed13))
        {
            return 13;
        }

        if (type == typeof(DispatchSealed14))
        {
            return 14;
        }

        if (type == typeof(DispatchSealed15))
        {
            return 15;
        }

        if (type == typeof(DispatchSealed16))
        {
            return 16;
        }

        if (type == typeof(DispatchSealed17))
        {
            return 17;
        }

        if (type == typeof(DispatchSealed18))
        {
            return 18;
        }

        if (type == typeof(DispatchSealed19))
        {
            return 19;
        }

        if (type == typeof(DispatchSealed20))
        {
            return 20;
        }

        if (type == typeof(DispatchSealed21))
        {
            return 21;
        }

        if (type == typeof(DispatchSealed22))
        {
            return 22;
        }

        if (type == typeof(DispatchSealed23))
        {
            return 23;
        }

        if (type == typeof(DispatchSealed24))
        {
            return 24;
        }

        if (type == typeof(DispatchSealed25))
        {
            return 25;
        }

        if (type == typeof(DispatchSealed26))
        {
            return 26;
        }

        if (type == typeof(DispatchSealed27))
        {
            return 27;
        }

        if (type == typeof(DispatchSealed28))
        {
            return 28;
        }

        if (type == typeof(DispatchSealed29))
        {
            return 29;
        }

        if (type == typeof(DispatchSealed30))
        {
            return 30;
        }

        if (type == typeof(DispatchSealed31))
        {
            return 31;
        }

        if (type == typeof(DispatchSealed32))
        {
            return 32;
        }

        if (type == typeof(DispatchSealed33))
        {
            return 33;
        }

        if (type == typeof(DispatchSealed34))
        {
            return 34;
        }

        if (type == typeof(DispatchSealed35))
        {
            return 35;
        }

        if (type == typeof(DispatchSealed36))
        {
            return 36;
        }

        if (type == typeof(DispatchSealed37))
        {
            return 37;
        }

        if (type == typeof(DispatchSealed38))
        {
            return 38;
        }

        if (type == typeof(DispatchSealed39))
        {
            return 39;
        }

        if (type == typeof(DispatchSealed40))
        {
            return 40;
        }

        if (type == typeof(DispatchSealed41))
        {
            return 41;
        }

        if (type == typeof(DispatchSealed42))
        {
            return 42;
        }

        if (type == typeof(DispatchSealed43))
        {
            return 43;
        }

        if (type == typeof(DispatchSealed44))
        {
            return 44;
        }

        if (type == typeof(DispatchSealed45))
        {
            return 45;
        }

        if (type == typeof(DispatchSealed46))
        {
            return 46;
        }

        if (type == typeof(DispatchSealed47))
        {
            return 47;
        }

        if (type == typeof(DispatchSealed48))
        {
            return 48;
        }

        if (type == typeof(DispatchSealed49))
        {
            return 49;
        }

        if (type == typeof(DispatchSealed50))
        {
            return 50;
        }

        if (type == typeof(DispatchSealed51))
        {
            return 51;
        }

        if (type == typeof(DispatchSealed52))
        {
            return 52;
        }

        if (type == typeof(DispatchSealed53))
        {
            return 53;
        }

        if (type == typeof(DispatchSealed54))
        {
            return 54;
        }

        if (type == typeof(DispatchSealed55))
        {
            return 55;
        }

        if (type == typeof(DispatchSealed56))
        {
            return 56;
        }

        if (type == typeof(DispatchSealed57))
        {
            return 57;
        }

        if (type == typeof(DispatchSealed58))
        {
            return 58;
        }

        if (type == typeof(DispatchSealed59))
        {
            return 59;
        }

        if (type == typeof(DispatchSealed60))
        {
            return 60;
        }

        if (type == typeof(DispatchSealed61))
        {
            return 61;
        }

        if (type == typeof(DispatchSealed62))
        {
            return 62;
        }

        if (type == typeof(DispatchSealed63))
        {
            return 63;
        }

        return -1;
    }

    private static int SwitchSealed4(object value) => value switch
    {
        DispatchSealed0 => 0,
        DispatchSealed1 => 1,
        DispatchSealed2 => 2,
        DispatchSealed3 => 3,
        _ => -1,
    };

    private static int SwitchSealed16(object value) => value switch
    {
        DispatchSealed0 => 0,
        DispatchSealed1 => 1,
        DispatchSealed2 => 2,
        DispatchSealed3 => 3,
        DispatchSealed4 => 4,
        DispatchSealed5 => 5,
        DispatchSealed6 => 6,
        DispatchSealed7 => 7,
        DispatchSealed8 => 8,
        DispatchSealed9 => 9,
        DispatchSealed10 => 10,
        DispatchSealed11 => 11,
        DispatchSealed12 => 12,
        DispatchSealed13 => 13,
        DispatchSealed14 => 14,
        DispatchSealed15 => 15,
        _ => -1,
    };

    private static int SwitchSealed64(object value) => value switch
    {
        DispatchSealed0 => 0,
        DispatchSealed1 => 1,
        DispatchSealed2 => 2,
        DispatchSealed3 => 3,
        DispatchSealed4 => 4,
        DispatchSealed5 => 5,
        DispatchSealed6 => 6,
        DispatchSealed7 => 7,
        DispatchSealed8 => 8,
        DispatchSealed9 => 9,
        DispatchSealed10 => 10,
        DispatchSealed11 => 11,
        DispatchSealed12 => 12,
        DispatchSealed13 => 13,
        DispatchSealed14 => 14,
        DispatchSealed15 => 15,
        DispatchSealed16 => 16,
        DispatchSealed17 => 17,
        DispatchSealed18 => 18,
        DispatchSealed19 => 19,
        DispatchSealed20 => 20,
        DispatchSealed21 => 21,
        DispatchSealed22 => 22,
        DispatchSealed23 => 23,
        DispatchSealed24 => 24,
        DispatchSealed25 => 25,
        DispatchSealed26 => 26,
        DispatchSealed27 => 27,
        DispatchSealed28 => 28,
        DispatchSealed29 => 29,
        DispatchSealed30 => 30,
        DispatchSealed31 => 31,
        DispatchSealed32 => 32,
        DispatchSealed33 => 33,
        DispatchSealed34 => 34,
        DispatchSealed35 => 35,
        DispatchSealed36 => 36,
        DispatchSealed37 => 37,
        DispatchSealed38 => 38,
        DispatchSealed39 => 39,
        DispatchSealed40 => 40,
        DispatchSealed41 => 41,
        DispatchSealed42 => 42,
        DispatchSealed43 => 43,
        DispatchSealed44 => 44,
        DispatchSealed45 => 45,
        DispatchSealed46 => 46,
        DispatchSealed47 => 47,
        DispatchSealed48 => 48,
        DispatchSealed49 => 49,
        DispatchSealed50 => 50,
        DispatchSealed51 => 51,
        DispatchSealed52 => 52,
        DispatchSealed53 => 53,
        DispatchSealed54 => 54,
        DispatchSealed55 => 55,
        DispatchSealed56 => 56,
        DispatchSealed57 => 57,
        DispatchSealed58 => 58,
        DispatchSealed59 => 59,
        DispatchSealed60 => 60,
        DispatchSealed61 => 61,
        DispatchSealed62 => 62,
        DispatchSealed63 => 63,
        _ => -1,
    };

    private static int SwitchOpen4(object value) => value switch
    {
        DispatchOpen0 => 0,
        DispatchOpen1 => 1,
        DispatchOpen2 => 2,
        DispatchOpen3 => 3,
        _ => -1,
    };

    private static int SwitchOpen16(object value) => value switch
    {
        DispatchOpen0 => 0,
        DispatchOpen1 => 1,
        DispatchOpen2 => 2,
        DispatchOpen3 => 3,
        DispatchOpen4 => 4,
        DispatchOpen5 => 5,
        DispatchOpen6 => 6,
        DispatchOpen7 => 7,
        DispatchOpen8 => 8,
        DispatchOpen9 => 9,
        DispatchOpen10 => 10,
        DispatchOpen11 => 11,
        DispatchOpen12 => 12,
        DispatchOpen13 => 13,
        DispatchOpen14 => 14,
        DispatchOpen15 => 15,
        _ => -1,
    };

    private static int SwitchOpen64(object value) => value switch
    {
        DispatchOpen0 => 0,
        DispatchOpen1 => 1,
        DispatchOpen2 => 2,
        DispatchOpen3 => 3,
        DispatchOpen4 => 4,
        DispatchOpen5 => 5,
        DispatchOpen6 => 6,
        DispatchOpen7 => 7,
        DispatchOpen8 => 8,
        DispatchOpen9 => 9,
        DispatchOpen10 => 10,
        DispatchOpen11 => 11,
        DispatchOpen12 => 12,
        DispatchOpen13 => 13,
        DispatchOpen14 => 14,
        DispatchOpen15 => 15,
        DispatchOpen16 => 16,
        DispatchOpen17 => 17,
        DispatchOpen18 => 18,
        DispatchOpen19 => 19,
        DispatchOpen20 => 20,
        DispatchOpen21 => 21,
        DispatchOpen22 => 22,
        DispatchOpen23 => 23,
        DispatchOpen24 => 24,
        DispatchOpen25 => 25,
        DispatchOpen26 => 26,
        DispatchOpen27 => 27,
        DispatchOpen28 => 28,
        DispatchOpen29 => 29,
        DispatchOpen30 => 30,
        DispatchOpen31 => 31,
        DispatchOpen32 => 32,
        DispatchOpen33 => 33,
        DispatchOpen34 => 34,
        DispatchOpen35 => 35,
        DispatchOpen36 => 36,
        DispatchOpen37 => 37,
        DispatchOpen38 => 38,
        DispatchOpen39 => 39,
        DispatchOpen40 => 40,
        DispatchOpen41 => 41,
        DispatchOpen42 => 42,
        DispatchOpen43 => 43,
        DispatchOpen44 => 44,
        DispatchOpen45 => 45,
        DispatchOpen46 => 46,
        DispatchOpen47 => 47,
        DispatchOpen48 => 48,
        DispatchOpen49 => 49,
        DispatchOpen50 => 50,
        DispatchOpen51 => 51,
        DispatchOpen52 => 52,
        DispatchOpen53 => 53,
        DispatchOpen54 => 54,
        DispatchOpen55 => 55,
        DispatchOpen56 => 56,
        DispatchOpen57 => 57,
        DispatchOpen58 => 58,
        DispatchOpen59 => 59,
        DispatchOpen60 => 60,
        DispatchOpen61 => 61,
        DispatchOpen62 => 62,
        DispatchOpen63 => 63,
        _ => -1,
    };
}

public enum DispatchPosition
{
    First,
    Last,
    Miss,
}

public sealed class DispatchOther
{
}

public sealed class DispatchSealed0
{
}

public sealed class DispatchSealed1
{
}

public sealed class DispatchSealed2
{
}

public sealed class DispatchSealed3
{
}

public sealed class DispatchSealed4
{
}

public sealed class DispatchSealed5
{
}

public sealed class DispatchSealed6
{
}

public sealed class DispatchSealed7
{
}

public sealed class DispatchSealed8
{
}

public sealed class DispatchSealed9
{
}

public sealed class DispatchSealed10
{
}

public sealed class DispatchSealed11
{
}

public sealed class DispatchSealed12
{
}

public sealed class DispatchSealed13
{
}

public sealed class DispatchSealed14
{
}

public sealed class DispatchSealed15
{
}

public sealed class DispatchSealed16
{
}

public sealed class DispatchSealed17
{
}

public sealed class DispatchSealed18
{
}

public sealed class DispatchSealed19
{
}

public sealed class DispatchSealed20
{
}

public sealed class DispatchSealed21
{
}

public sealed class DispatchSealed22
{
}

public sealed class DispatchSealed23
{
}

public sealed class DispatchSealed24
{
}

public sealed class DispatchSealed25
{
}

public sealed class DispatchSealed26
{
}

public sealed class DispatchSealed27
{
}

public sealed class DispatchSealed28
{
}

public sealed class DispatchSealed29
{
}

public sealed class DispatchSealed30
{
}

public sealed class DispatchSealed31
{
}

public sealed class DispatchSealed32
{
}

public sealed class DispatchSealed33
{
}

public sealed class DispatchSealed34
{
}

public sealed class DispatchSealed35
{
}

public sealed class DispatchSealed36
{
}

public sealed class DispatchSealed37
{
}

public sealed class DispatchSealed38
{
}

public sealed class DispatchSealed39
{
}

public sealed class DispatchSealed40
{
}

public sealed class DispatchSealed41
{
}

public sealed class DispatchSealed42
{
}

public sealed class DispatchSealed43
{
}

public sealed class DispatchSealed44
{
}

public sealed class DispatchSealed45
{
}

public sealed class DispatchSealed46
{
}

public sealed class DispatchSealed47
{
}

public sealed class DispatchSealed48
{
}

public sealed class DispatchSealed49
{
}

public sealed class DispatchSealed50
{
}

public sealed class DispatchSealed51
{
}

public sealed class DispatchSealed52
{
}

public sealed class DispatchSealed53
{
}

public sealed class DispatchSealed54
{
}

public sealed class DispatchSealed55
{
}

public sealed class DispatchSealed56
{
}

public sealed class DispatchSealed57
{
}

public sealed class DispatchSealed58
{
}

public sealed class DispatchSealed59
{
}

public sealed class DispatchSealed60
{
}

public sealed class DispatchSealed61
{
}

public sealed class DispatchSealed62
{
}

public sealed class DispatchSealed63
{
}

public class DispatchOpen0
{
}

public class DispatchOpen1
{
}

public class DispatchOpen2
{
}

public class DispatchOpen3
{
}

public class DispatchOpen4
{
}

public class DispatchOpen5
{
}

public class DispatchOpen6
{
}

public class DispatchOpen7
{
}

public class DispatchOpen8
{
}

public class DispatchOpen9
{
}

public class DispatchOpen10
{
}

public class DispatchOpen11
{
}

public class DispatchOpen12
{
}

public class DispatchOpen13
{
}

public class DispatchOpen14
{
}

public class DispatchOpen15
{
}

public class DispatchOpen16
{
}

public class DispatchOpen17
{
}

public class DispatchOpen18
{
}

public class DispatchOpen19
{
}

public class DispatchOpen20
{
}

public class DispatchOpen21
{
}

public class DispatchOpen22
{
}

public class DispatchOpen23
{
}

public class DispatchOpen24
{
}

public class DispatchOpen25
{
}

public class DispatchOpen26
{
}

public class DispatchOpen27
{
}

public class DispatchOpen28
{
}

public class DispatchOpen29
{
}

public class DispatchOpen30
{
}

public class DispatchOpen31
{
}

public class DispatchOpen32
{
}

public class DispatchOpen33
{
}

public class DispatchOpen34
{
}

public class DispatchOpen35
{
}

public class DispatchOpen36
{
}

public class DispatchOpen37
{
}

public class DispatchOpen38
{
}

public class DispatchOpen39
{
}

public class DispatchOpen40
{
}

public class DispatchOpen41
{
}

public class DispatchOpen42
{
}

public class DispatchOpen43
{
}

public class DispatchOpen44
{
}

public class DispatchOpen45
{
}

public class DispatchOpen46
{
}

public class DispatchOpen47
{
}

public class DispatchOpen48
{
}

public class DispatchOpen49
{
}

public class DispatchOpen50
{
}

public class DispatchOpen51
{
}

public class DispatchOpen52
{
}

public class DispatchOpen53
{
}

public class DispatchOpen54
{
}

public class DispatchOpen55
{
}

public class DispatchOpen56
{
}

public class DispatchOpen57
{
}

public class DispatchOpen58
{
}

public class DispatchOpen59
{
}

public class DispatchOpen60
{
}

public class DispatchOpen61
{
}

public class DispatchOpen62
{
}

public class DispatchOpen63
{
}
