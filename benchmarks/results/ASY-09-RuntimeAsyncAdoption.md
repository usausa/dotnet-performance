# ASY-09: Where to use runtime-async (caller / callee combinations)

## 2026-12-01, HX 370

- Verdict: with both sides on, runtime-async is faster for deep chains, suspension and exceptions, under the JIT
  and NativeAOT. With only the library on, pass-through shapes pay at the boundary
- Scaffold: `PerformancePatterns.RuntimeAsync.CalleeOff` / `CalleeOn` build `Shared/Callee.cs` (the shapes) and
  `CallerOff` / `CallerOn` build `Shared/Caller.cs` (the drivers) with `<Features>` fixed off and on; the harness
  stays off. `Combination` picks caller and callee, `Suspend` puts one `Task.Yield` at the leaf
- Shapes (S numbers from the survey of the libraries): `StreamForward` / `StreamAwait` read a wrapping stream 1,000
  times (S1), `ResultChain` chains `MapAsync` / `BindAsync` 5 times (S2), `CleanupAwait` / `CleanupForward` wrap a
  connection with `await using` and try/finally, the second forwarding when completed (S3, ASY-01),
  `Instrumented` / `InstrumentedAsyncLocal` measure around an inner call (S4), `WriteForward` awaits a
  pass-through `WriteAsync` 1,000 times (S5), `SendForward` forwards into an async body over a `ValueTask` (S6),
  `Chain1` / `Chain5` / `Chain10` are plain chains, `CanceledChain5` throws `OperationCanceledException` through
  5 levels
- Both on (`OnToOn`) against both off: `Chain10` 0.55x (JIT, completed) / 0.53x (suspending), NativeAOT 0.23x /
  0.31x; `CanceledChain5` 0.23-0.30x; suspending allocation of `StreamForward` 112,232 → 56,328 B
- Library only (`OffToOn`): `Chain10` 0.60x, `CanceledChain5` 0.29-0.45x, but `StreamForward` 1.48x and
  `WriteForward` 1.52x on synchronous completion under the JIT (NativeAOT 0.88x / 1.04x); suspending adds 64-80 B
  per call (`StreamForward` 112,232 → 184,232 B, `WriteForward` 112,120 → 192,120 B)
- App only (`OnToOff`): mostly 1.0-1.2x; suspending `StreamAwait` 1.40x and `InstrumentedAsyncLocal` 1.44x under
  the JIT; the on caller loop makes `StreamForward` 0.65x on synchronous completion
- `SendForward`: 0.89x completed (12.2 → 10.9 ns), 0.69x suspending (368 → 255 ns)
- Behavior and tools (probe library, 11.0.0): `AsyncLocal` flow, `SynchronizationContext` posts with default /
  `ConfigureAwait(true)` / `false`, a throw before the first await landing in the task, and the stack trace after
  an await were identical off and on under the JIT, ReadyToRun and NativeAOT. ReadyToRun: 14 methods JIT-compiled
  at start in both, 39 (off) and 28 (on) after the calls. NativeAOT exe 2,014,720 (off) and 2,000,896 B (on).
  Microsoft.Testing.Extensions.CodeCoverage (cobertura) reports line hits inside runtime-async methods. async void
  and async iterators get no `MethodImplAttributes.Async` (0x2000); a method with
  `[AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder<>))]` and one using stackalloc before an await
  do get it and return the same values. `<UseRuntimeAsync>false</UseRuntimeAsync>` leaves 0x2000 on all 11 methods
