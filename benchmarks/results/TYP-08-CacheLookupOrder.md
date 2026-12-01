# TYP-08: Put the cache lookup first (CacheLookupOrder / TypeMetadataLookup)

- Verdict: **adopted** - look the cache up first, build on a miss, and pass state to a `static` lambda. Two of
  the supporting claims do not hold on .NET 11 and are corrected in the catalog
- First measurement in this repository, on the reference environment (HX 370, x86-64-v4, .NET 11.0.0 JIT)
- Hit path: 33.44 ns / 368 B → 4.15 ns / 0 B (0.12x)
- Lookup first with a capturing lambda still allocates **32 B on every hit** (5.44 ns): the display class is
  allocated at method entry and Tier1 does not remove it, so no `NoInlining` variant was needed to separate it
- Per-type caching of `GetInterfaces` (42.75 ns / 120 B → 2.99 ns / 0 B) and `GetConstructor` (36.21 ns /
  128 B → 2.99 ns / 0 B) pays
- **`GetInterfaces` on a type without interfaces is 0 B** (2.62 ns), and caching it is slower (3.19 ns on .NET 11,
  3.56 ns on .NET 10). The cache pays from the first interface on (record: 7.52 ns / 32 B → 3.12 ns)
- **`Nullable.GetUnderlyingType` no longer allocates on .NET 11** (2.66 ns / 0 B; .NET 10: 29.11 ns / 32 B).
  Caching it is a gain on .NET 10 (0.12x) and a loss on .NET 11 (1.13x)
- With a type argument, a generic static class (TYP-04) stays faster on .NET 11 too: 0.80 ns against 2.48 ns for
  `Nullable.GetUnderlyingType(typeof(T))` every call (.NET 10: 28.67 ns / 32 B → 0.81 ns)
- Reusing the `GetConstructor` signature array saves 32 B (128 → 96 B) but no time (36.21 vs 36.44 ns,
  overlapping intervals): `GetConstructor` itself allocates the remaining 96 B

## CacheLookupOrderBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.24 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                     | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | Code Size | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|-------:|----------:|------------:|
| ReflectThenLookup          | 33.442 ns | 0.2118 ns | 0.2969 ns | 33.032 ns | 34.301 ns | 33.752 ns |  1.00 |  10,137 B | 0.0440 |     368 B |        1.00 |
| LookupFirstCapturingLambda |  5.439 ns | 0.0575 ns | 0.0748 ns |  5.352 ns |  5.620 ns |  5.543 ns |  0.16 |   3,774 B | 0.0038 |      32 B |        0.09 |
| LookupFirstStaticLambda    |  4.154 ns | 0.2072 ns | 0.2837 ns |  3.855 ns |  4.778 ns |  4.502 ns |  0.12 |   2,717 B |      - |         - |        0.00 |

## TypeMetadataLookupBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.24 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                     | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|----------:|------------:|
| GetUnderlyingTypeEveryCall |  2.653 ns | 0.0129 ns | 0.0177 ns |  2.622 ns |  2.696 ns |  2.673 ns |  1.00 |    0.00 |      - |   2,578 B |         - |          NA |
| CachedUnderlyingType       |  3.008 ns | 0.0308 ns | 0.0431 ns |  2.962 ns |  3.136 ns |  3.062 ns |  1.13 |    0.02 |      - |   3,824 B |         - |          NA |
| GetElementTypeEveryCall    | 42.754 ns | 1.0025 ns | 1.5005 ns | 40.985 ns | 46.988 ns | 44.523 ns | 16.12 |    0.57 | 0.0143 |   5,123 B |     120 B |          NA |
| CachedElementType          |  2.994 ns | 0.0153 ns | 0.0204 ns |  2.962 ns |  3.046 ns |  3.018 ns |  1.13 |    0.01 |      - |   4,142 B |         - |          NA |
| GetConstructorEveryCall    | 36.214 ns | 0.1692 ns | 0.2258 ns | 35.763 ns | 36.751 ns | 36.498 ns | 13.65 |    0.12 | 0.0153 |  17,797 B |     128 B |          NA |
| ReusedSignatureArray       | 36.436 ns | 0.5800 ns | 0.7743 ns | 35.500 ns | 37.922 ns | 37.461 ns | 13.74 |    0.30 | 0.0114 |  17,773 B |      96 B |          NA |
| CachedConstructor          |  2.985 ns | 0.0289 ns | 0.0405 ns |  2.926 ns |  3.103 ns |  3.034 ns |  1.13 |    0.02 |      - |   3,709 B |         - |          NA |

