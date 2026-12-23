# TXT-12: Formatting whole and two-decimal double values ahead of time

## Ahead-of-time formatting (2026-12-22, HX 370)

- Verdict: **adopted with a condition** - whole numbers and two decimals become 0.07-0.16x on the JIT and 0.09-0.16x on
  NativeAOT; with the default format, full-precision values pay for the check
- Default format, full-precision values: net10 61.159 → 62.070 ns and NativeAOT 77.431 → 78.154 ns (disjoint), net11
  59.651 → 60.144 ns (overlap, code size differs). Break-even: 4% of the values whole or two-decimal on net10 (2% on AOT)
- `WholeShortcut` handles whole numbers only (2.98 ns) and does nothing for two decimals
- The JIT rows of the NativeAOT run agree with the net11 rows below (Full: 59.866 vs 60.957 ns, disjoint there)

### DoubleFormatterBenchmark (net10 / net11)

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
| Method         | Job                 | Runtime   | Kind        | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|--------------- |-------------------- |---------- |------------ |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| **Standard**       | **.NET 10.0**           | **.NET 10.0** | **Whole**       | **32.173 ns** | **0.1770 ns** | **0.2538 ns** | **32.132 ns** | **31.717 ns** | **32.694 ns** | **32.531 ns** |  **1.00** |    **0.00** |  **16,593 B** |         **-** |          **NA** |
| WholeShortcut  | .NET 10.0           | .NET 10.0 | Whole       |  3.082 ns | 0.0083 ns | 0.0117 ns |  3.082 ns |  3.062 ns |  3.106 ns |  3.098 ns |  0.10 |    0.00 |   1,178 B |         - |          NA |
| ScaledShortcut | .NET 10.0           | .NET 10.0 | Whole       |  4.746 ns | 0.0125 ns | 0.0175 ns |  4.749 ns |  4.715 ns |  4.788 ns |  4.762 ns |  0.15 |    0.00 |   1,550 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |         |           |           |             |
| Standard       | MediumRun-.NET 11.0 | .NET 11.0 | Whole       | 30.281 ns | 0.2797 ns | 0.4011 ns | 30.216 ns | 29.762 ns | 31.302 ns | 30.731 ns |  1.00 |    0.00 |  17,114 B |         - |          NA |
| WholeShortcut  | MediumRun-.NET 11.0 | .NET 11.0 | Whole       |  2.979 ns | 0.0075 ns | 0.0108 ns |  2.980 ns |  2.958 ns |  2.996 ns |  2.991 ns |  0.10 |    0.00 |   1,371 B |         - |          NA |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0 | Whole       |  4.857 ns | 0.1499 ns | 0.2150 ns |  4.730 ns |  4.611 ns |  5.133 ns |  5.098 ns |  0.16 |    0.01 |   1,707 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |         |           |           |             |
| **Standard**       | **.NET 10.0**           | **.NET 10.0** | **TwoDecimals** | **39.986 ns** | **0.1909 ns** | **0.2738 ns** | **39.913 ns** | **39.521 ns** | **40.636 ns** | **40.268 ns** |  **1.00** |    **0.00** |  **16,898 B** |         **-** |          **NA** |
| WholeShortcut  | .NET 10.0           | .NET 10.0 | TwoDecimals | 40.318 ns | 0.2768 ns | 0.4058 ns | 40.334 ns | 39.504 ns | 41.286 ns | 40.832 ns |  1.01 |    0.01 |  17,692 B |         - |          NA |
| ScaledShortcut | .NET 10.0           | .NET 10.0 | TwoDecimals |  6.022 ns | 0.0226 ns | 0.0324 ns |  6.018 ns |  5.972 ns |  6.091 ns |  6.067 ns |  0.15 |    0.00 |   1,547 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |         |           |           |             |
| Standard       | MediumRun-.NET 11.0 | .NET 11.0 | TwoDecimals | 37.519 ns | 0.1265 ns | 0.1854 ns | 37.510 ns | 37.197 ns | 37.821 ns | 37.717 ns |  1.00 |    0.00 |  20,162 B |         - |          NA |
| WholeShortcut  | MediumRun-.NET 11.0 | .NET 11.0 | TwoDecimals | 37.580 ns | 0.2266 ns | 0.3392 ns | 37.498 ns | 37.071 ns | 38.309 ns | 37.998 ns |  1.00 |    0.01 |  19,281 B |         - |          NA |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0 | TwoDecimals |  6.065 ns | 0.0153 ns | 0.0210 ns |  6.065 ns |  6.028 ns |  6.112 ns |  6.090 ns |  0.16 |    0.00 |   1,734 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |         |           |           |             |
| **Standard**       | **.NET 10.0**           | **.NET 10.0** | **Full**        | **61.159 ns** | **0.2502 ns** | **0.3667 ns** | **61.121 ns** | **60.290 ns** | **61.765 ns** | **61.639 ns** |  **1.00** |    **0.00** |  **20,884 B** |         **-** |          **NA** |
| WholeShortcut  | .NET 10.0           | .NET 10.0 | Full        | 61.464 ns | 0.4199 ns | 0.6022 ns | 61.273 ns | 60.872 ns | 63.758 ns | 61.797 ns |  1.01 |    0.01 |  21,701 B |         - |          NA |
| ScaledShortcut | .NET 10.0           | .NET 10.0 | Full        | 62.070 ns | 0.3458 ns | 0.5068 ns | 62.115 ns | 61.241 ns | 63.495 ns | 62.697 ns |  1.01 |    0.01 |  21,103 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |         |           |           |             |
| Standard       | MediumRun-.NET 11.0 | .NET 11.0 | Full        | 59.651 ns | 1.0004 ns | 1.4347 ns | 59.630 ns | 57.974 ns | 61.812 ns | 61.236 ns |  1.00 |    0.00 |  20,652 B |         - |          NA |
| WholeShortcut  | MediumRun-.NET 11.0 | .NET 11.0 | Full        | 60.109 ns | 0.5821 ns | 0.8713 ns | 60.210 ns | 58.886 ns | 61.854 ns | 61.241 ns |  1.01 |    0.03 |  22,205 B |         - |          NA |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0 | Full        | 60.144 ns | 1.1119 ns | 1.6642 ns | 60.203 ns | 58.024 ns | 62.309 ns | 62.121 ns |  1.01 |    0.04 |  18,599 B |         - |          NA |

