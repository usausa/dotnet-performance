# VEC-03: Sums split across accumulators

## Accumulator count and vector width (2026-12-22, HX 370)

- Verdict: **adopted** - four accumulators are faster for `int` and `double`, at 64 elements as well as 4,096
- `int`, 4,096 elements: one `Vector256` accumulator 168.1 ns → four 76.6 ns (0.46x); one `Vector512` 80.7 ns (0.48x)
- `int`, 64 elements: 1.91 → 1.57 ns (0.82x); `Vector512` overlaps `Vector256` (1.89 ns)
- `double`, 4,096 elements: scalar 2,365 ns, four scalars 605 ns (0.26x), one `Vector256` 566 ns (0.24x),
  four `Vector256` 154 ns (0.07x). `Enumerable.Sum` over `double` equals the single scalar loop (2,365 ns)
- `int` with an overflow check (`Fixed256Checked`, 265.5 ns) is slower than `Enumerable.Sum` (249.2 ns), so
  keep `Enumerable.Sum` when the check is needed
- `Vector<T>` stays at 256 bits on this AVX-512 machine (`VectorT` 165.2 ns, same as `Fixed256`)

### VectorWidthBenchmark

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
| Method           | Length | Mean       | Error     | StdDev     | Median     | Min        | Max        | P90        | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |------- |-----------:|----------:|-----------:|-----------:|-----------:|-----------:|-----------:|------:|--------:|----------:|----------:|------------:|
| **VectorT**          | **64**     |   **1.897 ns** | **0.0125 ns** |  **0.0180 ns** |   **1.898 ns** |   **1.860 ns** |   **1.930 ns** |   **1.926 ns** |  **1.00** |    **0.00** |     **109 B** |         **-** |          **NA** |
| Fixed128         | 64     |   2.822 ns | 0.0279 ns |  0.0408 ns |   2.811 ns |   2.762 ns |   2.943 ns |   2.866 ns |  1.49 |    0.03 |      96 B |         - |          NA |
| Fixed256         | 64     |   1.912 ns | 0.0190 ns |  0.0266 ns |   1.906 ns |   1.877 ns |   1.989 ns |   1.947 ns |  1.01 |    0.02 |     109 B |         - |          NA |
| Fixed512         | 64     |   1.888 ns | 0.0080 ns |  0.0118 ns |   1.886 ns |   1.866 ns |   1.908 ns |   1.905 ns |  1.00 |    0.01 |     122 B |         - |          NA |
| Fixed256FourSums | 64     |   1.574 ns | 0.0759 ns |  0.1064 ns |   1.663 ns |   1.447 ns |   1.698 ns |   1.679 ns |  0.83 |    0.06 |     147 B |         - |          NA |
| Fixed256Checked  | 64     |   4.396 ns | 0.0823 ns |  0.1232 ns |   4.408 ns |   3.966 ns |   4.573 ns |   4.525 ns |  2.32 |    0.07 |     273 B |         - |          NA |
| EnumerableSum    | 64     |   3.685 ns | 0.0101 ns |  0.0145 ns |   3.681 ns |   3.662 ns |   3.724 ns |   3.702 ns |  1.94 |    0.02 |     800 B |         - |          NA |
|                  |        |            |           |            |            |            |            |            |       |         |           |           |             |
| **VectorT**          | **4096**   | **165.204 ns** | **1.9970 ns** |  **2.8640 ns** | **164.913 ns** | **160.830 ns** | **168.771 ns** | **168.490 ns** |  **1.00** |    **0.00** |     **109 B** |         **-** |          **NA** |
| Fixed128         | 4096   | 356.184 ns | 7.8031 ns | 11.6793 ns | 359.978 ns | 309.131 ns | 363.724 ns | 363.216 ns |  2.16 |    0.08 |      96 B |         - |          NA |
| Fixed256         | 4096   | 168.065 ns | 0.3439 ns |  0.5040 ns | 167.982 ns | 166.999 ns | 168.826 ns | 168.774 ns |  1.02 |    0.02 |     109 B |         - |          NA |
| Fixed512         | 4096   |  80.704 ns | 0.3079 ns |  0.4608 ns |  80.573 ns |  80.046 ns |  81.975 ns |  81.288 ns |  0.49 |    0.01 |     122 B |         - |          NA |
| Fixed256FourSums | 4096   |  76.632 ns | 0.4244 ns |  0.6221 ns |  76.594 ns |  75.832 ns |  77.794 ns |  77.505 ns |  0.46 |    0.01 |     147 B |         - |          NA |
| Fixed256Checked  | 4096   | 265.496 ns | 0.2629 ns |  0.3853 ns | 265.585 ns | 264.496 ns | 265.934 ns | 265.838 ns |  1.61 |    0.03 |     273 B |         - |          NA |
| EnumerableSum    | 4096   | 249.156 ns | 0.2876 ns |  0.3936 ns | 249.217 ns | 248.504 ns | 250.070 ns | 249.574 ns |  1.51 |    0.03 |   1,011 B |         - |          NA |

