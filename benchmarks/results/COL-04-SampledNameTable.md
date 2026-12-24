# BIT-01 / COL-04: SampledNameTable

## Multiply-shift index on net10 and net11 (2026-12-24, HX 370)

- Verdict: **unchanged** - with the multiply-shift index `SampledHashTable` stays faster than `Dictionary` at 4 / 16 / 32
  names for string and span keys on both runtimes
- String keys, `SampledHashTable` / `DictionaryLookup`: net11 0.64x / 0.60x / 0.72x (the 2026-12-23 run: 0.64x / 0.62x /
  0.69x), net10 0.65x / 0.63x / 0.76x. Code 748-763 B on net11, 773-785 B on net10
- Span keys, `SampledHashTable` / `DictionaryAlternateLookup`: net11 0.62x / 0.58x / 0.66x, net10 0.62x / 0.59x / 0.71x.
  Code 759-770 B on net11, 787-796 B on net10
- `FrozenAlternateLookup` is slower than the dictionary at 4 names (1.04x net11, 1.09x net10) and faster from 16 (0.86-0.90x)
- .NET SDK 11.0.101 / runtimes 10.0.16 and 11.0.1

### SampledNameTableBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 88.6 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method           | Job                 | Runtime   | Columns | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |-------------------- |---------- |-------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| **DictionaryLookup** | **.NET 10.0**           | **.NET 10.0** | **4**       |  **20.39 ns** |  **0.299 ns** |  **0.419 ns** |  **20.38 ns** |  **19.97 ns** |  **21.44 ns** |  **21.00 ns** |  **1.00** |    **0.00** |   **1,192 B** |         **-** |          **NA** |
| LinearScan       | .NET 10.0           | .NET 10.0 | 4       |  12.92 ns |  0.417 ns |  0.611 ns |  13.27 ns |  12.23 ns |  13.69 ns |  13.62 ns |  0.63 |    0.03 |     641 B |         - |          NA |
| SampledHashTable | .NET 10.0           | .NET 10.0 | 4       |  13.30 ns |  0.141 ns |  0.202 ns |  13.30 ns |  13.03 ns |  13.53 ns |  13.52 ns |  0.65 |    0.02 |     774 B |         - |          NA |
|                  |                     |           |         |           |           |           |           |           |           |           |       |         |           |           |             |
| DictionaryLookup | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  19.58 ns |  0.050 ns |  0.071 ns |  19.57 ns |  19.45 ns |  19.76 ns |  19.66 ns |  1.00 |    0.00 |   1,150 B |         - |          NA |
| LinearScan       | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  12.24 ns |  0.148 ns |  0.202 ns |  12.24 ns |  11.99 ns |  12.79 ns |  12.50 ns |  0.63 |    0.01 |     637 B |         - |          NA |
| SampledHashTable | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  12.56 ns |  0.036 ns |  0.048 ns |  12.56 ns |  12.49 ns |  12.66 ns |  12.62 ns |  0.64 |    0.00 |     748 B |         - |          NA |
|                  |                     |           |         |           |           |           |           |           |           |           |       |         |           |           |             |
| **DictionaryLookup** | **.NET 10.0**           | **.NET 10.0** | **16**      |  **76.74 ns** |  **0.243 ns** |  **0.333 ns** |  **76.72 ns** |  **76.30 ns** |  **77.64 ns** |  **77.21 ns** |  **1.00** |    **0.00** |   **1,194 B** |         **-** |          **NA** |
| LinearScan       | .NET 10.0           | .NET 10.0 | 16      | 129.73 ns |  0.566 ns |  0.829 ns | 129.86 ns | 128.11 ns | 131.71 ns | 130.48 ns |  1.69 |    0.01 |     641 B |         - |          NA |
| SampledHashTable | .NET 10.0           | .NET 10.0 | 16      |  48.40 ns |  0.106 ns |  0.144 ns |  48.41 ns |  48.19 ns |  48.89 ns |  48.53 ns |  0.63 |    0.00 |     773 B |         - |          NA |
|                  |                     |           |         |           |           |           |           |           |           |           |       |         |           |           |             |
| DictionaryLookup | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  76.35 ns |  0.832 ns |  1.166 ns |  77.04 ns |  75.01 ns |  77.81 ns |  77.69 ns |  1.00 |    0.00 |   1,164 B |         - |          NA |
| LinearScan       | MediumRun-.NET 11.0 | .NET 11.0 | 16      | 106.63 ns |  0.383 ns |  0.549 ns | 106.61 ns | 105.36 ns | 108.07 ns | 107.19 ns |  1.40 |    0.02 |     628 B |         - |          NA |
| SampledHashTable | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  46.10 ns |  0.113 ns |  0.170 ns |  46.10 ns |  45.83 ns |  46.38 ns |  46.32 ns |  0.60 |    0.01 |     749 B |         - |          NA |
|                  |                     |           |         |           |           |           |           |           |           |           |       |         |           |           |             |
| **DictionaryLookup** | **.NET 10.0**           | **.NET 10.0** | **32**      | **150.16 ns** |  **0.548 ns** |  **0.731 ns** | **150.18 ns** | **149.21 ns** | **152.67 ns** | **150.79 ns** |  **1.00** |    **0.00** |   **1,198 B** |         **-** |          **NA** |
| LinearScan       | .NET 10.0           | .NET 10.0 | 32      | 465.46 ns |  6.531 ns |  9.366 ns | 463.79 ns | 453.93 ns | 486.07 ns | 476.78 ns |  3.10 |    0.06 |     641 B |         - |          NA |
| SampledHashTable | .NET 10.0           | .NET 10.0 | 32      | 114.13 ns |  0.959 ns |  1.345 ns | 113.62 ns | 112.91 ns | 118.41 ns | 115.43 ns |  0.76 |    0.01 |     785 B |         - |          NA |
|                  |                     |           |         |           |           |           |           |           |           |           |       |         |           |           |             |
| DictionaryLookup | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 146.08 ns |  0.406 ns |  0.608 ns | 145.93 ns | 145.24 ns | 147.78 ns | 146.91 ns |  1.00 |    0.00 |   1,152 B |         - |          NA |
| LinearScan       | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 467.09 ns | 19.301 ns | 27.681 ns | 464.22 ns | 436.02 ns | 509.65 ns | 497.83 ns |  3.20 |    0.19 |     633 B |         - |          NA |
| SampledHashTable | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 104.65 ns |  0.226 ns |  0.332 ns | 104.64 ns | 104.20 ns | 105.42 ns | 105.10 ns |  0.72 |    0.00 |     763 B |         - |          NA |

### SampledNameTableSpanKeyBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 88.6 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                    | Job                 | Runtime   | Columns | Mean      | Error    | StdDev   | Median    | Min       | Max       | P90       | Ratio | Code Size | Allocated | Alloc Ratio |
|-------------------------- |-------------------- |---------- |-------- |----------:|---------:|---------:|----------:|----------:|----------:|----------:|------:|----------:|----------:|------------:|
| **DictionaryAlternateLookup** | **.NET 10.0**           | **.NET 10.0** | **4**       |  **21.24 ns** | **0.046 ns** | **0.065 ns** |  **21.23 ns** |  **21.12 ns** |  **21.40 ns** |  **21.32 ns** |  **1.00** |   **1,482 B** |         **-** |          **NA** |
| FrozenAlternateLookup     | .NET 10.0           | .NET 10.0 | 4       |  23.06 ns | 0.076 ns | 0.107 ns |  23.04 ns |  22.89 ns |  23.29 ns |  23.20 ns |  1.09 |   1,968 B |         - |          NA |
| SampledHashTable          | .NET 10.0           | .NET 10.0 | 4       |  13.19 ns | 0.034 ns | 0.049 ns |  13.19 ns |  13.11 ns |  13.28 ns |  13.24 ns |  0.62 |     787 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |           |           |             |
| DictionaryAlternateLookup | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  20.72 ns | 0.079 ns | 0.113 ns |  20.72 ns |  20.52 ns |  20.91 ns |  20.85 ns |  1.00 |   1,198 B |         - |          NA |
| FrozenAlternateLookup     | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  21.61 ns | 0.172 ns | 0.247 ns |  21.77 ns |  21.24 ns |  21.92 ns |  21.88 ns |  1.04 |   1,136 B |         - |          NA |
| SampledHashTable          | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  12.82 ns | 0.136 ns | 0.190 ns |  12.93 ns |  12.55 ns |  13.08 ns |  13.04 ns |  0.62 |     759 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |           |           |             |
| **DictionaryAlternateLookup** | **.NET 10.0**           | **.NET 10.0** | **16**      |  **83.22 ns** | **0.192 ns** | **0.269 ns** |  **83.24 ns** |  **82.82 ns** |  **83.95 ns** |  **83.49 ns** |  **1.00** |   **1,466 B** |         **-** |          **NA** |
| FrozenAlternateLookup     | .NET 10.0           | .NET 10.0 | 16      |  71.73 ns | 0.345 ns | 0.506 ns |  71.45 ns |  71.10 ns |  72.61 ns |  72.32 ns |  0.86 |   2,034 B |         - |          NA |
| SampledHashTable          | .NET 10.0           | .NET 10.0 | 16      |  48.72 ns | 0.128 ns | 0.191 ns |  48.72 ns |  48.41 ns |  49.12 ns |  48.94 ns |  0.59 |     789 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |           |           |             |
| DictionaryAlternateLookup | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  80.05 ns | 0.167 ns | 0.250 ns |  80.02 ns |  79.61 ns |  80.56 ns |  80.34 ns |  1.00 |   1,198 B |         - |          NA |
| FrozenAlternateLookup     | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  71.68 ns | 0.331 ns | 0.464 ns |  71.85 ns |  70.93 ns |  72.34 ns |  72.16 ns |  0.90 |   1,982 B |         - |          NA |
| SampledHashTable          | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  46.18 ns | 0.077 ns | 0.113 ns |  46.21 ns |  46.01 ns |  46.46 ns |  46.33 ns |  0.58 |     761 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |           |           |             |
| **DictionaryAlternateLookup** | **.NET 10.0**           | **.NET 10.0** | **32**      | **160.60 ns** | **0.695 ns** | **1.019 ns** | **160.76 ns** | **159.12 ns** | **162.57 ns** | **161.91 ns** |  **1.00** |   **1,239 B** |         **-** |          **NA** |
| FrozenAlternateLookup     | .NET 10.0           | .NET 10.0 | 32      | 139.49 ns | 0.424 ns | 0.594 ns | 139.35 ns | 138.53 ns | 141.00 ns | 140.19 ns |  0.87 |   2,031 B |         - |          NA |
| SampledHashTable          | .NET 10.0           | .NET 10.0 | 32      | 113.63 ns | 0.130 ns | 0.186 ns | 113.65 ns | 113.22 ns | 113.90 ns | 113.83 ns |  0.71 |     796 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |           |           |             |
| DictionaryAlternateLookup | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 158.72 ns | 1.563 ns | 2.241 ns | 157.42 ns | 155.85 ns | 161.72 ns | 161.31 ns |  1.00 |   1,209 B |         - |          NA |
| FrozenAlternateLookup     | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 140.95 ns | 0.619 ns | 0.847 ns | 141.25 ns | 139.45 ns | 142.85 ns | 141.89 ns |  0.89 |   1,979 B |         - |          NA |
| SampledHashTable          | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 105.03 ns | 0.261 ns | 0.366 ns | 105.02 ns | 104.38 ns | 105.81 ns | 105.57 ns |  0.66 |     770 B |         - |          NA |

