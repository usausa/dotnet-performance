# STK-05: Boxing vs cached boxes (-1/0/1 flag values)

## Enum.ToString (2026-12-01, HX 370)

- Verdict: `Enum.ToString()` of a defined value allocates the 24 B box only; the name string is reused. An undefined
  value 42 is 24 B too, and a [Flags] combination (`Read | Write`) builds a new string as well (72 B)
- `Enum.GetName` (1.27-1.30 ns, `null` for an undefined value or a combination), `Enum.TryFormat` into a `char[]`
  (2.70-8.36 ns) and a generated `switch` returning constants (1.63 ns) allocate 0 B; `ToString()` takes 4.82-5.85 ns
  and 13.1-13.3 ns for the combination. The generated `switch` falls back to `ToString()` for 42, hence its 24 B
- net10 and net11 are the same

### EnumToStringBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 80.66 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method          | Job                 | Runtime   | Case             | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|---------------- |-------------------- |---------- |----------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|----------:|------------:|
| **CallToString**    | **.NET 10.0**           | **.NET 10.0** | **Defined**          |  **4.839 ns** | **0.0555 ns** | **0.0814 ns** |  **4.697 ns** |  **4.991 ns** |  **4.975 ns** |  **1.00** |    **0.00** | **0.0029** |   **8,373 B** |      **24 B** |        **1.00** |
| CallGetName     | .NET 10.0           | .NET 10.0 | Defined          |  1.272 ns | 0.0074 ns | 0.0111 ns |  1.245 ns |  1.292 ns |  1.285 ns |  0.26 |    0.00 |      - |  10,154 B |         - |        0.00 |
| CallTryFormat   | .NET 10.0           | .NET 10.0 | Defined          |  3.002 ns | 0.0153 ns | 0.0214 ns |  2.952 ns |  3.040 ns |  3.028 ns |  0.62 |    0.01 |      - |  11,781 B |         - |        0.00 |
| GeneratedSwitch | .NET 10.0           | .NET 10.0 | Defined          |  1.628 ns | 0.0050 ns | 0.0073 ns |  1.611 ns |  1.641 ns |  1.636 ns |  0.34 |    0.01 |      - |   5,036 B |         - |        0.00 |
|                 |                     |           |                  |           |           |           |           |           |           |       |         |        |           |           |             |
| CallToString    | MediumRun-.NET 11.0 | .NET 11.0 | Defined          |  4.819 ns | 0.0605 ns | 0.0887 ns |  4.698 ns |  5.087 ns |  4.935 ns |  1.00 |    0.00 | 0.0029 |   8,301 B |      24 B |        1.00 |
| CallGetName     | MediumRun-.NET 11.0 | .NET 11.0 | Defined          |  1.302 ns | 0.0086 ns | 0.0126 ns |  1.281 ns |  1.321 ns |  1.317 ns |  0.27 |    0.01 |      - |   9,646 B |         - |        0.00 |
| CallTryFormat   | MediumRun-.NET 11.0 | .NET 11.0 | Defined          |  3.062 ns | 0.0380 ns | 0.0557 ns |  2.959 ns |  3.179 ns |  3.111 ns |  0.64 |    0.02 |      - |  12,161 B |         - |        0.00 |
| GeneratedSwitch | MediumRun-.NET 11.0 | .NET 11.0 | Defined          |  1.628 ns | 0.0074 ns | 0.0108 ns |  1.609 ns |  1.645 ns |  1.640 ns |  0.34 |    0.01 |      - |   5,215 B |         - |        0.00 |
|                 |                     |           |                  |           |           |           |           |           |           |       |         |        |           |           |             |
| **CallToString**    | **.NET 10.0**           | **.NET 10.0** | **Undefined**        |  **5.849 ns** | **0.0515 ns** | **0.0772 ns** |  **5.685 ns** |  **5.995 ns** |  **5.948 ns** |  **1.00** |    **0.00** | **0.0029** |   **8,837 B** |      **24 B** |        **1.00** |
| CallGetName     | .NET 10.0           | .NET 10.0 | Undefined        |  1.266 ns | 0.0094 ns | 0.0140 ns |  1.242 ns |  1.295 ns |  1.285 ns |  0.22 |    0.00 |      - |  10,113 B |         - |        0.00 |
| CallTryFormat   | .NET 10.0           | .NET 10.0 | Undefined        |  2.709 ns | 0.0408 ns | 0.0611 ns |  2.631 ns |  2.841 ns |  2.801 ns |  0.46 |    0.01 |      - |  11,737 B |         - |        0.00 |
| GeneratedSwitch | .NET 10.0           | .NET 10.0 | Undefined        |  6.688 ns | 0.0391 ns | 0.0561 ns |  6.559 ns |  6.785 ns |  6.761 ns |  1.14 |    0.02 | 0.0029 |   5,067 B |      24 B |        1.00 |
|                 |                     |           |                  |           |           |           |           |           |           |       |         |        |           |           |             |
| CallToString    | MediumRun-.NET 11.0 | .NET 11.0 | Undefined        |  4.857 ns | 0.0496 ns | 0.0711 ns |  4.757 ns |  5.056 ns |  4.946 ns |  1.00 |    0.00 | 0.0029 |   9,604 B |      24 B |        1.00 |
| CallGetName     | MediumRun-.NET 11.0 | .NET 11.0 | Undefined        |  1.268 ns | 0.0094 ns | 0.0137 ns |  1.245 ns |  1.308 ns |  1.280 ns |  0.26 |    0.00 |      - |   9,636 B |         - |        0.00 |
| CallTryFormat   | MediumRun-.NET 11.0 | .NET 11.0 | Undefined        |  2.704 ns | 0.0128 ns | 0.0188 ns |  2.666 ns |  2.742 ns |  2.729 ns |  0.56 |    0.01 |      - |  11,876 B |         - |        0.00 |
| GeneratedSwitch | MediumRun-.NET 11.0 | .NET 11.0 | Undefined        |  5.704 ns | 0.0722 ns | 0.1080 ns |  5.501 ns |  5.882 ns |  5.827 ns |  1.17 |    0.03 | 0.0029 |   6,536 B |      24 B |        1.00 |
|                 |                     |           |                  |           |           |           |           |           |           |       |         |        |           |           |             |
| **CallToString**    | **.NET 10.0**           | **.NET 10.0** | **FlagsCombination** | **13.280 ns** | **0.1172 ns** | **0.1681 ns** | **13.019 ns** | **13.736 ns** | **13.500 ns** |  **1.00** |    **0.00** | **0.0086** |  **11,544 B** |      **72 B** |        **1.00** |
| CallGetName     | .NET 10.0           | .NET 10.0 | FlagsCombination |  1.275 ns | 0.0150 ns | 0.0224 ns |  1.247 ns |  1.343 ns |  1.301 ns |  0.10 |    0.00 |      - |  11,384 B |         - |        0.00 |
| CallTryFormat   | .NET 10.0           | .NET 10.0 | FlagsCombination |  8.355 ns | 0.1111 ns | 0.1662 ns |  8.065 ns |  8.607 ns |  8.564 ns |  0.63 |    0.01 |      - |  13,599 B |         - |        0.00 |
| GeneratedSwitch | .NET 10.0           | .NET 10.0 | FlagsCombination |  1.627 ns | 0.0077 ns | 0.0113 ns |  1.605 ns |  1.656 ns |  1.641 ns |  0.12 |    0.00 |      - |   5,039 B |         - |        0.00 |
|                 |                     |           |                  |           |           |           |           |           |           |       |         |        |           |           |             |
| CallToString    | MediumRun-.NET 11.0 | .NET 11.0 | FlagsCombination | 13.096 ns | 0.0755 ns | 0.1083 ns | 12.941 ns | 13.396 ns | 13.253 ns |  1.00 |    0.00 | 0.0086 |  11,821 B |      72 B |        1.00 |
| CallGetName     | MediumRun-.NET 11.0 | .NET 11.0 | FlagsCombination |  1.269 ns | 0.0107 ns | 0.0153 ns |  1.248 ns |  1.316 ns |  1.290 ns |  0.10 |    0.00 |      - |  11,364 B |         - |        0.00 |
| CallTryFormat   | MediumRun-.NET 11.0 | .NET 11.0 | FlagsCombination |  8.083 ns | 0.0735 ns | 0.1077 ns |  7.851 ns |  8.284 ns |  8.199 ns |  0.62 |    0.01 |      - |  21,753 B |         - |        0.00 |
| GeneratedSwitch | MediumRun-.NET 11.0 | .NET 11.0 | FlagsCombination |  1.629 ns | 0.0065 ns | 0.0098 ns |  1.614 ns |  1.648 ns |  1.642 ns |  0.12 |    0.00 |      - |   5,224 B |         - |        0.00 |

