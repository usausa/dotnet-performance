# CON-06: Snapshots of read-mostly values

## Captured variable copied to a local (2026-12-24, HX 370)

- Verdict: **copying the captured state to a local before the loop is enough with one reader and for replacement with
  four; the version number with four readers stays slower than the own method** - `*LocalCopy` writes `var local = state;`
  before the loop inside the `Parallel.For` lambda
- Four Zen 5 cores (`--affinity 85`), two runs, same run and same `Workers`
- `*LocalCopy` / `*InLambda`: Workers=1 `Versioned` 0.85x / 0.81x, `Replaced` 0.84x / 0.73x; Workers=4 `Versioned`
  0.87x / 0.83x, `Replaced` 0.65x / 0.72x. All separated
- `*LocalCopy` / own method (`VersionedRead`, `ReplacedRead`):
  - Workers=1: `Versioned` 1.04x / 1.00x (overlapping in both runs); `Replaced` 1.01x / 0.97x (overlapping in run 1,
    separated in run 2 only), so both match the own method
  - Workers=4: `Versioned` 1.30x / 1.37x (1.252 vs 0.965 ns, 1.253 vs 0.913 ns); `Replaced` 0.84x / 0.94x (0.675 vs
    0.802 ns, 0.727 vs 0.773 ns), faster than the own method in both runs
