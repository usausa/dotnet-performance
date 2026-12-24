# BUF-09: Generation numbers for clearing and double-return checks

## Pool leases, second and third runs (2026-12-24, HX 370)

- Verdict: **the generation check costs a little, same direction as before** - `GenerationLease` is slower than
  `PlainStructLease` by +0.09 ns on net10 and +0.23 ns on net11 in run 3 (disjoint), matching the 2026-12-22 run
  (net10 +0.06 ns, net11 +0.23 / +0.02 ns)
- Run 2 overlaps: net10 2.836 → 2.793 ns, net11 2.792 → 2.736 ns; its `PlainStructLease` launches on net11 sat at
  2.784-2.785 ns against 2.648-2.672 ns in run 3
- Against `ClassLease` both struct leases stay at 0.42-0.45x and allocate nothing; `InterlockedGenerationLease` is
  0.97-1.01x of `ClassLease`
- .NET SDK 11.0.101 / runtimes 10.0.16 and 11.0.1

### PooledLeaseBenchmark (run 2)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 88.18 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                     | Job                 | Runtime   | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |-------------------- |---------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|-------:|----------:|------------:|
| ClassLease                 | .NET 10.0           | .NET 10.0 |  6.309 ns | 0.0281 ns | 0.0412 ns |  6.251 ns |  6.429 ns |  6.360 ns |  1.00 |    0.00 |     165 B | 0.0038 |      32 B |        1.00 |
| PlainStructLease           | .NET 10.0           | .NET 10.0 |  2.836 ns | 0.0745 ns | 0.1115 ns |  2.675 ns |  3.144 ns |  2.983 ns |  0.45 |    0.02 |     131 B |      - |         - |        0.00 |
| GenerationLease            | .NET 10.0           | .NET 10.0 |  2.793 ns | 0.0662 ns | 0.0992 ns |  2.674 ns |  3.040 ns |  2.952 ns |  0.44 |    0.02 |     156 B |      - |         - |        0.00 |
| InterlockedGenerationLease | .NET 10.0           | .NET 10.0 |  6.361 ns | 0.0524 ns | 0.0751 ns |  6.273 ns |  6.536 ns |  6.452 ns |  1.01 |    0.01 |     169 B |      - |         - |        0.00 |
| ClassLeaseAsync            | .NET 10.0           | .NET 10.0 | 12.538 ns | 0.1245 ns | 0.1864 ns | 12.230 ns | 12.891 ns | 12.779 ns |  1.99 |    0.03 |   2,398 B | 0.0124 |     104 B |        3.25 |
| GenerationLeaseAsync       | .NET 10.0           | .NET 10.0 | 12.920 ns | 0.1558 ns | 0.2332 ns | 12.605 ns | 13.280 ns | 13.215 ns |  2.05 |    0.04 |   2,358 B | 0.0086 |      72 B |        2.25 |
|                            |                     |           |           |           |           |           |           |           |       |         |           |        |           |             |
| ClassLease                 | MediumRun-.NET 11.0 | .NET 11.0 |  6.506 ns | 0.0904 ns | 0.1296 ns |  6.259 ns |  6.805 ns |  6.641 ns |  1.00 |    0.00 |     165 B | 0.0038 |      32 B |        1.00 |
| PlainStructLease           | MediumRun-.NET 11.0 | .NET 11.0 |  2.792 ns | 0.0629 ns | 0.0941 ns |  2.663 ns |  3.042 ns |  2.917 ns |  0.43 |    0.02 |     131 B |      - |         - |        0.00 |
| GenerationLease            | MediumRun-.NET 11.0 | .NET 11.0 |  2.736 ns | 0.0347 ns | 0.0509 ns |  2.659 ns |  2.830 ns |  2.807 ns |  0.42 |    0.01 |     156 B |      - |         - |        0.00 |
| InterlockedGenerationLease | MediumRun-.NET 11.0 | .NET 11.0 |  6.281 ns | 0.0110 ns | 0.0164 ns |  6.257 ns |  6.316 ns |  6.305 ns |  0.97 |    0.02 |     169 B |      - |         - |        0.00 |
| ClassLeaseAsync            | MediumRun-.NET 11.0 | .NET 11.0 | 12.824 ns | 0.2179 ns | 0.3262 ns | 12.291 ns | 13.429 ns | 13.104 ns |  1.97 |    0.06 |   3,040 B | 0.0124 |     104 B |        3.25 |
| GenerationLeaseAsync       | MediumRun-.NET 11.0 | .NET 11.0 | 12.020 ns | 0.0983 ns | 0.1410 ns | 11.809 ns | 12.354 ns | 12.184 ns |  1.85 |    0.04 |   3,034 B | 0.0086 |      72 B |        2.25 |

