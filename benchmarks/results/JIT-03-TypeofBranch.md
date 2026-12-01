# JIT-03: typeof(T) branch specialization

## A reference-type T (2026-12-01, HX 370)

- Verdict: the typeof branch is free for a value-type `T` only. `TypeofReferenceBranchBenchmark` calls a
  `NoInlining` generic method 1,024 times with one branch (`typeof(T) == typeof(int) || typeof(T) ==
  typeof(BranchTarget)`) or ten, the match in the last one. With `T = int` one and ten branches are equal
  (1.215 vs 1.207 μs); with `T = BranchTarget` (a sealed class) ten branches take 1.56x under the JIT
  (1.900 vs 1.293 μs) and 1.96x under NativeAOT (2.102 vs 1.080 μs): the method runs as shared canonical code
  and compares the type at runtime
- .NET 10 gives the same picture (1.898 vs 1.300 μs). The `MediumRun-.NET 11.0` rows of the .NET 10 run are `NA`
  because that child build compiled the work-in-progress `RuntimeAsyncAdoptionBenchmark` without its project
  references; the .NET 11 rows come from the AotHarness run

### TypeofReferenceBranchBenchmark, JIT and NativeAOT (AotHarness)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.66 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method               | Job                 | Runtime        | Mean     | Error     | StdDev    | Min      | Max      | P90      | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------- |-------------------- |--------------- |---------:|----------:|----------:|---------:|---------:|---------:|------:|--------:|----------:|------------:|
| ValueOneBranch       | MediumRun-.NET 11.0 | .NET 11.0      | 1.215 μs | 0.0079 μs | 0.0119 μs | 1.191 μs | 1.233 μs | 1.229 μs |  1.00 |    0.00 |         - |          NA |
| ValueTenBranches     | MediumRun-.NET 11.0 | .NET 11.0      | 1.207 μs | 0.0097 μs | 0.0139 μs | 1.179 μs | 1.234 μs | 1.227 μs |  0.99 |    0.01 |         - |          NA |
| ReferenceOneBranch   | MediumRun-.NET 11.0 | .NET 11.0      | 1.293 μs | 0.0488 μs | 0.0730 μs | 1.199 μs | 1.447 μs | 1.389 μs |  1.06 |    0.06 |         - |          NA |
| ReferenceTenBranches | MediumRun-.NET 11.0 | .NET 11.0      | 1.900 μs | 0.0073 μs | 0.0104 μs | 1.878 μs | 1.919 μs | 1.912 μs |  1.56 |    0.02 |         - |          NA |
|                      |                     |                |          |           |           |          |          |          |       |         |           |             |
| ValueOneBranch       | NativeAOT 11.0      | NativeAOT 11.0 | 1.070 μs | 0.0103 μs | 0.0151 μs | 1.046 μs | 1.105 μs | 1.093 μs |  1.00 |    0.00 |         - |          NA |
| ValueTenBranches     | NativeAOT 11.0      | NativeAOT 11.0 | 1.061 μs | 0.0053 μs | 0.0079 μs | 1.046 μs | 1.080 μs | 1.070 μs |  0.99 |    0.02 |         - |          NA |
| ReferenceOneBranch   | NativeAOT 11.0      | NativeAOT 11.0 | 1.080 μs | 0.0084 μs | 0.0121 μs | 1.062 μs | 1.106 μs | 1.099 μs |  1.01 |    0.02 |         - |          NA |
| ReferenceTenBranches | NativeAOT 11.0      | NativeAOT 11.0 | 2.102 μs | 0.0080 μs | 0.0120 μs | 2.087 μs | 2.128 μs | 2.121 μs |  1.96 |    0.03 |         - |          NA |

### TypeofReferenceBranchBenchmark, .NET 10

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.73 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method               | Job                 | Runtime   | Mean     | Error     | StdDev    | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|--------------------- |-------------------- |---------- |---------:|----------:|----------:|---------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| ValueOneBranch       | .NET 10.0           | .NET 10.0 | 1.218 μs | 0.0067 μs | 0.0101 μs | 1.194 μs | 1.237 μs | 1.229 μs |  1.00 |    0.00 |      48 B |         - |          NA |
| ValueTenBranches     | .NET 10.0           | .NET 10.0 | 1.214 μs | 0.0071 μs | 0.0107 μs | 1.198 μs | 1.235 μs | 1.230 μs |  1.00 |    0.01 |      48 B |         - |          NA |
| ReferenceOneBranch   | .NET 10.0           | .NET 10.0 | 1.300 μs | 0.0526 μs | 0.0770 μs | 1.202 μs | 1.434 μs | 1.399 μs |  1.07 |    0.06 |     105 B |         - |          NA |
| ReferenceTenBranches | .NET 10.0           | .NET 10.0 | 1.898 μs | 0.0133 μs | 0.0196 μs | 1.874 μs | 1.952 μs | 1.923 μs |  1.56 |    0.02 |     328 B |         - |          NA |
|                      |                     |           |          |           |           |          |          |          |       |         |           |           |             |
| ValueOneBranch       | MediumRun-.NET 11.0 | .NET 11.0 |       NA |        NA |        NA |       NA |       NA |       NA |     ? |       ? |        NA |        NA |           ? |
| ValueTenBranches     | MediumRun-.NET 11.0 | .NET 11.0 |       NA |        NA |        NA |       NA |       NA |       NA |     ? |       ? |        NA |        NA |           ? |
| ReferenceOneBranch   | MediumRun-.NET 11.0 | .NET 11.0 |       NA |        NA |        NA |       NA |       NA |       NA |     ? |       ? |        NA |        NA |           ? |
| ReferenceTenBranches | MediumRun-.NET 11.0 | .NET 11.0 |       NA |        NA |        NA |       NA |       NA |       NA |     ? |       ? |        NA |        NA |           ? |

