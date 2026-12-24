# DSP-07: Processing chains composed through type arguments

## Struct chains (2026-12-22, HX 370)

- Verdict: **adopted** - a chain of structs holding the next stage as a type argument unrolls into one loop
- 4-stage chain on net11: hand-written 0.337, delegates 5.889, interface array 4.516, struct 0.574 ns. net10 is the same
  order (0.343 / 5.596 / 4.388 / 0.574)
- 1,024 items on net11: loop 229.2, LINQ 590.6 / 48 B, delegates 434.5, struct 266.7 ns. net10: LINQ 717.5 (Error 92),
  delegates 456.4, struct 267.6
- NativeAOT widens the gap of the query and narrows the gap of the chain: 1,024 items loop 215.3, LINQ 8,568 / 88 B, delegates 1,500, struct 237.7 ns; chain
  delegates 3.049, interface array 1.310, struct 0.575 ns
- The JIT rows of the NativeAOT run agree; there `StructOperators` at 1,024 items reads 299.9 ± 22.9 ns (min 266.8)

### StructChainBenchmark (net10 / net11)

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
| Method         | Job                 | Runtime   | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|--------------- |-------------------- |---------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| HandWritten    | .NET 10.0           | .NET 10.0 | 0.3431 ns | 0.0029 ns | 0.0043 ns | 0.3422 ns | 0.3369 ns | 0.3513 ns | 0.3484 ns |  1.00 |    0.00 |      47 B |         - |          NA |
| DelegateChain  | .NET 10.0           | .NET 10.0 | 5.5964 ns | 0.1052 ns | 0.1509 ns | 5.5262 ns | 5.4077 ns | 5.7928 ns | 5.7657 ns | 16.31 |    0.48 |     251 B |         - |          NA |
| InterfaceArray | .NET 10.0           | .NET 10.0 | 4.3875 ns | 0.0392 ns | 0.0586 ns | 4.3821 ns | 4.3064 ns | 4.4864 ns | 4.4619 ns | 12.79 |    0.23 |     114 B |         - |          NA |
| StructChain    | .NET 10.0           | .NET 10.0 | 0.5739 ns | 0.0010 ns | 0.0014 ns | 0.5739 ns | 0.5712 ns | 0.5770 ns | 0.5755 ns |  1.67 |    0.02 |      51 B |         - |          NA |
|                |                     |           |           |           |           |           |           |           |           |       |         |           |           |             |
| HandWritten    | MediumRun-.NET 11.0 | .NET 11.0 | 0.3367 ns | 0.0023 ns | 0.0032 ns | 0.3368 ns | 0.3313 ns | 0.3423 ns | 0.3405 ns |  1.00 |    0.00 |      47 B |         - |          NA |
| DelegateChain  | MediumRun-.NET 11.0 | .NET 11.0 | 5.8894 ns | 0.2360 ns | 0.3385 ns | 5.8842 ns | 5.5208 ns | 6.2770 ns | 6.2469 ns | 17.49 |    1.00 |     245 B |         - |          NA |
| InterfaceArray | MediumRun-.NET 11.0 | .NET 11.0 | 4.5159 ns | 0.1460 ns | 0.1998 ns | 4.6720 ns | 4.2912 ns | 4.7414 ns | 4.7213 ns | 13.41 |    0.60 |     114 B |         - |          NA |
| StructChain    | MediumRun-.NET 11.0 | .NET 11.0 | 0.5738 ns | 0.0012 ns | 0.0017 ns | 0.5739 ns | 0.5705 ns | 0.5766 ns | 0.5760 ns |  1.70 |    0.02 |      51 B |         - |          NA |

