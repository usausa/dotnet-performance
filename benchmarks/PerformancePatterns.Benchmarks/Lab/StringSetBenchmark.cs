namespace PerformancePatterns.Benchmarks.Lab;

using System.Collections.Frozen;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class StringSetBenchmark
{
    private const int Probes = 64;

    private string[] keys = default!;

    private string[] probes = default!;

    private HashSet<string> hashSet = default!;

    private FrozenSet<string> frozenSet = default!;

    [Params(4, 16, 64, 256)]
    public int Count { get; set; }

    [Params(true, false)]
    public bool Hit { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        keys = new string[Count];
        for (var i = 0; i < Count; i++)
        {
            keys[i] = StringSetKeys.Name(i);
        }

        probes = new string[Probes];
        for (var i = 0; i < Probes; i++)
        {
            var source = Hit ? keys[i % Count] : StringSetKeys.Name(Count + i);
            probes[i] = new string(source.AsSpan());
        }

        hashSet = new HashSet<string>(keys, StringComparer.Ordinal);
        frozenSet = keys.ToFrozenSet(StringComparer.Ordinal);
    }

    [Benchmark(Baseline = true)]
    public int HashSetContains()
    {
        var found = 0;
        foreach (var probe in probes)
        {
            found += hashSet.Contains(probe) ? 1 : 0;
        }

        return found;
    }

    [Benchmark]
    public int FrozenSetContains()
    {
        var found = 0;
        foreach (var probe in probes)
        {
            found += frozenSet.Contains(probe) ? 1 : 0;
        }

        return found;
    }

    [Benchmark]
    public int SwitchContains()
    {
        var found = 0;
        foreach (var probe in probes)
        {
            found += SwitchFor(probe) ? 1 : 0;
        }

        return found;
    }

    [Benchmark]
    public int HashSetBuildAndProbe()
    {
        var set = new HashSet<string>(keys, StringComparer.Ordinal);
        var found = 0;
        foreach (var probe in probes)
        {
            found += set.Contains(probe) ? 1 : 0;
        }

        return found;
    }

    [Benchmark]
    public int FrozenSetBuildAndProbe()
    {
        var set = keys.ToFrozenSet(StringComparer.Ordinal);
        var found = 0;
        foreach (var probe in probes)
        {
            found += set.Contains(probe) ? 1 : 0;
        }

        return found;
    }

    public static void Verify()
    {
        foreach (var count in new[] { 4, 16, 64, 256 })
        {
            foreach (var hit in new[] { true, false })
            {
                var benchmark = new StringSetBenchmark { Count = count, Hit = hit };
                benchmark.Setup();
                var expected = hit ? Probes : 0;
                if ((benchmark.HashSetContains() != expected) ||
                    (benchmark.FrozenSetContains() != expected) ||
                    (benchmark.SwitchContains() != expected) ||
                    (benchmark.HashSetBuildAndProbe() != expected) ||
                    (benchmark.FrozenSetBuildAndProbe() != expected))
                {
                    throw new InvalidOperationException($"Verify failed. StringSet {count} {hit}");
                }
            }
        }
    }

    private bool SwitchFor(string probe) => Count switch
    {
        4 => StringSetKeys.Switch4(probe),
        16 => StringSetKeys.Switch16(probe),
        64 => StringSetKeys.Switch64(probe),
        _ => StringSetKeys.Switch256(probe),
    };
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class StringSetOrChainBenchmark
{
    private const int Probes = 64;

    private static readonly HashSet<string> HashSet = new(StringSetKeys.Names(4), StringComparer.Ordinal);

    private static readonly FrozenSet<string> FrozenSet = StringSetKeys.Names(4).ToFrozenSet(StringComparer.Ordinal);

    private string[] probes = default!;

    [Params(true, false)]
    public bool Hit { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        probes = new string[Probes];
        for (var i = 0; i < Probes; i++)
        {
            probes[i] = new string(StringSetKeys.Name(Hit ? i % 4 : 4 + i).AsSpan());
        }
    }

    [Benchmark(Baseline = true)]
    public int HashSetContains()
    {
        var found = 0;
        foreach (var probe in probes)
        {
            found += HashSet.Contains(probe) ? 1 : 0;
        }

        return found;
    }

    [Benchmark]
    public int FrozenSetContains()
    {
        var found = 0;
        foreach (var probe in probes)
        {
            found += FrozenSet.Contains(probe) ? 1 : 0;
        }

        return found;
    }

    [Benchmark]
    public int SwitchContains()
    {
        var found = 0;
        foreach (var probe in probes)
        {
            found += StringSetKeys.Switch4(probe) ? 1 : 0;
        }

        return found;
    }

    [Benchmark]
    public int OrChainContains()
    {
        var found = 0;
        foreach (var probe in probes)
        {
            found += (probe == "Key0") || (probe == "Key1") || (probe == "Key2") || (probe == "Key3") ? 1 : 0;
        }

        return found;
    }

    public static void Verify()
    {
        foreach (var hit in new[] { true, false })
        {
            var benchmark = new StringSetOrChainBenchmark { Hit = hit };
            benchmark.Setup();
            var expected = hit ? Probes : 0;
            if ((benchmark.HashSetContains() != expected) ||
                (benchmark.FrozenSetContains() != expected) ||
                (benchmark.SwitchContains() != expected) ||
                (benchmark.OrChainContains() != expected))
            {
                throw new InvalidOperationException($"Verify failed. StringSetOrChain {hit}");
            }
        }
    }
}

internal static class StringSetKeys
{
    public static string Name(int index) => "Key" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static string[] Names(int count)
    {
        var names = new string[count];
        for (var i = 0; i < count; i++)
        {
            names[i] = Name(i);
        }

        return names;
    }

    public static bool Switch4(string value) => value switch
    {
        "Key0" or "Key1" or "Key2" or "Key3" => true,
        _ => false,
    };

    public static bool Switch16(string value) => value switch
    {
        "Key0" or "Key1" or "Key2" or "Key3" or
        "Key4" or "Key5" or "Key6" or "Key7" or
        "Key8" or "Key9" or "Key10" or "Key11" or
        "Key12" or "Key13" or "Key14" or "Key15" => true,
        _ => false,
    };

    public static bool Switch64(string value) => value switch
    {
        "Key0" or "Key1" or "Key2" or "Key3" or
        "Key4" or "Key5" or "Key6" or "Key7" or
        "Key8" or "Key9" or "Key10" or "Key11" or
        "Key12" or "Key13" or "Key14" or "Key15" or
        "Key16" or "Key17" or "Key18" or "Key19" or
        "Key20" or "Key21" or "Key22" or "Key23" or
        "Key24" or "Key25" or "Key26" or "Key27" or
        "Key28" or "Key29" or "Key30" or "Key31" or
        "Key32" or "Key33" or "Key34" or "Key35" or
        "Key36" or "Key37" or "Key38" or "Key39" or
        "Key40" or "Key41" or "Key42" or "Key43" or
        "Key44" or "Key45" or "Key46" or "Key47" or
        "Key48" or "Key49" or "Key50" or "Key51" or
        "Key52" or "Key53" or "Key54" or "Key55" or
        "Key56" or "Key57" or "Key58" or "Key59" or
        "Key60" or "Key61" or "Key62" or "Key63" => true,
        _ => false,
    };

    public static bool Switch256(string value) => value switch
    {
        "Key0" or "Key1" or "Key2" or "Key3" or
        "Key4" or "Key5" or "Key6" or "Key7" or
        "Key8" or "Key9" or "Key10" or "Key11" or
        "Key12" or "Key13" or "Key14" or "Key15" or
        "Key16" or "Key17" or "Key18" or "Key19" or
        "Key20" or "Key21" or "Key22" or "Key23" or
        "Key24" or "Key25" or "Key26" or "Key27" or
        "Key28" or "Key29" or "Key30" or "Key31" or
        "Key32" or "Key33" or "Key34" or "Key35" or
        "Key36" or "Key37" or "Key38" or "Key39" or
        "Key40" or "Key41" or "Key42" or "Key43" or
        "Key44" or "Key45" or "Key46" or "Key47" or
        "Key48" or "Key49" or "Key50" or "Key51" or
        "Key52" or "Key53" or "Key54" or "Key55" or
        "Key56" or "Key57" or "Key58" or "Key59" or
        "Key60" or "Key61" or "Key62" or "Key63" or
        "Key64" or "Key65" or "Key66" or "Key67" or
        "Key68" or "Key69" or "Key70" or "Key71" or
        "Key72" or "Key73" or "Key74" or "Key75" or
        "Key76" or "Key77" or "Key78" or "Key79" or
        "Key80" or "Key81" or "Key82" or "Key83" or
        "Key84" or "Key85" or "Key86" or "Key87" or
        "Key88" or "Key89" or "Key90" or "Key91" or
        "Key92" or "Key93" or "Key94" or "Key95" or
        "Key96" or "Key97" or "Key98" or "Key99" or
        "Key100" or "Key101" or "Key102" or "Key103" or
        "Key104" or "Key105" or "Key106" or "Key107" or
        "Key108" or "Key109" or "Key110" or "Key111" or
        "Key112" or "Key113" or "Key114" or "Key115" or
        "Key116" or "Key117" or "Key118" or "Key119" or
        "Key120" or "Key121" or "Key122" or "Key123" or
        "Key124" or "Key125" or "Key126" or "Key127" or
        "Key128" or "Key129" or "Key130" or "Key131" or
        "Key132" or "Key133" or "Key134" or "Key135" or
        "Key136" or "Key137" or "Key138" or "Key139" or
        "Key140" or "Key141" or "Key142" or "Key143" or
        "Key144" or "Key145" or "Key146" or "Key147" or
        "Key148" or "Key149" or "Key150" or "Key151" or
        "Key152" or "Key153" or "Key154" or "Key155" or
        "Key156" or "Key157" or "Key158" or "Key159" or
        "Key160" or "Key161" or "Key162" or "Key163" or
        "Key164" or "Key165" or "Key166" or "Key167" or
        "Key168" or "Key169" or "Key170" or "Key171" or
        "Key172" or "Key173" or "Key174" or "Key175" or
        "Key176" or "Key177" or "Key178" or "Key179" or
        "Key180" or "Key181" or "Key182" or "Key183" or
        "Key184" or "Key185" or "Key186" or "Key187" or
        "Key188" or "Key189" or "Key190" or "Key191" or
        "Key192" or "Key193" or "Key194" or "Key195" or
        "Key196" or "Key197" or "Key198" or "Key199" or
        "Key200" or "Key201" or "Key202" or "Key203" or
        "Key204" or "Key205" or "Key206" or "Key207" or
        "Key208" or "Key209" or "Key210" or "Key211" or
        "Key212" or "Key213" or "Key214" or "Key215" or
        "Key216" or "Key217" or "Key218" or "Key219" or
        "Key220" or "Key221" or "Key222" or "Key223" or
        "Key224" or "Key225" or "Key226" or "Key227" or
        "Key228" or "Key229" or "Key230" or "Key231" or
        "Key232" or "Key233" or "Key234" or "Key235" or
        "Key236" or "Key237" or "Key238" or "Key239" or
        "Key240" or "Key241" or "Key242" or "Key243" or
        "Key244" or "Key245" or "Key246" or "Key247" or
        "Key248" or "Key249" or "Key250" or "Key251" or
        "Key252" or "Key253" or "Key254" or "Key255" => true,
        _ => false,
    };
}