### PooledLeaseBenchmark (run 3)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 88.8 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                     | Job                 | Runtime   | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |-------------------- |---------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|-------:|----------:|------------:|
| ClassLease                 | .NET 10.0           | .NET 10.0 |  6.333 ns | 0.0774 ns | 0.1110 ns |  6.197 ns |  6.616 ns |  6.490 ns |  1.00 |    0.00 |     165 B | 0.0038 |      32 B |        1.00 |
| PlainStructLease           | .NET 10.0           | .NET 10.0 |  2.660 ns | 0.0094 ns | 0.0135 ns |  2.642 ns |  2.684 ns |  2.681 ns |  0.42 |    0.01 |     131 B |      - |         - |        0.00 |
| GenerationLease            | .NET 10.0           | .NET 10.0 |  2.751 ns | 0.0102 ns | 0.0146 ns |  2.721 ns |  2.787 ns |  2.765 ns |  0.43 |    0.01 |     156 B |      - |         - |        0.00 |
| InterlockedGenerationLease | .NET 10.0           | .NET 10.0 |  6.282 ns | 0.0281 ns | 0.0411 ns |  6.221 ns |  6.361 ns |  6.341 ns |  0.99 |    0.02 |     169 B |      - |         - |        0.00 |
| ClassLeaseAsync            | .NET 10.0           | .NET 10.0 | 12.718 ns | 0.1285 ns | 0.1923 ns | 12.422 ns | 12.963 ns | 12.929 ns |  2.01 |    0.05 |   2,398 B | 0.0124 |     104 B |        3.25 |
| GenerationLeaseAsync       | .NET 10.0           | .NET 10.0 | 12.827 ns | 0.1349 ns | 0.1978 ns | 12.571 ns | 13.327 ns | 13.107 ns |  2.03 |    0.05 |   2,358 B | 0.0086 |      72 B |        2.25 |
|                            |                     |           |           |           |           |           |           |           |       |         |           |        |           |             |
| ClassLease                 | MediumRun-.NET 11.0 | .NET 11.0 |  6.387 ns | 0.0465 ns | 0.0666 ns |  6.256 ns |  6.480 ns |  6.466 ns |  1.00 |    0.00 |     171 B | 0.0038 |      32 B |        1.00 |
| PlainStructLease           | MediumRun-.NET 11.0 | .NET 11.0 |  2.663 ns | 0.0139 ns | 0.0191 ns |  2.638 ns |  2.713 ns |  2.684 ns |  0.42 |    0.01 |     137 B |      - |         - |        0.00 |
| GenerationLease            | MediumRun-.NET 11.0 | .NET 11.0 |  2.895 ns | 0.0284 ns | 0.0425 ns |  2.842 ns |  2.957 ns |  2.947 ns |  0.45 |    0.01 |     162 B |      - |         - |        0.00 |
| InterlockedGenerationLease | MediumRun-.NET 11.0 | .NET 11.0 |  6.402 ns | 0.0125 ns | 0.0188 ns |  6.362 ns |  6.436 ns |  6.425 ns |  1.00 |    0.01 |     175 B |      - |         - |        0.00 |
| ClassLeaseAsync            | MediumRun-.NET 11.0 | .NET 11.0 | 12.803 ns | 0.0810 ns | 0.1187 ns | 12.569 ns | 13.022 ns | 12.954 ns |  2.00 |    0.03 |   3,122 B | 0.0124 |     104 B |        3.25 |
| GenerationLeaseAsync       | MediumRun-.NET 11.0 | .NET 11.0 | 11.997 ns | 0.0699 ns | 0.1046 ns | 11.831 ns | 12.197 ns | 12.096 ns |  1.88 |    0.03 |   3,116 B | 0.0086 |      72 B |        2.25 |

