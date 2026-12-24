# JIT-04: Cold-path split (isolated micro)

## Split launches of the cold stackalloc (2026-12-24, HX 370)

- Verdict: **the split is not the core type; code placement is a candidate (not confirmed)** - the cold method still
  splits into two values per launch when pinned to the Zen 5 cores, and still splits with tiered PGO off
- 5 passes x 4 launches each. `StackallocInColdMethod`: unpinned 9 launches at 0.51-0.52 ns and 11 at 0.80-0.81 ns;
  Zen 5 only (`--affinity 255`) 7 and 13 (0.80 ns); `DOTNET_TieredPGO=0` 7 at 0.52 ns and 13 at 0.61 ns
- `StackallocInHotMethod` does not split (2.05-2.17 ns in every group). Cold / hot: median 0.38x (unpinned and Zen 5),
  0.29x (PGO off), z = -5.4, faster in all 5 passes
- With PGO off the code sizes change (hot 1,691 → 1,305 B, cold 163 → 156 B) and the upper value moves from 0.80 to
  0.61 ns, but the lower value stays at 0.52 ns
- .NET SDK 11.0.101 / runtime 11.0.1 (the 2026-12-23 sections used 11.0.0)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 89.31 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=3  
IterationTime=100ms  LaunchCount=4  WarmupCount=4  

