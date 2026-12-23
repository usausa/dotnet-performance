# LAB: ankerl::unordered_dense layout vs Dictionary<string, int> (1024 keys)

## Sparse int keys (2026-12-23, HX 370)

- Verdict: **adopted with a condition** - a linear-probing table twice the entry count, indexed by multiply-shift, hits at
  0.47-0.57x of `Dictionary<int, int>`; misses are faster only at 16 entries
- Hits (16 / 256 / 4,096): `Dictionary` 1.564 / 1.509 / 1.837, `FrozenDictionary` 1.441 / 1.441 / 1.730, linear probe
  0.732 / 0.861 / 0.897 ns
- Misses: `Dictionary` 1.220 / 1.102 / 1.217, `FrozenDictionary` 1.241 / 1.279 / 1.402, linear probe 0.956 / 1.179 /
  1.291 ns. `FrozenDictionary` misses are slower than `Dictionary` from 256 entries (16 overlaps)
- The string-key rejection of R-22 below is unchanged

### IntKeyTableBenchmark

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
| Method          | Count | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|---------------- |------ |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|----------:|------------:|
| **DictionaryHit**   | **16**    | **1.5644 ns** | **0.0169 ns** | **0.0237 ns** | **1.5581 ns** | **1.5270 ns** | **1.6159 ns** | **1.5946 ns** |  **1.00** |    **0.00** |     **429 B** |         **-** |          **NA** |
| FrozenHit       | 16    | 1.4412 ns | 0.0173 ns | 0.0253 ns | 1.4272 ns | 1.4155 ns | 1.4992 ns | 1.4844 ns |  0.92 |    0.02 |     285 B |         - |          NA |
| LinearProbeHit  | 16    | 0.7324 ns | 0.0032 ns | 0.0047 ns | 0.7317 ns | 0.7255 ns | 0.7429 ns | 0.7386 ns |  0.47 |    0.01 |     153 B |         - |          NA |
| DictionaryMiss  | 16    | 1.2203 ns | 0.0190 ns | 0.0285 ns | 1.2172 ns | 1.1805 ns | 1.2872 ns | 1.2608 ns |  0.78 |    0.02 |     429 B |         - |          NA |
| FrozenMiss      | 16    | 1.2410 ns | 0.0102 ns | 0.0153 ns | 1.2446 ns | 1.2164 ns | 1.2733 ns | 1.2579 ns |  0.79 |    0.02 |     312 B |         - |          NA |
| LinearProbeMiss | 16    | 0.9562 ns | 0.0311 ns | 0.0425 ns | 0.9383 ns | 0.9249 ns | 1.0938 ns | 1.0145 ns |  0.61 |    0.03 |     160 B |         - |          NA |
|                 |       |           |           |           |           |           |           |           |       |         |           |           |             |
| **DictionaryHit**   | **256**   | **1.5092 ns** | **0.0067 ns** | **0.0096 ns** | **1.5081 ns** | **1.4966 ns** | **1.5324 ns** | **1.5196 ns** |  **1.00** |    **0.00** |     **429 B** |         **-** |          **NA** |
| FrozenHit       | 256   | 1.4409 ns | 0.0311 ns | 0.0456 ns | 1.4314 ns | 1.3696 ns | 1.5030 ns | 1.4985 ns |  0.95 |    0.03 |     279 B |         - |          NA |
| LinearProbeHit  | 256   | 0.8610 ns | 0.0238 ns | 0.0349 ns | 0.8521 ns | 0.8284 ns | 0.9668 ns | 0.8990 ns |  0.57 |    0.02 |     153 B |         - |          NA |
| DictionaryMiss  | 256   | 1.1018 ns | 0.0126 ns | 0.0173 ns | 1.0987 ns | 1.0760 ns | 1.1343 ns | 1.1267 ns |  0.73 |    0.01 |     429 B |         - |          NA |
| FrozenMiss      | 256   | 1.2788 ns | 0.0228 ns | 0.0319 ns | 1.2792 ns | 1.2196 ns | 1.3523 ns | 1.3118 ns |  0.85 |    0.02 |     309 B |         - |          NA |
| LinearProbeMiss | 256   | 1.1790 ns | 0.0046 ns | 0.0066 ns | 1.1773 ns | 1.1700 ns | 1.1973 ns | 1.1859 ns |  0.78 |    0.01 |     160 B |         - |          NA |
|                 |       |           |           |           |           |           |           |           |       |         |           |           |             |
| **DictionaryHit**   | **4096**  | **1.8365 ns** | **0.0322 ns** | **0.0472 ns** | **1.8240 ns** | **1.7862 ns** | **1.9937 ns** | **1.8659 ns** |  **1.00** |    **0.00** |     **429 B** |         **-** |          **NA** |
| FrozenHit       | 4096  | 1.7300 ns | 0.0134 ns | 0.0196 ns | 1.7234 ns | 1.7006 ns | 1.7899 ns | 1.7579 ns |  0.94 |    0.02 |     279 B |         - |          NA |
| LinearProbeHit  | 4096  | 0.8969 ns | 0.0065 ns | 0.0094 ns | 0.8954 ns | 0.8818 ns | 0.9169 ns | 0.9110 ns |  0.49 |    0.01 |     153 B |         - |          NA |
| DictionaryMiss  | 4096  | 1.2167 ns | 0.0123 ns | 0.0185 ns | 1.2151 ns | 1.1829 ns | 1.2596 ns | 1.2439 ns |  0.66 |    0.02 |     429 B |         - |          NA |
| FrozenMiss      | 4096  | 1.4019 ns | 0.0107 ns | 0.0157 ns | 1.4023 ns | 1.3689 ns | 1.4402 ns | 1.4214 ns |  0.76 |    0.02 |     312 B |         - |          NA |
| LinearProbeMiss | 4096  | 1.2912 ns | 0.0138 ns | 0.0206 ns | 1.2887 ns | 1.2575 ns | 1.3386 ns | 1.3206 ns |  0.70 |    0.02 |     160 B |         - |          NA |