Benchmarks with issues:
  TypeofReferenceBranchBenchmark.ValueOneBranch: MediumRun-.NET 11.0(Runtime=.NET 11.0, IterationCount=15, LaunchCount=2, WarmupCount=10)
  TypeofReferenceBranchBenchmark.ValueTenBranches: MediumRun-.NET 11.0(Runtime=.NET 11.0, IterationCount=15, LaunchCount=2, WarmupCount=10)
  TypeofReferenceBranchBenchmark.ReferenceOneBranch: MediumRun-.NET 11.0(Runtime=.NET 11.0, IterationCount=15, LaunchCount=2, WarmupCount=10)
  TypeofReferenceBranchBenchmark.ReferenceTenBranches: MediumRun-.NET 11.0(Runtime=.NET 11.0, IterationCount=15, LaunchCount=2, WarmupCount=10)

## net11 / net10 re-verification (2026-11-18, HX 370)

- Verdict: unchanged - the typeof branch is free on both generations (220.0 vs 220.2 ns, 35 vs 32 B)

### TypeofBranchBenchmark

net10 → net11 per row:

| Method | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|
| HandwrittenIntSum | 220.2 ns | 220.2 ns | 1.00 | - → - | 32 B → 32 B |
| GenericWithTypeofBranch | 220.0 ns | 220.0 ns | 1.00 | - → - | 35 B → 35 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.86 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                  | Job                 | Runtime   | Mean     | Error   | StdDev  | Min      | Max      | P90      | Ratio | Code Size | Allocated | Alloc Ratio |
|------------------------ |-------------------- |---------- |---------:|--------:|--------:|---------:|---------:|---------:|------:|----------:|----------:|------------:|
| HandwrittenIntSum       | .NET 10.0           | .NET 10.0 | 220.2 ns | 0.45 ns | 0.63 ns | 218.8 ns | 221.9 ns | 220.9 ns |  1.00 |      32 B |         - |          NA |
| GenericWithTypeofBranch | .NET 10.0           | .NET 10.0 | 220.0 ns | 0.33 ns | 0.46 ns | 219.0 ns | 220.9 ns | 220.6 ns |  1.00 |      35 B |         - |          NA |
|                         |                     |           |          |         |         |          |          |          |       |           |           |             |
| HandwrittenIntSum       | MediumRun-.NET 11.0 | .NET 11.0 | 220.2 ns | 0.41 ns | 0.59 ns | 219.0 ns | 221.5 ns | 220.8 ns |  1.00 |      32 B |         - |          NA |
| GenericWithTypeofBranch | MediumRun-.NET 11.0 | .NET 11.0 | 220.0 ns | 0.52 ns | 0.78 ns | 218.8 ns | 222.3 ns | 221.0 ns |  1.00 |      35 B |         - |          NA |

## Earlier record

- Verdict: adopted (the branch is free)
- Generic with typeof branch 212.4 ns vs handwritten int sum 213.7 ns - parity; code size 35 vs 32 B (near-identical, branch folded per instantiation)
- The claim verified is 'no cost': the JIT folds typeof(T) == typeof(int) to a constant per instantiation; fallback path covered by Verify

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                  | Mean     | Error   | StdDev  | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|------------------------ |---------:|--------:|--------:|---------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| HandwrittenIntSum       | 213.7 ns | 2.60 ns | 3.72 ns | 210.6 ns | 223.3 ns | 220.4 ns |  1.00 |    0.02 |      32 B |         - |          NA |
| GenericWithTypeofBranch | 212.4 ns | 1.18 ns | 1.62 ns | 210.6 ns | 216.7 ns | 214.8 ns |  0.99 |    0.02 |      35 B |         - |          NA |