## Nullable.GetUnderlyingType on .NET 10 and .NET 11

The `MediumRun-.NET 11.0` rows come from the class attribute; the `.NET 10.0` / `.NET 11.0` rows were added
with `--runtimes net10.0 net11.0 --job medium`.

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.39 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 11.0           : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                     | Job                 | Runtime   | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | Code Size | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |-------------------- |---------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|-------:|----------:|------------:|
| GetUnderlyingTypeEveryCall | .NET 10.0           | .NET 10.0 | 29.108 ns | 0.3845 ns | 0.5390 ns | 28.404 ns | 30.311 ns | 29.883 ns |  1.00 |   2,421 B | 0.0038 |      32 B |        1.00 |
| CachedUnderlyingType       | .NET 10.0           | .NET 10.0 |  3.536 ns | 0.0279 ns | 0.0381 ns |  3.467 ns |  3.597 ns |  3.572 ns |  0.12 |   1,065 B |      - |         - |        0.00 |
| GetUnderlyingTypeEveryCall | .NET 11.0           | .NET 11.0 |  2.656 ns | 0.0206 ns | 0.0282 ns |  2.615 ns |  2.702 ns |  2.698 ns |  0.09 |   2,514 B |      - |         - |        0.00 |
| CachedUnderlyingType       | .NET 11.0           | .NET 11.0 |  3.018 ns | 0.0227 ns | 0.0303 ns |  2.970 ns |  3.092 ns |  3.048 ns |  0.10 |   3,824 B |      - |         - |        0.00 |
| GetUnderlyingTypeEveryCall | MediumRun-.NET 11.0 | .NET 11.0 |  2.657 ns | 0.0142 ns | 0.0194 ns |  2.628 ns |  2.710 ns |  2.685 ns |  0.09 |   2,514 B |      - |         - |        0.00 |
| CachedUnderlyingType       | MediumRun-.NET 11.0 | .NET 11.0 |  3.038 ns | 0.0209 ns | 0.0286 ns |  2.990 ns |  3.114 ns |  3.071 ns |  0.10 |   3,937 B |      - |         - |        0.00 |

## InterfaceProbeBenchmark, .NET 10 and .NET 11

