# SEQ-07: Reading small files

## Zen 5 and Zen 5c cores (2026-12-24, HX 370)

- Verdict: **the discarded run matches the values on Zen 5c** - pinned to the Zen 5c cores every row is 1.47-1.60x of
  Zen 5, and the five comparable rows are within 3 % of the discarded run. Which cores the discarded run used was not
  recorded, so the cause is not confirmed
- Zen 5 (`--affinity 255`) / Zen 5c (`--affinity 16776960`), one run each
- Zen 5c / Zen 5: `ReadAllBytes` 1.54x / 1.60x / 1.47x, `PooledRandomAccess` 1.55x / 1.55x / 1.54x (1 / 16 / 256 KB)
- Zen 5 matches the second and third runs (for example 16 KB 13.48 vs 13.50 / 13.47 µs for `PooledRandomAccess`)
- Zen 5c / discarded run: `PooledRandomAccess` 1 KB 20.55 vs 20.98 µs, 16 KB 20.91 vs 20.95 µs, 256 KB 28.58 vs 29.08 µs;
  `ReadAllBytes` 16 KB 22.20 vs 22.28 µs, 256 KB 113.17 vs 113.72 µs. `ReadAllBytes` at 1 KB is left out because the
  first launch of the discarded run was at normal speed
- `PooledRandomAccess` / `ReadAllBytes`, Zen 5 / Zen 5c: 1 KB 0.99x / 0.99x, 16 KB 0.97x / 0.94x, 256 KB 0.24x / 0.25x.
  1 KB and 16 KB are separated in the same direction as the second and third runs on both core types
- .NET SDK 11.0.101 / runtime 11.0.1

### SmallFileReadBenchmark, Zen 5

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 87.29 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Affinity=000000000000000011111111  Runtime=.NET 11.0  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method             | Size   | Mean     | Error    | StdDev   | Min      | Max      | P90      | Code Size | Gen0    | Gen1    | Gen2    | Allocated |
|------------------- |------- |---------:|---------:|---------:|---------:|---------:|---------:|----------:|--------:|--------:|--------:|----------:|
| **ReadAllBytes**       | **1024**   | **13.44 μs** | **0.058 μs** | **0.087 μs** | **13.30 μs** | **13.68 μs** | **13.56 μs** |   **9,914 B** |  **0.1221** |       **-** |       **-** |    **1128 B** |
| PooledRandomAccess | 1024   | 13.25 μs | 0.024 μs | 0.035 μs | 13.20 μs | 13.33 μs | 13.29 μs |  17,774 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **16384**  | **13.90 μs** | **0.032 μs** | **0.046 μs** | **13.80 μs** | **13.97 μs** | **13.97 μs** |  **10,878 B** |  **1.9684** |       **-** |       **-** |   **16488 B** |
| PooledRandomAccess | 16384  | 13.48 μs | 0.044 μs | 0.066 μs | 13.36 μs | 13.69 μs | 13.56 μs |  17,045 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **262144** | **77.01 μs** | **0.408 μs** | **0.572 μs** | **75.92 μs** | **78.29 μs** | **77.78 μs** |   **9,908 B** | **83.2520** | **83.2520** | **83.2520** |  **262375 B** |
| PooledRandomAccess | 262144 | 18.60 μs | 0.178 μs | 0.250 μs | 18.07 μs | 19.00 μs | 18.89 μs |  17,045 B |       - |       - |       - |      80 B |