## Same randomized hash (2026-12-01, HX 370)

- Verdict: unchanged - not adopted (R-22), but the reason changes. `DictionaryOrdinalHit` passed
  `StringComparer.Ordinal`, which `Dictionary<string, TValue>` replaces with its non-randomized comparer, so that
  row never used the randomized hash. `DictionaryRandomizedHit` now uses a comparer that calls
  `string.GetHashCode(StringComparison.Ordinal)` (randomized), the same hash the Ankerl table calls
- With the same hash, `Dictionary` takes 6.85 / 6.93 μs (net10 / net11) and the Ankerl table 5.84 / 5.94 μs:
  the table is 0.85x, disjoint intervals. Most of the 1.48x is the hash, not the layout
- The 1.40x on x86-64-v3 came from the same `StringComparer.Ordinal` control
- The `MediumRun-.NET 11.0` row of `DictionaryRandomizedHit` (9.53 μs, StdDev 2.40 μs) is noisy; the other two
  runs agree at 6.85-6.93 μs
- Run with `--runtimes net10.0 net11.0 --job medium`

### HashTableDesignBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 82.16 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 11.0           : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                  | Job                 | Runtime   | Mean     | Error     | StdDev    | Median    | Min      | Max       | P90       | Ratio | RatioSD | Gen0   | Code Size | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------------- |---------- |---------:|----------:|----------:|----------:|---------:|----------:|----------:|------:|--------:|-------:|----------:|-------:|----------:|------------:|
| DictionaryHit           | .NET 10.0           | .NET 10.0 | 4.091 μs | 0.0250 μs | 0.0366 μs |  4.078 μs | 4.040 μs |  4.162 μs |  4.148 μs |  1.00 |    0.00 |      - |   1,017 B |      - |         - |          NA |
| DictionaryRandomizedHit | .NET 10.0           | .NET 10.0 | 6.854 μs | 0.0204 μs | 0.0300 μs |  6.856 μs | 6.796 μs |  6.903 μs |  6.889 μs |  1.68 |    0.02 |      - |   1,461 B |      - |         - |          NA |
| AnkerlHit               | .NET 10.0           | .NET 10.0 | 5.836 μs | 0.0270 μs | 0.0360 μs |  5.837 μs | 5.781 μs |  5.910 μs |  5.877 μs |  1.43 |    0.02 |      - |   1,061 B |      - |         - |          NA |
| DictionaryMiss          | .NET 10.0           | .NET 10.0 | 3.468 μs | 0.0123 μs | 0.0176 μs |  3.464 μs | 3.434 μs |  3.509 μs |  3.490 μs |  0.85 |    0.01 |      - |     502 B |      - |         - |          NA |
| AnkerlMiss              | .NET 10.0           | .NET 10.0 | 5.339 μs | 0.0342 μs | 0.0501 μs |  5.339 μs | 5.268 μs |  5.440 μs |  5.418 μs |  1.31 |    0.02 |      - |   1,086 B |      - |         - |          NA |
| DictionaryBuild         | .NET 10.0           | .NET 10.0 | 6.148 μs | 0.0500 μs | 0.0733 μs |  6.136 μs | 6.039 μs |  6.297 μs |  6.237 μs |  1.50 |    0.02 | 3.6850 |   4,882 B |      - |   30936 B |          NA |
| AnkerlBuild             | .NET 10.0           | .NET 10.0 | 7.641 μs | 0.0424 μs | 0.0608 μs |  7.637 μs | 7.506 μs |  7.781 μs |  7.714 μs |  1.87 |    0.02 | 3.4332 |   1,135 B | 0.1984 |   28744 B |          NA |
| DictionaryHit           | .NET 11.0           | .NET 11.0 | 3.906 μs | 0.0198 μs | 0.0284 μs |  3.901 μs | 3.870 μs |  3.967 μs |  3.945 μs |  0.95 |    0.01 |      - |     991 B |      - |         - |          NA |
| DictionaryRandomizedHit | .NET 11.0           | .NET 11.0 | 6.929 μs | 0.0367 μs | 0.0538 μs |  6.910 μs | 6.864 μs |  7.083 μs |  6.995 μs |  1.69 |    0.02 |      - |     950 B |      - |         - |          NA |
| AnkerlHit               | .NET 11.0           | .NET 11.0 | 5.936 μs | 0.0249 μs | 0.0365 μs |  5.927 μs | 5.875 μs |  6.046 μs |  5.973 μs |  1.45 |    0.02 |      - |     557 B |      - |         - |          NA |
| DictionaryMiss          | .NET 11.0           | .NET 11.0 | 3.392 μs | 0.0138 μs | 0.0202 μs |  3.390 μs | 3.357 μs |  3.434 μs |  3.418 μs |  0.83 |    0.01 |      - |     487 B |      - |         - |          NA |
| AnkerlMiss              | .NET 11.0           | .NET 11.0 | 5.456 μs | 0.0587 μs | 0.0861 μs |  5.437 μs | 5.351 μs |  5.676 μs |  5.598 μs |  1.33 |    0.02 |      - |     968 B |      - |         - |          NA |
| DictionaryBuild         | .NET 11.0           | .NET 11.0 | 6.118 μs | 0.0367 μs | 0.0538 μs |  6.131 μs | 5.994 μs |  6.204 μs |  6.175 μs |  1.50 |    0.02 | 3.6850 |   5,129 B |      - |   30936 B |          NA |
| AnkerlBuild             | .NET 11.0           | .NET 11.0 | 7.269 μs | 0.0269 μs | 0.0386 μs |  7.270 μs | 7.182 μs |  7.363 μs |  7.310 μs |  1.78 |    0.02 | 3.4332 |   1,009 B | 0.1984 |   28744 B |          NA |
| DictionaryHit           | MediumRun-.NET 11.0 | .NET 11.0 | 3.860 μs | 0.0158 μs | 0.0216 μs |  3.858 μs | 3.818 μs |  3.916 μs |  3.887 μs |  0.94 |    0.01 |      - |   1,176 B |      - |         - |          NA |
| DictionaryRandomizedHit | MediumRun-.NET 11.0 | .NET 11.0 | 9.525 μs | 1.7086 μs | 2.3952 μs | 11.576 μs | 6.868 μs | 11.724 μs | 11.670 μs |  2.33 |    0.58 |      - |   1,365 B |      - |         - |          NA |
| AnkerlHit               | MediumRun-.NET 11.0 | .NET 11.0 | 5.920 μs | 0.0251 μs | 0.0352 μs |  5.917 μs | 5.859 μs |  6.028 μs |  5.960 μs |  1.45 |    0.02 |      - |     991 B |      - |         - |          NA |
| DictionaryMiss          | MediumRun-.NET 11.0 | .NET 11.0 | 3.389 μs | 0.0128 μs | 0.0188 μs |  3.385 μs | 3.355 μs |  3.428 μs |  3.413 μs |  0.83 |    0.01 |      - |     470 B |      - |         - |          NA |
| AnkerlMiss              | MediumRun-.NET 11.0 | .NET 11.0 | 5.447 μs | 0.0458 μs | 0.0685 μs |  5.471 μs | 5.322 μs |  5.559 μs |  5.518 μs |  1.33 |    0.02 |      - |   1,005 B |      - |         - |          NA |
| DictionaryBuild         | MediumRun-.NET 11.0 | .NET 11.0 | 6.153 μs | 0.0564 μs | 0.0845 μs |  6.142 μs | 5.974 μs |  6.380 μs |  6.238 μs |  1.50 |    0.02 | 3.6850 |   5,129 B |      - |   30936 B |          NA |
| AnkerlBuild             | MediumRun-.NET 11.0 | .NET 11.0 | 7.308 μs | 0.0292 μs | 0.0409 μs |  7.312 μs | 7.227 μs |  7.368 μs |  7.354 μs |  1.79 |    0.02 | 3.4332 |   1,503 B | 0.1984 |   28744 B |          NA |