## Visited marks (2026-12-23, HX 370)

- Verdict: **adopted** - a generation number is the fastest way to reset a reused table of marks at both sizes
- 16 marks in 256 slots: clear all 7.995, clear touched 9.457, generation 6.220, `HashSet<int>` 33.74 ns
- 16 marks in 16,384 slots: clear all 61.68, clear touched 9.822, generation 5.674, `HashSet<int>` 33.11 ns
- `Verify()` checks the wrap at `int.MaxValue`

### VisitedMarkBenchmark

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
| Method       | Size  | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|------------- |------ |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| **ClearAll**     | **256**   |  **7.995 ns** | **0.0672 ns** | **0.0985 ns** |  **7.978 ns** |  **7.861 ns** |  **8.252 ns** |  **8.146 ns** |  **1.00** |    **0.00** |     **498 B** |         **-** |          **NA** |
| ClearTouched | 256   |  9.457 ns | 0.0567 ns | 0.0831 ns |  9.453 ns |  9.352 ns |  9.670 ns |  9.559 ns |  1.18 |    0.02 |     141 B |         - |          NA |
| Generation   | 256   |  6.220 ns | 0.0778 ns | 0.1140 ns |  6.190 ns |  6.088 ns |  6.532 ns |  6.354 ns |  0.78 |    0.02 |   2,251 B |         - |          NA |
| HashSet      | 256   | 33.736 ns | 0.2547 ns | 0.3733 ns | 33.697 ns | 33.072 ns | 34.592 ns | 34.217 ns |  4.22 |    0.07 |   1,572 B |         - |          NA |
|              |       |           |           |           |           |           |           |           |       |         |           |           |             |
| **ClearAll**     | **16384** | **61.680 ns** | **0.3472 ns** | **0.5089 ns** | **61.674 ns** | **60.780 ns** | **62.815 ns** | **62.382 ns** |  **1.00** |    **0.00** |     **705 B** |         **-** |          **NA** |
| ClearTouched | 16384 |  9.822 ns | 0.4443 ns | 0.6228 ns | 10.339 ns |  9.117 ns | 10.512 ns | 10.437 ns |  0.16 |    0.01 |     140 B |         - |          NA |
| Generation   | 16384 |  5.674 ns | 0.0310 ns | 0.0425 ns |  5.675 ns |  5.595 ns |  5.739 ns |  5.730 ns |  0.09 |    0.00 |   2,437 B |         - |          NA |
| HashSet      | 16384 | 33.107 ns | 0.2236 ns | 0.3277 ns | 33.059 ns | 32.403 ns | 33.913 ns | 33.490 ns |  0.54 |    0.01 |   1,569 B |         - |          NA |

## Pool leases (2026-12-22, HX 370)

- Verdict: **adopted** - return a pool lease as a struct; check a generation number on return to stop double returns
- Class → plain struct: net11 6.40 ns / 32 B → 2.70 ns / 0 B (0.42x). NativeAOT 9.26 → 5.31 ns (0.57x)
- Plain struct → generation check: net11 2.70 → 2.92 ns (+0.23 ns), net10 2.68 → 2.74 ns (+0.06 ns), NativeAOT
  5.31 → 5.54 ns (+0.23 ns), disjoint in all three. The JIT rows of the NativeAOT run overlap (2.682 vs 2.699 ns)
- Generation check with `Interlocked.CompareExchange`: net11 6.31 ns (+3.4 ns over the plain check); only when another
  thread may return the item
