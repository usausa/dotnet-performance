# VEC-01: Explicit SIMD (Vector<T> / Vector256)

## Instruction sets on NativeAOT (2026-12-22, HX 370)

- Verdict: **adopted with a condition** - publishing for x86-64-v3 instead of the default x86-64-v2 halves the SIMD paths
  and `LeadingZeroCount`; v4 helps further only where the library uses 512-bit paths
- Baseline is x86-64-v2, the default of `dotnet publish` on x64. `native` is x86-64-v4 on this machine and matches the v4 rows
- v3 against v2: `VectorSum` 0.46x, `SpanIndexOf` 0.47x, `SpanSequenceEqual` 0.48x, `Utf8Encode` 0.50x, `LeadingZeros` 0.50x
- v4 against v3: `SpanIndexOf` 23.19 vs 30.16 ns, `Utf8Encode` 54.13 vs 56.68 ns (disjoint); `VectorSum`, `SpanSequenceEqual`
  and `LeadingZeros` overlap
- `PopCounts` is the same in all four jobs (x86-64-v2 already includes `popcnt`)

### InstructionSetBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 82.09 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  native    : .NET 11.0.0, X64 NativeAOT x86-64-v4
  x86-64-v2 : .NET 11.0.0, X64 NativeAOT x86-64-v2
  x86-64-v3 : .NET 11.0.0, X64 NativeAOT x86-64-v3
  x86-64-v4 : .NET 11.0.0, X64 NativeAOT x86-64-v4