## net11 / net10 re-verification (2026-11-19, HX 370)

- Verdict: unchanged - not adopted (R-22). The Robin Hood + fingerprint table is 1.55x of Dictionary on hit and 1.61x on miss on net11 (1.46x / 1.56x on net10)
- Dictionary hit got 0.95x faster on net11 (3.96 → 3.75 μs) and the table did not, so the gap widens slightly

### HashTableDesignBenchmark

net10 → net11 per row:

| Method | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|
| DictionaryHit | 3.961 μs | 3.750 μs | 0.95 | - → - | 1,173 B → 572 B |
| DictionaryOrdinalHit | 3.916 μs | 3.780 μs | 0.97 | - → - | 1,017 B → 759 B |
| AnkerlHit | 5.767 μs | 5.811 μs | 1.01 | - → - | 1,064 B → 557 B |
| DictionaryMiss | 3.371 μs | 3.322 μs | 0.99 | - → - | 502 B → 485 B |
| AnkerlMiss | 5.271 μs | 5.354 μs | 1.02 | - → - | 1,043 B → 553 B |
| DictionaryBuild | 5.964 μs | 5.891 μs | 0.99 | 30936 B → 30936 B | 4,880 B → 5,129 B |
| AnkerlBuild | 7.355 μs | 7.101 μs | 0.97 | 28744 B → 28744 B | 1,630 B → 1,009 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 69.93 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method               | Job                 | Runtime   | Mean     | Error     | StdDev    | Median   | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |-------------------- |---------- |---------:|----------:|----------:|---------:|---------:|---------:|---------:|------:|--------:|----------:|-------:|-------:|----------:|------------:|
| DictionaryHit        | .NET 10.0           | .NET 10.0 | 3.961 μs | 0.0672 μs | 0.1006 μs | 3.927 μs | 3.873 μs | 4.284 μs | 4.149 μs |  1.00 |    0.00 |   1,173 B |      - |      - |         - |          NA |
| DictionaryOrdinalHit | .NET 10.0           | .NET 10.0 | 3.916 μs | 0.0203 μs | 0.0297 μs | 3.924 μs | 3.861 μs | 3.953 μs | 3.947 μs |  0.99 |    0.02 |   1,017 B |      - |      - |         - |          NA |
| AnkerlHit            | .NET 10.0           | .NET 10.0 | 5.767 μs | 0.0425 μs | 0.0637 μs | 5.763 μs | 5.671 μs | 5.993 μs | 5.845 μs |  1.46 |    0.04 |   1,064 B |      - |      - |         - |          NA |
| DictionaryMiss       | .NET 10.0           | .NET 10.0 | 3.371 μs | 0.0097 μs | 0.0136 μs | 3.371 μs | 3.350 μs | 3.407 μs | 3.386 μs |  0.85 |    0.02 |     502 B |      - |      - |         - |          NA |
| AnkerlMiss           | .NET 10.0           | .NET 10.0 | 5.271 μs | 0.0290 μs | 0.0397 μs | 5.262 μs | 5.232 μs | 5.385 μs | 5.317 μs |  1.33 |    0.03 |   1,043 B |      - |      - |         - |          NA |
| DictionaryBuild      | .NET 10.0           | .NET 10.0 | 5.964 μs | 0.0980 μs | 0.1342 μs | 6.050 μs | 5.796 μs | 6.147 μs | 6.108 μs |  1.51 |    0.05 |   4,880 B | 3.6850 |      - |   30936 B |          NA |
| AnkerlBuild          | .NET 10.0           | .NET 10.0 | 7.355 μs | 0.0525 μs | 0.0736 μs | 7.389 μs | 7.255 μs | 7.462 μs | 7.437 μs |  1.86 |    0.05 |   1,630 B | 3.4332 | 0.1984 |   28744 B |          NA |
|                      |                     |           |          |           |           |          |          |          |          |       |         |           |        |        |           |             |
| DictionaryHit        | MediumRun-.NET 11.0 | .NET 11.0 | 3.750 μs | 0.0103 μs | 0.0151 μs | 3.751 μs | 3.727 μs | 3.777 μs | 3.772 μs |  1.00 |    0.00 |     572 B |      - |      - |         - |          NA |
| DictionaryOrdinalHit | MediumRun-.NET 11.0 | .NET 11.0 | 3.780 μs | 0.0300 μs | 0.0400 μs | 3.761 μs | 3.737 μs | 3.851 μs | 3.836 μs |  1.01 |    0.01 |     759 B |      - |      - |         - |          NA |
| AnkerlHit            | MediumRun-.NET 11.0 | .NET 11.0 | 5.811 μs | 0.0293 μs | 0.0430 μs | 5.799 μs | 5.753 μs | 5.876 μs | 5.863 μs |  1.55 |    0.01 |     557 B |      - |      - |         - |          NA |
| DictionaryMiss       | MediumRun-.NET 11.0 | .NET 11.0 | 3.322 μs | 0.0096 μs | 0.0131 μs | 3.322 μs | 3.296 μs | 3.349 μs | 3.337 μs |  0.89 |    0.00 |     485 B |      - |      - |         - |          NA |
| AnkerlMiss           | MediumRun-.NET 11.0 | .NET 11.0 | 5.354 μs | 0.0120 μs | 0.0179 μs | 5.356 μs | 5.328 μs | 5.391 μs | 5.373 μs |  1.43 |    0.01 |     553 B |      - |      - |         - |          NA |
| DictionaryBuild      | MediumRun-.NET 11.0 | .NET 11.0 | 5.891 μs | 0.0314 μs | 0.0460 μs | 5.896 μs | 5.812 μs | 5.992 μs | 5.943 μs |  1.57 |    0.01 |   5,129 B | 3.6850 |      - |   30936 B |          NA |
| AnkerlBuild          | MediumRun-.NET 11.0 | .NET 11.0 | 7.101 μs | 0.0136 μs | 0.0195 μs | 7.101 μs | 7.055 μs | 7.155 μs | 7.121 μs |  1.89 |    0.01 |   1,009 B | 3.4332 | 0.1984 |   28744 B |          NA |