### SmallFileReadBenchmark, Zen 5c

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 86.88 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Affinity=111111111111111100000000  Runtime=.NET 11.0  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method             | Size   | Mean      | Error    | StdDev   | Min       | Max       | P90       | Code Size | Gen0    | Gen1    | Gen2    | Allocated |
|------------------- |------- |----------:|---------:|---------:|----------:|----------:|----------:|----------:|--------:|--------:|--------:|----------:|
| **ReadAllBytes**       | **1024**   |  **20.67 μs** | **0.051 μs** | **0.073 μs** |  **20.57 μs** |  **20.83 μs** |  **20.76 μs** |   **9,457 B** |  **0.1221** |       **-** |       **-** |    **1128 B** |
| PooledRandomAccess | 1024   |  20.55 μs | 0.063 μs | 0.091 μs |  20.33 μs |  20.70 μs |  20.67 μs |  16,871 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **16384**  |  **22.20 μs** | **0.065 μs** | **0.095 μs** |  **21.90 μs** |  **22.39 μs** |  **22.30 μs** |   **9,384 B** |  **1.9531** |       **-** |       **-** |   **16488 B** |
| PooledRandomAccess | 16384  |  20.91 μs | 0.086 μs | 0.120 μs |  20.68 μs |  21.19 μs |  21.06 μs |  17,130 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **262144** | **113.17 μs** | **1.006 μs** | **1.474 μs** | **110.41 μs** | **115.94 μs** | **115.19 μs** |   **9,928 B** | **83.2520** | **83.2520** | **83.2520** |  **262375 B** |
| PooledRandomAccess | 262144 |  28.58 μs | 0.243 μs | 0.341 μs |  27.75 μs |  29.00 μs |  28.86 μs |  17,264 B |       - |       - |       - |      80 B |

## ReadAllBytes and pool + RandomAccess, second and third runs (2026-12-24, HX 370)

- Verdict: **pool + `RandomAccess.Read` is faster than `ReadAllBytes` from 1 KB** - separated in the same direction in both
  runs, by 1-2 % at 1 KB and 3-4 % at 16 KB
- `PooledRandomAccess` / `ReadAllBytes`, second / third run: 1 KB 0.98x / 0.99x (13.36 ± 0.10 vs 13.61 ± 0.05 µs,
  13.27 ± 0.03 vs 13.36 ± 0.04 µs), 16 KB 0.96x / 0.97x (13.50 vs 14.04 µs, 13.47 vs 13.95 µs), 256 KB 0.24x / 0.24x
- The 2026-12-23 run overlapped at 1 KB (14.06 vs 13.84 µs)
- A run between the two was discarded: from the second launch of `ReadAllBytes` at 1 KB every launch was 1.45-1.60x
  slower (`PooledRandomAccess` at 16 KB 13.5 → 21.0 µs, `ReadAllBytes` at 256 KB 78 → 114 µs); 16 KB was 0.94x and
  1 KB 1.28x there
- Only the two methods were run, so the tables have no `Ratio`
- .NET SDK 11.0.101 / runtime 11.0.1

### SmallFileReadBenchmark (second run)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 86.94 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method             | Size   | Mean     | Error    | StdDev   | Min      | Max      | P90      | Code Size | Gen0    | Gen1    | Gen2    | Allocated |
|------------------- |------- |---------:|---------:|---------:|---------:|---------:|---------:|----------:|--------:|--------:|--------:|----------:|
| **ReadAllBytes**       | **1024**   | **13.61 μs** | **0.049 μs** | **0.066 μs** | **13.46 μs** | **13.74 μs** | **13.69 μs** |   **9,880 B** |  **0.1221** |       **-** |       **-** |    **1128 B** |
| PooledRandomAccess | 1024   | 13.36 μs | 0.095 μs | 0.130 μs | 13.22 μs | 13.76 μs | 13.50 μs |  16,882 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **16384**  | **14.04 μs** | **0.096 μs** | **0.138 μs** | **13.76 μs** | **14.29 μs** | **14.20 μs** |   **9,690 B** |  **1.9684** |       **-** |       **-** |   **16488 B** |
| PooledRandomAccess | 16384  | 13.50 μs | 0.034 μs | 0.045 μs | 13.39 μs | 13.59 μs | 13.55 μs |  17,693 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **262144** | **78.49 μs** | **1.242 μs** | **1.859 μs** | **75.95 μs** | **83.59 μs** | **80.71 μs** |   **9,912 B** | **83.2520** | **83.2520** | **83.2520** |  **262375 B** |
| PooledRandomAccess | 262144 | 18.78 μs | 0.131 μs | 0.187 μs | 18.47 μs | 19.18 μs | 19.12 μs |  17,043 B |       - |       - |       - |      80 B |

