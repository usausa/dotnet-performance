# SEQ-07: Reading small files

## Small file reads (2026-12-23, HX 370)

- Verdict: **adopted** - pool + `RandomAccess.Read` is the fastest at 1 / 16 / 256 KB (0.49x / 0.46x / 0.32x of
  `ReadAllBytesAsync`) and allocates 80 B
- `ReadAllBytes` matches it up to 16 KB (overlapping at 1 KB) but is 1.39x of `ReadAllBytesAsync` at 256 KB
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