## Multiply-shift index (2026-12-23, HX 370)

- Verdict: **adopted** - `SampledNameTable` now selects the bucket by multiply-shift instead of the low-bit mask. Hits are
  no slower than the mask for any name set, and misses are faster for all four
- Bucket index on the skew benchmark (hit / miss, mask → multiply-shift): `Column` 32 names 112.8 → 108.1 / 144.0 → 138.0,
  64 names 370.9 → 371.2 (overlap) / 424.2 → 360.2, 128 names 1,021 → 881.7 / 1,136 → 662.6, 32 business names
  104.0 → 99.3 / 78.9 → 47.5 ns
- Numbered names: from 64 names `Dictionary` is faster than either index (hit 294.3 ns against 370.9 / 371.2 ns at 64,
  583.0 against 1,021 / 881.7 ns at 128)
- `SampledNameTableBenchmark` after the change: 0.64x / 0.62x / 0.69x of `Dictionary` at 4 / 16 / 32 names (the
  2026-11-19 run with the mask: 0.62x / 0.61x / 0.75x)

### SampledHashSkewBenchmark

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
| Method            | Names      | Mean        | Error     | StdDev    | Min         | Max         | P90         | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|------------------ |----------- |------------:|----------:|----------:|------------:|------------:|------------:|------:|--------:|----------:|----------:|------------:|
| **DictionaryHit**     | **Column32**   |   **150.09 ns** |  **1.119 ns** |  **1.675 ns** |   **147.31 ns** |   **152.85 ns** |   **152.10 ns** |  **1.00** |    **0.00** |   **1,137 B** |         **-** |          **NA** |
| MaskHit           | Column32   |   112.82 ns |  0.937 ns |  1.374 ns |   109.95 ns |   115.44 ns |   114.46 ns |  0.75 |    0.01 |     751 B |         - |          NA |
| MultiplyShiftHit  | Column32   |   108.14 ns |  0.658 ns |  0.964 ns |   106.35 ns |   110.18 ns |   109.39 ns |  0.72 |    0.01 |     762 B |         - |          NA |
| DictionaryMiss    | Column32   |    94.05 ns |  0.848 ns |  1.243 ns |    91.13 ns |    95.83 ns |    95.64 ns |  0.63 |    0.01 |     459 B |         - |          NA |
| MaskMiss          | Column32   |   143.96 ns |  1.249 ns |  1.831 ns |   140.73 ns |   148.59 ns |   146.64 ns |  0.96 |    0.02 |     747 B |         - |          NA |
| MultiplyShiftMiss | Column32   |   138.03 ns |  1.653 ns |  2.371 ns |   134.40 ns |   142.22 ns |   140.95 ns |  0.92 |    0.02 |     770 B |         - |          NA |
|                   |            |             |           |           |             |             |             |       |         |           |           |             |
| **DictionaryHit**     | **Column64**   |   **294.28 ns** |  **1.659 ns** |  **2.484 ns** |   **291.06 ns** |   **299.81 ns** |   **297.98 ns** |  **1.00** |    **0.00** |   **1,122 B** |         **-** |          **NA** |
| MaskHit           | Column64   |   370.87 ns |  4.065 ns |  5.830 ns |   360.76 ns |   382.80 ns |   379.01 ns |  1.26 |    0.02 |     749 B |         - |          NA |
| MultiplyShiftHit  | Column64   |   371.24 ns |  2.964 ns |  4.251 ns |   366.64 ns |   384.06 ns |   376.04 ns |  1.26 |    0.02 |     774 B |         - |          NA |
| DictionaryMiss    | Column64   |   181.38 ns |  1.306 ns |  1.915 ns |   179.38 ns |   186.85 ns |   184.28 ns |  0.62 |    0.01 |     459 B |         - |          NA |
| MaskMiss          | Column64   |   424.24 ns |  4.107 ns |  6.020 ns |   414.16 ns |   443.42 ns |   430.16 ns |  1.44 |    0.02 |     747 B |         - |          NA |
| MultiplyShiftMiss | Column64   |   360.22 ns |  2.165 ns |  3.240 ns |   355.72 ns |   366.52 ns |   364.28 ns |  1.22 |    0.01 |     759 B |         - |          NA |
|                   |            |             |           |           |             |             |             |       |         |           |           |             |
| **DictionaryHit**     | **Column128**  |   **583.02 ns** |  **3.206 ns** |  **4.799 ns** |   **575.16 ns** |   **592.83 ns** |   **589.71 ns** |  **1.00** |    **0.00** |   **1,132 B** |         **-** |          **NA** |
| MaskHit           | Column128  | 1,020.73 ns |  8.857 ns | 13.257 ns |   998.22 ns | 1,049.33 ns | 1,036.42 ns |  1.75 |    0.03 |     785 B |         - |          NA |
| MultiplyShiftHit  | Column128  |   881.66 ns |  8.839 ns | 12.955 ns |   861.34 ns |   914.32 ns |   897.87 ns |  1.51 |    0.03 |     755 B |         - |          NA |
| DictionaryMiss    | Column128  |   376.18 ns |  3.265 ns |  4.577 ns |   369.78 ns |   386.99 ns |   382.39 ns |  0.65 |    0.01 |     458 B |         - |          NA |
| MaskMiss          | Column128  | 1,136.03 ns | 19.953 ns | 29.248 ns | 1,087.03 ns | 1,182.20 ns | 1,168.79 ns |  1.95 |    0.05 |     725 B |         - |          NA |
| MultiplyShiftMiss | Column128  |   662.60 ns |  3.883 ns |  5.813 ns |   650.41 ns |   672.91 ns |   670.79 ns |  1.14 |    0.01 |     768 B |         - |          NA |
|                   |            |             |           |           |             |             |             |       |         |           |           |             |
| **DictionaryHit**     | **Business32** |   **160.09 ns** |  **1.599 ns** |  **2.293 ns** |   **155.52 ns** |   **165.34 ns** |   **163.92 ns** |  **1.00** |    **0.00** |   **1,146 B** |         **-** |          **NA** |
| MaskHit           | Business32 |   104.02 ns |  0.657 ns |  0.942 ns |   102.40 ns |   106.25 ns |   105.09 ns |  0.65 |    0.01 |     730 B |         - |          NA |
| MultiplyShiftHit  | Business32 |    99.32 ns |  1.121 ns |  1.644 ns |    97.24 ns |   102.55 ns |   101.60 ns |  0.62 |    0.01 |     754 B |         - |          NA |
| DictionaryMiss    | Business32 |   107.24 ns |  0.869 ns |  1.247 ns |   105.15 ns |   110.46 ns |   108.39 ns |  0.67 |    0.01 |     459 B |         - |          NA |
| MaskMiss          | Business32 |    78.94 ns |  1.029 ns |  1.540 ns |    76.51 ns |    82.43 ns |    81.20 ns |  0.49 |    0.01 |     723 B |         - |          NA |
| MultiplyShiftMiss | Business32 |    47.46 ns |  0.132 ns |  0.189 ns |    47.15 ns |    47.79 ns |    47.69 ns |  0.30 |    0.00 |     723 B |         - |          NA |