- Across `await`: class 13.10 ns / 104 B → generation struct 12.15 ns / 72 B on net11 (0.93x); net10 overlaps
  (12.66 vs 12.85 ns); NativeAOT 18.54 → 16.85 ns. The 72 B is the `Task<int>` of each call
- A plain struct can return twice from a copy (`Verify()` checks it); the generation check returns once

### PooledLeaseBenchmark (net10 / net11)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 79.82 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                     | Job                 | Runtime   | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|--------------------------- |-------------------- |---------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|----------:|------------:|
| ClassLease                 | .NET 10.0           | .NET 10.0 |  6.316 ns | 0.0526 ns | 0.0771 ns |  6.310 ns |  6.186 ns |  6.471 ns |  6.427 ns |  1.00 |    0.00 | 0.0038 |     165 B |      32 B |        1.00 |
| PlainStructLease           | .NET 10.0           | .NET 10.0 |  2.680 ns | 0.0065 ns | 0.0097 ns |  2.680 ns |  2.662 ns |  2.703 ns |  2.693 ns |  0.42 |    0.01 |      - |     131 B |         - |        0.00 |
| GenerationLease            | .NET 10.0           | .NET 10.0 |  2.736 ns | 0.0337 ns | 0.0505 ns |  2.731 ns |  2.667 ns |  2.821 ns |  2.796 ns |  0.43 |    0.01 |      - |     156 B |         - |        0.00 |
| InterlockedGenerationLease | .NET 10.0           | .NET 10.0 |  6.274 ns | 0.0183 ns | 0.0274 ns |  6.275 ns |  6.225 ns |  6.327 ns |  6.305 ns |  0.99 |    0.01 |      - |     169 B |         - |        0.00 |
| ClassLeaseAsync            | .NET 10.0           | .NET 10.0 | 12.660 ns | 0.0606 ns | 0.0830 ns | 12.657 ns | 12.540 ns | 12.928 ns | 12.729 ns |  2.00 |    0.03 | 0.0124 |   2,398 B |     104 B |        3.25 |
| GenerationLeaseAsync       | .NET 10.0           | .NET 10.0 | 12.845 ns | 0.2885 ns | 0.4228 ns | 12.637 ns | 12.333 ns | 13.922 ns | 13.369 ns |  2.03 |    0.07 | 0.0086 |   2,358 B |      72 B |        2.25 |
|                            |                     |           |           |           |           |           |           |           |           |       |         |        |           |           |             |
| ClassLease                 | MediumRun-.NET 11.0 | .NET 11.0 |  6.404 ns | 0.0363 ns | 0.0532 ns |  6.402 ns |  6.296 ns |  6.524 ns |  6.469 ns |  1.00 |    0.00 | 0.0038 |     165 B |      32 B |        1.00 |
| PlainStructLease           | MediumRun-.NET 11.0 | .NET 11.0 |  2.697 ns | 0.0100 ns | 0.0147 ns |  2.693 ns |  2.674 ns |  2.734 ns |  2.717 ns |  0.42 |    0.00 |      - |     131 B |         - |        0.00 |
| GenerationLease            | MediumRun-.NET 11.0 | .NET 11.0 |  2.924 ns | 0.0346 ns | 0.0496 ns |  2.890 ns |  2.868 ns |  3.015 ns |  2.988 ns |  0.46 |    0.01 |      - |     156 B |         - |        0.00 |
| InterlockedGenerationLease | MediumRun-.NET 11.0 | .NET 11.0 |  6.314 ns | 0.0328 ns | 0.0426 ns |  6.307 ns |  6.250 ns |  6.474 ns |  6.349 ns |  0.99 |    0.01 |      - |     169 B |         - |        0.00 |
| ClassLeaseAsync            | MediumRun-.NET 11.0 | .NET 11.0 | 13.096 ns | 0.0975 ns | 0.1367 ns | 13.111 ns | 12.846 ns | 13.330 ns | 13.247 ns |  2.05 |    0.03 | 0.0124 |   3,053 B |     104 B |        3.25 |
| GenerationLeaseAsync       | MediumRun-.NET 11.0 | .NET 11.0 | 12.147 ns | 0.1342 ns | 0.1967 ns | 12.189 ns | 11.807 ns | 12.469 ns | 12.392 ns |  1.90 |    0.03 | 0.0086 |   3,047 B |      72 B |        2.25 |