### DoubleTwoDecimalsBenchmark (net10 / net11)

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
| Method         | Job                 | Runtime   | Kind        | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | Code Size | Allocated | Alloc Ratio |
|--------------- |-------------------- |---------- |------------ |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|----------:|------------:|
| **Standard**       | **.NET 10.0**           | **.NET 10.0** | **Whole**       | **64.854 ns** | **0.2080 ns** | **0.2982 ns** | **64.868 ns** | **64.268 ns** | **65.524 ns** | **65.146 ns** |  **1.00** |  **18,011 B** |         **-** |          **NA** |
| ScaledShortcut | .NET 10.0           | .NET 10.0 | Whole       |  4.477 ns | 0.0299 ns | 0.0429 ns |  4.472 ns |  4.418 ns |  4.569 ns |  4.541 ns |  0.07 |   1,567 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |           |           |             |
| Standard       | MediumRun-.NET 11.0 | .NET 11.0 | Whole       | 58.485 ns | 0.2586 ns | 0.3791 ns | 58.536 ns | 57.665 ns | 59.533 ns | 58.799 ns |  1.00 |  19,215 B |         - |          NA |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0 | Whole       |  4.360 ns | 0.0163 ns | 0.0234 ns |  4.355 ns |  4.324 ns |  4.415 ns |  4.395 ns |  0.07 |   2,254 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |           |           |             |
| **Standard**       | **.NET 10.0**           | **.NET 10.0** | **TwoDecimals** | **60.781 ns** | **0.5393 ns** | **0.8072 ns** | **60.744 ns** | **59.681 ns** | **62.184 ns** | **61.769 ns** |  **1.00** |  **16,603 B** |         **-** |          **NA** |
| ScaledShortcut | .NET 10.0           | .NET 10.0 | TwoDecimals |  5.926 ns | 0.0159 ns | 0.0223 ns |  5.925 ns |  5.888 ns |  5.993 ns |  5.949 ns |  0.10 |   1,572 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |           |           |             |
| Standard       | MediumRun-.NET 11.0 | .NET 11.0 | TwoDecimals | 58.696 ns | 0.5432 ns | 0.7615 ns | 59.184 ns | 57.577 ns | 59.566 ns | 59.522 ns |  1.00 |  13,409 B |         - |          NA |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0 | TwoDecimals |  5.958 ns | 0.0172 ns | 0.0241 ns |  5.953 ns |  5.921 ns |  6.031 ns |  5.988 ns |  0.10 |   1,787 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |           |           |             |
| **Standard**       | **.NET 10.0**           | **.NET 10.0** | **Full**        | **57.193 ns** | **0.3451 ns** | **0.5059 ns** | **57.146 ns** | **56.464 ns** | **58.688 ns** | **57.891 ns** |  **1.00** |  **14,379 B** |         **-** |          **NA** |
| ScaledShortcut | .NET 10.0           | .NET 10.0 | Full        |  5.930 ns | 0.0208 ns | 0.0311 ns |  5.924 ns |  5.880 ns |  6.009 ns |  5.977 ns |  0.10 |   1,560 B |         - |          NA |
|                |                     |           |             |           |           |           |           |           |           |           |       |           |           |             |
| Standard       | MediumRun-.NET 11.0 | .NET 11.0 | Full        | 55.144 ns | 0.4285 ns | 0.6282 ns | 54.995 ns | 54.241 ns | 56.249 ns | 55.855 ns |  1.00 |  13,859 B |         - |          NA |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0 | Full        |  5.944 ns | 0.0146 ns | 0.0210 ns |  5.941 ns |  5.908 ns |  5.988 ns |  5.974 ns |  0.11 |   1,816 B |         - |          NA |