## Earlier record

- Verdict: NOT adopted (R-22). The Robin Hood + fingerprint layout is 1.48x SLOWER than Dictionary on hit lookups (5.82 vs 3.93 us), 1.58x slower on misses (5.33 vs 3.38 us) and 1.21x slower to build (7.98 vs 6.59 us); every pair has non-overlapping CIs
- The gap is not the hash function: giving Dictionary the same randomized string hash (StringComparer.Ordinal) leaves Ankerl still 1.48x slower (5.82 vs 3.92 us)
- The B550H (x86-64-v3) provisional run had the same sign at a smaller margin (hit 1.26-1.66x, miss 1.14-1.30x, build equal), so the newer core widens the gap rather than closing it. Allocation counts match on both machines (30,936 vs 28,744 B per build)
- The article's 3.8x came from a Dictionary baseline of 18.6 us per 1024 lookups; .NET 10's Dictionary does the same work in 3.9 us here (5.7-7.8 us on x86-64-v3), i.e. the baseline was the outlier

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.9457/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.401
  [Host]              : .NET 10.0.12 (10.0.12, 10.0.1226.42308), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.12 (10.0.12, 10.0.1226.42308), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method               | Mean     | Error     | StdDev    | Median   | Min      | Max      | P90      | Ratio | RatioSD | Gen0   | Code Size | Gen1   | Allocated | Alloc Ratio |