- Where the loop is (`mov` of 0xF4240, one launch per form and count):
  - Workers=1: in the lambda (`<CreateInLambdaWorker>b__0`, `<CreateLocalCopyWorker>b__0`) with the count in a
    register. `*InLambda` has one loop; `*LocalCopy` has two (the type check is hoisted and the loop is split)
  - Workers=4: in ``Parallel+<>c__DisplayClass19_0`2:<ForWorker>b__1`` for all four forms. `*InLambda` has one loop
    with the count on the stack. `ReplacedReadLocalCopy` has two loops, the checked one with the count in a register
    and the other on the stack; `VersionedReadLocalCopy` has two loops, both with the count on the stack
- Inside the loop:
  - `*InLambda` re-reads the captured field and repeats the type check on every iteration, at both counts
  - The checked `*LocalCopy` loop has neither. With Workers=4 the `Versioned` loop also stores and reloads registers
    through the stack on every iteration
- .NET SDK 11.0.101 / runtime 11.0.1

### SnapshotReadContendedBenchmark, four Zen 5 cores (run 1)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 87.44 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Affinity=000000000000000001010101  Runtime=.NET 11.0  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                 | Workers | Mean        | Error     | StdDev     | Median      | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|----------------------- |-------- |------------:|----------:|-----------:|------------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**               | **1**       |   **8.9983 ns** | **0.0174 ns** |  **0.0261 ns** |   **8.9987 ns** |   **8.9504 ns** |   **9.0567 ns** |   **9.0290 ns** |  **1.00** |   **8,688 B** |         **-** |          **NA** |
| VersionedRead          | 1       |   0.8339 ns | 0.0035 ns |  0.0049 ns |   0.8325 ns |   0.8288 ns |   0.8473 ns |   0.8423 ns |  0.09 |   8,631 B |         - |          NA |
| ReplacedRead           | 1       |   0.7323 ns | 0.0015 ns |  0.0022 ns |   0.7325 ns |   0.7292 ns |   0.7371 ns |   0.7348 ns |  0.08 |   8,685 B |         - |          NA |
| VersionedReadInLambda  | 1       |   1.0193 ns | 0.0011 ns |  0.0016 ns |   1.0194 ns |   1.0167 ns |   1.0232 ns |   1.0212 ns |  0.11 |   8,370 B |         - |          NA |
| ReplacedReadInLambda   | 1       |   0.8842 ns | 0.0252 ns |  0.0377 ns |   0.8952 ns |   0.8355 ns |   0.9483 ns |   0.9448 ns |  0.10 |   8,290 B |         - |          NA |
| VersionedReadLocalCopy | 1       |   0.8656 ns | 0.0523 ns |  0.0766 ns |   0.8309 ns |   0.8275 ns |   1.0675 ns |   1.0168 ns |  0.10 |   8,542 B |         - |          NA |
| ReplacedReadLocalCopy  | 1       |   0.7418 ns | 0.0409 ns |  0.0613 ns |   0.7417 ns |   0.6795 ns |   0.8057 ns |   0.8037 ns |  0.08 |   8,355 B |         - |          NA |
|                        |         |             |           |            |             |             |             |             |       |           |           |             |
| **LockRead**               | **4**       | **147.7339 ns** | **9.6009 ns** | **14.3702 ns** | **146.9092 ns** | **132.0505 ns** | **164.4912 ns** | **163.4737 ns** | **1.000** |   **8,653 B** |         **-** |          **NA** |
| VersionedRead          | 4       |   0.9650 ns | 0.0900 ns |  0.1291 ns |   0.9085 ns |   0.8998 ns |   1.2608 ns |   1.2492 ns | 0.007 |   8,781 B |         - |          NA |
| ReplacedRead           | 4       |   0.8022 ns | 0.0222 ns |  0.0311 ns |   0.7785 ns |   0.7651 ns |   0.8351 ns |   0.8343 ns | 0.005 |   8,855 B |         - |          NA |
| VersionedReadInLambda  | 4       |   1.4440 ns | 0.0219 ns |  0.0327 ns |   1.4598 ns |   1.3721 ns |   1.4777 ns |   1.4721 ns | 0.010 |   9,309 B |         - |          NA |
| ReplacedReadInLambda   | 4       |   1.0392 ns | 0.0251 ns |  0.0360 ns |   1.0418 ns |   0.9923 ns |   1.0772 ns |   1.0752 ns | 0.007 |   8,914 B |         - |          NA |
| VersionedReadLocalCopy | 4       |   1.2518 ns | 0.0188 ns |  0.0264 ns |   1.2320 ns |   1.2226 ns |   1.2862 ns |   1.2813 ns | 0.009 |   9,549 B |         - |          NA |
| ReplacedReadLocalCopy  | 4       |   0.6749 ns | 0.0041 ns |  0.0057 ns |   0.6740 ns |   0.6614 ns |   0.6821 ns |   0.6817 ns | 0.005 |   8,401 B |         - |          NA |

### SnapshotReadContendedBenchmark, four Zen 5 cores (run 2)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 87 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Affinity=000000000000000001010101  Runtime=.NET 11.0  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                 | Workers | Mean        | Error      | StdDev     | Median      | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|----------------------- |-------- |------------:|-----------:|-----------:|------------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**               | **1**       |   **8.9959 ns** |  **0.0074 ns** |  **0.0110 ns** |   **8.9954 ns** |   **8.9761 ns** |   **9.0174 ns** |   **9.0084 ns** |  **1.00** |     **123 B** |         **-** |          **NA** |
| VersionedRead          | 1       |   0.8295 ns |  0.0021 ns |  0.0030 ns |   0.8295 ns |   0.8250 ns |   0.8365 ns |   0.8331 ns |  0.09 |   8,632 B |         - |          NA |
| ReplacedRead           | 1       |   0.7325 ns |  0.0014 ns |  0.0021 ns |   0.7325 ns |   0.7287 ns |   0.7360 ns |   0.7351 ns |  0.08 |   8,824 B |         - |          NA |
| VersionedReadInLambda  | 1       |   1.0215 ns |  0.0018 ns |  0.0027 ns |   1.0213 ns |   1.0170 ns |   1.0262 ns |   1.0250 ns |  0.11 |   8,371 B |         - |          NA |
| ReplacedReadInLambda   | 1       |   0.9683 ns |  0.0506 ns |  0.0742 ns |   0.8999 ns |   0.8964 ns |   1.0469 ns |   1.0450 ns |  0.11 |   8,152 B |         - |          NA |
| VersionedReadLocalCopy | 1       |   0.8270 ns |  0.0011 ns |  0.0017 ns |   0.8270 ns |   0.8243 ns |   0.8304 ns |   0.8290 ns |  0.09 |   8,541 B |         - |          NA |
| ReplacedReadLocalCopy  | 1       |   0.7084 ns |  0.0159 ns |  0.0238 ns |   0.7091 ns |   0.6817 ns |   0.7342 ns |   0.7330 ns |  0.08 |   8,355 B |         - |          NA |
|                        |         |             |            |            |             |             |             |             |       |           |           |             |
| **LockRead**               | **4**       | **158.1013 ns** | **11.7354 ns** | **17.5650 ns** | **158.9405 ns** | **137.8919 ns** | **176.3540 ns** | **175.7863 ns** | **1.000** |   **8,758 B** |         **-** |          **NA** |
| VersionedRead          | 4       |   0.9132 ns |  0.0028 ns |  0.0040 ns |   0.9133 ns |   0.9065 ns |   0.9212 ns |   0.9178 ns | 0.006 |   8,606 B |         - |          NA |
| ReplacedRead           | 4       |   0.7725 ns |  0.0027 ns |  0.0038 ns |   0.7724 ns |   0.7662 ns |   0.7790 ns |   0.7773 ns | 0.005 |   8,861 B |         - |          NA |
| VersionedReadInLambda  | 4       |   1.5112 ns |  0.0780 ns |  0.1143 ns |   1.6041 ns |   1.3917 ns |   1.6372 ns |   1.6299 ns | 0.010 |   9,173 B |         - |          NA |
| ReplacedReadInLambda   | 4       |   1.0041 ns |  0.0052 ns |  0.0077 ns |   1.0055 ns |   0.9923 ns |   1.0179 ns |   1.0137 ns | 0.006 |   8,569 B |         - |          NA |
| VersionedReadLocalCopy | 4       |   1.2528 ns |  0.0136 ns |  0.0195 ns |   1.2540 ns |   1.2284 ns |   1.2771 ns |   1.2731 ns | 0.008 |   9,132 B |         - |          NA |
| ReplacedReadLocalCopy  | 4       |   0.7268 ns |  0.0056 ns |  0.0083 ns |   0.7283 ns |   0.7136 ns |   0.7384 ns |   0.7366 ns | 0.005 |   8,387 B |         - |          NA |

## Read loop in its own method (2026-12-24, HX 370)

- Verdict: **only 1.05-1.10x slower with four readers** - pinned to four Zen 5 cores, the version number is 1.09-1.10x and
  replacement 1.05-1.09x of one reading thread (separated in both runs) once the read loop is a `NoInlining` method
  (`ReadLoop`) called from the `Parallel.For` body
- Four Zen 5 cores (`--affinity 85`), Workers=4 / Workers=1, two runs: `VersionedRead` 1.088x / 1.099x (0.831 → 0.904 ns,
  0.829 → 0.911 ns), `ReplacedRead` 1.085x / 1.054x (0.706 → 0.766 ns, 0.730 → 0.770 ns), `LockRead` 17.1x / 16.0x
- Loop written inside the lambda (`*InLambda`, the form of the previous section) / `ReadLoop`, same `Workers`, separated in
  both runs: Workers=1 `Versioned` 1.22x / 1.23x, `Replaced` 1.25x / 1.26x; Workers=4 `Versioned` 1.65x / 1.53x,
  `Replaced` 1.29x / 1.37x
- The lambda form repeats the previous section: Workers=4 / Workers=1 `VersionedReadInLambda` 1.46x / 1.37x,
  `ReplacedReadInLambda` 1.12x / 1.15x
- Disassembly of `VersionedReadInLambda` (`DOTNET_JitDisasm`, one launch per count, four Zen 5 cores): in the Workers=4
  process the Tier1 ``Parallel+<>c__DisplayClass19_0`2:<ForWorker>b__1`` contains the `SpinWait.SpinOnceCore` call and the
  lambda has no Tier1 body of its own; in the Workers=1 process the call is in the Tier1 `<CreateInLambdaWorker>b__0`
