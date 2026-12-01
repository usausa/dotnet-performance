# ASY-01: Async state machine elision

## Forwarding a try/finally wrapper when the inner task has finished (2026-12-01, HX 370)

- Verdict: adopted for synchronous completion. `AsyncWrapperBenchmark` calls a wrapper with cleanup 100 times;
  `ForwardWhenCompleted` runs the cleanup and returns the inner task when `IsCompletedSuccessfully`, otherwise it
  awaits in an async helper. Synchronous completion: 12.0-12.3 ns / 73 B against 1.95-1.96 ns / 1 B (0.16x) on
  net10 and net11; NativeAOT 10.7 against 1.5 ns (0.14x)
- Suspending (`Task.Yield` in the inner task): 1.02-1.08x of `AlwaysAsync` with runtime-async off, 0.94x under
  NativeAOT. With runtime-async on (environment variable `Features=runtime-async=on`) the forward is 1.76x slower
  when suspending (271 against 476 ns, 2.04x the allocation); synchronous completion stays faster (4.0 against
  1.0 ns)
- `Verify()` checks the result and that the cleanup runs once per call in both forms

### AsyncWrapperBenchmark, .NET 10 and .NET 11

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 80.9 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method               | Job                 | Runtime   | Suspend | Mean       | Error      | StdDev     | Median     | Min        | Max        | P90        | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|--------------------- |-------------------- |---------- |-------- |-----------:|-----------:|-----------:|-----------:|-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|----------:|------------:|
| **AlwaysAsync**          | **.NET 10.0**           | **.NET 10.0** | **False**   |  **12.016 ns** |  **0.0648 ns** |  **0.0888 ns** |  **12.032 ns** |  **11.794 ns** |  **12.166 ns** |  **12.111 ns** |  **1.00** |    **0.00** | **0.0087** |   **3,160 B** |      **73 B** |        **1.00** |
| ForwardWhenCompleted | .NET 10.0           | .NET 10.0 | False   |   1.961 ns |  0.0068 ns |  0.0097 ns |   1.960 ns |   1.945 ns |   1.984 ns |   1.972 ns |  0.16 |    0.00 | 0.0001 |   2,294 B |       1 B |        0.01 |
|                      |                     |           |         |            |            |            |            |            |            |            |       |         |        |           |           |             |
| AlwaysAsync          | MediumRun-.NET 11.0 | .NET 11.0 | False   |  12.286 ns |  0.0785 ns |  0.1126 ns |  12.267 ns |  12.171 ns |  12.605 ns |  12.420 ns |  1.00 |    0.00 | 0.0087 |   3,725 B |      73 B |        1.00 |
| ForwardWhenCompleted | MediumRun-.NET 11.0 | .NET 11.0 | False   |   1.950 ns |  0.0088 ns |  0.0129 ns |   1.952 ns |   1.915 ns |   1.968 ns |   1.965 ns |  0.16 |    0.00 | 0.0001 |   2,906 B |       1 B |        0.01 |
|                      |                     |           |         |            |            |            |            |            |            |            |       |         |        |           |           |             |
| **AlwaysAsync**          | **.NET 10.0**           | **.NET 10.0** | **True**    | **669.212 ns** |  **9.4624 ns** | **14.1628 ns** | **667.754 ns** | **641.003 ns** | **700.736 ns** | **689.151 ns** |  **1.00** |    **0.00** | **0.0244** |   **6,955 B** |     **206 B** |        **1.00** |
| ForwardWhenCompleted | .NET 10.0           | .NET 10.0 | True    | 682.004 ns | 11.1980 ns | 16.7607 ns | 682.850 ns | 651.026 ns | 715.137 ns | 701.316 ns |  1.02 |    0.03 | 0.0244 |   8,483 B |     206 B |        1.00 |
|                      |                     |           |         |            |            |            |            |            |            |            |       |         |        |           |           |             |
| AlwaysAsync          | MediumRun-.NET 11.0 | .NET 11.0 | True    | 453.604 ns |  8.7380 ns | 13.0786 ns | 446.681 ns | 443.901 ns | 476.793 ns | 474.800 ns |  1.00 |    0.00 | 0.0250 |   8,546 B |     208 B |        1.00 |
| ForwardWhenCompleted | MediumRun-.NET 11.0 | .NET 11.0 | True    | 477.121 ns | 12.0717 ns | 18.0684 ns | 464.498 ns | 458.972 ns | 502.117 ns | 499.123 ns |  1.05 |    0.05 | 0.0256 |  10,122 B |     214 B |        1.03 |