### StructQueryBenchmark (net10 / net11)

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
| Method            | Job                 | Runtime   | Length | Mean       | Error      | StdDev      | Median     | Min        | Max        | P90        | Ratio | RatioSD | Code Size | Gen0   | Allocated | Alloc Ratio |
|------------------ |-------------------- |---------- |------- |-----------:|-----------:|------------:|-----------:|-----------:|-----------:|-----------:|------:|--------:|----------:|-------:|----------:|------------:|
| **Loop**              | **.NET 10.0**           | **.NET 10.0** | **16**     |   **4.311 ns** |  **0.0274 ns** |   **0.0402 ns** |   **4.306 ns** |   **4.239 ns** |   **4.402 ns** |   **4.362 ns** |  **1.00** |    **0.00** |      **62 B** |      **-** |         **-** |          **NA** |
| Linq              | .NET 10.0           | .NET 10.0 | 16     |  16.997 ns |  0.0857 ns |   0.1257 ns |  16.992 ns |  16.833 ns |  17.335 ns |  17.143 ns |  3.94 |    0.05 |   1,355 B | 0.0057 |      48 B |          NA |
| DelegateOperators | .NET 10.0           | .NET 10.0 | 16     |   7.289 ns |  0.0259 ns |   0.0363 ns |   7.282 ns |   7.232 ns |   7.387 ns |   7.326 ns |  1.69 |    0.02 |     433 B |      - |         - |          NA |
| StructOperators   | .NET 10.0           | .NET 10.0 | 16     |   5.279 ns |  0.4493 ns |   0.6586 ns |   4.760 ns |   4.530 ns |   6.130 ns |   6.013 ns |  1.22 |    0.15 |      53 B |      - |         - |          NA |
|                   |                     |           |        |            |            |             |            |            |            |            |       |         |           |        |           |             |
| Loop              | MediumRun-.NET 11.0 | .NET 11.0 | 16     |   4.337 ns |  0.0361 ns |   0.0541 ns |   4.342 ns |   4.223 ns |   4.418 ns |   4.404 ns |  1.00 |    0.00 |      62 B |      - |         - |          NA |
| Linq              | MediumRun-.NET 11.0 | .NET 11.0 | 16     |  15.192 ns |  0.0450 ns |   0.0645 ns |  15.186 ns |  15.076 ns |  15.318 ns |  15.272 ns |  3.50 |    0.05 |   1,360 B | 0.0057 |      48 B |          NA |
| DelegateOperators | MediumRun-.NET 11.0 | .NET 11.0 | 16     |   7.412 ns |  0.0864 ns |   0.1294 ns |   7.415 ns |   7.224 ns |   7.642 ns |   7.609 ns |  1.71 |    0.04 |     433 B |      - |         - |          NA |
| StructOperators   | MediumRun-.NET 11.0 | .NET 11.0 | 16     |   5.298 ns |  0.4410 ns |   0.6464 ns |   4.771 ns |   4.548 ns |   6.038 ns |   5.991 ns |  1.22 |    0.15 |      53 B |      - |         - |          NA |
|                   |                     |           |        |            |            |             |            |            |            |            |       |         |           |        |           |             |
| **Loop**              | **.NET 10.0**           | **.NET 10.0** | **1024**   | **229.194 ns** |  **1.2310 ns** |   **1.8043 ns** | **229.354 ns** | **226.353 ns** | **232.324 ns** | **231.769 ns** |  **1.00** |    **0.00** |      **61 B** |      **-** |         **-** |          **NA** |
| Linq              | .NET 10.0           | .NET 10.0 | 1024   | 717.473 ns | 92.0852 ns | 134.9773 ns | 595.719 ns | 582.077 ns | 858.650 ns | 856.071 ns |  3.13 |    0.58 |   1,373 B | 0.0057 |      48 B |          NA |
| DelegateOperators | .NET 10.0           | .NET 10.0 | 1024   | 456.396 ns |  2.7016 ns |   3.8745 ns | 456.263 ns | 449.241 ns | 466.026 ns | 460.749 ns |  1.99 |    0.02 |     433 B |      - |         - |          NA |
| StructOperators   | .NET 10.0           | .NET 10.0 | 1024   | 267.595 ns |  1.5007 ns |   2.2462 ns | 267.633 ns | 263.570 ns | 272.649 ns | 269.780 ns |  1.17 |    0.01 |      65 B |      - |         - |          NA |
|                   |                     |           |        |            |            |             |            |            |            |            |       |         |           |        |           |             |
| Loop              | MediumRun-.NET 11.0 | .NET 11.0 | 1024   | 229.248 ns |  2.2833 ns |   3.3468 ns | 229.196 ns | 219.116 ns | 234.637 ns | 232.816 ns |  1.00 |    0.00 |      61 B |      - |         - |          NA |
| Linq              | MediumRun-.NET 11.0 | .NET 11.0 | 1024   | 590.589 ns |  1.9313 ns |   2.8906 ns | 590.819 ns | 582.816 ns | 595.058 ns | 594.252 ns |  2.58 |    0.04 |   1,378 B | 0.0057 |      48 B |          NA |
| DelegateOperators | MediumRun-.NET 11.0 | .NET 11.0 | 1024   | 434.517 ns |  1.5893 ns |   2.3296 ns | 434.503 ns | 428.334 ns | 439.851 ns | 437.103 ns |  1.90 |    0.03 |     433 B |      - |         - |          NA |
| StructOperators   | MediumRun-.NET 11.0 | .NET 11.0 | 1024   | 266.733 ns |  0.9434 ns |   1.3828 ns | 266.577 ns | 264.273 ns | 269.628 ns | 268.671 ns |  1.16 |    0.02 |      65 B |      - |         - |          NA |

