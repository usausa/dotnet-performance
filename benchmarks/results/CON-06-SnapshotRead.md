# CON-06: Snapshots of read-mostly values

## Snapshot reads (2026-12-23, HX 370)

- Verdict: **adopted** - a seqlock-style version number or an immutable holder swapped by reference removes the lock
  from reads
- One thread: read lock 9.890, version 1.268, replacement 0.839 ns; write lock 10.395, version 10.978, replacement
  3.801 ns / 48 B
- Four threads reading: lock 164.84, version 2.917, replacement 1.988 ns
- `Verify()` runs a writer against readers and checks that no torn value is observed

### SnapshotReadBenchmark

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
| Method         | Mean       | Error     | StdDev    | Min        | Max        | P90        | Ratio | Gen0   | Code Size | Allocated | Alloc Ratio |
|--------------- |-----------:|----------:|----------:|-----------:|-----------:|-----------:|------:|-------:|----------:|----------:|------------:|
| LockRead       |  9.8905 ns | 0.0522 ns | 0.0749 ns |  9.7838 ns | 10.0216 ns | 10.0104 ns |  1.00 |      - |   4,351 B |         - |          NA |
| VersionedRead  |  1.2684 ns | 0.0130 ns | 0.0183 ns |  1.2444 ns |  1.3091 ns |  1.2987 ns |  0.13 |      - |   1,152 B |         - |          NA |
| ReplacedRead   |  0.8393 ns | 0.0070 ns | 0.0098 ns |  0.8279 ns |  0.8715 ns |  0.8485 ns |  0.08 |      - |      34 B |         - |          NA |
| LockWrite      | 10.3945 ns | 0.0693 ns | 0.1037 ns | 10.2364 ns | 10.6157 ns | 10.5487 ns |  1.05 |      - |   4,354 B |         - |          NA |
| VersionedWrite | 10.9778 ns | 0.0761 ns | 0.1139 ns | 10.8261 ns | 11.2668 ns | 11.1479 ns |  1.11 |      - |   4,360 B |         - |          NA |
| ReplacedWrite  |  3.8014 ns | 0.0689 ns | 0.0966 ns |  3.6652 ns |  4.0300 ns |  3.9697 ns |  0.38 | 0.0057 |      84 B |      48 B |          NA |

### SnapshotReadContendedBenchmark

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
| Method        | Workers | Mean       | Error     | StdDev    | Min        | Max        | P90        | Ratio | Code Size | Gen0   | Allocated | Alloc Ratio |
|-------------- |-------- |-----------:|----------:|----------:|-----------:|-----------:|-----------:|------:|----------:|-------:|----------:|------------:|
| LockRead      | 4       | 164.836 ns | 1.5397 ns | 2.2569 ns | 160.108 ns | 169.407 ns | 167.876 ns |  1.00 |   8,752 B |      - |         - |          NA |
| VersionedRead | 4       |   2.917 ns | 0.0191 ns | 0.0286 ns |   2.873 ns |   2.995 ns |   2.949 ns |  0.02 |   8,414 B | 0.0000 |         - |          NA |
| ReplacedRead  | 4       |   1.988 ns | 0.0194 ns | 0.0291 ns |   1.940 ns |   2.052 ns |   2.021 ns |  0.01 |   8,654 B | 0.0000 |         - |          NA |