### AsyncWrapperBenchmark, JIT and NativeAOT (AotHarness)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.72 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method               | Job                 | Runtime        | Suspend | Mean       | Error     | StdDev    | Median     | Min        | Max        | P90        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------------- |--------------- |-------- |-----------:|----------:|----------:|-----------:|-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| **AlwaysAsync**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **False**   |   **7.858 ns** | **0.1062 ns** | **0.1488 ns** |   **7.814 ns** |   **7.661 ns** |   **8.228 ns** |   **8.036 ns** |  **1.00** |    **0.00** | **0.0087** |      **73 B** |        **1.00** |
| ForwardWhenCompleted | MediumRun-.NET 11.0 | .NET 11.0      | False   |   1.307 ns | 0.0109 ns | 0.0146 ns |   1.308 ns |   1.282 ns |   1.336 ns |   1.324 ns |  0.17 |    0.00 | 0.0001 |       1 B |        0.01 |
|                      |                     |                |         |            |           |           |            |            |            |            |       |         |        |           |             |
| AlwaysAsync          | NativeAOT 11.0      | NativeAOT 11.0 | False   |  10.713 ns | 0.2770 ns | 0.3791 ns |  10.684 ns |  10.199 ns |  11.851 ns |  11.081 ns |  1.00 |    0.00 | 0.0087 |      73 B |        1.00 |
| ForwardWhenCompleted | NativeAOT 11.0      | NativeAOT 11.0 | False   |   1.539 ns | 0.0104 ns | 0.0156 ns |   1.535 ns |   1.515 ns |   1.564 ns |   1.562 ns |  0.14 |    0.01 | 0.0001 |       1 B |        0.01 |
|                      |                     |                |         |            |           |           |            |            |            |            |       |         |        |           |             |
| **AlwaysAsync**          | **MediumRun-.NET 11.0** | **.NET 11.0**      | **True**    | **291.322 ns** | **6.7106 ns** | **9.8363 ns** | **289.845 ns** | **278.229 ns** | **316.041 ns** | **308.024 ns** |  **1.00** |    **0.00** | **0.0250** |     **209 B** |        **1.00** |
| ForwardWhenCompleted | MediumRun-.NET 11.0 | .NET 11.0      | True    | 314.779 ns | 5.6124 ns | 8.0491 ns | 319.388 ns | 301.716 ns | 324.395 ns | 322.617 ns |  1.08 |    0.04 | 0.0256 |     216 B |        1.03 |
|                      |                     |                |         |            |           |           |            |            |            |            |       |         |        |           |             |
| AlwaysAsync          | NativeAOT 11.0      | NativeAOT 11.0 | True    | 370.147 ns | 3.5259 ns | 5.1682 ns | 369.324 ns | 359.728 ns | 385.523 ns | 377.072 ns |  1.00 |    0.00 | 0.0250 |     208 B |        1.00 |
| ForwardWhenCompleted | NativeAOT 11.0      | NativeAOT 11.0 | True    | 346.853 ns | 2.7400 ns | 3.9297 ns | 347.696 ns | 335.899 ns | 352.995 ns | 351.032 ns |  0.94 |    0.02 | 0.0256 |     215 B |        1.03 |

### AsyncWrapperBenchmark, runtime-async on

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.9 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method               | Suspend | Mean       | Error     | StdDev     | Median     | Min         | Max        | P90        | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|--------------------- |-------- |-----------:|----------:|-----------:|-----------:|------------:|-----------:|-----------:|------:|--------:|-------:|----------:|----------:|------------:|
| **AlwaysAsync**          | **False**   |   **4.036 ns** | **0.0221 ns** |  **0.0331 ns** |   **4.038 ns** |   **3.9801 ns** |   **4.112 ns** |   **4.079 ns** |  **1.00** |    **0.00** |      **-** |         **-** |         **-** |          **NA** |
| ForwardWhenCompleted | False   |   1.047 ns | 0.1503 ns |  0.2155 ns |   1.049 ns |   0.8287 ns |   1.263 ns |   1.262 ns |  0.26 |    0.05 |      - |         - |         - |          NA |
|                      |         |            |           |            |            |             |            |            |       |         |        |           |           |             |
| **AlwaysAsync**          | **True**    | **271.292 ns** | **5.1302 ns** |  **7.5198 ns** | **275.919 ns** | **262.6987 ns** | **279.499 ns** | **278.981 ns** |  **1.00** |    **0.00** | **0.0143** |         **-** |     **121 B** |        **1.00** |
| ForwardWhenCompleted | True    | 476.391 ns | 9.9030 ns | 14.5157 ns | 488.190 ns | 458.0439 ns | 491.546 ns | 490.664 ns |  1.76 |    0.07 | 0.0293 |         - |     247 B |        2.04 |

## net11 re-verification with runtime-async off and on (2026-11-18, HX 370)

- Verdict: unchanged with the default compiler settings. With `<Features>runtime-async=on</Features>` the await
  wrapper no longer allocates, so eliding it is a time saving only
- runtime-async off (the default on net11): `TaskAwaitForward` 6.77 ns / 73 B against `TaskDirectForward`
  1.00 ns / 1 B (0.15x); ValueTask 4.10 ns against 0.83 ns