### StructChainBenchmark (NativeAOT)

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
| Method         | Job                 | Runtime        | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------- |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| HandWritten    | MediumRun-.NET 11.0 | .NET 11.0      | 0.3359 ns | 0.0034 ns | 0.0050 ns | 0.3351 ns | 0.3302 ns | 0.3508 ns | 0.3425 ns |  1.00 |    0.00 |         - |          NA |
| DelegateChain  | MediumRun-.NET 11.0 | .NET 11.0      | 4.7302 ns | 0.6071 ns | 0.8899 ns | 3.9348 ns | 3.8373 ns | 5.7986 ns | 5.6893 ns | 14.09 |    2.61 |         - |          NA |
| InterfaceArray | MediumRun-.NET 11.0 | .NET 11.0      | 4.3867 ns | 0.0404 ns | 0.0592 ns | 4.3865 ns | 4.3020 ns | 4.4871 ns | 4.4670 ns | 13.06 |    0.26 |         - |          NA |
| StructChain    | MediumRun-.NET 11.0 | .NET 11.0      | 0.5741 ns | 0.0021 ns | 0.0030 ns | 0.5735 ns | 0.5697 ns | 0.5814 ns | 0.5783 ns |  1.71 |    0.03 |         - |          NA |
|                |                     |                |           |           |           |           |           |           |           |       |         |           |             |
| HandWritten    | NativeAOT 11.0      | NativeAOT 11.0 | 0.3340 ns | 0.0010 ns | 0.0015 ns | 0.3341 ns | 0.3315 ns | 0.3370 ns | 0.3362 ns |  1.00 |    0.00 |         - |          NA |
| DelegateChain  | NativeAOT 11.0      | NativeAOT 11.0 | 3.0489 ns | 0.0161 ns | 0.0242 ns | 3.0484 ns | 2.9986 ns | 3.1097 ns | 3.0791 ns |  9.13 |    0.08 |         - |          NA |
| InterfaceArray | NativeAOT 11.0      | NativeAOT 11.0 | 1.3101 ns | 0.0085 ns | 0.0122 ns | 1.3092 ns | 1.2860 ns | 1.3414 ns | 1.3232 ns |  3.92 |    0.04 |         - |          NA |
| StructChain    | NativeAOT 11.0      | NativeAOT 11.0 | 0.5747 ns | 0.0012 ns | 0.0017 ns | 0.5744 ns | 0.5727 ns | 0.5799 ns | 0.5767 ns |  1.72 |    0.01 |         - |          NA |