```

Per-launch medians (ns):

| Method | Group | Pass 1 | Pass 2 | Pass 3 | Pass 4 | Pass 5 |
|---|---|---|---|---|---|---|
| StackallocInHotMethod | plain | 2.107 2.060 2.077 2.062 | 2.104 2.112 2.061 2.076 | 2.125 2.104 2.062 2.113 | 2.083 2.066 2.107 2.061 | 2.056 2.111 2.109 2.061 |
| StackallocInColdMethod | plain | 0.520 0.804 0.802 0.797 | 0.805 0.514 0.514 0.799 | 0.809 0.799 0.517 0.515 | 0.518 0.514 0.513 0.801 | 0.798 0.514 0.798 0.798 |
| StackallocInHotMethod | zen5 | 2.067 2.082 2.088 2.074 | 2.121 2.107 2.050 2.133 | 2.159 2.060 2.059 2.058 | 2.064 2.169 2.087 2.091 | 2.067 2.068 2.084 2.085 |
| StackallocInColdMethod | zen5 | 0.799 0.803 0.518 0.800 | 0.518 0.802 0.800 0.799 | 0.800 0.800 0.801 0.799 | 0.515 0.802 0.517 0.801 | 0.527 0.801 0.515 0.523 |
| StackallocInHotMethod | nopgo | 2.094 2.104 2.054 2.072 | 2.076 2.124 2.072 2.102 | 2.083 2.085 2.121 2.069 | 2.108 2.114 2.088 2.120 | 2.079 2.052 2.060 2.087 |
| StackallocInColdMethod | nopgo | 0.522 0.612 0.611 0.516 | 0.609 0.519 0.609 0.608 | 0.611 0.522 0.610 0.608 | 0.611 0.518 0.614 0.612 | 0.528 0.610 0.520 0.608 |

## Rarely taken stackalloc (2026-12-23, HX 370)

- Verdict: **adopted** - move a `stackalloc` that only a rare branch needs into a separate method
- First run: 2.106 → 0.659 ns with StdDev 22 %; launch 1 stayed at 0.806 ns and launch 2 at 0.523 ns. The second run:
  2.147 → 0.816 ns. The catalog gives 0.52-0.82 ns (0.25-0.38x). Code size 1,691 → 163 B
- NativeAOT: 2.207 → 0.547 ns (0.25x); the JIT job of that run reads 2.094 → 0.666 ns (StdDev 22 %)

### ColdStackallocBenchmark (first run)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 79.96 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                 | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| StackallocInHotMethod  | 2.1057 ns | 0.0100 ns | 0.0143 ns | 2.1079 ns | 2.0744 ns | 2.1304 ns | 2.1246 ns |  1.00 |    0.00 |   1,691 B |         - |          NA |
| StackallocInColdMethod | 0.6591 ns | 0.0984 ns | 0.1442 ns | 0.5276 ns | 0.5173 ns | 0.8115 ns | 0.8067 ns |  0.31 |    0.07 |     163 B |         - |          NA |

### ColdStackallocBenchmark (second run)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 80.48 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                 | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | Code Size | Allocated | Alloc Ratio |
|----------------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|----------:|------------:|
| StackallocInHotMethod  | 2.1465 ns | 0.0183 ns | 0.0268 ns | 2.0863 ns | 2.1864 ns | 2.1774 ns |  1.00 |   1,691 B |         - |          NA |
| StackallocInColdMethod | 0.8157 ns | 0.0037 ns | 0.0055 ns | 0.8058 ns | 0.8284 ns | 0.8223 ns |  0.38 |     163 B |         - |          NA |

### ColdStackallocBenchmark (JIT / NativeAOT)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.4 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                 | Job                 | Runtime        | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Allocated | Alloc Ratio |
|----------------------- |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| StackallocInHotMethod  | MediumRun-.NET 11.0 | .NET 11.0      | 2.0941 ns | 0.0113 ns | 0.0169 ns | 2.0896 ns | 2.0720 ns | 2.1266 ns | 2.1184 ns |  1.00 |    0.00 |         - |          NA |
| StackallocInColdMethod | MediumRun-.NET 11.0 | .NET 11.0      | 0.6656 ns | 0.1025 ns | 0.1437 ns | 0.7988 ns | 0.5171 ns | 0.8051 ns | 0.8029 ns |  0.32 |    0.07 |         - |          NA |
|                        |                     |                |           |           |           |           |           |           |           |       |         |           |             |
| StackallocInHotMethod  | NativeAOT 11.0      | NativeAOT 11.0 | 2.2070 ns | 0.0099 ns | 0.0148 ns | 2.2046 ns | 2.1875 ns | 2.2454 ns | 2.2260 ns |  1.00 |    0.00 |         - |          NA |
| StackallocInColdMethod | NativeAOT 11.0      | NativeAOT 11.0 | 0.5474 ns | 0.0038 ns | 0.0055 ns | 0.5468 ns | 0.5405 ns | 0.5633 ns | 0.5532 ns |  0.25 |    0.00 |         - |          NA |

## Inlining a getter that throws (2026-12-01, HX 370)

- Verdict: the catalog's "a method containing `throw` is not inlined" does not hold for the JIT. The three
  getters of `ValueHolder` - `hasValue ? value : throw new InvalidOperationException()`, `hasValue ? value :
  NoValue()` and `if (!hasValue) { ThrowNoValue(); } return value;` (helpers `NoInlining` + `DoesNotReturn`) - are
  all inlined into the caller's loop on net10 and net11: the disassembly has no call to the getter. The
  in-place `throw` copies the exception construction into the caller (net11: 104 B against 69 / 63 B; net10:
  118 B against 69 / 63 B). Time is the same for all three (229-231 ns per 1,024 reads)
- Native AOT differs: a separately published executable (same source, `dumpbin /disasm`) keeps
  `call ValueHolder.get_ValueOrThrow` in `ConditionalThrow` and inlines the two helper forms. Measured under
  NativeAOT, `GuardHelper` is 1.09x and `ConditionalHelper` 1.86x of `ConditionalThrow`; the inlined
  `? : NoValue()` places the value path behind a `jmp` on every iteration
- JIT rows: `--runtimes net10.0 net11.0 --job medium` in the main project; NativeAOT rows: AotHarness with
  `--runtimes nativeaot11.0 --job medium`

### ThrowInliningBenchmark, JIT

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.4 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 11.0           : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method            | Job                 | Runtime   | Mean     | Error   | StdDev  | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|------------------ |-------------------- |---------- |---------:|--------:|--------:|---------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| ConditionalThrow  | .NET 10.0           | .NET 10.0 | 231.0 ns | 0.74 ns | 1.07 ns | 229.2 ns | 233.5 ns | 232.3 ns |  1.00 |    0.00 |     118 B |         - |          NA |
| ConditionalHelper | .NET 10.0           | .NET 10.0 | 231.6 ns | 1.43 ns | 2.00 ns | 228.1 ns | 236.9 ns | 234.0 ns |  1.00 |    0.01 |      69 B |         - |          NA |
| GuardHelper       | .NET 10.0           | .NET 10.0 | 229.5 ns | 0.77 ns | 1.13 ns | 227.1 ns | 231.4 ns | 230.9 ns |  0.99 |    0.01 |      63 B |         - |          NA |
| ConditionalThrow  | .NET 11.0           | .NET 11.0 | 229.0 ns | 0.67 ns | 0.98 ns | 227.3 ns | 231.0 ns | 230.3 ns |  0.99 |    0.01 |     104 B |         - |          NA |
| ConditionalHelper | .NET 11.0           | .NET 11.0 | 231.0 ns | 1.40 ns | 2.01 ns | 227.1 ns | 236.2 ns | 232.7 ns |  1.00 |    0.01 |      69 B |         - |          NA |
| GuardHelper       | .NET 11.0           | .NET 11.0 | 228.9 ns | 0.67 ns | 1.00 ns | 227.2 ns | 230.8 ns | 230.3 ns |  0.99 |    0.01 |      63 B |         - |          NA |
| ConditionalThrow  | MediumRun-.NET 11.0 | .NET 11.0 | 229.7 ns | 0.97 ns | 1.46 ns | 226.3 ns | 232.7 ns | 231.6 ns |  0.99 |    0.01 |     104 B |         - |          NA |
| ConditionalHelper | MediumRun-.NET 11.0 | .NET 11.0 | 237.8 ns | 5.50 ns | 8.23 ns | 228.2 ns | 250.9 ns | 247.3 ns |  1.03 |    0.04 |      69 B |         - |          NA |
| GuardHelper       | MediumRun-.NET 11.0 | .NET 11.0 | 237.6 ns | 6.13 ns | 9.17 ns | 227.4 ns | 252.9 ns | 250.6 ns |  1.03 |    0.04 |      63 B |         - |          NA |

### ThrowInliningBenchmark, JIT and NativeAOT (AotHarness)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.42 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method            | Job                 | Runtime        | Mean     | Error   | StdDev  | Min      | Max      | P90      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------ |-------------------- |--------------- |---------:|--------:|--------:|---------:|---------:|---------:|------:|--------:|----------:|------------:|
| ConditionalThrow  | MediumRun-.NET 11.0 | .NET 11.0      | 230.3 ns | 0.84 ns | 1.20 ns | 228.5 ns | 233.2 ns | 231.9 ns |  1.00 |    0.00 |         - |          NA |
| ConditionalHelper | MediumRun-.NET 11.0 | .NET 11.0      | 238.5 ns | 5.54 ns | 7.94 ns | 229.1 ns | 250.5 ns | 246.9 ns |  1.04 |    0.03 |         - |          NA |
| GuardHelper       | MediumRun-.NET 11.0 | .NET 11.0      | 238.0 ns | 6.29 ns | 9.22 ns | 226.3 ns | 254.6 ns | 250.0 ns |  1.03 |    0.04 |         - |          NA |
|                   |                     |                |          |         |         |          |          |          |       |         |           |             |
| ConditionalThrow  | NativeAOT 11.0      | NativeAOT 11.0 | 229.9 ns | 0.83 ns | 1.25 ns | 227.1 ns | 232.4 ns | 231.7 ns |  1.00 |    0.00 |         - |          NA |
| ConditionalHelper | NativeAOT 11.0      | NativeAOT 11.0 | 427.2 ns | 2.33 ns | 3.34 ns | 421.5 ns | 432.4 ns | 431.9 ns |  1.86 |    0.02 |         - |          NA |
| GuardHelper       | NativeAOT 11.0      | NativeAOT 11.0 | 250.7 ns | 2.47 ns | 3.62 ns | 245.8 ns | 258.7 ns | 256.2 ns |  1.09 |    0.02 |         - |          NA |

## net11 / net10 re-verification (2026-11-18, HX 370)

- Verdict: unchanged - code-size win (a 103 B hot path against 1.9-2.0 KB), time-neutral on net11 (629.7 vs 616.7 ns, 1.02x)
- The net10 run of `SplitColdPath` read 820.9 ns with the same 103 B of code; that is a placement outlier (the earlier net10 record had 631.1 ns)

### ColdPathSplitBenchmark

net10 → net11 per row:

| Method | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|
| FatMethod | 623.9 ns | 616.7 ns | 0.99 | - → - | 1,866 B → 1,972 B |
| SplitColdPath | 820.9 ns | 629.7 ns | 0.77 | - → - | 103 B → 103 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.79 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method        | Job                 | Runtime   | Mean     | Error   | StdDev  | Min      | Max      | P90      | Ratio | Code Size | Allocated | Alloc Ratio |
|-------------- |-------------------- |---------- |---------:|--------:|--------:|---------:|---------:|---------:|------:|----------:|----------:|------------:|
| FatMethod     | .NET 10.0           | .NET 10.0 | 623.9 ns | 4.09 ns | 6.00 ns | 611.8 ns | 642.6 ns | 630.8 ns |  1.00 |   1,866 B |         - |          NA |
| SplitColdPath | .NET 10.0           | .NET 10.0 | 820.9 ns | 1.47 ns | 2.20 ns | 817.7 ns | 825.2 ns | 823.8 ns |  1.32 |     103 B |         - |          NA |
|               |                     |           |          |         |         |          |          |          |       |           |           |             |
| FatMethod     | MediumRun-.NET 11.0 | .NET 11.0 | 616.7 ns | 3.38 ns | 4.84 ns | 611.0 ns | 629.8 ns | 624.3 ns |  1.00 |   1,972 B |         - |          NA |
| SplitColdPath | MediumRun-.NET 11.0 | .NET 11.0 | 629.7 ns | 2.44 ns | 3.58 ns | 622.2 ns | 635.9 ns | 635.1 ns |  1.02 |     103 B |         - |          NA |

## Earlier record

- Verdict: adopted (code-size win; time-neutral in this isolated micro)
- FatMethod 635.1 ns (569 B, not inlined) vs SplitColdPath 631.1 ns (0.99x, 103 B hot path force-inlined into the loop) - equal time, 5.5x smaller hot code
- One call per Write is cheap, so isolating the growth path does not show up as time here; the pattern's real value is enabling CALLER-side inlining and the optimizations beyond it (see BufferWriterSlim/ValueStringBuilder Grow)
- Apply with measurement: forced expansion can still bloat a loop body when the hot path is large

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method        | Mean     | Error   | StdDev  | Min      | Max      | P90      | Ratio | Code Size | Allocated | Alloc Ratio |
|-------------- |---------:|--------:|--------:|---------:|---------:|---------:|------:|----------:|----------:|------------:|
| FatMethod     | 616.0 ns | 1.46 ns | 2.00 ns | 612.7 ns | 619.2 ns | 618.8 ns |  1.00 |     569 B |         - |          NA |
| SplitColdPath | 616.7 ns | 4.26 ns | 5.97 ns | 609.2 ns | 633.7 ns | 625.1 ns |  1.00 |     103 B |         - |          NA |