Added 2026-12-01. `ProbeEveryCall` scans `GetInterfaces()` for `IEnumerable<T>` (arrays leave early through
`GetElementType()`), `Cached` keeps the answer in a `ConcurrentDictionary<Type, Type?>`, and `GetInterfacesOnly`
returns the length of the copied array. `None` is a sealed class without interfaces, `Record` a sealed record
(`IEquatable<T>` only), `List` is `List<int>` and `String` is `string`.

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.2 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method            | Job                 | Runtime   | Shape  | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Gen0   | Allocated | Alloc Ratio |
|------------------ |-------------------- |---------- |------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|-------:|----------:|------------:|
| **GetInterfacesOnly** | **MediumRun-.NET 10.0** | **.NET 10.0** | **None**   |  **1.753 ns** | **0.0271 ns** | **0.0397 ns** |  **1.736 ns** |  **1.707 ns** |  **1.848 ns** |  **1.803 ns** |  **0.67** |    **0.02** |   **2,823 B** |      **-** |         **-** |          **NA** |
| ProbeEveryCall    | MediumRun-.NET 10.0 | .NET 10.0 | None   |  2.619 ns | 0.0150 ns | 0.0225 ns |  2.617 ns |  2.583 ns |  2.674 ns |  2.645 ns |  1.00 |    0.00 |  12,007 B |      - |         - |          NA |
| Cached            | MediumRun-.NET 10.0 | .NET 10.0 | None   |  3.557 ns | 0.0108 ns | 0.0155 ns |  3.555 ns |  3.535 ns |  3.588 ns |  3.580 ns |  1.36 |    0.01 |   3,184 B |      - |         - |          NA |
|                   |                     |           |        |           |           |           |           |           |           |           |       |         |           |        |           |             |
| GetInterfacesOnly | MediumRun-.NET 11.0 | .NET 11.0 | None   |  1.797 ns | 0.0753 ns | 0.1080 ns |  1.857 ns |  1.673 ns |  1.955 ns |  1.913 ns |  0.69 |    0.04 |   2,765 B |      - |         - |          NA |
| ProbeEveryCall    | MediumRun-.NET 11.0 | .NET 11.0 | None   |  2.617 ns | 0.0084 ns | 0.0121 ns |  2.618 ns |  2.595 ns |  2.642 ns |  2.632 ns |  1.00 |    0.00 |  12,482 B |      - |         - |          NA |
| Cached            | MediumRun-.NET 11.0 | .NET 11.0 | None   |  3.194 ns | 0.0915 ns | 0.1283 ns |  3.281 ns |  3.017 ns |  3.342 ns |  3.329 ns |  1.22 |    0.05 |   4,154 B |      - |         - |          NA |
|                   |                     |           |        |           |           |           |           |           |           |           |       |         |           |        |           |             |
| **GetInterfacesOnly** | **MediumRun-.NET 10.0** | **.NET 10.0** | **Record** |  **5.357 ns** | **0.0488 ns** | **0.0715 ns** |  **5.344 ns** |  **5.254 ns** |  **5.521 ns** |  **5.475 ns** |  **0.65** |    **0.01** |   **2,807 B** | **0.0038** |      **32 B** |        **1.00** |
| ProbeEveryCall    | MediumRun-.NET 10.0 | .NET 10.0 | Record |  8.243 ns | 0.0481 ns | 0.0674 ns |  8.241 ns |  8.146 ns |  8.453 ns |  8.316 ns |  1.00 |    0.00 |  13,397 B | 0.0038 |      32 B |        1.00 |
| Cached            | MediumRun-.NET 10.0 | .NET 10.0 | Record |  3.560 ns | 0.0227 ns | 0.0333 ns |  3.553 ns |  3.511 ns |  3.641 ns |  3.603 ns |  0.43 |    0.01 |   3,275 B |      - |         - |        0.00 |
|                   |                     |           |        |           |           |           |           |           |           |           |       |         |           |        |           |             |
| GetInterfacesOnly | MediumRun-.NET 11.0 | .NET 11.0 | Record |  5.251 ns | 0.0270 ns | 0.0387 ns |  5.260 ns |  5.181 ns |  5.317 ns |  5.300 ns |  0.70 |    0.01 |   2,843 B | 0.0038 |      32 B |        1.00 |
| ProbeEveryCall    | MediumRun-.NET 11.0 | .NET 11.0 | Record |  7.518 ns | 0.0512 ns | 0.0734 ns |  7.506 ns |  7.390 ns |  7.729 ns |  7.622 ns |  1.00 |    0.00 |  12,907 B | 0.0038 |      32 B |        1.00 |
| Cached            | MediumRun-.NET 11.0 | .NET 11.0 | Record |  3.115 ns | 0.0411 ns | 0.0590 ns |  3.096 ns |  3.023 ns |  3.210 ns |  3.178 ns |  0.41 |    0.01 |   4,245 B |      - |         - |        0.00 |
|                   |                     |           |        |           |           |           |           |           |           |           |       |         |           |        |           |             |
| **GetInterfacesOnly** | **MediumRun-.NET 10.0** | **.NET 10.0** | **List**   |  **7.238 ns** | **0.0402 ns** | **0.0576 ns** |  **7.239 ns** |  **7.096 ns** |  **7.365 ns** |  **7.295 ns** |  **0.16** |    **0.00** |   **2,807 B** | **0.0105** |      **88 B** |        **0.73** |
| ProbeEveryCall    | MediumRun-.NET 10.0 | .NET 10.0 | List   | 44.082 ns | 0.3334 ns | 0.4888 ns | 43.970 ns | 43.372 ns | 45.251 ns | 44.731 ns |  1.00 |    0.00 |  14,192 B | 0.0143 |     120 B |        1.00 |
| Cached            | MediumRun-.NET 10.0 | .NET 10.0 | List   |  3.558 ns | 0.0078 ns | 0.0115 ns |  3.558 ns |  3.537 ns |  3.580 ns |  3.574 ns |  0.08 |    0.00 |   3,275 B |      - |         - |        0.00 |
|                   |                     |           |        |           |           |           |           |           |           |           |       |         |           |        |           |             |
| GetInterfacesOnly | MediumRun-.NET 11.0 | .NET 11.0 | List   |  7.239 ns | 0.0337 ns | 0.0473 ns |  7.234 ns |  7.145 ns |  7.370 ns |  7.286 ns |  0.17 |    0.00 |   2,843 B | 0.0105 |      88 B |        0.73 |
| ProbeEveryCall    | MediumRun-.NET 11.0 | .NET 11.0 | List   | 42.929 ns | 0.3307 ns | 0.4636 ns | 43.103 ns | 42.154 ns | 43.477 ns | 43.430 ns |  1.00 |    0.00 |  14,105 B | 0.0143 |     120 B |        1.00 |
| Cached            | MediumRun-.NET 11.0 | .NET 11.0 | List   |  3.063 ns | 0.0159 ns | 0.0223 ns |  3.053 ns |  3.039 ns |  3.138 ns |  3.089 ns |  0.07 |    0.00 |   4,245 B |      - |         - |        0.00 |
|                   |                     |           |        |           |           |           |           |           |           |           |       |         |           |        |           |             |
| **GetInterfacesOnly** | **MediumRun-.NET 10.0** | **.NET 10.0** | **String** |  **7.789 ns** | **0.0995 ns** | **0.1362 ns** |  **7.733 ns** |  **7.616 ns** |  **8.054 ns** |  **7.975 ns** |  **0.18** |    **0.00** |   **2,822 B** | **0.0115** |      **96 B** |        **0.75** |
| ProbeEveryCall    | MediumRun-.NET 10.0 | .NET 10.0 | String | 43.268 ns | 0.2481 ns | 0.3559 ns | 43.338 ns | 42.602 ns | 44.045 ns | 43.650 ns |  1.00 |    0.00 |  14,146 B | 0.0153 |     128 B |        1.00 |
| Cached            | MediumRun-.NET 10.0 | .NET 10.0 | String |  3.552 ns | 0.0082 ns | 0.0118 ns |  3.550 ns |  3.536 ns |  3.584 ns |  3.566 ns |  0.08 |    0.00 |   3,275 B |      - |         - |        0.00 |
|                   |                     |           |        |           |           |           |           |           |           |           |       |         |           |        |           |             |
| GetInterfacesOnly | MediumRun-.NET 11.0 | .NET 11.0 | String |  7.708 ns | 0.0618 ns | 0.0887 ns |  7.686 ns |  7.554 ns |  7.879 ns |  7.833 ns |  0.17 |    0.00 |   2,843 B | 0.0115 |      96 B |        0.75 |
| ProbeEveryCall    | MediumRun-.NET 11.0 | .NET 11.0 | String | 45.127 ns | 0.1885 ns | 0.2822 ns | 45.130 ns | 44.706 ns | 45.810 ns | 45.515 ns |  1.00 |    0.00 |  14,060 B | 0.0153 |     128 B |        1.00 |
| Cached            | MediumRun-.NET 11.0 | .NET 11.0 | String |  3.058 ns | 0.0089 ns | 0.0130 ns |  3.057 ns |  3.036 ns |  3.086 ns |  3.072 ns |  0.07 |    0.00 |   4,245 B |      - |         - |        0.00 |