- Unpinned (reference; includes threads placed on the slower Zen 5c cores): Workers=4 / Workers=1 `VersionedRead` 2.08x /
  2.09x, `ReplacedRead` 2.13x / 2.22x, `LockRead` 18.2x / 17.5x
- With four readers the version number and replacement are 0.005-0.006x of `lock` pinned and 0.010-0.011x unpinned
- .NET SDK 11.0.101 / runtime 11.0.1

### SnapshotReadContendedBenchmark, four Zen 5 cores (run 1)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 87.35 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Affinity=000000000000000001010101  Runtime=.NET 11.0  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                | Workers | Mean        | Error      | StdDev     | Median      | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|---------------------- |-------- |------------:|-----------:|-----------:|------------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**              | **1**       |   **8.9939 ns** |  **0.0115 ns** |  **0.0168 ns** |   **8.9891 ns** |   **8.9519 ns** |   **9.0272 ns** |   **9.0160 ns** |  **1.00** |   **8,482 B** |         **-** |          **NA** |
| VersionedRead         | 1       |   0.8313 ns |  0.0010 ns |  0.0015 ns |   0.8310 ns |   0.8283 ns |   0.8344 ns |   0.8335 ns |  0.09 |   8,769 B |         - |          NA |
| ReplacedRead          | 1       |   0.7061 ns |  0.0158 ns |  0.0231 ns |   0.6860 ns |   0.6813 ns |   0.7315 ns |   0.7303 ns |  0.08 |   8,823 B |         - |          NA |
| VersionedReadInLambda | 1       |   1.0181 ns |  0.0014 ns |  0.0020 ns |   1.0186 ns |   1.0140 ns |   1.0224 ns |   1.0200 ns |  0.11 |   8,524 B |         - |          NA |
| ReplacedReadInLambda  | 1       |   0.8818 ns |  0.0118 ns |  0.0173 ns |   0.8883 ns |   0.8386 ns |   0.8924 ns |   0.8897 ns |  0.10 |   8,152 B |         - |          NA |
|                       |         |             |            |            |             |             |             |             |       |           |           |             |
| **LockRead**              | **4**       | **153.6616 ns** | **11.9028 ns** | **17.0706 ns** | **153.2389 ns** | **133.8297 ns** | **174.1750 ns** | **171.2143 ns** | **1.000** |   **8,583 B** |         **-** |          **NA** |
| VersionedRead         | 4       |   0.9044 ns |  0.0065 ns |  0.0097 ns |   0.9062 ns |   0.8905 ns |   0.9193 ns |   0.9159 ns | 0.006 |   8,844 B |         - |          NA |
| ReplacedRead          | 4       |   0.7663 ns |  0.0014 ns |  0.0020 ns |   0.7661 ns |   0.7619 ns |   0.7713 ns |   0.7685 ns | 0.005 |   8,788 B |         - |          NA |
| VersionedReadInLambda | 4       |   1.4885 ns |  0.0792 ns |  0.1161 ns |   1.5816 ns |   1.3664 ns |   1.6178 ns |   1.6042 ns | 0.010 |   8,759 B |         - |          NA |
| ReplacedReadInLambda  | 4       |   0.9849 ns |  0.0163 ns |  0.0228 ns |   1.0018 ns |   0.9579 ns |   1.0124 ns |   1.0096 ns | 0.006 |   8,593 B |         - |          NA |