Runtime=NativeAOT 11.0  Toolchain=CsProjNativeAot  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method            | Job       | InstructionSet | Mean        | Error    | StdDev   | Median      | Min         | Max         | P90         | Ratio | RatioSD |
|------------------ |---------- |--------------- |------------:|---------:|---------:|------------:|------------:|------------:|------------:|------:|--------:|
| VectorSum         | native    | native         |   169.53 ns | 0.599 ns | 0.897 ns |   169.52 ns |   167.69 ns |   171.33 ns |   170.78 ns |  0.47 |    0.00 |
| VectorSum         | x86-64-v2 | x86-64-v2      |   364.05 ns | 1.243 ns | 1.860 ns |   364.39 ns |   357.40 ns |   366.96 ns |   365.99 ns |  1.00 |    0.00 |
| VectorSum         | x86-64-v3 | x86-64-v3      |   168.23 ns | 0.442 ns | 0.661 ns |   168.33 ns |   165.90 ns |   169.15 ns |   168.74 ns |  0.46 |    0.00 |
| VectorSum         | x86-64-v4 | x86-64-v4      |   168.38 ns | 0.238 ns | 0.325 ns |   168.35 ns |   167.71 ns |   169.09 ns |   168.75 ns |  0.46 |    0.00 |
|                   |           |                |             |          |          |             |             |             |             |       |         |
| SpanIndexOf       | native    | native         |    23.12 ns | 0.103 ns | 0.148 ns |    23.11 ns |    22.89 ns |    23.50 ns |    23.31 ns |  0.36 |    0.00 |
| SpanIndexOf       | x86-64-v2 | x86-64-v2      |    64.17 ns | 0.257 ns | 0.377 ns |    64.08 ns |    63.53 ns |    65.04 ns |    64.72 ns |  1.00 |    0.00 |
| SpanIndexOf       | x86-64-v3 | x86-64-v3      |    30.16 ns | 0.082 ns | 0.121 ns |    30.14 ns |    29.99 ns |    30.59 ns |    30.32 ns |  0.47 |    0.00 |
| SpanIndexOf       | x86-64-v4 | x86-64-v4      |    23.19 ns | 0.082 ns | 0.118 ns |    23.22 ns |    23.01 ns |    23.44 ns |    23.31 ns |  0.36 |    0.00 |
|                   |           |                |             |          |          |             |             |             |             |       |         |
| SpanSequenceEqual | native    | native         |    39.52 ns | 0.074 ns | 0.111 ns |    39.50 ns |    39.34 ns |    39.73 ns |    39.67 ns |  0.51 |    0.01 |
| SpanSequenceEqual | x86-64-v2 | x86-64-v2      |    77.24 ns | 0.861 ns | 1.234 ns |    76.95 ns |    76.08 ns |    81.16 ns |    78.73 ns |  1.00 |    0.00 |
| SpanSequenceEqual | x86-64-v3 | x86-64-v3      |    37.35 ns | 2.353 ns | 3.449 ns |    40.37 ns |    33.72 ns |    40.87 ns |    40.76 ns |  0.48 |    0.04 |
| SpanSequenceEqual | x86-64-v4 | x86-64-v4      |    39.50 ns | 0.071 ns | 0.104 ns |    39.49 ns |    39.35 ns |    39.64 ns |    39.63 ns |  0.51 |    0.01 |
|                   |           |                |             |          |          |             |             |             |             |       |         |
| Utf8Encode        | native    | native         |    54.43 ns | 0.235 ns | 0.352 ns |    54.43 ns |    53.84 ns |    55.10 ns |    54.90 ns |  0.48 |    0.00 |
| Utf8Encode        | x86-64-v2 | x86-64-v2      |   113.66 ns | 0.275 ns | 0.403 ns |   113.68 ns |   113.01 ns |   114.43 ns |   114.20 ns |  1.00 |    0.00 |
| Utf8Encode        | x86-64-v3 | x86-64-v3      |    56.68 ns | 0.105 ns | 0.158 ns |    56.70 ns |    56.34 ns |    56.92 ns |    56.85 ns |  0.50 |    0.00 |
| Utf8Encode        | x86-64-v4 | x86-64-v4      |    54.13 ns | 0.152 ns | 0.208 ns |    54.13 ns |    53.79 ns |    54.60 ns |    54.39 ns |  0.48 |    0.00 |
|                   |           |                |             |          |          |             |             |             |             |       |         |
| LeadingZeros      | native    | native         |   827.12 ns | 2.339 ns | 3.501 ns |   826.66 ns |   821.90 ns |   835.86 ns |   830.37 ns |  0.50 |    0.00 |
| LeadingZeros      | x86-64-v2 | x86-64-v2      | 1,646.61 ns | 3.467 ns | 4.860 ns | 1,647.28 ns | 1,637.66 ns | 1,656.52 ns | 1,651.01 ns |  1.00 |    0.00 |
| LeadingZeros      | x86-64-v3 | x86-64-v3      |   825.66 ns | 1.595 ns | 2.288 ns |   825.28 ns |   821.38 ns |   831.23 ns |   828.22 ns |  0.50 |    0.00 |
| LeadingZeros      | x86-64-v4 | x86-64-v4      |   827.39 ns | 3.738 ns | 5.479 ns |   826.32 ns |   821.71 ns |   846.10 ns |   834.16 ns |  0.50 |    0.00 |
|                   |           |                |             |          |          |             |             |             |             |       |         |
| PopCounts         | native    | native         |   827.11 ns | 2.459 ns | 3.526 ns |   826.61 ns |   822.40 ns |   836.95 ns |   831.87 ns |  1.00 |    0.00 |
| PopCounts         | x86-64-v2 | x86-64-v2      |   825.08 ns | 1.390 ns | 1.902 ns |   825.08 ns |   822.21 ns |   829.67 ns |   827.32 ns |  1.00 |    0.00 |
| PopCounts         | x86-64-v3 | x86-64-v3      |   825.04 ns | 1.458 ns | 2.137 ns |   824.70 ns |   821.64 ns |   830.18 ns |   827.53 ns |  1.00 |    0.00 |
| PopCounts         | x86-64-v4 | x86-64-v4      |   826.38 ns | 2.022 ns | 2.964 ns |   825.88 ns |   821.56 ns |   832.73 ns |   830.68 ns |  1.00 |    0.00 |

## net11 / net10 re-verification (2026-11-18, HX 370)

- Verdict: unchanged - Vector<T> 0.17x and Vector256 0.22x of the scalar loop on net11 (0.15x / 0.23x on net10)
- Vector<T> reads 1.10x on net11 (125.2 → 137.5 ns, code 161 → 167 B); it is still the fastest form

### VectorSumBenchmark

net10 → net11 per row:

| Method | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|
| ScalarSum | 819.7 ns | 817.6 ns | 1.00 | - → - | 51 B → 51 B |
| EnumerableSum | 254.9 ns | 248.9 ns | 0.98 | - → - | 608 B → 801 B |
| VectorTSum | 125.2 ns | 137.5 ns | 1.10 | - → - | 161 B → 167 B |
| Vector256Sum | 187.0 ns | 181.5 ns | 0.97 | - → - | 122 B → 118 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.64 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method        | Job                 | Runtime   | Mean     | Error   | StdDev  | Min      | Max      | P90      | Ratio | Code Size | Allocated | Alloc Ratio |
|-------------- |-------------------- |---------- |---------:|--------:|--------:|---------:|---------:|---------:|------:|----------:|----------:|------------:|
| ScalarSum     | .NET 10.0           | .NET 10.0 | 819.7 ns | 2.12 ns | 3.11 ns | 815.3 ns | 828.7 ns | 824.0 ns |  1.00 |      51 B |         - |          NA |
| EnumerableSum | .NET 10.0           | .NET 10.0 | 254.9 ns | 0.39 ns | 0.58 ns | 253.9 ns | 256.0 ns | 255.5 ns |  0.31 |     608 B |         - |          NA |
| VectorTSum    | .NET 10.0           | .NET 10.0 | 125.2 ns | 0.67 ns | 0.96 ns | 123.9 ns | 127.3 ns | 126.5 ns |  0.15 |     161 B |         - |          NA |
| Vector256Sum  | .NET 10.0           | .NET 10.0 | 187.0 ns | 0.25 ns | 0.37 ns | 186.2 ns | 187.7 ns | 187.3 ns |  0.23 |     122 B |         - |          NA |
|               |                     |           |          |         |         |          |          |          |       |           |           |             |
| ScalarSum     | MediumRun-.NET 11.0 | .NET 11.0 | 817.6 ns | 1.31 ns | 1.79 ns | 813.4 ns | 821.5 ns | 819.3 ns |  1.00 |      51 B |         - |          NA |
| EnumerableSum | MediumRun-.NET 11.0 | .NET 11.0 | 248.9 ns | 0.39 ns | 0.56 ns | 247.4 ns | 249.9 ns | 249.5 ns |  0.30 |     801 B |         - |          NA |
| VectorTSum    | MediumRun-.NET 11.0 | .NET 11.0 | 137.5 ns | 4.53 ns | 6.21 ns | 130.5 ns | 144.8 ns | 144.0 ns |  0.17 |     167 B |         - |          NA |
| Vector256Sum  | MediumRun-.NET 11.0 | .NET 11.0 | 181.5 ns | 3.39 ns | 5.08 ns | 175.4 ns | 187.5 ns | 186.9 ns |  0.22 |     118 B |         - |          NA |

## Earlier record

- Verdict: adopted - explicit SIMD is decisively faster than scalar; write it width-agnostic (`Vector<T>`)
- Both SIMD forms beat the scalar loop by a wide margin: Vector\<T\> 0.14x, Vector256 0.22x - the policy "use SIMD for bulk aggregation" stands regardless of CPU
- **Correction (2026-12-22): the gap between the two forms (118.3 vs 184.3 ns, non-overlapping CIs) is not a matter of width.** `Vector<T>` is at most 256 bits by default, so `Vector<int>.Count` is 8 on AVX-512 cores too (512 bits needs `DOTNET_MaxVectorTBitWidth=512`), and both methods have the same code size on an AVX2-only machine (167 / 118 B on .NET 11). The `Vector256` form re-reads the length of the field array and sign-extends its index every iteration; the `Vector<T>` form keeps both in registers
- `Enumerable.Sum` checks for overflow and the other three forms wrap, so its row is not the same work
- Width-agnostic code is the safe default across CPUs; hardcode a width only when the algorithm needs specific lane semantics
- Enumerable.Sum is 0.31x with no code of your own (BCL is vectorized) - prefer BCL SIMD APIs first

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method        | Mean     | Error    | StdDev   | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|-------------- |---------:|---------:|---------:|---------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| ScalarSum     | 826.3 ns | 17.81 ns | 24.97 ns | 809.5 ns | 903.3 ns | 856.8 ns |  1.00 |    0.04 |      51 B |         - |          NA |
| EnumerableSum | 252.3 ns |  0.29 ns |  0.42 ns | 251.4 ns | 253.2 ns | 252.8 ns |  0.31 |    0.01 |     857 B |         - |          NA |
| VectorTSum    | 118.3 ns |  0.53 ns |  0.79 ns | 116.8 ns | 119.9 ns | 119.4 ns |  0.14 |    0.00 |     161 B |         - |          NA |
| Vector256Sum  | 184.3 ns |  2.85 ns |  4.26 ns | 168.2 ns | 186.7 ns | 186.2 ns |  0.22 |    0.01 |     122 B |         - |          NA |