## Nullable.GetUnderlyingType with a type argument, .NET 10 and .NET 11

Added 2026-12-01. `GetUnderlyingTypeOfTypeArgument` calls `Nullable.GetUnderlyingType(typeof(T))` with `T = int?`
every time; `GenericStaticUnderlyingType` reads the same answer from a static property of a generic static class
(TYP-04). Run with `--filter "*TypeMetadataLookupBenchmark.*Underlying*" --runtimes net10.0 net11.0 --job medium`.

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.54 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 11.0           : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                          | Job                 | Runtime   | Mean       | Error     | StdDev    | Median     | Min        | Max        | P90        | Ratio | RatioSD | Code Size | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |-------------------- |---------- |-----------:|----------:|----------:|-----------:|-----------:|-----------:|-----------:|------:|--------:|----------:|-------:|----------:|------------:|
| GetUnderlyingTypeEveryCall      | .NET 10.0           | .NET 10.0 | 30.8987 ns | 0.5695 ns | 0.8348 ns | 30.9442 ns | 29.7603 ns | 32.5884 ns | 31.9374 ns |  1.00 |    0.00 |   2,421 B | 0.0038 |      32 B |        1.00 |
| CachedUnderlyingType            | .NET 10.0           | .NET 10.0 |  3.5705 ns | 0.0160 ns | 0.0235 ns |  3.5756 ns |  3.5256 ns |  3.6076 ns |  3.5978 ns |  0.12 |    0.00 |   3,056 B |      - |         - |        0.00 |
| GetUnderlyingTypeOfTypeArgument | .NET 10.0           | .NET 10.0 | 28.6690 ns | 0.2366 ns | 0.3468 ns | 28.7020 ns | 27.9806 ns | 29.3573 ns | 29.1191 ns |  0.93 |    0.03 |     589 B | 0.0038 |      32 B |        1.00 |
| GenericStaticUnderlyingType     | .NET 10.0           | .NET 10.0 |  0.8068 ns | 0.0035 ns | 0.0049 ns |  0.8051 ns |  0.8017 ns |  0.8211 ns |  0.8140 ns |  0.03 |    0.00 |      11 B |      - |         - |        0.00 |
| GetUnderlyingTypeEveryCall      | .NET 11.0           | .NET 11.0 |  2.7332 ns | 0.0249 ns | 0.0357 ns |  2.7296 ns |  2.6814 ns |  2.8380 ns |  2.7750 ns |  0.09 |    0.00 |   2,514 B |      - |         - |        0.00 |
| CachedUnderlyingType            | .NET 11.0           | .NET 11.0 |  3.0905 ns | 0.0234 ns | 0.0320 ns |  3.0797 ns |  3.0512 ns |  3.1584 ns |  3.1334 ns |  0.10 |    0.00 |   3,824 B |      - |         - |        0.00 |
| GetUnderlyingTypeOfTypeArgument | .NET 11.0           | .NET 11.0 |  2.4829 ns | 0.0068 ns | 0.0096 ns |  2.4799 ns |  2.4700 ns |  2.5088 ns |  2.4968 ns |  0.08 |    0.00 |   2,427 B |      - |         - |        0.00 |
| GenericStaticUnderlyingType     | .NET 11.0           | .NET 11.0 |  0.8038 ns | 0.0018 ns | 0.0027 ns |  0.8037 ns |  0.7991 ns |  0.8092 ns |  0.8071 ns |  0.03 |    0.00 |      11 B |      - |         - |        0.00 |
| GetUnderlyingTypeEveryCall      | MediumRun-.NET 11.0 | .NET 11.0 |  2.7193 ns | 0.0193 ns | 0.0283 ns |  2.7194 ns |  2.6755 ns |  2.7843 ns |  2.7544 ns |  0.09 |    0.00 |   2,514 B |      - |         - |        0.00 |
| CachedUnderlyingType            | MediumRun-.NET 11.0 | .NET 11.0 |  3.2516 ns | 0.1351 ns | 0.1849 ns |  3.3922 ns |  3.0409 ns |  3.4564 ns |  3.4407 ns |  0.11 |    0.01 |   3,824 B |      - |         - |        0.00 |
| GetUnderlyingTypeOfTypeArgument | MediumRun-.NET 11.0 | .NET 11.0 |  2.4831 ns | 0.0071 ns | 0.0101 ns |  2.4822 ns |  2.4669 ns |  2.5017 ns |  2.4974 ns |  0.08 |    0.00 |   2,427 B |      - |         - |        0.00 |
| GenericStaticUnderlyingType     | MediumRun-.NET 11.0 | .NET 11.0 |  0.8050 ns | 0.0014 ns | 0.0019 ns |  0.8047 ns |  0.8022 ns |  0.8090 ns |  0.8084 ns |  0.03 |    0.00 |      11 B |      - |         - |        0.00 |