### SnapshotReadContendedBenchmark, four Zen 5 cores (run 2)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 87.26 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Affinity=000000000000000001010101  Runtime=.NET 11.0  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                | Workers | Mean        | Error     | StdDev    | Median      | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|---------------------- |-------- |------------:|----------:|----------:|------------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**              | **1**       |   **9.0232 ns** | **0.0116 ns** | **0.0174 ns** |   **9.0208 ns** |   **8.9977 ns** |   **9.0619 ns** |   **9.0424 ns** |  **1.00** |   **8,689 B** |         **-** |          **NA** |
| VersionedRead         | 1       |   0.8286 ns | 0.0015 ns | 0.0023 ns |   0.8273 ns |   0.8257 ns |   0.8332 ns |   0.8316 ns |  0.09 |   8,769 B |         - |          NA |
| ReplacedRead          | 1       |   0.7304 ns | 0.0007 ns | 0.0010 ns |   0.7303 ns |   0.7289 ns |   0.7323 ns |   0.7318 ns |  0.08 |   8,453 B |         - |          NA |
| VersionedReadInLambda | 1       |   1.0227 ns | 0.0021 ns | 0.0032 ns |   1.0229 ns |   1.0181 ns |   1.0300 ns |   1.0272 ns |  0.11 |   8,346 B |         - |          NA |
| ReplacedReadInLambda  | 1       |   0.9200 ns | 0.0166 ns | 0.0248 ns |   0.8991 ns |   0.8957 ns |   0.9536 ns |   0.9468 ns |  0.10 |   8,291 B |         - |          NA |
|                       |         |             |           |           |             |             |             |             |       |           |           |             |
| **LockRead**              | **4**       | **144.1660 ns** | **5.6495 ns** | **8.4559 ns** | **142.6238 ns** | **134.0303 ns** | **158.3408 ns** | **155.1206 ns** | **1.000** |   **8,745 B** |         **-** |          **NA** |
| VersionedRead         | 4       |   0.9108 ns | 0.0056 ns | 0.0077 ns |   0.9089 ns |   0.9003 ns |   0.9201 ns |   0.9193 ns | 0.006 |   8,751 B |         - |          NA |
| ReplacedRead          | 4       |   0.7699 ns | 0.0043 ns | 0.0060 ns |   0.7721 ns |   0.7553 ns |   0.7811 ns |   0.7766 ns | 0.005 |   8,454 B |         - |          NA |
| VersionedReadInLambda | 4       |   1.3979 ns | 0.0038 ns | 0.0054 ns |   1.3967 ns |   1.3918 ns |   1.4139 ns |   1.4028 ns | 0.010 |   8,811 B |         - |          NA |
| ReplacedReadInLambda  | 4       |   1.0582 ns | 0.0730 ns | 0.1070 ns |   0.9700 ns |   0.9231 ns |   1.1821 ns |   1.1729 ns | 0.007 |   8,467 B |         - |          NA |