### SmallFileReadBenchmark (third run)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 86.71 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method             | Size   | Mean     | Error    | StdDev   | Min      | Max      | P90      | Code Size | Gen0    | Gen1    | Gen2    | Allocated |
|------------------- |------- |---------:|---------:|---------:|---------:|---------:|---------:|----------:|--------:|--------:|--------:|----------:|
| **ReadAllBytes**       | **1024**   | **13.36 μs** | **0.037 μs** | **0.052 μs** | **13.22 μs** | **13.44 μs** | **13.42 μs** |  **10,213 B** |  **0.1221** |       **-** |       **-** |    **1128 B** |
| PooledRandomAccess | 1024   | 13.27 μs | 0.032 μs | 0.047 μs | 13.19 μs | 13.36 μs | 13.33 μs |  12,223 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **16384**  | **13.95 μs** | **0.068 μs** | **0.097 μs** | **13.78 μs** | **14.19 μs** | **14.06 μs** |   **9,813 B** |  **1.9684** |       **-** |       **-** |   **16488 B** |
| PooledRandomAccess | 16384  | 13.47 μs | 0.038 μs | 0.052 μs | 13.39 μs | 13.62 μs | 13.53 μs |  17,043 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **262144** | **77.37 μs** | **0.788 μs** | **1.155 μs** | **75.46 μs** | **80.36 μs** | **78.79 μs** |  **13,728 B** | **83.2520** | **83.2520** | **83.2520** |  **262375 B** |
| PooledRandomAccess | 262144 | 18.50 μs | 0.181 μs | 0.266 μs | 18.12 μs | 18.86 μs | 18.82 μs |  17,056 B |       - |       - |       - |      80 B |

### SmallFileReadBenchmark (discarded run)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 86.4 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method             | Size   | Mean      | Error    | StdDev   | Median    | Min       | Max       | P90       | Code Size | Gen0    | Gen1    | Gen2    | Allocated |
|------------------- |------- |----------:|---------:|---------:|----------:|----------:|----------:|----------:|----------:|--------:|--------:|--------:|----------:|
| **ReadAllBytes**       | **1024**   |  **16.44 μs** | **2.588 μs** | **3.793 μs** |  **13.52 μs** |  **13.34 μs** |  **21.54 μs** |  **21.31 μs** |  **10,096 B** |  **0.1221** |       **-** |       **-** |    **1128 B** |
| PooledRandomAccess | 1024   |  20.98 μs | 0.319 μs | 0.447 μs |  20.87 μs |  20.51 μs |  22.45 μs |  21.40 μs |  17,653 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **16384**  |  **22.28 μs** | **0.146 μs** | **0.204 μs** |  **22.25 μs** |  **22.00 μs** |  **22.96 μs** |  **22.46 μs** |   **9,920 B** |  **1.9531** |       **-** |       **-** |   **16488 B** |
| PooledRandomAccess | 16384  |  20.95 μs | 0.080 μs | 0.115 μs |  20.96 μs |  20.72 μs |  21.23 μs |  21.07 μs |  17,149 B |       - |       - |       - |      80 B |
| **ReadAllBytes**       | **262144** | **113.72 μs** | **1.301 μs** | **1.866 μs** | **113.83 μs** | **110.70 μs** | **119.23 μs** | **115.61 μs** |  **10,763 B** | **83.2520** | **83.2520** | **83.2520** |  **262375 B** |
| PooledRandomAccess | 262144 |  29.08 μs | 0.475 μs | 0.696 μs |  28.97 μs |  28.08 μs |  31.14 μs |  29.63 μs |  17,749 B |       - |       - |       - |      80 B |

## Small file reads (2026-12-23, HX 370)

- Verdict: **adopted** - pool + `RandomAccess.Read` is the fastest at 16 and 256 KB and overlaps `ReadAllBytes` at 1 KB
  (0.49x / 0.46x / 0.32x of `ReadAllBytesAsync`) and allocates 80 B
- `ReadAllBytes` is 1.06x of it at 16 KB but 1.39x of `ReadAllBytesAsync` at 256 KB
- Pool + async `FileStream` overlaps `ReadAllBytesAsync` at 1 and 16 KB and is 0.58x at 256 KB, with 656 B
- The file is written once to the temp folder in setup, so reads come from the OS cache

### SmallFileReadBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 79.23 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method             | Size   | Mean     | Error    | StdDev   | Min      | Max      | P90      | Ratio | RatioSD | Gen0    | Code Size | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------- |------- |---------:|---------:|---------:|---------:|---------:|---------:|------:|--------:|--------:|----------:|--------:|--------:|----------:|------------:|
| **ReadAllBytesAsync**  | **1024**   | **28.52 μs** | **0.579 μs** | **0.830 μs** | **27.22 μs** | **30.26 μs** | **29.50 μs** |  **1.00** |    **0.00** |  **0.2136** |  **18,355 B** |       **-** |       **-** |    **1832 B** |        **1.00** |
| ReadAllBytes       | 1024   | 13.84 μs | 0.130 μs | 0.195 μs | 13.51 μs | 14.23 μs | 14.17 μs |  0.49 |    0.02 |  0.1221 |   9,444 B |       - |       - |    1128 B |        0.62 |
| PooledStreamAsync  | 1024   | 28.36 μs | 0.569 μs | 0.815 μs | 27.08 μs | 29.98 μs | 29.49 μs |  0.99 |    0.04 |  0.0610 |  32,620 B |       - |       - |     656 B |        0.36 |
| PooledRandomAccess | 1024   | 14.06 μs | 0.294 μs | 0.403 μs | 13.54 μs | 15.07 μs | 14.48 μs |  0.49 |    0.02 |       - |  12,406 B |       - |       - |      80 B |        0.04 |
|                    |        |          |          |          |          |          |          |       |         |         |           |         |         |           |             |
| **ReadAllBytesAsync**  | **16384**  | **30.60 μs** | **0.743 μs** | **1.112 μs** | **28.83 μs** | **33.51 μs** | **32.02 μs** |  **1.00** |    **0.00** |  **2.4414** |  **18,381 B** |  **0.2136** |       **-** |   **17193 B** |       **1.000** |
| ReadAllBytes       | 16384  | 14.86 μs | 0.367 μs | 0.549 μs | 14.07 μs | 15.95 μs | 15.73 μs |  0.49 |    0.02 |  1.9684 |   9,446 B |       - |       - |   16488 B |       0.959 |
| PooledStreamAsync  | 16384  | 29.06 μs | 1.203 μs | 1.686 μs | 27.03 μs | 33.36 μs | 31.91 μs |  0.95 |    0.06 |  0.0610 |  33,026 B |       - |       - |     656 B |       0.038 |
| PooledRandomAccess | 16384  | 14.02 μs | 0.171 μs | 0.251 μs | 13.58 μs | 14.52 μs | 14.37 μs |  0.46 |    0.02 |       - |  17,897 B |       - |       - |      80 B |       0.005 |
|                    |        |          |          |          |          |          |          |       |         |         |           |         |         |           |             |
| **ReadAllBytesAsync**  | **262144** | **59.77 μs** | **0.778 μs** | **1.140 μs** | **58.28 μs** | **62.55 μs** | **61.25 μs** |  **1.00** |    **0.00** | **83.3130** |  **18,589 B** | **83.3130** | **83.3130** |  **263079 B** |       **1.000** |
| ReadAllBytes       | 262144 | 83.16 μs | 1.292 μs | 1.894 μs | 78.94 μs | 86.00 μs | 85.07 μs |  1.39 |    0.04 | 83.2520 |   9,854 B | 83.2520 | 83.2520 |  262375 B |       0.997 |
| PooledStreamAsync  | 262144 | 34.61 μs | 0.665 μs | 0.954 μs | 32.93 μs | 37.06 μs | 35.65 μs |  0.58 |    0.02 |  0.0610 |  32,944 B |       - |       - |     656 B |       0.002 |
| PooledRandomAccess | 262144 | 19.37 μs | 0.286 μs | 0.419 μs | 18.71 μs | 20.69 μs | 19.88 μs |  0.32 |    0.01 |       - |  13,321 B |       - |       - |      80 B |       0.000 |