### SampledNameTableBenchmark (multiply-shift)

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
| Method           | Columns | Mean      | Error    | StdDev   | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |-------- |----------:|---------:|---------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| **DictionaryLookup** | **4**       |  **19.99 ns** | **0.245 ns** | **0.343 ns** |  **19.60 ns** |  **21.17 ns** |  **20.43 ns** |  **1.00** |    **0.00** |   **1,150 B** |         **-** |          **NA** |
| LinearScan       | 4       |  12.81 ns | 0.126 ns | 0.185 ns |  12.58 ns |  13.19 ns |  13.07 ns |  0.64 |    0.01 |     637 B |         - |          NA |
| SampledHashTable | 4       |  12.76 ns | 0.101 ns | 0.142 ns |  12.58 ns |  13.18 ns |  12.90 ns |  0.64 |    0.01 |     748 B |         - |          NA |
|                  |         |           |          |          |           |           |           |       |         |           |           |             |
| **DictionaryLookup** | **16**      |  **77.08 ns** | **0.921 ns** | **1.379 ns** |  **75.49 ns** |  **81.37 ns** |  **78.88 ns** |  **1.00** |    **0.00** |   **1,164 B** |         **-** |          **NA** |
| LinearScan       | 16      | 116.75 ns | 3.448 ns | 4.833 ns | 110.23 ns | 125.21 ns | 122.51 ns |  1.52 |    0.07 |     628 B |         - |          NA |
| SampledHashTable | 16      |  47.89 ns | 0.571 ns | 0.819 ns |  46.80 ns |  49.58 ns |  48.96 ns |  0.62 |    0.01 |     749 B |         - |          NA |
|                  |         |           |          |          |           |           |           |       |         |           |           |             |
| **DictionaryLookup** | **32**      | **154.17 ns** | **2.459 ns** | **3.604 ns** | **150.13 ns** | **165.40 ns** | **158.95 ns** |  **1.00** |    **0.00** |   **1,152 B** |         **-** |          **NA** |
| LinearScan       | 32      | 466.77 ns | 6.538 ns | 9.377 ns | 451.27 ns | 487.11 ns | 480.03 ns |  3.03 |    0.09 |     633 B |         - |          NA |
| SampledHashTable | 32      | 106.05 ns | 0.358 ns | 0.536 ns | 105.17 ns | 106.98 ns | 106.69 ns |  0.69 |    0.02 |     763 B |         - |          NA |