### SnapshotReadContendedBenchmark, unpinned (run 1)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 87.43 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                | Workers | Mean        | Error     | StdDev    | Median      | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|---------------------- |-------- |------------:|----------:|----------:|------------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**              | **1**       |   **9.0389 ns** | **0.0147 ns** | **0.0216 ns** |   **9.0393 ns** |   **9.0025 ns** |   **9.0796 ns** |   **9.0729 ns** |  **1.00** |   **8,688 B** |         **-** |          **NA** |
| VersionedRead         | 1       |   0.8403 ns | 0.0021 ns | 0.0030 ns |   0.8396 ns |   0.8366 ns |   0.8522 ns |   0.8424 ns |  0.09 |   8,770 B |         - |          NA |
| ReplacedRead          | 1       |   0.7480 ns | 0.0407 ns | 0.0596 ns |   0.6932 ns |   0.6899 ns |   0.8106 ns |   0.8101 ns |  0.08 |   8,591 B |         - |          NA |
| VersionedReadInLambda | 1       |   1.0297 ns | 0.0052 ns | 0.0076 ns |   1.0273 ns |   1.0228 ns |   1.0504 ns |   1.0414 ns |  0.11 |   8,371 B |         - |          NA |
| ReplacedReadInLambda  | 1       |   0.8726 ns | 0.0207 ns | 0.0290 ns |   0.8479 ns |   0.8425 ns |   0.9048 ns |   0.9030 ns |  0.10 |   8,153 B |         - |          NA |
|                       |         |             |           |           |             |             |             |             |       |           |           |             |
| **LockRead**              | **4**       | **164.1462 ns** | **1.6976 ns** | **2.5408 ns** | **164.7275 ns** | **158.7711 ns** | **167.6826 ns** | **166.9236 ns** | **1.000** |   **8,744 B** |         **-** |          **NA** |
| VersionedRead         | 4       |   1.7500 ns | 0.0097 ns | 0.0142 ns |   1.7436 ns |   1.7194 ns |   1.7720 ns |   1.7689 ns | 0.011 |   8,756 B |         - |          NA |
| ReplacedRead          | 4       |   1.5927 ns | 0.0149 ns | 0.0223 ns |   1.5931 ns |   1.5656 ns |   1.6468 ns |   1.6306 ns | 0.010 |   8,819 B |         - |          NA |
| VersionedReadInLambda | 4       |   2.6792 ns | 0.0075 ns | 0.0102 ns |   2.6817 ns |   2.6475 ns |   2.6915 ns |   2.6869 ns | 0.016 |   9,199 B |         - |          NA |
| ReplacedReadInLambda  | 4       |   1.7976 ns | 0.0303 ns | 0.0453 ns |   1.7967 ns |   1.7424 ns |   1.8584 ns |   1.8497 ns | 0.011 |   8,476 B |         - |          NA |

