# STK-07: Lazy allocation and shared empty singletons

## Shared empty enumerator (2026-12-22, HX 370)

- Verdict: **adopted with a condition** - return the enumerator of `[]` when empty; on the net11 JIT a caller that always
  gets one type keeps the allocation removed only with a plain `new`
- Empty: net11 4.125 ns / 32 B → 2.269 ns / 0 B (0.55x); net10 4.103 → 2.067 ns; NativeAOT 8.100 → 6.501 ns / 0 B
- Mixed (16 sources of five types, half empty): net11 14.125 ns / 37 B → 13.148 ns / 21 B; NativeAOT 19.217 → 17.133 ns
- Three items: net11 `NewWithThree` 2.252 ns / 0 B, `SharedWithThree` 6.073 ns / 32 B. net10 2.266 vs 2.346 ns, both
  0 B (overlap). NativeAOT 17.207 vs 17.792 ns, both 32 B
- The JIT rows of the NativeAOT run agree (three items: 2.245 ns / 0 B vs 6.112 ns / 32 B)

### EmptyEnumeratorBenchmark (net10 / net11)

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
| Method          | Job                 | Runtime   | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Gen0   | Allocated | Alloc Ratio |
|---------------- |-------------------- |---------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|-------:|----------:|------------:|
| NewWhenEmpty    | .NET 10.0           | .NET 10.0 |  4.103 ns | 0.0300 ns | 0.0448 ns |  4.104 ns |  3.955 ns |  4.164 ns |  4.158 ns |  1.00 |    0.00 |     361 B | 0.0038 |      32 B |        1.00 |
| SharedWhenEmpty | .NET 10.0           | .NET 10.0 |  2.067 ns | 0.0108 ns | 0.0148 ns |  2.067 ns |  2.048 ns |  2.091 ns |  2.088 ns |  0.50 |    0.01 |     386 B |      - |         - |        0.00 |
| NewWithThree    | .NET 10.0           | .NET 10.0 |  2.266 ns | 0.0122 ns | 0.0183 ns |  2.266 ns |  2.222 ns |  2.302 ns |  2.292 ns |  0.55 |    0.01 |     216 B |      - |         - |        0.00 |
| SharedWithThree | .NET 10.0           | .NET 10.0 |  2.346 ns | 0.0779 ns | 0.1067 ns |  2.276 ns |  2.235 ns |  2.467 ns |  2.462 ns |  0.57 |    0.03 |     333 B |      - |         - |        0.00 |
| NewMixed        | .NET 10.0           | .NET 10.0 | 13.663 ns | 0.1601 ns | 0.2245 ns | 13.541 ns | 13.369 ns | 13.997 ns | 13.927 ns |  3.33 |    0.06 |     446 B | 0.0044 |      37 B |        1.16 |
| SharedMixed     | .NET 10.0           | .NET 10.0 | 12.431 ns | 0.1208 ns | 0.1808 ns | 12.369 ns | 12.217 ns | 12.917 ns | 12.643 ns |  3.03 |    0.05 |     502 B | 0.0025 |      21 B |        0.66 |
|                 |                     |           |           |           |           |           |           |           |           |       |         |           |        |           |             |
| NewWhenEmpty    | MediumRun-.NET 11.0 | .NET 11.0 |  4.125 ns | 0.0305 ns | 0.0456 ns |  4.128 ns |  4.028 ns |  4.228 ns |  4.178 ns |  1.00 |    0.00 |     359 B | 0.0038 |      32 B |        1.00 |
| SharedWhenEmpty | MediumRun-.NET 11.0 | .NET 11.0 |  2.269 ns | 0.0089 ns | 0.0125 ns |  2.266 ns |  2.251 ns |  2.300 ns |  2.290 ns |  0.55 |    0.01 |     392 B |      - |         - |        0.00 |
| NewWithThree    | MediumRun-.NET 11.0 | .NET 11.0 |  2.252 ns | 0.0152 ns | 0.0218 ns |  2.249 ns |  2.203 ns |  2.310 ns |  2.276 ns |  0.55 |    0.01 |     205 B |      - |         - |        0.00 |
| SharedWithThree | MediumRun-.NET 11.0 | .NET 11.0 |  6.073 ns | 0.0152 ns | 0.0207 ns |  6.078 ns |  6.030 ns |  6.102 ns |  6.094 ns |  1.47 |    0.02 |     538 B | 0.0038 |      32 B |        1.00 |
| NewMixed        | MediumRun-.NET 11.0 | .NET 11.0 | 14.125 ns | 0.1440 ns | 0.2156 ns | 14.148 ns | 13.725 ns | 14.517 ns | 14.364 ns |  3.43 |    0.06 |     451 B | 0.0044 |      37 B |        1.16 |
| SharedMixed     | MediumRun-.NET 11.0 | .NET 11.0 | 13.148 ns | 0.1035 ns | 0.1518 ns | 13.144 ns | 12.907 ns | 13.434 ns | 13.342 ns |  3.19 |    0.05 |     441 B | 0.0025 |      21 B |        0.66 |

