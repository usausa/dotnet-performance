# COL-10: An LRU built on timestamps

## Stamped LRU (2026-12-23, HX 370)

- Verdict: **adopted with a condition** - a hit is 0.19x of a linked-list LRU; adding when full gets slower, so only for
  caches with far more hits than adds (break-even at about four hits per add, sampling 8)
- Hit with 1,024 entries: 11.770 → 2.251 ns
- Adding when full: 128 entries 13.65 ns / 48 B → scan 44.05 / sample 50.92 ns, 0 B; 1,024 entries 14.44 ns / 48 B →
  scan 247.35 / sample 47.57 ns, 0 B

### LruHitBenchmark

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
| Method     | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | Code Size | Allocated | Alloc Ratio |
|----------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|----------:|------------:|
| LinkedList | 11.770 ns | 0.0496 ns | 0.0711 ns | 11.642 ns | 11.936 ns | 11.850 ns |  1.00 |     837 B |         - |          NA |
| Stamp      |  2.251 ns | 0.0228 ns | 0.0334 ns |  2.203 ns |  2.305 ns |  2.291 ns |  0.19 |     487 B |         - |          NA |

### LruInsertBenchmark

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
| Method      | Capacity | Mean      | Error    | StdDev   | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Code Size | Gen1   | Allocated | Alloc Ratio |
|------------ |--------- |----------:|---------:|---------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|-------:|----------:|------------:|
| **LinkedList**  | **128**      |  **13.65 ns** | **0.200 ns** | **0.299 ns** |  **12.99 ns** |  **14.10 ns** |  **14.03 ns** |  **1.00** |    **0.00** | **0.0057** |   **3,761 B** | **0.0001** |      **48 B** |        **1.00** |
| StampScan   | 128      |  44.05 ns | 0.271 ns | 0.397 ns |  43.31 ns |  45.13 ns |  44.54 ns |  3.23 |    0.08 |      - |   5,219 B |      - |         - |        0.00 |
| StampSample | 128      |  50.92 ns | 0.858 ns | 1.257 ns |  49.21 ns |  52.69 ns |  52.39 ns |  3.73 |    0.12 |      - |   5,363 B |      - |         - |        0.00 |
|             |          |           |          |          |           |           |           |       |         |        |           |        |           |             |
| **LinkedList**  | **1024**     |  **14.44 ns** | **0.150 ns** | **0.225 ns** |  **13.99 ns** |  **14.89 ns** |  **14.79 ns** |  **1.00** |    **0.00** | **0.0057** |   **3,761 B** | **0.0008** |      **48 B** |        **1.00** |
| StampScan   | 1024     | 247.35 ns | 2.066 ns | 2.828 ns | 243.45 ns | 253.90 ns | 250.69 ns | 17.13 |    0.33 |      - |   5,225 B |      - |         - |        0.00 |
| StampSample | 1024     |  47.57 ns | 0.278 ns | 0.407 ns |  46.86 ns |  48.07 ns |  48.03 ns |  3.29 |    0.06 |      - |   5,363 B |      - |         - |        0.00 |