### DoubleFormatterBenchmark (NativeAOT)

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
| Method         | Job                 | Runtime        | Kind        | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------- |-------------------- |--------------- |------------ |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| **Standard**       | **MediumRun-.NET 11.0** | **.NET 11.0**      | **Whole**       | **29.853 ns** | **0.0841 ns** | **0.1151 ns** | **29.858 ns** | **29.651 ns** | **30.079 ns** | **29.996 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| WholeShortcut  | MediumRun-.NET 11.0 | .NET 11.0      | Whole       |  2.965 ns | 0.0078 ns | 0.0112 ns |  2.964 ns |  2.946 ns |  2.997 ns |  2.976 ns |  0.10 |    0.00 |         - |          NA |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0      | Whole       |  4.593 ns | 0.0152 ns | 0.0223 ns |  4.590 ns |  4.564 ns |  4.651 ns |  4.624 ns |  0.15 |    0.00 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |         |           |             |
| Standard       | NativeAOT 11.0      | NativeAOT 11.0 | Whole       | 50.359 ns | 0.2146 ns | 0.3077 ns | 50.304 ns | 49.812 ns | 51.352 ns | 50.740 ns |  1.00 |    0.00 |         - |          NA |
| WholeShortcut  | NativeAOT 11.0      | NativeAOT 11.0 | Whole       |  4.632 ns | 0.0847 ns | 0.1268 ns |  4.600 ns |  4.513 ns |  5.030 ns |  4.832 ns |  0.09 |    0.00 |         - |          NA |
| ScaledShortcut | NativeAOT 11.0      | NativeAOT 11.0 | Whole       |  7.920 ns | 0.0218 ns | 0.0327 ns |  7.926 ns |  7.861 ns |  7.982 ns |  7.961 ns |  0.16 |    0.00 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |         |           |             |
| **Standard**       | **MediumRun-.NET 11.0** | **.NET 11.0**      | **TwoDecimals** | **37.277 ns** | **0.1294 ns** | **0.1815 ns** | **37.274 ns** | **36.980 ns** | **37.781 ns** | **37.499 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| WholeShortcut  | MediumRun-.NET 11.0 | .NET 11.0      | TwoDecimals | 37.220 ns | 0.1967 ns | 0.2883 ns | 37.309 ns | 36.757 ns | 37.742 ns | 37.505 ns |  1.00 |    0.01 |         - |          NA |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0      | TwoDecimals |  6.019 ns | 0.0174 ns | 0.0255 ns |  6.023 ns |  5.979 ns |  6.082 ns |  6.050 ns |  0.16 |    0.00 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |         |           |             |
| Standard       | NativeAOT 11.0      | NativeAOT 11.0 | TwoDecimals | 61.637 ns | 0.1739 ns | 0.2548 ns | 61.618 ns | 61.098 ns | 62.052 ns | 61.939 ns |  1.00 |    0.00 |         - |          NA |
| WholeShortcut  | NativeAOT 11.0      | NativeAOT 11.0 | TwoDecimals | 62.147 ns | 0.1910 ns | 0.2739 ns | 62.127 ns | 61.747 ns | 62.917 ns | 62.498 ns |  1.01 |    0.01 |         - |          NA |
| ScaledShortcut | NativeAOT 11.0      | NativeAOT 11.0 | TwoDecimals |  7.178 ns | 0.0259 ns | 0.0379 ns |  7.181 ns |  7.093 ns |  7.273 ns |  7.224 ns |  0.12 |    0.00 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |         |           |             |
| **Standard**       | **MediumRun-.NET 11.0** | **.NET 11.0**      | **Full**        | **59.866 ns** | **0.6628 ns** | **0.9715 ns** | **60.425 ns** | **58.444 ns** | **60.992 ns** | **60.943 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| WholeShortcut  | MediumRun-.NET 11.0 | .NET 11.0      | Full        | 59.943 ns | 0.5926 ns | 0.8499 ns | 60.237 ns | 58.808 ns | 61.337 ns | 61.056 ns |  1.00 |    0.02 |         - |          NA |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0      | Full        | 60.957 ns | 0.2085 ns | 0.3057 ns | 60.984 ns | 60.399 ns | 61.618 ns | 61.352 ns |  1.02 |    0.02 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |         |           |             |
| Standard       | NativeAOT 11.0      | NativeAOT 11.0 | Full        | 77.431 ns | 0.3552 ns | 0.5316 ns | 77.277 ns | 76.456 ns | 78.859 ns | 78.004 ns |  1.00 |    0.00 |         - |          NA |
| WholeShortcut  | NativeAOT 11.0      | NativeAOT 11.0 | Full        | 78.951 ns | 0.3029 ns | 0.4440 ns | 78.887 ns | 78.264 ns | 80.075 ns | 79.502 ns |  1.02 |    0.01 |         - |          NA |
| ScaledShortcut | NativeAOT 11.0      | NativeAOT 11.0 | Full        | 78.154 ns | 0.2486 ns | 0.3565 ns | 78.130 ns | 77.633 ns | 79.244 ns | 78.573 ns |  1.01 |    0.01 |         - |          NA |