### SnapshotReadContendedBenchmark, unpinned (run 2)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 87.75 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                | Workers | Mean        | Error     | StdDev    | Median      | Min         | Max         | P90         | Ratio | Code Size | Allocated | Alloc Ratio |
|---------------------- |-------- |------------:|----------:|----------:|------------:|------------:|------------:|------------:|------:|----------:|----------:|------------:|
| **LockRead**              | **1**       |   **9.0418 ns** | **0.0121 ns** | **0.0177 ns** |   **9.0394 ns** |   **9.0106 ns** |   **9.0862 ns** |   **9.0631 ns** |  **1.00** |   **8,688 B** |         **-** |          **NA** |
| VersionedRead         | 1       |   0.8378 ns | 0.0017 ns | 0.0025 ns |   0.8380 ns |   0.8330 ns |   0.8436 ns |   0.8404 ns |  0.09 |   8,631 B |         - |          NA |
| ReplacedRead          | 1       |   0.6929 ns | 0.0015 ns | 0.0022 ns |   0.6923 ns |   0.6901 ns |   0.6984 ns |   0.6966 ns |  0.08 |   8,595 B |         - |          NA |
| VersionedReadInLambda | 1       |   1.0293 ns | 0.0017 ns | 0.0024 ns |   1.0295 ns |   1.0250 ns |   1.0334 ns |   1.0320 ns |  0.11 |   8,370 B |         - |          NA |
| ReplacedReadInLambda  | 1       |   0.8907 ns | 0.0297 ns | 0.0426 ns |   0.9046 ns |   0.8452 ns |   0.9561 ns |   0.9548 ns |  0.10 |   8,152 B |         - |          NA |
|                       |         |             |           |           |             |             |             |             |       |           |           |             |
| **LockRead**              | **4**       | **157.8492 ns** | **1.5925 ns** | **2.3342 ns** | **157.7642 ns** | **151.8799 ns** | **162.9499 ns** | **160.5819 ns** | **1.000** |   **8,745 B** |         **-** |          **NA** |
| VersionedRead         | 4       |   1.7504 ns | 0.0030 ns | 0.0044 ns |   1.7504 ns |   1.7404 ns |   1.7588 ns |   1.7562 ns | 0.011 |   9,002 B |         - |          NA |
| ReplacedRead          | 4       |   1.5409 ns | 0.0349 ns | 0.0501 ns |   1.5714 ns |   1.4767 ns |   1.6057 ns |   1.5958 ns | 0.010 |   8,592 B |         - |          NA |
| VersionedReadInLambda | 4       |   2.8983 ns | 0.1431 ns | 0.2053 ns |   2.7258 ns |   2.7072 ns |   3.1569 ns |   3.1479 ns | 0.018 |   9,204 B |         - |          NA |
| ReplacedReadInLambda  | 4       |   2.1204 ns | 0.0988 ns | 0.1479 ns |   2.1188 ns |   1.9461 ns |   2.2883 ns |   2.2733 ns | 0.013 |   8,759 B |         - |          NA |

## One and four reading threads with the same harness (2026-12-24, HX 370)

- Verdict: **pinned to four Zen 5 cores, the version number is 1.35x slower with four readers; replacement is
  1.07-1.10x** - `SnapshotReadContendedBenchmark` now runs 1,000,000 reads per worker with `Workers` 1 and 4, so both
  counts use the same `Parallel.For` harness
- Superseded for four readers by the section above: with `Workers` 4 the JIT inlined the loop in the lambda into
  `Parallel.For`, and in its own method the version number is 1.09-1.10x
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
