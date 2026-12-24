# CON-06: Snapshots of read-mostly values

## One and four reading threads with the same harness (2026-12-24, HX 370)

- Verdict: **pinned to four Zen 5 cores, the version number is 1.35x slower with four readers; replacement is
  1.07-1.10x** - `SnapshotReadContendedBenchmark` now runs 1,000,000 reads per worker with `Workers` 1 and 4, so both
  counts use the same `Parallel.For` harness
- Four Zen 5 cores (`--affinity 85`), Workers=4 / Workers=1, two runs: `VersionedRead` 1.357x / 1.345x (1.035 → 1.404 ns,
  1.030 → 1.385 ns), `ReplacedRead` 1.100x / 1.074x (0.874 → 0.962 ns, 0.921 → 0.989 ns), `LockRead` 20.6x / 18.8x
- Unpinned (reference; includes threads placed on the slower Zen 5c cores): `VersionedRead` 2.73x / 2.69x, `ReplacedRead`
  2.20x / 2.11x, `LockRead` 19.2x / 19.9x
- With four readers the version number and replacement stay at 0.005-0.008x of `lock` pinned and 0.01-0.02x unpinned
- .NET SDK 11.0.101 / runtime 11.0.1

### SnapshotReadContendedBenchmark, four Zen 5 cores (run 1)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 88.51 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Affinity=000000000000000001010101  Runtime=.NET 11.0  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method        | Workers | Mean        | Error     | StdDev    | Median      | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|-------------- |-------- |------------:|----------:|----------:|------------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**      | **1**       |   **9.0933 ns** | **0.0395 ns** | **0.0579 ns** |   **9.0993 ns** |   **9.0259 ns** |   **9.2105 ns** |   **9.1779 ns** |  **1.00** |   **8,318 B** |         **-** |          **NA** |
| VersionedRead | 1       |   1.0351 ns | 0.0049 ns | 0.0072 ns |   1.0348 ns |   1.0257 ns |   1.0533 ns |   1.0450 ns |  0.11 |   8,371 B |         - |          NA |
| ReplacedRead  | 1       |   0.8742 ns | 0.0216 ns | 0.0296 ns |   0.8521 ns |   0.8439 ns |   0.9076 ns |   0.9062 ns |  0.10 |   8,291 B |         - |          NA |
|               |         |             |           |           |             |             |             |             |       |           |           |             |
| **LockRead**      | **4**       | **187.0223 ns** | **2.8977 ns** | **4.3371 ns** | **186.9603 ns** | **179.8075 ns** | **192.8288 ns** | **191.6734 ns** | **1.000** |   **8,309 B** |         **-** |          **NA** |
| VersionedRead | 4       |   1.4042 ns | 0.0027 ns | 0.0037 ns |   1.4042 ns |   1.3978 ns |   1.4110 ns |   1.4090 ns | 0.008 |   8,962 B |         - |          NA |
| ReplacedRead  | 4       |   0.9619 ns | 0.0131 ns | 0.0192 ns |   0.9513 ns |   0.9415 ns |   0.9928 ns |   0.9881 ns | 0.005 |   7,947 B |         - |          NA |

### SnapshotReadContendedBenchmark, four Zen 5 cores (run 2)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 88.46 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Affinity=000000000000000001010101  Runtime=.NET 11.0  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method        | Workers | Mean        | Error     | StdDev     | Median      | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|-------------- |-------- |------------:|----------:|-----------:|------------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**      | **1**       |   **9.0548 ns** | **0.0282 ns** |  **0.0414 ns** |   **9.0452 ns** |   **8.9963 ns** |   **9.1501 ns** |   **9.1034 ns** |  **1.00** |   **8,343 B** |         **-** |          **NA** |
| VersionedRead | 1       |   1.0298 ns | 0.0032 ns |  0.0047 ns |   1.0277 ns |   1.0247 ns |   1.0393 ns |   1.0368 ns |  0.11 |   8,371 B |         - |          NA |
| ReplacedRead  | 1       |   0.9209 ns | 0.0161 ns |  0.0240 ns |   0.9024 ns |   0.8966 ns |   0.9496 ns |   0.9471 ns |  0.10 |   8,384 B |         - |          NA |
|               |         |             |           |            |             |             |             |             |       |           |           |             |
| **LockRead**      | **4**       | **170.5224 ns** | **8.8227 ns** | **13.2054 ns** | **170.5235 ns** | **154.0011 ns** | **186.2623 ns** | **184.3860 ns** | **1.000** |   **8,656 B** |         **-** |          **NA** |
| VersionedRead | 4       |   1.3853 ns | 0.0062 ns |  0.0087 ns |   1.3895 ns |   1.3735 ns |   1.4001 ns |   1.3950 ns | 0.008 |   8,583 B |         - |          NA |
| ReplacedRead  | 4       |   0.9893 ns | 0.0170 ns |  0.0250 ns |   0.9742 ns |   0.9592 ns |   1.0237 ns |   1.0182 ns | 0.006 |   8,960 B |         - |          NA |

