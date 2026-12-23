# LAB: Splitting the type initializer of generated code

## Type initializer granularity (2026-12-22, HX 370)

- Verdict: **adopted** - keep only what is needed first (`Instance`) in the type initializer and move the metadata
  table to a nested type
- The benchmark registers 36 types in a fresh process (`ColdStart`, 30 launches, one invocation each)
- JIT: 2,868 → 1,347 µs (0.47x, disjoint). NativeAOT: median 37.0 → 14.7 µs (0.40x); compared by the median because
  a launch or two lands far out
- Per-launch medians from the NativeAOT run log: MetadataInFactory 37.0 µs (min 34.3), MetadataInHolder 14.65 µs
  (min 12.8). The JIT job of the same run: 2,761.6 → 1,226.3 µs

### TypeInitGranularityBenchmark (JIT)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.19 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-ZGOMFV : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Runtime=.NET 11.0  InvocationCount=1  IterationCount=1  
LaunchCount=30  RunStrategy=ColdStart  UnrollFactor=1  

```
| Method            | Mean     | Error     | StdDev    | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|------------------ |---------:|----------:|----------:|---------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| MetadataInFactory | 2.868 ms | 0.0846 ms | 0.1266 ms | 2.749 ms | 3.320 ms | 3.008 ms |  1.00 |    0.00 |   2,712 B |   1.12 KB |        1.00 |
| MetadataInHolder  | 1.347 ms | 0.0554 ms | 0.0828 ms | 1.284 ms | 1.573 ms | 1.478 ms |  0.47 |    0.03 |   2,712 B |   1.12 KB |        1.00 |

### TypeInitGranularityBenchmark (NativeAOT)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.56 GB Available
.NET SDK 11.0.100
  [Host]         : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-ZGOMFV     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0 : .NET 11.0.0, X64 NativeAOT x86-64-v4

InvocationCount=1  IterationCount=1  LaunchCount=30  
RunStrategy=ColdStart  UnrollFactor=1  

```
| Method            | Job            | Runtime        | Mean        | Error      | StdDev     | Min         | Max         | P90         | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------ |--------------- |--------------- |------------:|-----------:|-----------:|------------:|------------:|------------:|------:|--------:|----------:|------------:|
| MetadataInFactory | Job-ZGOMFV     | .NET 11.0      | 2,924.40 μs | 331.385 μs | 496.001 μs | 2,675.10 μs | 4,617.40 μs | 3,262.40 μs |  1.00 |    0.00 |   1.12 KB |        1.00 |
| MetadataInHolder  | Job-ZGOMFV     | .NET 11.0      | 1,238.97 μs |  33.371 μs |  49.948 μs | 1,203.20 μs | 1,440.60 μs | 1,273.09 μs |  0.43 |    0.05 |   1.12 KB |        1.00 |
|                   |                |                |             |            |            |             |             |             |       |         |           |             |
| MetadataInFactory | NativeAOT 11.0 | NativeAOT 11.0 |    37.95 μs |   2.682 μs |   4.015 μs |    34.30 μs |    55.90 μs |    41.13 μs |  1.00 |    0.00 |   1.12 KB |        1.00 |
| MetadataInHolder  | NativeAOT 11.0 | NativeAOT 11.0 |    15.28 μs |   1.566 μs |   2.343 μs |    12.80 μs |    24.00 μs |    17.31 μs |  0.41 |    0.07 |   1.12 KB |        1.00 |