### EmptyEnumeratorBenchmark (NativeAOT)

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
| Method          | Job                 | Runtime        | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------- |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| NewWhenEmpty    | MediumRun-.NET 11.0 | .NET 11.0      |  4.074 ns | 0.0536 ns | 0.0769 ns |  4.091 ns |  3.973 ns |  4.214 ns |  4.163 ns |  1.00 |    0.00 | 0.0038 |      32 B |        1.00 |
| SharedWhenEmpty | MediumRun-.NET 11.0 | .NET 11.0      |  2.253 ns | 0.0062 ns | 0.0092 ns |  2.252 ns |  2.237 ns |  2.272 ns |  2.264 ns |  0.55 |    0.01 |      - |         - |        0.00 |
| NewWithThree    | MediumRun-.NET 11.0 | .NET 11.0      |  2.245 ns | 0.0091 ns | 0.0127 ns |  2.246 ns |  2.224 ns |  2.285 ns |  2.258 ns |  0.55 |    0.01 |      - |         - |        0.00 |
| SharedWithThree | MediumRun-.NET 11.0 | .NET 11.0      |  6.112 ns | 0.0202 ns | 0.0289 ns |  6.115 ns |  6.037 ns |  6.164 ns |  6.140 ns |  1.50 |    0.03 | 0.0038 |      32 B |        1.00 |
| NewMixed        | MediumRun-.NET 11.0 | .NET 11.0      | 13.798 ns | 0.1234 ns | 0.1808 ns | 13.794 ns | 13.532 ns | 14.189 ns | 14.005 ns |  3.39 |    0.08 | 0.0044 |      37 B |        1.16 |
| SharedMixed     | MediumRun-.NET 11.0 | .NET 11.0      | 12.586 ns | 0.1436 ns | 0.2012 ns | 12.520 ns | 12.332 ns | 13.153 ns | 12.784 ns |  3.09 |    0.08 | 0.0025 |      21 B |        0.66 |
|                 |                     |                |           |           |           |           |           |           |           |       |         |        |           |             |
| NewWhenEmpty    | NativeAOT 11.0      | NativeAOT 11.0 |  8.100 ns | 0.0532 ns | 0.0797 ns |  8.090 ns |  7.963 ns |  8.257 ns |  8.219 ns |  1.00 |    0.00 | 0.0038 |      32 B |        1.00 |
| SharedWhenEmpty | NativeAOT 11.0      | NativeAOT 11.0 |  6.501 ns | 0.0309 ns | 0.0433 ns |  6.496 ns |  6.403 ns |  6.607 ns |  6.555 ns |  0.80 |    0.01 |      - |         - |        0.00 |
| NewWithThree    | NativeAOT 11.0      | NativeAOT 11.0 | 17.207 ns | 0.1603 ns | 0.2299 ns | 17.206 ns | 16.759 ns | 17.597 ns | 17.486 ns |  2.12 |    0.03 | 0.0038 |      32 B |        1.00 |
| SharedWithThree | NativeAOT 11.0      | NativeAOT 11.0 | 17.792 ns | 0.1113 ns | 0.1665 ns | 17.773 ns | 17.469 ns | 18.183 ns | 17.981 ns |  2.20 |    0.03 | 0.0038 |      32 B |        1.00 |
| NewMixed        | NativeAOT 11.0      | NativeAOT 11.0 | 19.217 ns | 0.1454 ns | 0.2176 ns | 19.231 ns | 18.775 ns | 19.740 ns | 19.437 ns |  2.37 |    0.03 | 0.0044 |      37 B |        1.16 |
| SharedMixed     | NativeAOT 11.0      | NativeAOT 11.0 | 17.133 ns | 0.6441 ns | 0.9237 ns | 16.587 ns | 15.879 ns | 18.221 ns | 18.153 ns |  2.12 |    0.11 | 0.0025 |      21 B |        0.66 |