## net11 / net10 re-verification (2026-11-18, HX 370)

- Verdict: unchanged - the cached box is 0.69x of direct boxing on net11 (0.76x on net10), 0 B against 24 B

### BoxingCacheBenchmark

net10 → net11 per row:

| Method | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|
| DirectBoxing | 3.604 ns | 3.475 ns | 0.96 | 24 B → 24 B | 557 B → 522 B |
| CachedBox | 2.725 ns | 2.393 ns | 0.88 | - → - | 634 B → 605 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.46 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method       | Job                 | Runtime   | Mean     | Error     | StdDev    | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------- |-------------------- |---------- |---------:|----------:|----------:|---------:|---------:|---------:|------:|--------:|----------:|-------:|-------:|----------:|------------:|
| DirectBoxing | .NET 10.0           | .NET 10.0 | 3.604 ns | 0.0256 ns | 0.0351 ns | 3.567 ns | 3.718 ns | 3.644 ns |  1.00 |    0.00 |     557 B | 0.0029 | 0.0000 |      24 B |        1.00 |
| CachedBox    | .NET 10.0           | .NET 10.0 | 2.725 ns | 0.0080 ns | 0.0118 ns | 2.698 ns | 2.741 ns | 2.739 ns |  0.76 |    0.01 |     634 B |      - |      - |         - |        0.00 |
|              |                     |           |          |           |           |          |          |          |       |         |           |        |        |           |             |
| DirectBoxing | MediumRun-.NET 11.0 | .NET 11.0 | 3.475 ns | 0.0331 ns | 0.0485 ns | 3.405 ns | 3.600 ns | 3.566 ns |  1.00 |    0.00 |     522 B | 0.0029 | 0.0000 |      24 B |        1.00 |
| CachedBox    | MediumRun-.NET 11.0 | .NET 11.0 | 2.393 ns | 0.0445 ns | 0.0594 ns | 2.323 ns | 2.473 ns | 2.463 ns |  0.69 |    0.02 |     605 B |      - |      - |         - |        0.00 |

## Earlier record

- Verdict: adopted (wins on both axes here)
- Direct boxing: 3.68 ns + 24 B per op; cached-box switch: 2.54 ns / 0 B (0.69x)
- The three-way branch is cheaper than the pointer-bump allocation on this core; where allocation outpaces branching the time can flip, but the GC-pressure win holds regardless
- Escape analysis already stack-allocates non-escaping boxes (see pattern body) - cache only escaping, hot, known-value boxes

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method       | Mean     | Error     | StdDev    | Min      | Max      | P90      | Ratio | RatioSD | Gen0   | Code Size | Gen1   | Allocated | Alloc Ratio |
|------------- |---------:|----------:|----------:|---------:|---------:|---------:|------:|--------:|-------:|----------:|-------:|----------:|------------:|
| DirectBoxing | 3.677 ns | 0.0845 ns | 0.1156 ns | 3.281 ns | 3.911 ns | 3.808 ns |  1.00 |    0.04 | 0.0029 |     597 B | 0.0000 |      24 B |        1.00 |
| CachedBox    | 2.537 ns | 0.0182 ns | 0.0255 ns | 2.492 ns | 2.615 ns | 2.568 ns |  0.69 |    0.02 |      - |     677 B |      - |         - |        0.00 |