### PooledLeaseBenchmark (NativeAOT)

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
| Method                     | Job                 | Runtime        | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ClassLease                 | MediumRun-.NET 11.0 | .NET 11.0      |  6.424 ns | 0.0331 ns | 0.0484 ns |  6.344 ns |  6.538 ns |  6.497 ns |  1.00 |    0.00 | 0.0038 |      32 B |        1.00 |
| PlainStructLease           | MediumRun-.NET 11.0 | .NET 11.0      |  2.682 ns | 0.0068 ns | 0.0098 ns |  2.664 ns |  2.699 ns |  2.694 ns |  0.42 |    0.00 |      - |         - |        0.00 |
| GenerationLease            | MediumRun-.NET 11.0 | .NET 11.0      |  2.699 ns | 0.0116 ns | 0.0166 ns |  2.673 ns |  2.745 ns |  2.717 ns |  0.42 |    0.00 |      - |         - |        0.00 |
| InterlockedGenerationLease | MediumRun-.NET 11.0 | .NET 11.0      |  6.282 ns | 0.0161 ns | 0.0231 ns |  6.245 ns |  6.331 ns |  6.310 ns |  0.98 |    0.01 |      - |         - |        0.00 |
| ClassLeaseAsync            | MediumRun-.NET 11.0 | .NET 11.0      | 12.754 ns | 0.1392 ns | 0.2084 ns | 12.419 ns | 13.087 ns | 13.026 ns |  1.99 |    0.04 | 0.0124 |     104 B |        3.25 |
| GenerationLeaseAsync       | MediumRun-.NET 11.0 | .NET 11.0      | 11.967 ns | 0.0595 ns | 0.0872 ns | 11.834 ns | 12.194 ns | 12.085 ns |  1.86 |    0.02 | 0.0086 |      72 B |        2.25 |
|                            |                     |                |           |           |           |           |           |           |       |         |        |           |             |
| ClassLease                 | NativeAOT 11.0      | NativeAOT 11.0 |  9.257 ns | 0.0475 ns | 0.0711 ns |  9.153 ns |  9.429 ns |  9.350 ns |  1.00 |    0.00 | 0.0038 |      32 B |        1.00 |
| PlainStructLease           | NativeAOT 11.0      | NativeAOT 11.0 |  5.310 ns | 0.0137 ns | 0.0200 ns |  5.271 ns |  5.350 ns |  5.337 ns |  0.57 |    0.00 |      - |         - |        0.00 |
| GenerationLease            | NativeAOT 11.0      | NativeAOT 11.0 |  5.540 ns | 0.0265 ns | 0.0379 ns |  5.489 ns |  5.644 ns |  5.586 ns |  0.60 |    0.01 |      - |         - |        0.00 |
| InterlockedGenerationLease | NativeAOT 11.0      | NativeAOT 11.0 |  8.920 ns | 0.0274 ns | 0.0410 ns |  8.864 ns |  9.014 ns |  8.981 ns |  0.96 |    0.01 |      - |         - |        0.00 |
| ClassLeaseAsync            | NativeAOT 11.0      | NativeAOT 11.0 | 18.544 ns | 0.1089 ns | 0.1630 ns | 18.250 ns | 18.838 ns | 18.768 ns |  2.00 |    0.02 | 0.0124 |     104 B |        3.25 |
| GenerationLeaseAsync       | NativeAOT 11.0      | NativeAOT 11.0 | 16.853 ns | 0.1626 ns | 0.2383 ns | 16.487 ns | 17.227 ns | 17.149 ns |  1.82 |    0.03 | 0.0086 |      72 B |        2.25 |