## net11 / net10 re-verification (2026-11-19, HX 370)

- Verdict: unchanged - adopted. String key: 0.62x / 0.61x / 0.75x of Dictionary at 4 / 16 / 32 names on both generations
- Span key on net11: 0.57x / 0.59x / 0.69x of Dictionary AlternateLookup and ahead of Frozen AlternateLookup at every size (net10 0.54x / 0.57x / 0.70x)
- Linear scan got 0.83-0.90x faster on net11 and now ties the table at 4 names (12.13 vs 12.10 ns); it still degrades to 1.53x / 3.40x at 16 / 32

### SampledNameTableBenchmark

net10 → net11 per row:

| Method | Columns | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|---|
| DictionaryLookup | 4 | 19.95 ns | 19.63 ns | 0.98 | - → - | 1,216 B → 1,180 B |
| LinearScan | 4 | 14.63 ns | 12.13 ns | 0.83 | - → - | 641 B → 637 B |
| SampledHashTable | 4 | 12.37 ns | 12.10 ns | 0.98 | - → - | 766 B → 742 B |
| DictionaryLookup | 16 | 77.54 ns | 75.78 ns | 0.98 | - → - | 1,210 B → 1,194 B |
| LinearScan | 16 | 129.83 ns | 116.15 ns | 0.89 | - → - | 641 B → 628 B |
| SampledHashTable | 16 | 47.66 ns | 46.41 ns | 0.97 | - → - | 763 B → 741 B |
| DictionaryLookup | 32 | 150.36 ns | 146.70 ns | 0.98 | - → - | 1,198 B → 1,182 B |
| LinearScan | 32 | 552.56 ns | 498.55 ns | 0.90 | - → - | 656 B → 637 B |
| SampledHashTable | 32 | 112.69 ns | 109.73 ns | 0.97 | - → - | 770 B → 758 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.32 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method           | Job                 | Runtime   | Columns | Mean      | Error    | StdDev   | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |-------------------- |---------- |-------- |----------:|---------:|---------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| **DictionaryLookup** | **.NET 10.0**           | **.NET 10.0** | **4**       |  **19.95 ns** | **0.065 ns** | **0.096 ns** |  **19.81 ns** |  **20.15 ns** |  **20.06 ns** |  **1.00** |    **0.00** |   **1,216 B** |         **-** |          **NA** |
| LinearScan       | .NET 10.0           | .NET 10.0 | 4       |  14.63 ns | 0.551 ns | 0.824 ns |  13.45 ns |  15.64 ns |  15.53 ns |  0.73 |    0.04 |     641 B |         - |          NA |
| SampledHashTable | .NET 10.0           | .NET 10.0 | 4       |  12.37 ns | 0.078 ns | 0.106 ns |  12.22 ns |  12.51 ns |  12.48 ns |  0.62 |    0.01 |     766 B |         - |          NA |
|                  |                     |           |         |           |          |          |           |           |           |       |         |           |           |             |
| DictionaryLookup | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  19.63 ns | 0.058 ns | 0.084 ns |  19.49 ns |  19.79 ns |  19.72 ns |  1.00 |    0.00 |   1,180 B |         - |          NA |
| LinearScan       | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  12.13 ns | 0.047 ns | 0.069 ns |  11.99 ns |  12.23 ns |  12.20 ns |  0.62 |    0.00 |     637 B |         - |          NA |
| SampledHashTable | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  12.10 ns | 0.064 ns | 0.091 ns |  11.95 ns |  12.22 ns |  12.20 ns |  0.62 |    0.01 |     742 B |         - |          NA |
|                  |                     |           |         |           |          |          |           |           |           |       |         |           |           |             |
| **DictionaryLookup** | **.NET 10.0**           | **.NET 10.0** | **16**      |  **77.54 ns** | **0.193 ns** | **0.264 ns** |  **76.95 ns** |  **78.17 ns** |  **77.83 ns** |  **1.00** |    **0.00** |   **1,210 B** |         **-** |          **NA** |
| LinearScan       | .NET 10.0           | .NET 10.0 | 16      | 129.83 ns | 0.576 ns | 0.807 ns | 128.29 ns | 131.40 ns | 130.82 ns |  1.67 |    0.01 |     641 B |         - |          NA |
| SampledHashTable | .NET 10.0           | .NET 10.0 | 16      |  47.66 ns | 0.188 ns | 0.269 ns |  47.24 ns |  48.15 ns |  47.98 ns |  0.61 |    0.00 |     763 B |         - |          NA |
|                  |                     |           |         |           |          |          |           |           |           |       |         |           |           |             |
| DictionaryLookup | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  75.78 ns | 0.193 ns | 0.277 ns |  75.19 ns |  76.44 ns |  76.11 ns |  1.00 |    0.00 |   1,194 B |         - |          NA |
| LinearScan       | MediumRun-.NET 11.0 | .NET 11.0 | 16      | 116.15 ns | 0.364 ns | 0.545 ns | 114.98 ns | 117.12 ns | 116.78 ns |  1.53 |    0.01 |     628 B |         - |          NA |
| SampledHashTable | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  46.41 ns | 0.117 ns | 0.168 ns |  46.14 ns |  46.75 ns |  46.63 ns |  0.61 |    0.00 |     741 B |         - |          NA |
|                  |                     |           |         |           |          |          |           |           |           |       |         |           |           |             |
| **DictionaryLookup** | **.NET 10.0**           | **.NET 10.0** | **32**      | **150.36 ns** | **0.574 ns** | **0.786 ns** | **148.97 ns** | **152.47 ns** | **151.27 ns** |  **1.00** |    **0.00** |   **1,198 B** |         **-** |          **NA** |
| LinearScan       | .NET 10.0           | .NET 10.0 | 32      | 552.56 ns | 2.336 ns | 3.423 ns | 546.76 ns | 560.41 ns | 556.71 ns |  3.67 |    0.03 |     656 B |         - |          NA |
| SampledHashTable | .NET 10.0           | .NET 10.0 | 32      | 112.69 ns | 0.261 ns | 0.366 ns | 112.11 ns | 113.64 ns | 113.05 ns |  0.75 |    0.00 |     770 B |         - |          NA |
|                  |                     |           |         |           |          |          |           |           |           |       |         |           |           |             |
| DictionaryLookup | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 146.70 ns | 0.534 ns | 0.749 ns | 145.59 ns | 148.41 ns | 147.65 ns |  1.00 |    0.00 |   1,182 B |         - |          NA |
| LinearScan       | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 498.55 ns | 4.133 ns | 6.186 ns | 486.62 ns | 509.32 ns | 506.13 ns |  3.40 |    0.04 |     637 B |         - |          NA |
| SampledHashTable | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 109.73 ns | 0.891 ns | 1.306 ns | 107.77 ns | 113.32 ns | 111.47 ns |  0.75 |    0.01 |     758 B |         - |          NA |

