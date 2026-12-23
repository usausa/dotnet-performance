# ASY-10: Setting the AsyncLocal holder only once

## AsyncLocal writes (2026-12-23, HX 370)

- Verdict: **adopted** - set a reference-type holder once and write inside it; keep per-flow values in one `AsyncLocal`
- 0 other `AsyncLocal`s: replacing the value 12.198 ns / 112 B; same reference 1.016 ns, writing inside the holder
  0.963 ns, reading 0.953 ns, all 0 B
- 4 others: replacing 20.560 ns / 208 B; same reference 1.890, inside the holder 2.096, reading 1.996 ns. Reads are
  2.1x slower than with no other `AsyncLocal`

### AsyncLocalWriteBenchmark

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
| Method             | Others | Mean       | Error     | StdDev    | Min        | Max        | P90        | Ratio | Code Size | Gen0   | Allocated | Alloc Ratio |
|------------------- |------- |-----------:|----------:|----------:|-----------:|-----------:|-----------:|------:|----------:|-------:|----------:|------------:|
| **WriteValue**         | **0**      | **12.1983 ns** | **0.1413 ns** | **0.1981 ns** | **11.8043 ns** | **12.6475 ns** | **12.4006 ns** |  **1.00** |   **4,158 B** | **0.0134** |     **112 B** |        **1.00** |
| WriteSameReference | 0      |  1.0157 ns | 0.0528 ns | 0.0791 ns |  0.9233 ns |  1.1063 ns |  1.1006 ns |  0.08 |   3,341 B |      - |         - |        0.00 |
| UpdateState        | 0      |  0.9625 ns | 0.0087 ns | 0.0122 ns |  0.9471 ns |  0.9968 ns |  0.9756 ns |  0.08 |   2,381 B |      - |         - |        0.00 |
| ReadState          | 0      |  0.9532 ns | 0.0090 ns | 0.0134 ns |  0.9330 ns |  0.9846 ns |  0.9700 ns |  0.08 |   2,192 B |      - |         - |        0.00 |
|                    |        |            |           |           |            |            |            |       |           |        |           |             |
| **WriteValue**         | **4**      | **20.5602 ns** | **0.2616 ns** | **0.3667 ns** | **19.9150 ns** | **21.2756 ns** | **21.0166 ns** |  **1.00** |   **9,915 B** | **0.0248** |     **208 B** |        **1.00** |
| WriteSameReference | 4      |  1.8899 ns | 0.0133 ns | 0.0190 ns |  1.8551 ns |  1.9246 ns |  1.9120 ns |  0.09 |   3,417 B |      - |         - |        0.00 |
| UpdateState        | 4      |  2.0960 ns | 0.0247 ns | 0.0362 ns |  2.0481 ns |  2.1733 ns |  2.1421 ns |  0.10 |   2,450 B |      - |         - |        0.00 |
| ReadState          | 4      |  1.9964 ns | 0.0090 ns | 0.0128 ns |  1.9800 ns |  2.0255 ns |  2.0128 ns |  0.10 |   2,231 B |      - |         - |        0.00 |
