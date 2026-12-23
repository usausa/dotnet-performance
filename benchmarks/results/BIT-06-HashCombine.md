# BIT-06: Hashing small integer pairs

## Mix choice for `(int, int)` keys (2026-12-22, HX 370)

- Verdict: **adopted** - multiply-and-xor and the `record struct` default are faster than `HashCode.Combine`
  for the hash alone and for the dictionary lookup
- Hash only: `HashCode.Combine` 1.213 ns, multiply-xor 0.267 ns (0.22x), multiply-shift 0.386 ns (0.32x),
  `record struct` 0.404 ns (0.33x)
- Dictionary 8×8: 3.604 → 1.861 / 2.160 / 1.862 ns (0.52x / 0.60x / 0.52x)
- Dictionary 64×64: 4.394 → 2.434 / 2.661 / 2.424 ns (0.55x / 0.61x / 0.55x)
- Multiply-xor and the `record struct` default produce the same code size (507 B) and overlap; multiply-shift
  is slower than both in the dictionary (intervals disjoint)
- `HashCode.Combine` stays the choice for keys that come from outside (per-process seed)

### HashCombineBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.19 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method          | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | Code Size | Allocated | Alloc Ratio |
|---------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|----------:|------------:|
| HashCodeCombine | 1.2134 ns | 0.0062 ns | 0.0089 ns | 1.1989 ns | 1.2381 ns | 1.2241 ns |  1.00 |     126 B |         - |          NA |
| MultiplyXor     | 0.2668 ns | 0.0020 ns | 0.0028 ns | 0.2620 ns | 0.2730 ns | 0.2713 ns |  0.22 |      61 B |         - |          NA |
| MultiplyShift   | 0.3860 ns | 0.0016 ns | 0.0023 ns | 0.3820 ns | 0.3910 ns | 0.3885 ns |  0.32 |      61 B |         - |          NA |
| RecordStruct    | 0.4036 ns | 0.0024 ns | 0.0033 ns | 0.4005 ns | 0.4119 ns | 0.4100 ns |  0.33 |      61 B |         - |          NA |

### HashCombineLookupBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.19 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method          | Side | Mean     | Error     | StdDev    | Min      | Max      | P90      | Ratio | Code Size | Allocated | Alloc Ratio |
|---------------- |----- |---------:|----------:|----------:|---------:|---------:|---------:|------:|----------:|----------:|------------:|
| **HashCodeCombine** | **8**    | **3.604 ns** | **0.0385 ns** | **0.0540 ns** | **3.531 ns** | **3.690 ns** | **3.670 ns** |  **1.00** |     **580 B** |         **-** |          **NA** |
| MultiplyXor     | 8    | 1.861 ns | 0.0057 ns | 0.0082 ns | 1.847 ns | 1.881 ns | 1.873 ns |  0.52 |     507 B |         - |          NA |
| MultiplyShift   | 8    | 2.160 ns | 0.0153 ns | 0.0225 ns | 2.132 ns | 2.218 ns | 2.188 ns |  0.60 |     529 B |         - |          NA |
| RecordStruct    | 8    | 1.862 ns | 0.0056 ns | 0.0075 ns | 1.851 ns | 1.878 ns | 1.873 ns |  0.52 |     507 B |         - |          NA |
|                 |      |          |           |           |          |          |          |       |           |           |             |
| **HashCodeCombine** | **64**   | **4.394 ns** | **0.0239 ns** | **0.0336 ns** | **4.342 ns** | **4.453 ns** | **4.432 ns** |  **1.00** |     **580 B** |         **-** |          **NA** |
| MultiplyXor     | 64   | 2.434 ns | 0.0107 ns | 0.0150 ns | 2.409 ns | 2.465 ns | 2.457 ns |  0.55 |     507 B |         - |          NA |
| MultiplyShift   | 64   | 2.661 ns | 0.0185 ns | 0.0260 ns | 2.624 ns | 2.732 ns | 2.691 ns |  0.61 |     529 B |         - |          NA |
| RecordStruct    | 64   | 2.424 ns | 0.0171 ns | 0.0240 ns | 2.402 ns | 2.511 ns | 2.445 ns |  0.55 |     507 B |         - |          NA |