### SampledNameTableSpanKeyBenchmark

net10 → net11 per row:

| Method | Columns | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|---|
| DictionaryAlternateLookup | 4 | 23.52 ns | 20.64 ns | 0.88 | - → - | 1,482 B → 1,210 B |
| FrozenAlternateLookup | 4 | 22.88 ns | 21.03 ns | 0.92 | - → - | 1,968 B → 1,143 B |
| SampledHashTable | 4 | 12.48 ns | 11.82 ns | 0.95 | - → - | 779 B → 751 B |
| DictionaryAlternateLookup | 16 | 84.40 ns | 79.26 ns | 0.94 | - → - | 1,466 B → 1,210 B |
| FrozenAlternateLookup | 16 | 72.58 ns | 74.21 ns | 1.02 | - → - | 2,034 B → 2,019 B |
| SampledHashTable | 16 | 48.09 ns | 46.61 ns | 0.97 | - → - | 779 B → 753 B |
| DictionaryAlternateLookup | 32 | 160.30 ns | 158.60 ns | 0.99 | - → - | 1,239 B → 1,221 B |
| FrozenAlternateLookup | 32 | 139.48 ns | 140.44 ns | 1.01 | - → - | 2,031 B → 2,016 B |
| SampledHashTable | 32 | 112.01 ns | 109.61 ns | 0.98 | - → - | 789 B → 772 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 69.52 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                    | Job                 | Runtime   | Columns | Mean      | Error    | StdDev   | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|-------------------------- |-------------------- |---------- |-------- |----------:|---------:|---------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| **DictionaryAlternateLookup** | **.NET 10.0**           | **.NET 10.0** | **4**       |  **23.52 ns** | **1.824 ns** | **2.617 ns** |  **21.26 ns** |  **21.01 ns** |  **26.51 ns** |  **26.35 ns** |  **1.00** |    **0.00** |   **1,482 B** |         **-** |          **NA** |
| FrozenAlternateLookup     | .NET 10.0           | .NET 10.0 | 4       |  22.88 ns | 0.090 ns | 0.132 ns |  22.92 ns |  22.61 ns |  23.15 ns |  23.04 ns |  0.98 |    0.11 |   1,968 B |         - |          NA |
| SampledHashTable          | .NET 10.0           | .NET 10.0 | 4       |  12.48 ns | 0.024 ns | 0.034 ns |  12.48 ns |  12.43 ns |  12.54 ns |  12.52 ns |  0.54 |    0.06 |     779 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |         |           |           |             |
| DictionaryAlternateLookup | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  20.64 ns | 0.095 ns | 0.136 ns |  20.63 ns |  20.44 ns |  20.94 ns |  20.81 ns |  1.00 |    0.00 |   1,210 B |         - |          NA |
| FrozenAlternateLookup     | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  21.03 ns | 0.140 ns | 0.209 ns |  21.05 ns |  20.70 ns |  21.39 ns |  21.28 ns |  1.02 |    0.01 |   1,143 B |         - |          NA |
| SampledHashTable          | MediumRun-.NET 11.0 | .NET 11.0 | 4       |  11.82 ns | 0.051 ns | 0.075 ns |  11.81 ns |  11.69 ns |  11.99 ns |  11.92 ns |  0.57 |    0.01 |     751 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |         |           |           |             |
| **DictionaryAlternateLookup** | **.NET 10.0**           | **.NET 10.0** | **16**      |  **84.40 ns** | **1.050 ns** | **1.539 ns** |  **84.91 ns** |  **82.03 ns** |  **86.41 ns** |  **86.08 ns** |  **1.00** |    **0.00** |   **1,466 B** |         **-** |          **NA** |
| FrozenAlternateLookup     | .NET 10.0           | .NET 10.0 | 16      |  72.58 ns | 0.832 ns | 1.219 ns |  73.10 ns |  70.71 ns |  74.39 ns |  73.91 ns |  0.86 |    0.02 |   2,034 B |         - |          NA |
| SampledHashTable          | .NET 10.0           | .NET 10.0 | 16      |  48.09 ns | 0.288 ns | 0.423 ns |  48.08 ns |  47.45 ns |  48.60 ns |  48.58 ns |  0.57 |    0.01 |     779 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |         |           |           |             |
| DictionaryAlternateLookup | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  79.26 ns | 0.268 ns | 0.384 ns |  79.30 ns |  78.49 ns |  80.02 ns |  79.74 ns |  1.00 |    0.00 |   1,210 B |         - |          NA |
| FrozenAlternateLookup     | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  74.21 ns | 0.589 ns | 0.845 ns |  74.23 ns |  72.99 ns |  75.44 ns |  75.13 ns |  0.94 |    0.01 |   2,019 B |         - |          NA |
| SampledHashTable          | MediumRun-.NET 11.0 | .NET 11.0 | 16      |  46.61 ns | 0.080 ns | 0.115 ns |  46.60 ns |  46.40 ns |  46.84 ns |  46.75 ns |  0.59 |    0.00 |     753 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |         |           |           |             |
| **DictionaryAlternateLookup** | **.NET 10.0**           | **.NET 10.0** | **32**      | **160.30 ns** | **0.831 ns** | **1.243 ns** | **160.32 ns** | **158.58 ns** | **162.62 ns** | **162.08 ns** |  **1.00** |    **0.00** |   **1,239 B** |         **-** |          **NA** |
| FrozenAlternateLookup     | .NET 10.0           | .NET 10.0 | 32      | 139.48 ns | 0.505 ns | 0.724 ns | 139.57 ns | 137.96 ns | 140.42 ns | 140.32 ns |  0.87 |    0.01 |   2,031 B |         - |          NA |
| SampledHashTable          | .NET 10.0           | .NET 10.0 | 32      | 112.01 ns | 0.284 ns | 0.388 ns | 111.90 ns | 111.40 ns | 112.90 ns | 112.61 ns |  0.70 |    0.01 |     789 B |         - |          NA |
|                           |                     |           |         |           |          |          |           |           |           |           |       |         |           |           |             |
| DictionaryAlternateLookup | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 158.60 ns | 1.377 ns | 1.931 ns | 157.94 ns | 156.81 ns | 164.94 ns | 160.64 ns |  1.00 |    0.00 |   1,221 B |         - |          NA |
| FrozenAlternateLookup     | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 140.44 ns | 0.798 ns | 1.144 ns | 140.39 ns | 138.21 ns | 142.52 ns | 141.91 ns |  0.89 |    0.01 |   2,016 B |         - |          NA |
| SampledHashTable          | MediumRun-.NET 11.0 | .NET 11.0 | 32      | 109.61 ns | 0.621 ns | 0.910 ns | 109.55 ns | 106.98 ns | 111.21 ns | 110.90 ns |  0.69 |    0.01 |     772 B |         - |          NA |

