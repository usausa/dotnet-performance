# MEM-07: Filling with a pattern by doubling copies

## Pattern fill (2026-12-23, HX 370)

- Verdict: **adopted with a condition** - doubling copies beat `Span.Fill` from 64 elements for a 3-byte type and from
  256 elements for a 24-byte type; keep `Span.Fill` for short ranges
- 3 bytes: 16 elements 5.245 → 13.004 ns, 64 20.06 → 18.31, 256 78.15 → 25.25, 4,096 1,259 → 84.2 ns
- 24 bytes: 16 elements 4.987 → 13.021 ns, 64 19.45 → 22.60, 256 77.24 → 45.75, 4,096 1,255 → 624.4 ns

### PatternFill3Benchmark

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
| Method       | Length | Mean         | Error     | StdDev     | Min          | Max          | P90          | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|------------- |------- |-------------:|----------:|-----------:|-------------:|-------------:|-------------:|------:|--------:|----------:|----------:|------------:|
| **SpanFill**     | **16**     |     **5.245 ns** | **0.0316 ns** |  **0.0454 ns** |     **5.149 ns** |     **5.334 ns** |     **5.308 ns** |  **1.00** |    **0.00** |     **422 B** |         **-** |          **NA** |
| DoublingCopy | 16     |    13.004 ns | 0.0392 ns |  0.0575 ns |    12.888 ns |    13.131 ns |    13.079 ns |  2.48 |    0.02 |     888 B |         - |          NA |
|              |        |              |           |            |              |              |              |       |         |           |           |             |
| **SpanFill**     | **64**     |    **20.058 ns** | **0.1424 ns** |  **0.2131 ns** |    **19.674 ns** |    **20.507 ns** |    **20.370 ns** |  **1.00** |    **0.00** |     **422 B** |         **-** |          **NA** |
| DoublingCopy | 64     |    18.306 ns | 0.1336 ns |  0.1916 ns |    17.944 ns |    18.666 ns |    18.511 ns |  0.91 |    0.01 |     888 B |         - |          NA |
|              |        |              |           |            |              |              |              |       |         |           |           |             |
| **SpanFill**     | **256**    |    **78.145 ns** | **0.4471 ns** |  **0.6412 ns** |    **77.216 ns** |    **80.149 ns** |    **78.840 ns** |  **1.00** |    **0.00** |     **422 B** |         **-** |          **NA** |
| DoublingCopy | 256    |    25.254 ns | 0.2990 ns |  0.4476 ns |    24.544 ns |    26.131 ns |    25.843 ns |  0.32 |    0.01 |     888 B |         - |          NA |
|              |        |              |           |            |              |              |              |       |         |           |           |             |
| **SpanFill**     | **4096**   | **1,258.986 ns** | **8.9954 ns** | **13.4639 ns** | **1,240.774 ns** | **1,300.031 ns** | **1,272.978 ns** |  **1.00** |    **0.00** |     **422 B** |         **-** |          **NA** |
| DoublingCopy | 4096   |    84.161 ns | 0.9955 ns |  1.4591 ns |    81.503 ns |    86.966 ns |    86.171 ns |  0.07 |    0.00 |     655 B |         - |          NA |

### PatternFill24Benchmark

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
| Method       | Length | Mean         | Error     | StdDev    | Median       | Min          | Max          | P90          | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|------------- |------- |-------------:|----------:|----------:|-------------:|-------------:|-------------:|-------------:|------:|--------:|----------:|----------:|------------:|
| **SpanFill**     | **16**     |     **4.987 ns** | **0.0221 ns** | **0.0331 ns** |     **4.984 ns** |     **4.922 ns** |     **5.054 ns** |     **5.040 ns** |  **1.00** |    **0.00** |     **538 B** |         **-** |          **NA** |
| DoublingCopy | 16     |    13.021 ns | 0.3566 ns | 0.5226 ns |    13.412 ns |    12.428 ns |    13.682 ns |    13.589 ns |  2.61 |    0.10 |     907 B |         - |          NA |
|              |        |              |           |           |              |              |              |              |       |         |           |           |             |
| **SpanFill**     | **64**     |    **19.449 ns** | **0.1015 ns** | **0.1487 ns** |    **19.425 ns** |    **19.255 ns** |    **19.813 ns** |    **19.658 ns** |  **1.00** |    **0.00** |     **538 B** |         **-** |          **NA** |
| DoublingCopy | 64     |    22.600 ns | 0.4610 ns | 0.6757 ns |    22.774 ns |    21.763 ns |    23.706 ns |    23.452 ns |  1.16 |    0.04 |     907 B |         - |          NA |
|              |        |              |           |           |              |              |              |              |       |         |           |           |             |
| **SpanFill**     | **256**    |    **77.240 ns** | **0.4547 ns** | **0.6521 ns** |    **77.187 ns** |    **76.225 ns** |    **78.719 ns** |    **78.077 ns** |  **1.00** |    **0.00** |     **538 B** |         **-** |          **NA** |
| DoublingCopy | 256    |    45.746 ns | 0.2863 ns | 0.4285 ns |    45.831 ns |    44.924 ns |    46.364 ns |    46.262 ns |  0.59 |    0.01 |     674 B |         - |          NA |
|              |        |              |           |           |              |              |              |              |       |         |           |           |             |
| **SpanFill**     | **4096**   | **1,254.809 ns** | **4.1462 ns** | **5.9464 ns** | **1,254.940 ns** | **1,244.429 ns** | **1,265.875 ns** | **1,262.053 ns** |  **1.00** |    **0.00** |     **538 B** |         **-** |          **NA** |
| DoublingCopy | 4096   |   624.379 ns | 3.2505 ns | 4.7645 ns |   623.269 ns |   617.307 ns |   635.668 ns |   630.572 ns |  0.50 |    0.00 |     674 B |         - |          NA |