### StructQueryBenchmark (NativeAOT)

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
| Method            | Job                 | Runtime        | Length | Mean         | Error      | StdDev     | Median       | Min          | Max          | P90          | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------ |-------------------- |--------------- |------- |-------------:|-----------:|-----------:|-------------:|-------------:|-------------:|-------------:|------:|--------:|-------:|----------:|------------:|
| **Loop**              | **MediumRun-.NET 11.0** | **.NET 11.0**      | **16**     |     **4.340 ns** |  **0.0383 ns** |  **0.0549 ns** |     **4.335 ns** |     **4.237 ns** |     **4.468 ns** |     **4.412 ns** |  **1.00** |    **0.00** |      **-** |         **-** |          **NA** |
| Linq              | MediumRun-.NET 11.0 | .NET 11.0      | 16     |    15.168 ns |  0.0553 ns |  0.0810 ns |    15.171 ns |    15.054 ns |    15.373 ns |    15.258 ns |  3.50 |    0.05 | 0.0057 |      48 B |          NA |
| DelegateOperators | MediumRun-.NET 11.0 | .NET 11.0      | 16     |     7.275 ns |  0.0286 ns |  0.0419 ns |     7.288 ns |     7.204 ns |     7.362 ns |     7.314 ns |  1.68 |    0.02 |      - |         - |          NA |
| StructOperators   | MediumRun-.NET 11.0 | .NET 11.0      | 16     |     4.708 ns |  0.0413 ns |  0.0605 ns |     4.703 ns |     4.587 ns |     4.826 ns |     4.774 ns |  1.08 |    0.02 |      - |         - |          NA |
|                   |                     |                |        |              |            |            |              |              |              |              |       |         |        |           |             |
| Loop              | NativeAOT 11.0      | NativeAOT 11.0 | 16     |     4.876 ns |  0.0528 ns |  0.0791 ns |     4.896 ns |     4.710 ns |     5.011 ns |     4.976 ns |  1.00 |    0.00 |      - |         - |          NA |
| Linq              | NativeAOT 11.0      | NativeAOT 11.0 | 16     |   112.059 ns |  0.4261 ns |  0.6245 ns |   111.989 ns |   111.061 ns |   113.352 ns |   112.886 ns | 22.99 |    0.39 | 0.0105 |      88 B |          NA |
| DelegateOperators | NativeAOT 11.0      | NativeAOT 11.0 | 16     |    24.355 ns |  0.1365 ns |  0.2043 ns |    24.311 ns |    24.021 ns |    24.763 ns |    24.658 ns |  5.00 |    0.09 |      - |         - |          NA |
| StructOperators   | NativeAOT 11.0      | NativeAOT 11.0 | 16     |     4.942 ns |  0.0677 ns |  0.0993 ns |     4.915 ns |     4.783 ns |     5.165 ns |     5.081 ns |  1.01 |    0.03 |      - |         - |          NA |
|                   |                     |                |        |              |            |            |              |              |              |              |       |         |        |           |             |
| **Loop**              | **MediumRun-.NET 11.0** | **.NET 11.0**      | **1024**   |   **228.953 ns** |  **1.2498 ns** |  **1.7924 ns** |   **228.912 ns** |   **225.123 ns** |   **232.605 ns** |   **230.884 ns** |  **1.00** |    **0.00** |      **-** |         **-** |          **NA** |
| Linq              | MediumRun-.NET 11.0 | .NET 11.0      | 1024   |   586.397 ns |  3.2224 ns |  4.6215 ns |   585.827 ns |   579.156 ns |   598.942 ns |   592.088 ns |  2.56 |    0.03 | 0.0057 |      48 B |          NA |
| DelegateOperators | MediumRun-.NET 11.0 | .NET 11.0      | 1024   |   453.961 ns |  2.0553 ns |  3.0763 ns |   453.830 ns |   447.641 ns |   459.598 ns |   458.699 ns |  1.98 |    0.02 |      - |         - |          NA |
| StructOperators   | MediumRun-.NET 11.0 | .NET 11.0      | 1024   |   299.945 ns | 22.9297 ns | 32.8850 ns |   272.974 ns |   266.832 ns |   337.525 ns |   335.677 ns |  1.31 |    0.14 |      - |         - |          NA |
|                   |                     |                |        |              |            |            |              |              |              |              |       |         |        |           |             |
| Loop              | NativeAOT 11.0      | NativeAOT 11.0 | 1024   |   215.316 ns |  1.0248 ns |  1.4697 ns |   215.107 ns |   212.946 ns |   218.975 ns |   216.803 ns |  1.00 |    0.00 |      - |         - |          NA |
| Linq              | NativeAOT 11.0      | NativeAOT 11.0 | 1024   | 8,567.630 ns | 39.8394 ns | 59.6297 ns | 8,562.224 ns | 8,452.487 ns | 8,731.392 ns | 8,644.235 ns | 39.79 |    0.38 |      - |      88 B |          NA |
| DelegateOperators | NativeAOT 11.0      | NativeAOT 11.0 | 1024   | 1,499.637 ns | 10.0933 ns | 14.7946 ns | 1,498.366 ns | 1,468.899 ns | 1,525.529 ns | 1,521.751 ns |  6.97 |    0.08 |      - |         - |          NA |
| StructOperators   | NativeAOT 11.0      | NativeAOT 11.0 | 1024   |   237.675 ns |  0.9329 ns |  1.3379 ns |   237.593 ns |   235.073 ns |   241.076 ns |   239.157 ns |  1.10 |    0.01 |      - |         - |          NA |