## Earlier record

- Verdict: adopted (implemented)
- string key: 0.60x (4 names) / 0.62x (16) / 0.75x (32) vs Dictionary
- span key: 0.59x (4) / 0.60x (16) / 0.75x (32) vs Dictionary AlternateLookup; beats FrozenDictionary AlternateLookup at every size
- Linear scan is on par at 4 names (0.62x, same as the table) but degrades fast: 1.77x at 16, 3.23x at 32
- Code size 692-706 B vs 1,081-1,110 B (Dictionary) / 2,126-2,177 B (Frozen)

## String key

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method           | Columns | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |-------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| **DictionaryLookup** | **4**       |  **20.08 ns** |  **0.061 ns** |  **0.088 ns** |  **20.08 ns** |  **19.88 ns** |  **20.25 ns** |  **20.19 ns** |  **1.00** |    **0.01** |   **1,081 B** |         **-** |          **NA** |
| LinearScan       | 4       |  12.39 ns |  0.087 ns |  0.125 ns |  12.39 ns |  12.16 ns |  12.65 ns |  12.52 ns |  0.62 |    0.01 |     523 B |         - |          NA |
| SampledHashTable | 4       |  11.98 ns |  0.029 ns |  0.042 ns |  11.97 ns |  11.92 ns |  12.06 ns |  12.04 ns |  0.60 |    0.00 |     692 B |         - |          NA |
|                  |         |           |           |           |           |           |           |           |       |         |           |           |             |
| **DictionaryLookup** | **16**      |  **76.51 ns** |  **0.408 ns** |  **0.598 ns** |  **76.59 ns** |  **75.38 ns** |  **77.65 ns** |  **77.18 ns** |  **1.00** |    **0.01** |   **1,110 B** |         **-** |          **NA** |
| LinearScan       | 16      | 135.39 ns |  4.518 ns |  6.031 ns | 139.89 ns | 127.94 ns | 141.92 ns | 141.62 ns |  1.77 |    0.08 |     567 B |         - |          NA |
| SampledHashTable | 16      |  47.79 ns |  0.623 ns |  0.852 ns |  47.48 ns |  47.01 ns |  50.75 ns |  48.65 ns |  0.62 |    0.01 |     706 B |         - |          NA |
|                  |         |           |           |           |           |           |           |           |       |         |           |           |             |
| **DictionaryLookup** | **32**      | **150.13 ns** |  **0.911 ns** |  **1.364 ns** | **150.08 ns** | **148.15 ns** | **153.61 ns** | **152.28 ns** |  **1.00** |    **0.01** |   **1,102 B** |         **-** |          **NA** |
| LinearScan       | 32      | 485.10 ns | 32.674 ns | 44.724 ns | 468.34 ns | 458.59 ns | 667.58 ns | 516.85 ns |  3.23 |    0.29 |     557 B |         - |          NA |
| SampledHashTable | 32      | 113.02 ns |  0.488 ns |  0.731 ns | 113.04 ns | 111.88 ns | 114.90 ns | 113.90 ns |  0.75 |    0.01 |     697 B |         - |          NA |