### DoubleTwoDecimalsBenchmark (NativeAOT)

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
| Method         | Job                 | Runtime        | Kind        | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | Allocated | Alloc Ratio |
|--------------- |-------------------- |--------------- |------------ |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|------------:|
| **Standard**       | **MediumRun-.NET 11.0** | **.NET 11.0**      | **Whole**       | **59.476 ns** | **0.2944 ns** | **0.4406 ns** | **59.417 ns** | **58.507 ns** | **60.596 ns** | **60.016 ns** |  **1.00** |         **-** |          **NA** |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0      | Whole       |  4.328 ns | 0.0142 ns | 0.0200 ns |  4.329 ns |  4.298 ns |  4.361 ns |  4.353 ns |  0.07 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |           |             |
| Standard       | NativeAOT 11.0      | NativeAOT 11.0 | Whole       | 95.043 ns | 0.2728 ns | 0.4083 ns | 95.072 ns | 94.388 ns | 95.722 ns | 95.708 ns |  1.00 |         - |          NA |
| ScaledShortcut | NativeAOT 11.0      | NativeAOT 11.0 | Whole       |  8.518 ns | 0.5048 ns | 0.7400 ns |  7.876 ns |  7.755 ns |  9.325 ns |  9.297 ns |  0.09 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |           |             |
| **Standard**       | **MediumRun-.NET 11.0** | **.NET 11.0**      | **TwoDecimals** | **59.345 ns** | **0.1346 ns** | **0.1887 ns** | **59.318 ns** | **59.042 ns** | **59.673 ns** | **59.653 ns** |  **1.00** |         **-** |          **NA** |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0      | TwoDecimals |  5.979 ns | 0.0314 ns | 0.0460 ns |  5.977 ns |  5.908 ns |  6.042 ns |  6.033 ns |  0.10 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |           |             |
| Standard       | NativeAOT 11.0      | NativeAOT 11.0 | TwoDecimals | 78.502 ns | 0.2834 ns | 0.4154 ns | 78.638 ns | 77.738 ns | 79.373 ns | 78.959 ns |  1.00 |         - |          NA |
| ScaledShortcut | NativeAOT 11.0      | NativeAOT 11.0 | TwoDecimals |  6.927 ns | 0.0155 ns | 0.0217 ns |  6.929 ns |  6.894 ns |  6.973 ns |  6.954 ns |  0.09 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |           |             |
| **Standard**       | **MediumRun-.NET 11.0** | **.NET 11.0**      | **Full**        | **56.142 ns** | **0.8717 ns** | **1.2777 ns** | **55.332 ns** | **54.565 ns** | **57.609 ns** | **57.507 ns** |  **1.00** |         **-** |          **NA** |
| ScaledShortcut | MediumRun-.NET 11.0 | .NET 11.0      | Full        |  5.939 ns | 0.0208 ns | 0.0284 ns |  5.934 ns |  5.893 ns |  6.017 ns |  5.971 ns |  0.11 |         - |          NA |
|                |                     |                |             |           |           |           |           |           |           |           |       |           |             |
| Standard       | NativeAOT 11.0      | NativeAOT 11.0 | Full        | 77.533 ns | 0.2610 ns | 0.3659 ns | 77.509 ns | 76.898 ns | 78.260 ns | 78.019 ns |  1.00 |         - |          NA |
| ScaledShortcut | NativeAOT 11.0      | NativeAOT 11.0 | Full        |  6.932 ns | 0.0168 ns | 0.0251 ns |  6.935 ns |  6.882 ns |  6.981 ns |  6.958 ns |  0.09 |         - |          NA |