### SnapshotReadContendedBenchmark, unpinned (run 1)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 88.46 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method        | Workers | Mean        | Error     | StdDev    | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|-------------- |-------- |------------:|----------:|----------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**      | **1**       |   **9.1219 ns** | **0.0451 ns** | **0.0633 ns** |   **9.0577 ns** |   **9.2704 ns** |   **9.2032 ns** |  **1.00** |   **8,318 B** |         **-** |          **NA** |
| VersionedRead | 1       |   1.0418 ns | 0.0067 ns | 0.0094 ns |   1.0308 ns |   1.0715 ns |   1.0527 ns |  0.11 |   8,347 B |         - |          NA |
| ReplacedRead  | 1       |   0.8772 ns | 0.0188 ns | 0.0282 ns |   0.8499 ns |   0.9385 ns |   0.9123 ns |  0.10 |   8,291 B |         - |          NA |
|               |         |             |           |           |             |             |             |       |           |           |             |
| **LockRead**      | **4**       | **175.1833 ns** | **4.0650 ns** | **6.0844 ns** | **167.2474 ns** | **185.7196 ns** | **183.9870 ns** |  **1.00** |   **8,765 B** |         **-** |          **NA** |
| VersionedRead | 4       |   2.8457 ns | 0.0308 ns | 0.0451 ns |   2.7745 ns |   2.9510 ns |   2.9127 ns |  0.02 |   9,199 B |         - |          NA |
| ReplacedRead  | 4       |   1.9296 ns | 0.0092 ns | 0.0135 ns |   1.9022 ns |   1.9589 ns |   1.9445 ns |  0.01 |   8,322 B |         - |          NA |

### SnapshotReadContendedBenchmark, unpinned (run 2)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 88.37 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method        | Workers | Mean        | Error     | StdDev    | Median      | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|-------------- |-------- |------------:|----------:|----------:|------------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**      | **1**       |   **9.1452 ns** | **0.0671 ns** | **0.0962 ns** |   **9.1025 ns** |   **9.0476 ns** |   **9.4205 ns** |   **9.2911 ns** |  **1.00** |   **8,325 B** |         **-** |          **NA** |
| VersionedRead | 1       |   1.0461 ns | 0.0098 ns | 0.0147 ns |   1.0404 ns |   1.0304 ns |   1.0775 ns |   1.0679 ns |  0.11 |   8,373 B |         - |          NA |
| ReplacedRead  | 1       |   0.9120 ns | 0.0408 ns | 0.0572 ns |   0.9564 ns |   0.8492 ns |   0.9790 ns |   0.9744 ns |  0.10 |   8,152 B |         - |          NA |
|               |         |             |           |           |             |             |             |             |       |           |           |             |
| **LockRead**      | **4**       | **182.3882 ns** | **1.3550 ns** | **1.9433 ns** | **181.9848 ns** | **179.1204 ns** | **186.9440 ns** | **184.7628 ns** |  **1.00** |   **8,807 B** |         **-** |          **NA** |
| VersionedRead | 4       |   2.8185 ns | 0.0241 ns | 0.0361 ns |   2.8165 ns |   2.7292 ns |   2.8869 ns |   2.8637 ns |  0.02 |   9,262 B |         - |          NA |
| ReplacedRead  | 4       |   1.9284 ns | 0.0099 ns | 0.0144 ns |   1.9263 ns |   1.8958 ns |   1.9680 ns |   1.9425 ns |  0.01 |   8,542 B |         - |          NA |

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