### FloatSumBenchmark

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
| Method         | Length | Mean         | Error     | StdDev    | Min          | Max          | P90          | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|--------------- |------- |-------------:|----------:|----------:|-------------:|-------------:|-------------:|------:|--------:|----------:|----------:|------------:|
| **ScalarOneSum**   | **64**     |    **16.680 ns** | **0.1191 ns** | **0.1782 ns** |    **16.277 ns** |    **17.152 ns** |    **16.883 ns** |  **1.00** |    **0.00** |      **32 B** |         **-** |          **NA** |
| ScalarFourSums | 64     |     7.271 ns | 0.0223 ns | 0.0334 ns |     7.213 ns |     7.341 ns |     7.317 ns |  0.44 |    0.00 |     117 B |         - |          NA |
| VectorOneSum   | 64     |     3.403 ns | 0.0534 ns | 0.0799 ns |     3.263 ns |     3.597 ns |     3.497 ns |  0.20 |    0.01 |      94 B |         - |          NA |
| VectorFourSums | 64     |     2.496 ns | 0.0080 ns | 0.0110 ns |     2.471 ns |     2.522 ns |     2.507 ns |  0.15 |    0.00 |     132 B |         - |          NA |
| EnumerableSum  | 64     |    16.995 ns | 0.1505 ns | 0.2252 ns |    16.692 ns |    17.524 ns |    17.283 ns |  1.02 |    0.02 |     571 B |         - |          NA |
|                |        |              |           |           |              |              |              |       |         |           |           |             |
| **ScalarOneSum**   | **4096**   | **2,365.176 ns** | **3.3444 ns** | **4.9021 ns** | **2,357.531 ns** | **2,376.825 ns** | **2,370.458 ns** |  **1.00** |    **0.00** |      **32 B** |         **-** |          **NA** |
| ScalarFourSums | 4096   |   605.194 ns | 1.8730 ns | 2.6861 ns |   601.569 ns |   612.860 ns |   607.444 ns |  0.26 |    0.00 |     119 B |         - |          NA |
| VectorOneSum   | 4096   |   566.373 ns | 1.1562 ns | 1.7306 ns |   563.705 ns |   571.098 ns |   567.933 ns |  0.24 |    0.00 |      94 B |         - |          NA |
| VectorFourSums | 4096   |   153.837 ns | 0.6012 ns | 0.8998 ns |   152.578 ns |   156.274 ns |   154.756 ns |  0.07 |    0.00 |     132 B |         - |          NA |
| EnumerableSum  | 4096   | 2,365.178 ns | 3.5656 ns | 5.2264 ns | 2,357.221 ns | 2,375.602 ns | 2,372.383 ns |  1.00 |    0.00 |     571 B |         - |          NA |