## net11 / net10 re-verification (2026-11-18, HX 370)

- Verdict: unchanged. The lazy list is 1.34x of the eager list at a 10% failure rate on net11 (1.24x on net10) and 0.63x when everything is valid
- `new int[0]` against `Array.Empty`: both 12 B of code and 0 B on both generations; the 0.15-0.18 ns gap swaps sign between the generations (noise)

### LazyAllocationBenchmark

net10 → net11 per row:

| Method | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|
| EagerList | 39.88 ns | 35.58 ns | 0.89 | 216 B → 216 B | 1,712 B → 2,070 B |
| LazyList | 49.32 ns | 47.58 ns | 0.96 | 216 B → 216 B | 1,741 B → 2,103 B |
| LazyListAllValid | 25.31 ns | 22.50 ns | 0.89 | - → - | 150 B → 165 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.38 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method           | Job                 | Runtime   | Mean     | Error    | StdDev   | Median   | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Gen0   | Allocated | Alloc Ratio |
|----------------- |-------------------- |---------- |---------:|---------:|---------:|---------:|---------:|---------:|---------:|------:|--------:|----------:|-------:|----------:|------------:|
| EagerList        | .NET 10.0           | .NET 10.0 | 39.88 ns | 1.097 ns | 1.643 ns | 39.75 ns | 37.78 ns | 43.05 ns | 41.86 ns |  1.00 |    0.00 |   1,712 B | 0.0258 |     216 B |        1.00 |
| LazyList         | .NET 10.0           | .NET 10.0 | 49.32 ns | 0.701 ns | 1.027 ns | 49.34 ns | 47.00 ns | 51.29 ns | 50.50 ns |  1.24 |    0.06 |   1,741 B | 0.0258 |     216 B |        1.00 |
| LazyListAllValid | .NET 10.0           | .NET 10.0 | 25.31 ns | 0.496 ns | 0.711 ns | 25.72 ns | 24.32 ns | 26.30 ns | 26.08 ns |  0.64 |    0.03 |     150 B |      - |         - |        0.00 |
|                  |                     |           |          |          |          |          |          |          |          |       |         |           |        |           |             |
| EagerList        | MediumRun-.NET 11.0 | .NET 11.0 | 35.58 ns | 1.053 ns | 1.576 ns | 35.83 ns | 33.39 ns | 37.87 ns | 37.72 ns |  1.00 |    0.00 |   2,070 B | 0.0258 |     216 B |        1.00 |
| LazyList         | MediumRun-.NET 11.0 | .NET 11.0 | 47.58 ns | 0.958 ns | 1.434 ns | 47.37 ns | 45.47 ns | 49.92 ns | 49.45 ns |  1.34 |    0.07 |   2,103 B | 0.0258 |     216 B |        1.00 |
| LazyListAllValid | MediumRun-.NET 11.0 | .NET 11.0 | 22.50 ns | 0.373 ns | 0.547 ns | 22.35 ns | 22.06 ns | 24.45 ns | 22.97 ns |  0.63 |    0.03 |     165 B |      - |         - |        0.00 |