|--------------------- |---------:|----------:|----------:|---------:|---------:|---------:|---------:|------:|--------:|-------:|----------:|-------:|----------:|------------:|
| DictionaryHit        | 3.931 μs | 0.0292 μs | 0.0400 μs | 3.929 μs | 3.878 μs | 4.048 μs | 3.986 μs |  1.00 |    0.01 |      - |     991 B |      - |         - |          NA |
| DictionaryOrdinalHit | 3.919 μs | 0.0229 μs | 0.0322 μs | 3.910 μs | 3.874 μs | 4.014 μs | 3.956 μs |  1.00 |    0.01 |      - |     803 B |      - |         - |          NA |
| AnkerlHit            | 5.819 μs | 0.0299 μs | 0.0389 μs | 5.806 μs | 5.763 μs | 5.918 μs | 5.864 μs |  1.48 |    0.02 |      - |     978 B |      - |         - |          NA |
| DictionaryMiss       | 3.376 μs | 0.0304 μs | 0.0436 μs | 3.365 μs | 3.331 μs | 3.520 μs | 3.421 μs |  0.86 |    0.01 |      - |     502 B |      - |         - |          NA |
| AnkerlMiss           | 5.328 μs | 0.0225 μs | 0.0309 μs | 5.327 μs | 5.278 μs | 5.376 μs | 5.368 μs |  1.36 |    0.02 |      - |     849 B |      - |         - |          NA |
| DictionaryBuild      | 6.593 μs | 0.3365 μs | 0.4717 μs | 6.848 μs | 6.075 μs | 7.369 μs | 7.129 μs |  1.68 |    0.12 | 3.6850 |   4,098 B |      - |   30936 B |          NA |
| AnkerlBuild          | 7.976 μs | 0.0778 μs | 0.1140 μs | 7.982 μs | 7.730 μs | 8.160 μs | 8.110 μs |  2.03 |    0.03 | 3.4256 |   1,633 B | 0.1678 |   28744 B |          NA |
