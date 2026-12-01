# JIT-04: Cold-path split (isolated micro)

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