- runtime-async on: `TaskAwaitForward` 2.49 ns / 0 B against `TaskDirectForward` 0.38 ns (0.15x); ValueTask 1.15 ns
  against 0.17 ns
- How it was run: the environment variable `Features=runtime-async=on` becomes the MSBuild property of BDN's child
  build. net10 cannot build with the flag (SYSLIB5007, the API is preview there)
- Checked on 2026-12-01 with a probe library: built with `<Features>runtime-async=on</Features>` or the environment
  variable, its async methods carry `MethodImplAttributes.Async` (0x2000; 11 of 11). `Runtime-Async=On` and an
  incremental build that only adds `-p:Features=runtime-async=on` silently give 0; `<UseRuntimeAsync>false</UseRuntimeAsync>`
  does not turn it off (11). The library runs from a console app (JIT, ReadyToRun) and Native AOT, and a
  Blazor WebAssembly app (Mono) throws `PlatformNotSupportedException: Runtime Async is not supported on this platform.`
  on the first call (the same library built with the flag off runs)
- Caveats: the generated harness is compiled with runtime-async too, so the benchmark call is async-to-async; the
  disassembly diagnoser cannot locate runtime-async methods, so `Code Size` is empty on that job

### runtime-async off

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.41 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                 | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | Code Size | Gen0   | Allocated | Alloc Ratio |
|----------------------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|-------:|----------:|------------:|
| TaskAwaitForward       | 6.7729 ns | 0.0567 ns | 0.0849 ns | 6.7578 ns | 6.6625 ns | 7.0381 ns | 6.8655 ns |  1.00 |   3,578 B | 0.0087 |      73 B |        1.00 |
| TaskDirectForward      | 1.0044 ns | 0.0056 ns | 0.0078 ns | 1.0032 ns | 0.9932 ns | 1.0250 ns | 1.0139 ns |  0.15 |   2,827 B | 0.0001 |       1 B |        0.01 |
| ValueTaskAwaitForward  | 4.0954 ns | 0.0295 ns | 0.0432 ns | 4.0908 ns | 4.0348 ns | 4.1980 ns | 4.1458 ns |  0.60 |   3,965 B | 0.0001 |       1 B |        0.01 |
| ValueTaskDirectForward | 0.8293 ns | 0.0132 ns | 0.0189 ns | 0.8190 ns | 0.8070 ns | 0.8539 ns | 0.8517 ns |  0.12 |   3,123 B | 0.0001 |       1 B |        0.01 |

### runtime-async on

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.39 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                 | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| TaskAwaitForward       | 2.4856 ns | 0.0092 ns | 0.0129 ns | 2.4586 ns | 2.5168 ns | 2.5007 ns |  1.00 |    0.00 |         - |         - |          NA |
| TaskDirectForward      | 0.3769 ns | 0.0293 ns | 0.0400 ns | 0.3347 ns | 0.4182 ns | 0.4169 ns |  0.15 |    0.02 |         - |         - |          NA |
| ValueTaskAwaitForward  | 1.1468 ns | 0.0265 ns | 0.0396 ns | 1.0558 ns | 1.2313 ns | 1.1892 ns |  0.46 |    0.02 |         - |         - |          NA |
| ValueTaskDirectForward | 0.1679 ns | 0.0012 ns | 0.0017 ns | 0.1654 ns | 0.1713 ns | 0.1706 ns |  0.07 |    0.00 |         - |         - |          NA |

## Earlier record

- Verdict: adopted
- Task direct return 0.16x, 73 B -> ~0 B (async wrapper re-wraps even a cached completed Task)
- ValueTask direct return 0.13x vs await wrapper 0.67x (both 0 B)
- Apply only to pure forwards (single await, no try/using/lock across it)

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                 | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|----------------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|----------:|------------:|
| TaskAwaitForward       | 6.3668 ns | 0.1941 ns | 0.2721 ns | 6.1188 ns | 7.2739 ns | 6.5284 ns |  1.00 |    0.06 | 0.0087 |   2,041 B |      73 B |        1.00 |
| TaskDirectForward      | 0.9974 ns | 0.0322 ns | 0.0462 ns | 0.9715 ns | 1.1464 ns | 1.0639 ns |  0.16 |    0.01 | 0.0001 |   1,248 B |       1 B |        0.01 |
| ValueTaskAwaitForward  | 4.2302 ns | 0.0575 ns | 0.0825 ns | 4.1295 ns | 4.3567 ns | 4.3309 ns |  0.67 |    0.03 | 0.0001 |   3,761 B |       1 B |        0.01 |
| ValueTaskDirectForward | 0.8312 ns | 0.0119 ns | 0.0166 ns | 0.7965 ns | 0.8764 ns | 0.8514 ns |  0.13 |    0.01 | 0.0001 |   2,228 B |       1 B |        0.01 |
