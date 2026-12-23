# SYS-02: Not measuring when nobody listens

## Metrics gate (2026-12-23, HX 370)

- Verdict: **adopted** - check `Histogram<T>.Enabled` before reading the clock and recording
- No listener: 41.673 → 1.686 ns (0.04x); the work alone is 1.617 ns
- Listener attached: 41.983 vs 42.084 ns (overlap); the check costs nothing measurable

### MetricsGateBenchmark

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
| Method             | Listening | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | Code Size | Allocated | Alloc Ratio |
|------------------- |---------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|----------:|------------:|
| **AlwaysMeasure**      | **False**     | **41.673 ns** | **0.1458 ns** | **0.2182 ns** | **41.336 ns** | **42.202 ns** | **41.953 ns** |  **1.00** |     **399 B** |         **-** |          **NA** |
| MeasureWhenEnabled | False     |  1.686 ns | 0.0157 ns | 0.0230 ns |  1.640 ns |  1.739 ns |  1.717 ns |  0.04 |   1,885 B |         - |          NA |
| WorkOnly           | False     |  1.617 ns | 0.0152 ns | 0.0228 ns |  1.594 ns |  1.667 ns |  1.656 ns |  0.04 |      25 B |         - |          NA |
|                    |           |           |           |           |           |           |           |       |           |           |             |
| **AlwaysMeasure**      | **True**      | **41.983 ns** | **0.1143 ns** | **0.1603 ns** | **41.577 ns** | **42.246 ns** | **42.205 ns** |  **1.00** |     **449 B** |         **-** |          **NA** |
| MeasureWhenEnabled | True      | 42.084 ns | 0.1443 ns | 0.1975 ns | 41.778 ns | 42.594 ns | 42.385 ns |  1.00 |     518 B |         - |          NA |
| WorkOnly           | True      |  1.637 ns | 0.0056 ns | 0.0081 ns |  1.621 ns |  1.654 ns |  1.648 ns |  0.04 |      25 B |         - |          NA |