## Span key (.NET 9+ AlternateLookup comparison)

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                    | Columns | Mean      | Error    | StdDev   | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|-------------------------- |-------- |----------:|---------:|---------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| **DictionaryAlternateLookup** | **4**       |  **20.30 ns** | **0.201 ns** | **0.275 ns** |  **20.01 ns** |  **21.36 ns** |  **20.45 ns** |  **1.00** |    **0.02** |   **1,700 B** |         **-** |          **NA** |
| FrozenAlternateLookup     | 4       |  20.97 ns | 0.426 ns | 0.597 ns |  20.44 ns |  23.56 ns |  21.45 ns |  1.03 |    0.03 |   2,126 B |         - |          NA |
| SampledHashTable          | 4       |  11.89 ns | 0.043 ns | 0.061 ns |  11.77 ns |  12.00 ns |  11.99 ns |  0.59 |    0.01 |     693 B |         - |          NA |
|                           |         |           |          |          |           |           |           |       |         |           |           |             |
| **DictionaryAlternateLookup** | **16**      |  **79.29 ns** | **1.351 ns** | **1.938 ns** |  **77.27 ns** |  **84.70 ns** |  **82.25 ns** |  **1.00** |    **0.03** |   **1,752 B** |         **-** |          **NA** |
| FrozenAlternateLookup     | 16      |  71.21 ns | 0.439 ns | 0.586 ns |  70.26 ns |  72.67 ns |  72.06 ns |  0.90 |    0.02 |   2,177 B |         - |          NA |
| SampledHashTable          | 16      |  47.42 ns | 0.185 ns | 0.277 ns |  46.90 ns |  48.10 ns |  47.76 ns |  0.60 |    0.01 |     706 B |         - |          NA |
|                           |         |           |          |          |           |           |           |       |         |           |           |             |
| **DictionaryAlternateLookup** | **32**      | **156.09 ns** | **0.464 ns** | **0.636 ns** | **154.96 ns** | **157.44 ns** | **156.90 ns** |  **1.00** |    **0.01** |   **1,757 B** |         **-** |          **NA** |
| FrozenAlternateLookup     | 32      | 139.09 ns | 0.512 ns | 0.718 ns | 137.81 ns | 140.81 ns | 139.81 ns |  0.89 |    0.01 |   2,136 B |         - |          NA |
| SampledHashTable          | 32      | 117.18 ns | 5.652 ns | 8.459 ns | 111.33 ns | 140.87 ns | 128.63 ns |  0.75 |    0.05 |     694 B |         - |          NA |
