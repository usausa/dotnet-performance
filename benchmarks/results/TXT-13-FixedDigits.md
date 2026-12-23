# TXT-13: Parsing fixed-width digit strings in one go

## Fixed digits (2026-12-23, HX 370)

- Verdict: **adopted** - reading 8 digits as one `ulong` is 0.33x of `int.TryParse`; a digit-by-digit loop with an early
  exit is 0.49x
- `int.TryParse` 5.977, early exit 2.921, collected failure 4.180, 8 at once 1.947 ns (all disjoint)
- `Verify()` checks every byte value at every position; only `int.TryParse` accepts a trailing NUL

### FixedDigitsBenchmark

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
| Method           | Mean     | Error     | StdDev    | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|---------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| BclTryParse      | 5.977 ns | 0.2744 ns | 0.4107 ns | 5.530 ns | 6.425 ns | 6.400 ns |  1.00 |    0.00 |   3,164 B |         - |          NA |
| EarlyExit        | 2.921 ns | 0.0202 ns | 0.0296 ns | 2.883 ns | 3.003 ns | 2.976 ns |  0.49 |    0.03 |     188 B |         - |          NA |
| CollectedFailure | 4.180 ns | 0.0364 ns | 0.0522 ns | 4.124 ns | 4.340 ns | 4.233 ns |  0.70 |    0.05 |     196 B |         - |          NA |
| EightAtOnce      | 1.947 ns | 0.0085 ns | 0.0125 ns | 1.922 ns | 1.965 ns | 1.962 ns |  0.33 |    0.02 |     295 B |         - |          NA |