- Not checked: iOS / Mac Catalyst CoreCLR (no Mac)
- Open report: Tier0 code losing a live local across an await on 11.0.0 (https://github.com/dotnet/runtime/issues/137356, milestone 12.0.0). It depends
  on call order; `DOTNET_TieredCompilation=0`, `DOTNET_TC_QuickJit=0` or turning runtime-async off avoid it,
  ReadyToRun does not
- Run in AotHarness with `--runtimes nativeaot11.0 --job medium`; the `MediumRun-.NET 11.0` rows are the JIT

### Summary (mean, ratio against OffToOff, allocated)

```
method                   job sus |             OffToOff |              OffToOn |              OnToOff |               OnToOn
StreamForward            JIT F   |    4595.0 1.00x    168B |    6785.0 1.48x    168B |    2988.2 0.65x    168B |    2314.4 0.50x    168B
StreamForward            JIT T   |  215311.3 1.00x 112232B |  222165.2 1.03x 184232B |  259700.5 1.21x 112344B |  204638.5 0.95x  56328B
StreamForward            AOT F   |    7886.4 1.00x    168B |    6953.9 0.88x    168B |    7070.8 0.90x    168B |    2770.0 0.35x    168B
StreamForward            AOT T   |  239771.9 1.00x 112232B |  269341.5 1.12x 176232B |  252293.9 1.05x 112312B |  123233.3 0.51x  56312B
StreamAwait              JIT F   |    9219.5 1.00x    168B |    9484.9 1.03x    168B |    7750.1 0.84x    168B |    4635.9 0.50x    168B
StreamAwait              JIT T   |  295230.4 1.00x 253846B |  235858.8 0.80x 240232B |  414405.2 1.40x 249772B |  171284.1 0.58x 112328B
StreamAwait              AOT F   |   19256.8 1.00x    168B |    9465.9 0.49x    168B |   17876.5 0.93x    168B |    5010.1 0.26x    168B
StreamAwait              AOT T   |  406277.9 1.00x 251536B |  313722.7 0.77x 232232B |  434199.7 1.07x 253660B |  167537.5 0.41x 112312B
ResultChain              JIT F   |     121.1 1.00x      0B |      47.9 0.40x      0B |     124.8 1.03x      0B |      43.7 0.36x      0B
ResultChain              JIT T   |     691.0 1.00x    942B |     747.2 1.08x   1598B |     768.2 1.11x   1033B |     694.0 1.00x   1536B
ResultChain              AOT F   |     134.2 1.00x      0B |     130.7 0.97x      0B |     122.2 0.91x      0B |     120.9 0.90x      0B
ResultChain              AOT T   |    1765.0 1.00x   1090B |    1670.3 0.95x   1534B |    1767.8 1.00x   1148B |    1493.3 0.85x   1474B
CleanupAwait             JIT F   |      17.9 1.00x     32B |      14.9 0.83x     32B |      19.2 1.07x     32B |      13.2 0.74x     32B
CleanupAwait             JIT T   |     377.8 1.00x    414B |     319.7 0.85x    408B |     430.1 1.14x    484B |     261.2 0.69x    352B
CleanupAwait             AOT F   |      28.5 1.00x     32B |      22.1 0.77x     32B |      27.1 0.95x     32B |      17.6 0.62x     32B
CleanupAwait             AOT T   |     670.2 1.00x    410B |     517.6 0.77x    414B |     653.6 0.98x    472B |     397.6 0.59x    360B
CleanupForward           JIT F   |      11.5 1.00x     32B |      12.8 1.12x     32B |      11.6 1.01x     32B |      13.7 1.20x     32B
CleanupForward           JIT T   |     400.0 1.00x    364B |     410.5 1.03x    526B |     392.9 0.98x    438B |     387.1 0.97x    470B
CleanupForward           AOT F   |      19.0 1.00x     32B |      18.8 0.99x     32B |      17.7 0.93x     32B |      18.9 0.99x     32B
CleanupForward           AOT T   |     609.4 1.00x    363B |     640.4 1.05x    506B |     601.5 0.99x    426B |     519.6 0.85x    452B
Instrumented             JIT F   |      44.3 1.00x      0B |      43.4 0.98x      0B |      46.5 1.05x      0B |      42.6 0.96x      0B
Instrumented             JIT T   |     396.7 1.00x    335B |     356.0 0.90x    376B |     457.5 1.15x    400B |     289.3 0.73x    320B
Instrumented             AOT F   |      55.6 1.00x      0B |      50.8 0.91x      0B |      55.1 0.99x      0B |      46.8 0.84x      0B
Instrumented             AOT T   |     675.4 1.00x    331B |     558.3 0.83x    366B |     688.1 1.02x    393B |     450.4 0.67x    312B
InstrumentedAsyncLocal   JIT F   |      44.8 1.00x      0B |      44.1 0.98x      0B |      47.1 1.05x      0B |      43.2 0.96x      0B
InstrumentedAsyncLocal   JIT T   |     407.0 1.00x    335B |     360.9 0.89x    376B |     587.2 1.44x    396B |     292.0 0.72x    320B
InstrumentedAsyncLocal   AOT F   |      57.2 1.00x      0B |      52.6 0.92x      0B |      55.8 0.97x      0B |      48.7 0.85x      0B
InstrumentedAsyncLocal   AOT T   |     680.1 1.00x    332B |     567.4 0.83x    366B |     707.3 1.04x    395B |     451.4 0.66x    312B
WriteForward             JIT F   |    3844.4 1.00x     72B |    5829.3 1.52x     72B |    3059.2 0.80x     72B |    2318.0 0.60x     72B
WriteForward             JIT T   |  211079.6 1.00x 112120B |  214544.1 1.02x 192120B |  243148.2 1.15x 112200B |  147723.9 0.70x  64208B
WriteForward             AOT F   |    5699.9 1.00x     72B |    5955.2 1.04x     72B |    5574.2 0.98x     72B |    2495.7 0.44x     72B
WriteForward             AOT T   |  218810.4 1.00x 112120B |  261680.7 1.20x 184120B |  237187.5 1.08x 112192B |  123674.7 0.57x  64192B
SendForward              JIT F   |      12.2 1.00x      0B |      13.0 1.06x      0B |      13.6 1.11x      0B |      10.9 0.89x      0B
SendForward              JIT T   |     368.1 1.00x    334B |     338.1 0.92x    351B |     393.1 1.07x    405B |     255.2 0.69x    296B
SendForward              AOT F   |      22.9 1.00x      0B |      16.4 0.72x      0B |      20.8 0.91x      0B |      12.3 0.54x      0B
SendForward              AOT T   |     626.3 1.00x    331B |     510.2 0.81x    342B |     634.8 1.01x    394B |     357.8 0.57x    288B
Chain1                   JIT F   |      16.7 1.00x      0B |      15.1 0.90x      0B |      19.5 1.17x      0B |      14.0 0.84x      0B
Chain1                   JIT T   |     435.2 1.00x    455B |     342.5 0.79x    415B |     462.1 1.06x    522B |     272.7 0.63x    352B
Chain1                   AOT F   |      27.3 1.00x      0B |      19.1 0.70x      0B |      25.5 0.94x      0B |      16.9 0.62x      0B
Chain1                   AOT T   |     824.2 1.00x    457B |     524.2 0.64x    406B |     837.9 1.02x    509B |     419.7 0.51x    344B
Chain5                   JIT F   |      33.3 1.00x      0B |      23.8 0.72x      0B |      35.4 1.06x      0B |      22.2 0.67x      0B
Chain5                   JIT T   |     543.2 1.00x    810B |     398.5 0.73x    640B |     586.9 1.08x    875B |     335.3 0.62x    576B
Chain5                   AOT F   |      53.5 1.00x      0B |      27.8 0.52x      0B |      51.7 0.97x      0B |      24.0 0.45x      0B
Chain5                   AOT T   |    1714.9 1.00x    928B |     728.5 0.42x    630B |    1790.9 1.04x    985B |     608.6 0.35x    568B
Chain10                  JIT F   |      65.4 1.00x    288B |      39.2 0.60x    144B |      65.4 1.00x    288B |      36.1 0.55x     72B
Chain10                  JIT T   |     809.9 1.00x   1469B |     510.3 0.63x    920B |     823.5 1.02x   1525B |     425.6 0.53x    856B
Chain10                  AOT F   |     164.9 1.00x    288B |      44.4 0.27x    144B |     171.3 1.04x    288B |      38.5 0.23x     72B
Chain10                  AOT T   |    2742.5 1.00x   1520B |    1038.6 0.38x    911B |    2842.6 1.04x   1577B |     860.8 0.31x    848B
CanceledChain5           JIT F   |    8989.1 1.00x   6112B |    3954.5 0.44x   1872B |    9060.4 1.01x   6112B |    2675.2 0.30x    768B
CanceledChain5           JIT T   |   14475.6 1.00x   6461B |    4261.3 0.29x   2384B |   15916.0 1.10x   6553B |    3269.8 0.23x   1296B
CanceledChain5           AOT F   |    5108.1 1.00x   4736B |    2303.8 0.45x    792B |    5495.9 1.08x   4736B |    1479.2 0.29x    248B
CanceledChain5           AOT T   |   11194.3 1.00x   5192B |    4443.8 0.40x   1296B |   11882.1 1.06x   5256B |    2653.9 0.24x    768B
```

### RuntimeAsyncAdoptionBenchmark, JIT and NativeAOT (AotHarness)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.85 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                 | Job                 | Runtime        | Suspend | Combination | Mean          | Error         | StdDev         | Median        | Min           | Max           | P90           | Gen0    | Gen1   | Allocated |
|----------------------- |-------------------- |--------------- |-------- |------------ |--------------:|--------------:|---------------:|--------------:|--------------:|--------------:|--------------:|--------:|-------:|----------:|
| **StreamForward**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **False**   | **OffToOff**    |   **4,594.96 ns** |     **52.447 ns** |      **76.876 ns** |   **4,600.66 ns** |   **4,424.47 ns** |   **4,737.60 ns** |   **4,682.62 ns** |  **0.0153** |      **-** |     **168 B** |
| StreamAwait            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |   9,219.46 ns |    171.136 ns |     250.849 ns |   9,120.24 ns |   8,934.49 ns |   9,823.38 ns |   9,545.29 ns |  0.0153 |      - |     168 B |
| ResultChain            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |     121.09 ns |      0.793 ns |       1.138 ns |     121.25 ns |     118.82 ns |     123.27 ns |     122.44 ns |       - |      - |         - |
| CleanupAwait           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |      17.95 ns |      0.211 ns |       0.309 ns |      17.98 ns |      17.33 ns |      18.64 ns |      18.28 ns |  0.0038 |      - |      32 B |
| CleanupForward         | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |      11.46 ns |      0.217 ns |       0.304 ns |      11.43 ns |      11.03 ns |      12.30 ns |      11.83 ns |  0.0038 |      - |      32 B |
| Instrumented           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |      44.29 ns |      0.117 ns |       0.160 ns |      44.28 ns |      44.01 ns |      44.70 ns |      44.46 ns |       - |      - |         - |
| InstrumentedAsyncLocal | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |      44.84 ns |      0.159 ns |       0.229 ns |      44.85 ns |      44.50 ns |      45.44 ns |      45.10 ns |       - |      - |         - |
| WriteForward           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |   3,844.37 ns |     18.951 ns |      27.778 ns |   3,840.59 ns |   3,771.80 ns |   3,888.50 ns |   3,875.98 ns |  0.0076 |      - |      72 B |
| SendForward            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |      12.25 ns |      0.098 ns |       0.144 ns |      12.30 ns |      11.95 ns |      12.48 ns |      12.41 ns |       - |      - |         - |
| Chain1                 | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |      16.71 ns |      0.133 ns |       0.190 ns |      16.70 ns |      16.32 ns |      17.06 ns |      16.96 ns |       - |      - |         - |
| Chain5                 | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |      33.30 ns |      0.179 ns |       0.267 ns |      33.26 ns |      32.74 ns |      33.92 ns |      33.60 ns |       - |      - |         - |
| Chain10                | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |      65.44 ns |      1.005 ns |       1.473 ns |      65.45 ns |      63.05 ns |      67.59 ns |      67.27 ns |  0.0343 |      - |     288 B |
| CanceledChain5         | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOff    |   8,989.12 ns |     51.896 ns |      77.675 ns |   8,990.21 ns |   8,826.52 ns |   9,138.49 ns |   9,075.88 ns |  0.7172 |      - |    6112 B |
| StreamForward          | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |   7,886.36 ns |     54.958 ns |      77.044 ns |   7,882.69 ns |   7,767.21 ns |   8,121.69 ns |   7,966.23 ns |  0.0153 |      - |     168 B |
| StreamAwait            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |  19,256.79 ns |    144.204 ns |     215.838 ns |  19,256.15 ns |  18,810.51 ns |  19,644.89 ns |  19,527.50 ns |       - |      - |     168 B |
| ResultChain            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |     134.17 ns |      2.875 ns |       4.124 ns |     134.60 ns |     129.37 ns |     139.19 ns |     138.68 ns |       - |      - |         - |
| CleanupAwait           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |      28.50 ns |      0.199 ns |       0.292 ns |      28.48 ns |      27.90 ns |      29.10 ns |      28.82 ns |  0.0038 |      - |      32 B |
| CleanupForward         | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |      19.00 ns |      0.203 ns |       0.298 ns |      19.05 ns |      18.44 ns |      19.58 ns |      19.39 ns |  0.0038 |      - |      32 B |
| Instrumented           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |      55.56 ns |      0.142 ns |       0.212 ns |      55.53 ns |      55.11 ns |      56.00 ns |      55.87 ns |       - |      - |         - |
| InstrumentedAsyncLocal | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |      57.24 ns |      0.208 ns |       0.299 ns |      57.19 ns |      56.83 ns |      57.88 ns |      57.69 ns |       - |      - |         - |
| WriteForward           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |   5,699.85 ns |     52.281 ns |      78.252 ns |   5,666.34 ns |   5,601.13 ns |   5,934.25 ns |   5,829.42 ns |  0.0076 |      - |      72 B |
| SendForward            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |      22.89 ns |      0.150 ns |       0.225 ns |      22.89 ns |      22.48 ns |      23.41 ns |      23.16 ns |       - |      - |         - |
| Chain1                 | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |      27.26 ns |      0.132 ns |       0.186 ns |      27.29 ns |      26.71 ns |      27.57 ns |      27.43 ns |       - |      - |         - |
| Chain5                 | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |      53.51 ns |      0.249 ns |       0.373 ns |      53.41 ns |      52.97 ns |      54.39 ns |      54.05 ns |       - |      - |         - |
| Chain10                | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |     164.95 ns |      0.491 ns |       0.688 ns |     165.04 ns |     163.53 ns |     166.76 ns |     165.58 ns |  0.0343 |      - |     288 B |
| CanceledChain5         | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOff    |   5,108.11 ns |     34.742 ns |      49.826 ns |   5,108.23 ns |   5,013.46 ns |   5,239.98 ns |   5,158.80 ns |  0.5646 |      - |    4736 B |
| **StreamForward**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **False**   | **OffToOn**     |   **6,785.03 ns** |     **40.985 ns** |      **61.345 ns** |   **6,777.99 ns** |   **6,670.49 ns** |   **6,929.10 ns** |   **6,858.85 ns** |  **0.0153** |      **-** |     **168 B** |
| StreamAwait            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |   9,484.89 ns |    108.500 ns |     155.607 ns |   9,523.37 ns |   9,249.82 ns |   9,678.31 ns |   9,657.31 ns |  0.0153 |      - |     168 B |
| ResultChain            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |      47.87 ns |      0.431 ns |       0.645 ns |      47.95 ns |      46.95 ns |      49.21 ns |      48.70 ns |       - |      - |         - |
| CleanupAwait           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |      14.94 ns |      0.118 ns |       0.169 ns |      14.90 ns |      14.68 ns |      15.42 ns |      15.17 ns |  0.0038 |      - |      32 B |
| CleanupForward         | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |      12.84 ns |      0.133 ns |       0.186 ns |      12.88 ns |      12.53 ns |      13.25 ns |      13.04 ns |  0.0038 |      - |      32 B |
| Instrumented           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |      43.35 ns |      0.097 ns |       0.142 ns |      43.35 ns |      43.11 ns |      43.65 ns |      43.54 ns |       - |      - |         - |
| InstrumentedAsyncLocal | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |      44.11 ns |      0.099 ns |       0.146 ns |      44.09 ns |      43.91 ns |      44.54 ns |      44.25 ns |       - |      - |         - |
| WriteForward           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |   5,829.34 ns |    137.673 ns |     197.447 ns |   5,955.02 ns |   5,561.65 ns |   6,077.43 ns |   6,062.06 ns |  0.0076 |      - |      72 B |
| SendForward            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |      13.04 ns |      0.069 ns |       0.101 ns |      13.05 ns |      12.80 ns |      13.21 ns |      13.15 ns |       - |      - |         - |
| Chain1                 | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |      15.10 ns |      0.114 ns |       0.171 ns |      15.08 ns |      14.83 ns |      15.51 ns |      15.28 ns |       - |      - |         - |
| Chain5                 | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |      23.83 ns |      0.318 ns |       0.456 ns |      23.96 ns |      23.10 ns |      24.60 ns |      24.33 ns |       - |      - |         - |
| Chain10                | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |      39.23 ns |      0.230 ns |       0.344 ns |      39.29 ns |      38.24 ns |      39.77 ns |      39.59 ns |  0.0172 |      - |     144 B |
| CanceledChain5         | MediumRun-.NET 11.0 | .NET 11.0      | False   | OffToOn     |   3,954.49 ns |     36.441 ns |      53.415 ns |   3,958.92 ns |   3,876.53 ns |   4,056.23 ns |   4,021.42 ns |  0.2213 |      - |    1872 B |
| StreamForward          | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |   6,953.92 ns |     25.275 ns |      35.432 ns |   6,949.95 ns |   6,883.23 ns |   7,040.22 ns |   6,993.06 ns |  0.0153 |      - |     168 B |
| StreamAwait            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |   9,465.88 ns |    178.700 ns |     244.606 ns |   9,613.79 ns |   9,152.75 ns |   9,761.45 ns |   9,733.34 ns |  0.0153 |      - |     168 B |
| ResultChain            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |     130.69 ns |      0.346 ns |       0.449 ns |     130.70 ns |     129.91 ns |     131.88 ns |     131.25 ns |       - |      - |         - |
| CleanupAwait           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |      22.05 ns |      0.258 ns |       0.387 ns |      22.01 ns |      21.47 ns |      22.60 ns |      22.52 ns |  0.0038 |      - |      32 B |
| CleanupForward         | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |      18.75 ns |      0.254 ns |       0.372 ns |      18.79 ns |      18.07 ns |      19.34 ns |      19.26 ns |  0.0038 |      - |      32 B |
| Instrumented           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |      50.76 ns |      0.152 ns |       0.217 ns |      50.74 ns |      50.33 ns |      51.32 ns |      51.01 ns |       - |      - |         - |
| InstrumentedAsyncLocal | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |      52.59 ns |      0.129 ns |       0.185 ns |      52.61 ns |      52.16 ns |      52.91 ns |      52.84 ns |       - |      - |         - |
| WriteForward           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |   5,955.23 ns |     43.239 ns |      63.380 ns |   5,955.87 ns |   5,810.77 ns |   6,061.51 ns |   6,028.22 ns |  0.0076 |      - |      72 B |
| SendForward            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |      16.44 ns |      0.105 ns |       0.151 ns |      16.43 ns |      16.22 ns |      16.78 ns |      16.62 ns |       - |      - |         - |
| Chain1                 | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |      19.10 ns |      0.258 ns |       0.379 ns |      19.12 ns |      18.51 ns |      19.90 ns |      19.53 ns |       - |      - |         - |
| Chain5                 | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |      27.82 ns |      0.125 ns |       0.187 ns |      27.79 ns |      27.56 ns |      28.28 ns |      28.08 ns |       - |      - |         - |
| Chain10                | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |      44.39 ns |      0.288 ns |       0.431 ns |      44.33 ns |      43.50 ns |      45.44 ns |      44.88 ns |  0.0172 |      - |     144 B |
| CanceledChain5         | NativeAOT 11.0      | NativeAOT 11.0 | False   | OffToOn     |   2,303.81 ns |     14.228 ns |      21.296 ns |   2,304.13 ns |   2,264.03 ns |   2,351.08 ns |   2,328.79 ns |  0.0916 |      - |     792 B |
| **StreamForward**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **False**   | **OnToOff**     |   **2,988.22 ns** |     **24.103 ns** |      **36.077 ns** |   **2,984.70 ns** |   **2,926.03 ns** |   **3,079.23 ns** |   **3,028.01 ns** |  **0.0191** |      **-** |     **168 B** |
| StreamAwait            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |   7,750.08 ns |    287.902 ns |     403.599 ns |   7,574.36 ns |   7,421.26 ns |   8,830.46 ns |   8,421.16 ns |  0.0153 |      - |     168 B |
| ResultChain            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |     124.82 ns |      4.566 ns |       6.834 ns |     123.35 ns |     117.78 ns |     144.49 ns |     134.47 ns |       - |      - |         - |
| CleanupAwait           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |      19.22 ns |      0.734 ns |       1.099 ns |      18.77 ns |      18.06 ns |      21.95 ns |      20.69 ns |  0.0038 |      - |      32 B |
| CleanupForward         | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |      11.57 ns |      0.114 ns |       0.167 ns |      11.51 ns |      11.29 ns |      12.04 ns |      11.78 ns |  0.0038 |      - |      32 B |
| Instrumented           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |      46.48 ns |      0.172 ns |       0.258 ns |      46.46 ns |      45.99 ns |      47.04 ns |      46.82 ns |       - |      - |         - |
| InstrumentedAsyncLocal | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |      47.14 ns |      0.155 ns |       0.228 ns |      47.08 ns |      46.76 ns |      47.58 ns |      47.46 ns |       - |      - |         - |
| WriteForward           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |   3,059.18 ns |     33.182 ns |      48.638 ns |   3,055.29 ns |   2,976.45 ns |   3,156.18 ns |   3,126.35 ns |  0.0076 |      - |      72 B |
| SendForward            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |      13.58 ns |      0.172 ns |       0.230 ns |      13.52 ns |      13.12 ns |      14.15 ns |      13.91 ns |       - |      - |         - |
| Chain1                 | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |      19.49 ns |      0.300 ns |       0.420 ns |      19.45 ns |      18.74 ns |      20.32 ns |      20.07 ns |       - |      - |         - |
| Chain5                 | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |      35.39 ns |      0.352 ns |       0.515 ns |      35.33 ns |      34.63 ns |      36.53 ns |      36.00 ns |       - |      - |         - |
| Chain10                | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |      65.40 ns |      0.720 ns |       1.055 ns |      65.26 ns |      63.23 ns |      68.52 ns |      66.31 ns |  0.0343 |      - |     288 B |
| CanceledChain5         | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOff     |   9,060.40 ns |     54.957 ns |      80.555 ns |   9,066.66 ns |   8,909.15 ns |   9,213.53 ns |   9,150.39 ns |  0.7172 |      - |    6112 B |
| StreamForward          | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |   7,070.79 ns |     41.342 ns |      59.292 ns |   7,067.62 ns |   6,983.16 ns |   7,221.27 ns |   7,137.87 ns |  0.0153 |      - |     168 B |
| StreamAwait            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |  17,876.52 ns |    324.924 ns |     465.996 ns |  17,981.19 ns |  17,153.57 ns |  18,897.21 ns |  18,495.03 ns |       - |      - |     168 B |
| ResultChain            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |     122.17 ns |      1.217 ns |       1.821 ns |     121.47 ns |     119.94 ns |     127.12 ns |     124.55 ns |       - |      - |         - |
| CleanupAwait           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |      27.10 ns |      0.249 ns |       0.358 ns |      27.09 ns |      26.34 ns |      27.73 ns |      27.56 ns |  0.0038 |      - |      32 B |
| CleanupForward         | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |      17.71 ns |      0.156 ns |       0.228 ns |      17.70 ns |      17.26 ns |      18.16 ns |      17.99 ns |  0.0038 |      - |      32 B |
| Instrumented           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |      55.14 ns |      1.385 ns |       1.987 ns |      54.33 ns |      53.64 ns |      61.56 ns |      58.04 ns |       - |      - |         - |
| InstrumentedAsyncLocal | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |      55.77 ns |      0.138 ns |       0.202 ns |      55.75 ns |      55.37 ns |      56.12 ns |      56.00 ns |       - |      - |         - |
| WriteForward           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |   5,574.19 ns |     40.108 ns |      58.790 ns |   5,564.93 ns |   5,450.63 ns |   5,699.02 ns |   5,645.11 ns |  0.0076 |      - |      72 B |
| SendForward            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |      20.83 ns |      0.145 ns |       0.212 ns |      20.84 ns |      20.45 ns |      21.32 ns |      21.11 ns |       - |      - |         - |
| Chain1                 | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |      25.52 ns |      0.127 ns |       0.182 ns |      25.50 ns |      25.14 ns |      25.89 ns |      25.76 ns |       - |      - |         - |
| Chain5                 | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |      51.74 ns |      0.179 ns |       0.262 ns |      51.77 ns |      51.25 ns |      52.24 ns |      52.06 ns |       - |      - |         - |
| Chain10                | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |     171.27 ns |      3.541 ns |       5.300 ns |     172.47 ns |     160.18 ns |     179.44 ns |     177.98 ns |  0.0343 |      - |     288 B |
| CanceledChain5         | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOff     |   5,495.91 ns |    209.046 ns |     306.416 ns |   5,348.42 ns |   5,256.62 ns |   6,285.87 ns |   6,044.34 ns |  0.5646 |      - |    4736 B |
| **StreamForward**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **False**   | **OnToOn**      |   **2,314.44 ns** |     **20.108 ns** |      **30.097 ns** |   **2,310.99 ns** |   **2,263.84 ns** |   **2,385.08 ns** |   **2,348.47 ns** |  **0.0191** |      **-** |     **168 B** |
| StreamAwait            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |   4,635.90 ns |     35.514 ns |      53.155 ns |   4,632.52 ns |   4,544.16 ns |   4,760.89 ns |   4,701.67 ns |  0.0153 |      - |     168 B |
| ResultChain            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |      43.68 ns |      0.239 ns |       0.358 ns |      43.62 ns |      43.15 ns |      44.47 ns |      44.13 ns |       - |      - |         - |
| CleanupAwait           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |      13.21 ns |      0.081 ns |       0.119 ns |      13.20 ns |      12.90 ns |      13.46 ns |      13.36 ns |  0.0038 |      - |      32 B |
| CleanupForward         | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |      13.72 ns |      0.100 ns |       0.143 ns |      13.75 ns |      13.45 ns |      13.98 ns |      13.92 ns |  0.0038 |      - |      32 B |
| Instrumented           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |      42.57 ns |      0.083 ns |       0.121 ns |      42.60 ns |      42.23 ns |      42.78 ns |      42.72 ns |       - |      - |         - |
| InstrumentedAsyncLocal | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |      43.17 ns |      0.105 ns |       0.154 ns |      43.14 ns |      42.84 ns |      43.59 ns |      43.36 ns |       - |      - |         - |
| WriteForward           | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |   2,317.99 ns |     86.843 ns |     129.982 ns |   2,322.06 ns |   2,155.54 ns |   2,493.16 ns |   2,457.90 ns |  0.0076 |      - |      72 B |
| SendForward            | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |      10.89 ns |      0.067 ns |       0.100 ns |      10.88 ns |      10.73 ns |      11.13 ns |      11.01 ns |       - |      - |         - |
| Chain1                 | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |      13.98 ns |      0.085 ns |       0.127 ns |      13.98 ns |      13.78 ns |      14.20 ns |      14.15 ns |       - |      - |         - |
| Chain5                 | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |      22.21 ns |      0.225 ns |       0.323 ns |      22.24 ns |      21.70 ns |      22.78 ns |      22.61 ns |       - |      - |         - |
| Chain10                | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |      36.15 ns |      0.277 ns |       0.405 ns |      36.28 ns |      35.45 ns |      36.85 ns |      36.64 ns |  0.0086 |      - |      72 B |
| CanceledChain5         | MediumRun-.NET 11.0 | .NET 11.0      | False   | OnToOn      |   2,675.21 ns |     20.961 ns |      31.374 ns |   2,674.48 ns |   2,615.75 ns |   2,734.32 ns |   2,717.07 ns |  0.0916 |      - |     768 B |
| StreamForward          | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |   2,770.04 ns |     18.013 ns |      26.403 ns |   2,768.37 ns |   2,703.75 ns |   2,828.54 ns |   2,801.16 ns |  0.0191 |      - |     168 B |
| StreamAwait            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |   5,010.13 ns |     70.237 ns |     105.128 ns |   4,989.25 ns |   4,823.92 ns |   5,222.39 ns |   5,140.41 ns |  0.0153 |      - |     168 B |
| ResultChain            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |     120.86 ns |      0.569 ns |       0.817 ns |     120.96 ns |     119.16 ns |     122.32 ns |     121.74 ns |       - |      - |         - |
| CleanupAwait           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |      17.55 ns |      0.136 ns |       0.204 ns |      17.58 ns |      17.16 ns |      17.99 ns |      17.77 ns |  0.0038 |      - |      32 B |
| CleanupForward         | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |      18.87 ns |      1.495 ns |       2.238 ns |      18.96 ns |      16.29 ns |      21.43 ns |      21.19 ns |  0.0038 |      - |      32 B |
| Instrumented           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |      46.79 ns |      0.080 ns |       0.114 ns |      46.80 ns |      46.52 ns |      47.01 ns |      46.93 ns |       - |      - |         - |
| InstrumentedAsyncLocal | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |      48.73 ns |      0.114 ns |       0.159 ns |      48.75 ns |      48.42 ns |      48.97 ns |      48.94 ns |       - |      - |         - |
| WriteForward           | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |   2,495.68 ns |     18.725 ns |      28.027 ns |   2,492.57 ns |   2,440.91 ns |   2,557.84 ns |   2,527.47 ns |  0.0076 |      - |      72 B |
| SendForward            | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |      12.35 ns |      0.130 ns |       0.186 ns |      12.32 ns |      12.07 ns |      12.72 ns |      12.58 ns |       - |      - |         - |
| Chain1                 | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |      16.93 ns |      1.422 ns |       2.128 ns |      16.88 ns |      14.67 ns |      19.59 ns |      19.17 ns |       - |      - |         - |
| Chain5                 | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |      23.98 ns |      0.288 ns |       0.403 ns |      23.97 ns |      23.31 ns |      24.62 ns |      24.53 ns |       - |      - |         - |
| Chain10                | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |      38.45 ns |      0.383 ns |       0.561 ns |      38.49 ns |      37.26 ns |      39.34 ns |      39.13 ns |  0.0086 |      - |      72 B |
| CanceledChain5         | NativeAOT 11.0      | NativeAOT 11.0 | False   | OnToOn      |   1,479.25 ns |      5.236 ns |       7.837 ns |   1,480.87 ns |   1,465.14 ns |   1,493.48 ns |   1,488.82 ns |  0.0286 |      - |     248 B |
| **StreamForward**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **True**    | **OffToOff**    | **215,311.28 ns** |  **3,494.927 ns** |   **5,122.818 ns** | **216,778.08 ns** | **198,162.84 ns** | **222,329.69 ns** | **219,548.09 ns** | **13.1836** |      **-** |  **112232 B** |
| StreamAwait            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    | 295,230.43 ns |  4,203.990 ns |   6,029.237 ns | 293,911.23 ns | 286,153.76 ns | 309,243.90 ns | 304,206.24 ns | 30.2734 |      - |  253846 B |
| ResultChain            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |     691.00 ns |     17.666 ns |      26.442 ns |     690.37 ns |     652.78 ns |     736.62 ns |     728.42 ns |  0.1125 |      - |     942 B |
| CleanupAwait           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |     377.75 ns |      8.662 ns |      12.142 ns |     373.84 ns |     360.53 ns |     407.77 ns |     398.59 ns |  0.0496 |      - |     414 B |
| CleanupForward         | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |     399.96 ns |      9.392 ns |      13.766 ns |     395.56 ns |     381.73 ns |     442.80 ns |     416.49 ns |  0.0439 |      - |     364 B |
| Instrumented           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |     396.66 ns |      3.027 ns |       4.143 ns |     394.84 ns |     390.35 ns |     408.09 ns |     401.61 ns |  0.0401 |      - |     335 B |
| InstrumentedAsyncLocal | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |     407.04 ns |      9.175 ns |      13.448 ns |     405.51 ns |     384.90 ns |     430.94 ns |     424.40 ns |  0.0401 |      - |     335 B |
| WriteForward           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    | 211,079.61 ns |  3,678.271 ns |   5,156.422 ns | 211,248.49 ns | 197,657.81 ns | 223,576.32 ns | 217,918.01 ns | 13.1836 |      - |  112120 B |
| SendForward            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |     368.14 ns |      4.444 ns |       6.514 ns |     368.01 ns |     354.83 ns |     383.36 ns |     375.76 ns |  0.0401 |      - |     334 B |
| Chain1                 | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |     435.22 ns |     13.218 ns |      19.784 ns |     433.97 ns |     410.35 ns |     490.02 ns |     460.34 ns |  0.0544 |      - |     455 B |
| Chain5                 | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |     543.23 ns |      7.188 ns |      10.309 ns |     542.88 ns |     525.26 ns |     569.50 ns |     556.80 ns |  0.0973 |      - |     810 B |
| Chain10                | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |     809.93 ns |     46.928 ns |      67.303 ns |     791.85 ns |     763.16 ns |   1,017.46 ns |     855.58 ns |  0.1755 |      - |    1469 B |
| CanceledChain5         | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOff    |  14,475.65 ns |    316.957 ns |     464.592 ns |  14,346.37 ns |  13,880.54 ns |  15,849.65 ns |  15,140.57 ns |  0.7782 | 0.0153 |    6461 B |
| StreamForward          | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    | 239,771.93 ns |  3,977.451 ns |   5,704.342 ns | 241,427.09 ns | 226,701.54 ns | 249,768.92 ns | 244,865.75 ns | 13.4277 |      - |  112232 B |
| StreamAwait            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    | 406,277.86 ns |  5,102.121 ns |   7,478.624 ns | 404,345.46 ns | 394,024.71 ns | 420,182.57 ns | 416,339.57 ns | 29.7852 |      - |  251536 B |
| ResultChain            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |   1,764.97 ns |     14.012 ns |      20.538 ns |   1,763.05 ns |   1,722.83 ns |   1,807.80 ns |   1,791.44 ns |  0.1297 |      - |    1090 B |
| CleanupAwait           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |     670.21 ns |      4.898 ns |       7.025 ns |     669.27 ns |     658.04 ns |     682.20 ns |     679.72 ns |  0.0486 |      - |     410 B |
| CleanupForward         | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |     609.38 ns |      4.399 ns |       6.447 ns |     608.01 ns |     600.65 ns |     625.36 ns |     617.87 ns |  0.0434 |      - |     363 B |
| Instrumented           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |     675.40 ns |      5.055 ns |       7.250 ns |     675.76 ns |     657.54 ns |     692.25 ns |     682.86 ns |  0.0391 |      - |     331 B |
| InstrumentedAsyncLocal | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |     680.12 ns |     12.079 ns |      17.323 ns |     671.51 ns |     663.97 ns |     720.21 ns |     706.83 ns |  0.0391 |      - |     332 B |
| WriteForward           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    | 218,810.42 ns |  3,433.713 ns |   5,139.421 ns | 219,581.13 ns | 203,273.32 ns | 225,942.31 ns | 224,060.80 ns | 13.4277 |      - |  112120 B |
| SendForward            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |     626.26 ns |      5.464 ns |       7.660 ns |     625.57 ns |     610.34 ns |     640.32 ns |     634.32 ns |  0.0396 |      - |     331 B |
| Chain1                 | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |     824.24 ns |      8.349 ns |      12.497 ns |     821.77 ns |     797.61 ns |     849.23 ns |     843.49 ns |  0.0544 |      - |     457 B |
| Chain5                 | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |   1,714.92 ns |     15.658 ns |      21.951 ns |   1,713.75 ns |   1,676.07 ns |   1,765.48 ns |   1,740.83 ns |  0.1106 |      - |     928 B |
| Chain10                | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |   2,742.48 ns |     53.304 ns |      71.159 ns |   2,732.66 ns |   2,594.08 ns |   2,850.70 ns |   2,833.44 ns |  0.1793 |      - |    1520 B |
| CanceledChain5         | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOff    |  11,194.31 ns |     67.192 ns |     100.570 ns |  11,199.58 ns |  11,009.49 ns |  11,395.45 ns |  11,332.67 ns |  0.6104 |      - |    5192 B |
| **StreamForward**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **True**    | **OffToOn**     | **222,165.19 ns** |  **2,050.490 ns** |   **3,005.582 ns** | **221,354.30 ns** | **217,497.95 ns** | **230,264.55 ns** | **225,735.52 ns** | **21.9727** |      **-** |  **184232 B** |
| StreamAwait            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     | 235,858.75 ns |  2,575.260 ns |   3,854.528 ns | 236,873.49 ns | 228,630.03 ns | 242,317.09 ns | 240,514.51 ns | 28.8086 |      - |  240232 B |
| ResultChain            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |     747.16 ns |     11.593 ns |      16.993 ns |     747.24 ns |     714.19 ns |     787.69 ns |     769.39 ns |  0.1907 |      - |    1598 B |
| CleanupAwait           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |     319.68 ns |      2.298 ns |       3.295 ns |     319.65 ns |     314.81 ns |     328.43 ns |     322.84 ns |  0.0486 |      - |     408 B |
| CleanupForward         | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |     410.54 ns |     11.955 ns |      17.893 ns |     406.20 ns |     388.03 ns |     455.19 ns |     431.38 ns |  0.0629 |      - |     526 B |
| Instrumented           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |     355.96 ns |      4.150 ns |       6.082 ns |     355.29 ns |     347.29 ns |     368.19 ns |     364.11 ns |  0.0448 |      - |     376 B |
| InstrumentedAsyncLocal | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |     360.94 ns |     20.203 ns |      30.238 ns |     351.48 ns |     332.76 ns |     434.54 ns |     423.13 ns |  0.0448 |      - |     376 B |
| WriteForward           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     | 214,544.11 ns |  4,254.189 ns |   6,235.735 ns | 213,092.82 ns | 206,737.40 ns | 235,761.87 ns | 222,267.95 ns | 22.9492 |      - |  192120 B |
| SendForward            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |     338.06 ns |      6.505 ns |       9.736 ns |     339.83 ns |     321.31 ns |     354.93 ns |     349.74 ns |  0.0420 |      - |     351 B |
| Chain1                 | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |     342.50 ns |     12.028 ns |      18.003 ns |     334.59 ns |     322.91 ns |     387.09 ns |     368.92 ns |  0.0496 |      - |     415 B |
| Chain5                 | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |     398.52 ns |      3.724 ns |       5.574 ns |     398.77 ns |     389.20 ns |     408.38 ns |     405.87 ns |  0.0763 |      - |     640 B |
| Chain10                | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |     510.29 ns |      4.293 ns |       6.292 ns |     509.73 ns |     502.30 ns |     528.45 ns |     518.83 ns |  0.1106 |      - |     920 B |
| CanceledChain5         | MediumRun-.NET 11.0 | .NET 11.0      | True    | OffToOn     |   4,261.27 ns |     56.988 ns |      81.730 ns |   4,284.47 ns |   4,139.84 ns |   4,360.53 ns |   4,347.15 ns |  0.2861 |      - |    2384 B |
| StreamForward          | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     | 269,341.45 ns |  2,990.384 ns |   4,288.720 ns | 270,321.78 ns | 260,412.82 ns | 278,141.41 ns | 273,803.28 ns | 20.9961 |      - |  176232 B |
| StreamAwait            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     | 313,722.72 ns |  2,402.800 ns |   3,446.024 ns | 314,228.74 ns | 302,242.75 ns | 318,117.72 ns | 316,936.81 ns | 27.5879 |      - |  232232 B |
| ResultChain            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |   1,670.35 ns |     18.845 ns |      25.796 ns |   1,665.07 ns |   1,630.81 ns |   1,741.32 ns |   1,708.93 ns |  0.1831 |      - |    1534 B |
| CleanupAwait           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |     517.63 ns |      3.315 ns |       4.860 ns |     518.31 ns |     506.21 ns |     527.54 ns |     522.89 ns |  0.0496 |      - |     414 B |
| CleanupForward         | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |     640.43 ns |      6.404 ns |       9.184 ns |     640.35 ns |     622.79 ns |     661.86 ns |     651.64 ns |  0.0606 |      - |     506 B |
| Instrumented           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |     558.27 ns |      1.626 ns |       2.384 ns |     558.64 ns |     552.28 ns |     561.47 ns |     561.03 ns |  0.0439 |      - |     366 B |
| InstrumentedAsyncLocal | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |     567.44 ns |      3.279 ns |       4.597 ns |     567.41 ns |     557.09 ns |     572.96 ns |     572.26 ns |  0.0439 |      - |     366 B |
| WriteForward           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     | 261,680.70 ns |  1,448.449 ns |   2,123.118 ns | 261,690.01 ns | 257,199.98 ns | 266,812.94 ns | 263,748.26 ns | 21.9727 |      - |  184120 B |
| SendForward            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |     510.19 ns |      4.749 ns |       6.961 ns |     510.16 ns |     499.93 ns |     521.79 ns |     519.47 ns |  0.0405 |      - |     342 B |
| Chain1                 | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |     524.22 ns |      6.232 ns |       9.327 ns |     524.22 ns |     507.94 ns |     541.14 ns |     536.59 ns |  0.0486 |      - |     406 B |
| Chain5                 | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |     728.54 ns |      4.878 ns |       7.150 ns |     727.01 ns |     718.75 ns |     743.78 ns |     736.79 ns |  0.0753 |      - |     630 B |
| Chain10                | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |   1,038.61 ns |      7.309 ns |      10.940 ns |   1,038.45 ns |   1,018.09 ns |   1,062.53 ns |   1,052.61 ns |  0.1087 |      - |     911 B |
| CanceledChain5         | NativeAOT 11.0      | NativeAOT 11.0 | True    | OffToOn     |   4,443.84 ns |     18.718 ns |      26.240 ns |   4,449.54 ns |   4,389.64 ns |   4,489.67 ns |   4,476.14 ns |  0.1526 |      - |    1296 B |
| **StreamForward**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **True**    | **OnToOff**     | **259,700.49 ns** |  **7,847.767 ns** |  **11,746.169 ns** | **257,927.69 ns** | **245,636.62 ns** | **281,819.24 ns** | **278,147.10 ns** | **13.1836** |      **-** |  **112344 B** |
| StreamAwait            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     | 414,405.23 ns | 67,311.164 ns | 100,748.190 ns | 359,691.06 ns | 326,127.83 ns | 570,749.90 ns | 562,928.00 ns | 29.2969 |      - |  249772 B |
| ResultChain            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |     768.20 ns |     30.682 ns |      45.923 ns |     750.74 ns |     703.29 ns |     873.30 ns |     830.78 ns |  0.1240 |      - |    1033 B |
| CleanupAwait           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |     430.15 ns |     16.485 ns |      24.163 ns |     421.70 ns |     381.28 ns |     480.18 ns |     464.26 ns |  0.0582 |      - |     484 B |
| CleanupForward         | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |     392.92 ns |      8.247 ns |      12.344 ns |     391.99 ns |     373.06 ns |     417.99 ns |     410.22 ns |  0.0525 |      - |     438 B |
| Instrumented           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |     457.48 ns |     21.650 ns |      31.050 ns |     455.07 ns |     416.44 ns |     557.91 ns |     487.46 ns |  0.0477 |      - |     400 B |
| InstrumentedAsyncLocal | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |     587.22 ns |    107.657 ns |     157.802 ns |     723.86 ns |     410.23 ns |     743.26 ns |     740.00 ns |  0.0477 |      - |     396 B |
| WriteForward           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     | 243,148.25 ns |  3,931.680 ns |   5,638.698 ns | 242,325.76 ns | 233,427.29 ns | 256,640.43 ns | 251,917.87 ns | 13.1836 |      - |  112200 B |
| SendForward            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |     393.10 ns |      4.209 ns |       6.299 ns |     392.81 ns |     382.49 ns |     405.30 ns |     401.00 ns |  0.0486 |      - |     405 B |
| Chain1                 | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |     462.06 ns |      7.052 ns |       9.886 ns |     461.97 ns |     440.92 ns |     483.69 ns |     474.31 ns |  0.0620 |      - |     522 B |
| Chain5                 | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |     586.86 ns |     11.784 ns |      17.272 ns |     584.88 ns |     564.35 ns |     640.85 ns |     606.26 ns |  0.1049 |      - |     875 B |
| Chain10                | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |     823.48 ns |     11.309 ns |      15.480 ns |     827.13 ns |     794.50 ns |     861.55 ns |     838.17 ns |  0.1831 |      - |    1525 B |
| CanceledChain5         | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOff     |  15,915.96 ns |    222.372 ns |     325.950 ns |  15,993.55 ns |  15,418.01 ns |  16,423.19 ns |  16,290.17 ns |  0.7935 | 0.0153 |    6553 B |
| StreamForward          | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     | 252,293.86 ns |  1,501.731 ns |   2,201.217 ns | 252,254.44 ns | 248,855.57 ns | 256,287.28 ns | 255,228.23 ns | 13.4277 |      - |  112312 B |
| StreamAwait            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     | 434,199.67 ns |  3,482.239 ns |   5,104.221 ns | 434,166.70 ns | 424,243.07 ns | 445,002.49 ns | 441,029.41 ns | 30.2734 |      - |  253660 B |
| ResultChain            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |   1,767.76 ns |     13.441 ns |      19.277 ns |   1,763.45 ns |   1,740.66 ns |   1,812.78 ns |   1,794.99 ns |  0.1373 |      - |    1148 B |
| CleanupAwait           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |     653.62 ns |      5.037 ns |       7.061 ns |     652.89 ns |     640.15 ns |     667.52 ns |     663.12 ns |  0.0563 |      - |     472 B |
| CleanupForward         | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |     601.51 ns |      7.803 ns |      11.438 ns |     599.53 ns |     585.29 ns |     636.85 ns |     613.29 ns |  0.0510 |      - |     426 B |
| Instrumented           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |     688.09 ns |      4.461 ns |       6.397 ns |     686.85 ns |     677.94 ns |     702.52 ns |     695.21 ns |  0.0467 |      - |     393 B |
| InstrumentedAsyncLocal | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |     707.27 ns |     12.175 ns |      17.461 ns |     704.10 ns |     685.86 ns |     747.13 ns |     731.77 ns |  0.0467 |      - |     395 B |
| WriteForward           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     | 237,187.46 ns |  2,158.468 ns |   3,163.854 ns | 236,910.38 ns | 231,149.24 ns | 244,639.75 ns | 241,239.27 ns | 13.4277 |      - |  112192 B |
| SendForward            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |     634.82 ns |      5.356 ns |       7.851 ns |     633.72 ns |     621.99 ns |     650.68 ns |     645.74 ns |  0.0472 |      - |     394 B |
| Chain1                 | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |     837.86 ns |      8.496 ns |      12.717 ns |     835.44 ns |     815.08 ns |     868.67 ns |     853.30 ns |  0.0610 |      - |     509 B |
| Chain5                 | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |   1,790.90 ns |     14.735 ns |      21.598 ns |   1,792.05 ns |   1,753.89 ns |   1,827.93 ns |   1,822.77 ns |  0.1183 |      - |     985 B |
| Chain10                | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |   2,842.59 ns |     59.020 ns |      86.510 ns |   2,825.61 ns |   2,703.30 ns |   3,064.76 ns |   2,965.60 ns |  0.1869 |      - |    1577 B |
| CanceledChain5         | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOff     |  11,882.15 ns |     76.521 ns |     107.272 ns |  11,871.92 ns |  11,736.66 ns |  12,206.83 ns |  12,016.23 ns |  0.6256 |      - |    5256 B |
| **StreamForward**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **True**    | **OnToOn**      | **204,638.47 ns** | **22,945.853 ns** |  **34,344.275 ns** | **209,772.08 ns** | **157,334.20 ns** | **242,599.66 ns** | **239,595.18 ns** |  **6.5918** |      **-** |   **56328 B** |
| StreamAwait            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      | 171,284.09 ns |  4,406.869 ns |   6,459.532 ns | 169,758.50 ns | 161,749.66 ns | 187,352.54 ns | 180,321.02 ns | 13.1836 |      - |  112328 B |
| ResultChain            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |     693.96 ns |     14.229 ns |      21.297 ns |     695.71 ns |     651.44 ns |     738.45 ns |     718.38 ns |  0.1831 |      - |    1536 B |
| CleanupAwait           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |     261.20 ns |      5.223 ns |       7.491 ns |     260.47 ns |     250.79 ns |     272.13 ns |     270.60 ns |  0.0420 |      - |     352 B |
| CleanupForward         | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |     387.15 ns |     20.489 ns |      29.384 ns |     395.29 ns |     351.94 ns |     430.57 ns |     423.94 ns |  0.0563 |      - |     470 B |
| Instrumented           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |     289.26 ns |      4.128 ns |       5.787 ns |     289.25 ns |     279.57 ns |     304.28 ns |     296.03 ns |  0.0381 |      - |     320 B |
| InstrumentedAsyncLocal | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |     292.01 ns |      5.902 ns |       8.833 ns |     290.29 ns |     280.16 ns |     308.27 ns |     303.83 ns |  0.0381 |      - |     320 B |
| WriteForward           | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      | 147,723.87 ns |  1,713.452 ns |   2,402.021 ns | 147,428.88 ns | 145,173.34 ns | 155,846.22 ns | 149,826.16 ns |  7.5684 |      - |   64208 B |
| SendForward            | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |     255.25 ns |      3.659 ns |       5.363 ns |     255.88 ns |     243.28 ns |     264.44 ns |     260.73 ns |  0.0353 |      - |     296 B |
| Chain1                 | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |     272.68 ns |      6.270 ns |       8.992 ns |     269.75 ns |     263.18 ns |     302.55 ns |     280.08 ns |  0.0420 |      - |     352 B |
| Chain5                 | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |     335.34 ns |      2.983 ns |       4.373 ns |     336.40 ns |     327.61 ns |     342.70 ns |     339.47 ns |  0.0691 |      - |     576 B |
| Chain10                | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |     425.62 ns |      5.715 ns |       8.378 ns |     423.86 ns |     402.23 ns |     442.41 ns |     437.09 ns |  0.1020 |      - |     856 B |
| CanceledChain5         | MediumRun-.NET 11.0 | .NET 11.0      | True    | OnToOn      |   3,269.75 ns |     36.570 ns |      52.447 ns |   3,280.30 ns |   3,196.60 ns |   3,349.28 ns |   3,335.93 ns |  0.1526 |      - |    1296 B |
| StreamForward          | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      | 123,233.28 ns |    995.753 ns |   1,329.302 ns | 122,818.08 ns | 121,395.04 ns | 126,695.95 ns | 125,229.89 ns |  6.7139 |      - |   56312 B |
| StreamAwait            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      | 167,537.54 ns |  2,053.420 ns |   2,944.954 ns | 167,284.75 ns | 163,087.01 ns | 174,641.64 ns | 172,192.25 ns | 13.4277 |      - |  112312 B |
| ResultChain            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |   1,493.28 ns |     15.507 ns |      23.209 ns |   1,490.58 ns |   1,457.41 ns |   1,548.10 ns |   1,519.72 ns |  0.1755 |      - |    1474 B |
| CleanupAwait           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |     397.59 ns |      3.236 ns |       4.743 ns |     398.91 ns |     387.75 ns |     404.09 ns |     402.25 ns |  0.0429 |      - |     360 B |
| CleanupForward         | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |     519.57 ns |      6.555 ns |       9.608 ns |     518.09 ns |     501.52 ns |     534.25 ns |     531.60 ns |  0.0539 |      - |     452 B |
| Instrumented           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |     450.37 ns |      4.545 ns |       6.803 ns |     451.18 ns |     436.35 ns |     463.10 ns |     458.30 ns |  0.0372 |      - |     312 B |
| InstrumentedAsyncLocal | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |     451.43 ns |      2.227 ns |       3.193 ns |     451.13 ns |     445.15 ns |     458.59 ns |     455.15 ns |  0.0372 |      - |     312 B |
| WriteForward           | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      | 123,674.69 ns |    973.315 ns |   1,426.672 ns | 123,851.48 ns | 120,355.63 ns | 126,135.61 ns | 125,115.62 ns |  7.6904 |      - |   64192 B |
| SendForward            | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |     357.81 ns |      4.875 ns |       7.146 ns |     355.01 ns |     345.73 ns |     371.39 ns |     369.18 ns |  0.0343 |      - |     288 B |
| Chain1                 | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |     419.72 ns |      6.113 ns |       8.767 ns |     420.81 ns |     401.65 ns |     434.89 ns |     429.26 ns |  0.0410 |      - |     344 B |
| Chain5                 | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |     608.60 ns |      3.963 ns |       5.810 ns |     607.50 ns |     597.75 ns |     621.41 ns |     615.72 ns |  0.0677 |      - |     568 B |
| Chain10                | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |     860.75 ns |      4.518 ns |       6.762 ns |     861.28 ns |     844.94 ns |     873.74 ns |     868.88 ns |  0.1011 |      - |     848 B |
| CanceledChain5         | NativeAOT 11.0      | NativeAOT 11.0 | True    | OnToOn      |   2,653.94 ns |     11.774 ns |      17.623 ns |   2,650.50 ns |   2,621.14 ns |   2,687.70 ns |   2,678.56 ns |  0.0916 |      - |     768 B |