### SharedEmptyBenchmark

net10 → net11 per row:

| Method | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|
| NewEmptyArray | 0.1775 ns | 0.1653 ns | 0.93 | - → - | 12 B → 12 B |
| SharedEmptyArray | 0.1520 ns | 0.1815 ns | 1.19 | - → - | 12 B → 12 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.42 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method           | Job                 | Runtime   | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |-------------------- |---------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| NewEmptyArray    | .NET 10.0           | .NET 10.0 | 0.1775 ns | 0.0069 ns | 0.0103 ns | 0.1625 ns | 0.1926 ns | 0.1893 ns |  1.00 |    0.00 |      12 B |         - |          NA |
| SharedEmptyArray | .NET 10.0           | .NET 10.0 | 0.1520 ns | 0.0031 ns | 0.0046 ns | 0.1431 ns | 0.1603 ns | 0.1569 ns |  0.86 |    0.06 |      12 B |         - |          NA |
|                  |                     |           |           |           |           |           |           |           |       |         |           |           |             |
| NewEmptyArray    | MediumRun-.NET 11.0 | .NET 11.0 | 0.1653 ns | 0.0132 ns | 0.0198 ns | 0.1402 ns | 0.1900 ns | 0.1877 ns |  1.00 |    0.00 |      12 B |         - |          NA |
| SharedEmptyArray | MediumRun-.NET 11.0 | .NET 11.0 | 0.1815 ns | 0.0045 ns | 0.0068 ns | 0.1691 ns | 0.1939 ns | 0.1909 ns |  1.11 |    0.14 |      12 B |         - |          NA |

## Earlier record

## Lazy error list (10% failure rate vs all-valid)

- Verdict: adopted (allocation semantics)
- With failures present: lazy 46.1 ns vs eager 37.3 ns (1.24x - the null check plus branchy first-add has a small cost when the failure branch actually runs), both allocate the list (216 B)
- All-valid path: lazy allocates NOTHING (0 B, 21.1 ns = 0.57x) while eager always pays 216 B - the win is structural, sized by how rare the failure path is

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method           | Mean     | Error    | StdDev   | Min      | Max      | P90      | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|----------------- |---------:|---------:|---------:|---------:|---------:|---------:|------:|--------:|-------:|----------:|----------:|------------:|
| EagerList        | 37.32 ns | 1.242 ns | 1.820 ns | 35.22 ns | 41.92 ns | 40.05 ns |  1.00 |    0.07 | 0.0258 |   1,889 B |     216 B |        1.00 |
| LazyList         | 46.13 ns | 0.670 ns | 0.917 ns | 44.35 ns | 48.69 ns | 47.18 ns |  1.24 |    0.06 | 0.0258 |   1,918 B |     216 B |        1.00 |
| LazyListAllValid | 21.13 ns | 0.162 ns | 0.233 ns | 20.70 ns | 21.66 ns | 21.39 ns |  0.57 |    0.03 |      - |     259 B |         - |        0.00 |

## new int[0] vs Array.Empty (shared empty)

- Surprise: on net10, even new int[0] (const-foldable length) measures ZERO allocation - the runtime returns a shared instance from the helper path
- Codegen still differs: helper call 27 B vs cached-reference load 11 B; time 0.28 vs 0.31 ns (CIs overlap -> measurement-noise)
- Verdict: keep [] / Array.Empty as the default (smaller code, works for non-foldable lengths and collections); the allocation-avoidance claim is now enforced by the runtime itself in this shape

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method           | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| NewEmptyArray    | 0.1368 ns | 0.0018 ns | 0.0024 ns | 0.1324 ns | 0.1418 ns | 0.1397 ns |  1.00 |    0.02 |      12 B |         - |          NA |
| SharedEmptyArray | 0.1396 ns | 0.0018 ns | 0.0025 ns | 0.1349 ns | 0.1448 ns | 0.1427 ns |  1.02 |    0.02 |      12 B |         - |          NA |