## Basis for the verdict

1. **Hit path:** reflection in front of the lookup is the whole cost - 368 B and 29 ns of the 33 ns. The
   intervals of the three forms are disjoint
2. **The capturing lambda:** 32 B remains on the hit path and is not removed by escape analysis, which is the
   reason the order fix alone is not enough. The static lambda with state is the only 0 B form
3. **Metadata caching:** decided per API. `GetInterfaces` and `GetConstructor` keep allocating on .NET 11 and
   caching them is 12-14x faster. `Nullable.GetUnderlyingType` changed between generations; on a multi-target
   library the cache still pays on `net10.0` and costs 0.36 ns on `net11.0`
4. **Reusing the signature array:** allocation axis only. The time difference is within the intervals; Code
   Size 17,797 vs 17,773 B differs, so it is recorded as noise rather than no difference
5. **Against the Zen 3 reference:** same direction. The hit path is 33 ns here against 129-146 ns there, and
   the 32 B of the capturing form matches the 32-40 B the first library attempt left behind
6. **`GetInterfaces` by the shape of the type:** a type without interfaces allocates nothing (0 B,
   2.62 ns on both runtimes), so the per-type cache only adds the dictionary lookup (1.22x on .NET 11, 1.36x on
   .NET 10, disjoint intervals). With one interface the copy is 32 B and the cache wins (0.41x); `List<int>` and
   `string` copy 88-96 B plus 32 B for `GenericTypeArguments` and the cache is 0.07-0.08x. .NET 10 and .NET 11
   agree, so this is not a version difference
7. **`Nullable.GetUnderlyingType` with a type argument:** the generic static class reads a static property (11 B
   of code, 0.80 ns on both runtimes) and beats calling with `typeof(T)` every time on .NET 11 as well (2.48 ns,
   disjoint intervals). Unlike the dictionary cache, it does not turn into a loss on .NET 11
