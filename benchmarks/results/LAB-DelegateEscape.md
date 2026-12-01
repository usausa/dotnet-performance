# LAB: delegate allocation under .NET 10 escape analysis (DSP-04 follow-up)

## Where the delegate disappears (2026-12-01, HX 370)

- Verdict: the delegate **is** removed when it is created once before the loop and only invoked in the same method:
  `CapturingHoisted` and `CapturingSingleCall` allocate 24 B (the display class alone) on net10 and net11. The
  disassembly allocates only the display class (`MT_...<>c__DisplayClass`) and the lambda body is inlined into
  the loop; no `Func<int, int>` is constructed
- Passing that delegate to a `NoInlining` callee (`CapturingHoistedPassed`) keeps it: 88 B on net10, 80 B on net11
  (display class + delegate, constructed once)
- A non-capturing lambda without `static` (`NonCapturingWithoutStatic`) is 0 B: the compiler caches the delegate
  because the lambda captures nothing; `static` only forbids the capture
- The rows that create the delegate inside the loop are unchanged from the earlier record (88 / 96 B on net10,
  80 / 88 B on net11)
- The hoisted forms use a local function converted to a delegate (`int Add(int x) => x + local; var func = Add;`)
  because IDE0039 flags a lambda assigned to a local; Roslyn lowers both to the same display class method and
  delegate construction
- Run with `--runtimes net10.0 net11.0 --job medium`

### DelegateEscapeBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 82.24 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 11.0           : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                    | Job                 | Runtime   | Mean       | Error     | StdDev     | Min        | Max        | P90        | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|-------------------------- |-------------------- |---------- |-----------:|----------:|-----------:|-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|----------:|------------:|
| CapturingLocal            | .NET 10.0           | .NET 10.0 |  27.579 ns | 0.3458 ns |  0.4617 ns |  26.821 ns |  28.685 ns |  28.213 ns |  1.00 |    0.00 | 0.0115 |     173 B |      96 B |        1.00 |
| StaticWithState           | .NET 10.0           | .NET 10.0 |  25.387 ns | 0.4578 ns |  0.6852 ns |  24.370 ns |  27.370 ns |  26.408 ns |  0.92 |    0.03 |      - |     170 B |         - |        0.00 |
| CapturingLoopLocal        | .NET 10.0           | .NET 10.0 | 268.824 ns | 8.4204 ns | 12.6032 ns | 254.905 ns | 301.818 ns | 288.698 ns |  9.75 |    0.48 | 0.6733 |     161 B |    5632 B |       58.67 |
| CapturingEscaped          | .NET 10.0           | .NET 10.0 | 126.685 ns | 2.0847 ns |  2.9898 ns | 122.219 ns | 133.466 ns | 129.934 ns |  4.59 |    0.13 | 0.0114 |     194 B |      96 B |        1.00 |
| CapturingHoisted          | .NET 10.0           | .NET 10.0 |  14.235 ns | 0.1653 ns |  0.2262 ns |  13.926 ns |  14.738 ns |  14.504 ns |  0.52 |    0.01 | 0.0029 |      58 B |      24 B |        0.25 |
| CapturingSingleCall       | .NET 10.0           | .NET 10.0 |   1.996 ns | 0.0145 ns |  0.0213 ns |   1.965 ns |   2.036 ns |   2.027 ns |  0.07 |    0.00 | 0.0029 |      38 B |      24 B |        0.25 |
| CapturingHoistedPassed    | .NET 10.0           | .NET 10.0 |  79.990 ns | 3.2210 ns |  4.8210 ns |  68.510 ns |  85.633 ns |  84.950 ns |  2.90 |    0.18 | 0.0105 |     164 B |      88 B |        0.92 |
| NonCapturingWithoutStatic | .NET 10.0           | .NET 10.0 |  25.508 ns | 0.1382 ns |  0.2025 ns |  25.205 ns |  25.821 ns |  25.755 ns |  0.93 |    0.02 |      - |     156 B |         - |        0.00 |
| CapturingLocal            | .NET 11.0           | .NET 11.0 |  32.543 ns | 0.3062 ns |  0.4583 ns |  31.779 ns |  33.451 ns |  33.153 ns |  1.18 |    0.03 | 0.0105 |     173 B |      88 B |        0.92 |
| StaticWithState           | .NET 11.0           | .NET 11.0 |  24.277 ns | 0.1771 ns |  0.2596 ns |  23.919 ns |  25.125 ns |  24.577 ns |  0.88 |    0.02 |      - |     170 B |         - |        0.00 |
| CapturingLoopLocal        | .NET 11.0           | .NET 11.0 | 255.778 ns | 1.8092 ns |  2.6519 ns | 252.325 ns | 263.619 ns | 258.029 ns |  9.28 |    0.18 | 0.6118 |     161 B |    5120 B |       53.33 |
| CapturingEscaped          | .NET 11.0           | .NET 11.0 | 129.908 ns | 1.0095 ns |  1.4151 ns | 126.324 ns | 133.135 ns | 131.659 ns |  4.71 |    0.09 | 0.0105 |     194 B |      88 B |        0.92 |
| CapturingHoisted          | .NET 11.0           | .NET 11.0 |  14.014 ns | 0.0656 ns |  0.0961 ns |  13.775 ns |  14.236 ns |  14.149 ns |  0.51 |    0.01 | 0.0029 |      58 B |      24 B |        0.25 |
| CapturingSingleCall       | .NET 11.0           | .NET 11.0 |   2.004 ns | 0.0159 ns |  0.0238 ns |   1.973 ns |   2.064 ns |   2.030 ns |  0.07 |    0.00 | 0.0029 |      38 B |      24 B |        0.25 |
| CapturingHoistedPassed    | .NET 11.0           | .NET 11.0 |  83.578 ns | 0.9735 ns |  1.4269 ns |  80.338 ns |  86.445 ns |  85.445 ns |  3.03 |    0.07 | 0.0095 |     164 B |      80 B |        0.83 |
| NonCapturingWithoutStatic | .NET 11.0           | .NET 11.0 |  25.789 ns | 0.1381 ns |  0.2024 ns |  25.516 ns |  26.254 ns |  26.124 ns |  0.94 |    0.02 |      - |     156 B |         - |        0.00 |
| CapturingLocal            | MediumRun-.NET 11.0 | .NET 11.0 |  32.622 ns | 0.3446 ns |  0.4942 ns |  31.817 ns |  34.142 ns |  33.172 ns |  1.18 |    0.03 | 0.0105 |     173 B |      88 B |        0.92 |
| StaticWithState           | MediumRun-.NET 11.0 | .NET 11.0 |  24.277 ns | 0.1018 ns |  0.1427 ns |  24.060 ns |  24.607 ns |  24.434 ns |  0.88 |    0.02 |      - |     170 B |         - |        0.00 |
| CapturingLoopLocal        | MediumRun-.NET 11.0 | .NET 11.0 | 252.407 ns | 1.5482 ns |  2.3173 ns | 249.113 ns | 258.172 ns | 255.329 ns |  9.15 |    0.17 | 0.6118 |     161 B |    5120 B |       53.33 |
| CapturingEscaped          | MediumRun-.NET 11.0 | .NET 11.0 | 130.307 ns | 1.6263 ns |  2.4341 ns | 125.164 ns | 135.758 ns | 133.106 ns |  4.73 |    0.12 | 0.0105 |     194 B |      88 B |        0.92 |
| CapturingHoisted          | MediumRun-.NET 11.0 | .NET 11.0 |  14.238 ns | 0.1931 ns |  0.2770 ns |  13.846 ns |  14.808 ns |  14.655 ns |  0.52 |    0.01 | 0.0029 |      58 B |      24 B |        0.25 |
| CapturingSingleCall       | MediumRun-.NET 11.0 | .NET 11.0 |   2.054 ns | 0.0288 ns |  0.0431 ns |   1.987 ns |   2.152 ns |   2.121 ns |  0.07 |    0.00 | 0.0029 |      38 B |      24 B |        0.25 |
| CapturingHoistedPassed    | MediumRun-.NET 11.0 | .NET 11.0 |  83.671 ns | 0.9327 ns |  1.3672 ns |  80.541 ns |  86.044 ns |  85.209 ns |  3.03 |    0.07 | 0.0095 |     164 B |      80 B |        0.83 |
| NonCapturingWithoutStatic | MediumRun-.NET 11.0 | .NET 11.0 |  25.336 ns | 0.0445 ns |  0.0667 ns |  25.232 ns |  25.479 ns |  25.434 ns |  0.92 |    0.02 |      - |     156 B |         - |        0.00 |

## net11 / net10 re-verification (2026-11-18, HX 370)

- Verdict: unchanged - the capture is still not stack-allocated on net11. Every capturing row shrinks by 8 B only (96 → 88 B, 5,632 → 5,120 B over 64 iterations), from the smaller delegate (#99200)
- CapturingLocal reads 1.25x on net11 (25.2 → 31.6 ns) with the same 173 B of code; not attributed to the generation without a second process

### DelegateEscapeBenchmark

net10 → net11 per row:

| Method | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|
| CapturingLocal | 25.21 ns | 31.62 ns | 1.25 | 96 B → 88 B | 173 B → 173 B |
| StaticWithState | 23.80 ns | 23.92 ns | 1.01 | - → - | 170 B → 170 B |
| CapturingLoopLocal | 256.90 ns | 251.57 ns | 0.98 | 5632 B → 5120 B | 161 B → 161 B |
| CapturingEscaped | 127.80 ns | 129.56 ns | 1.01 | 96 B → 88 B | 194 B → 194 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.56 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method             | Job                 | Runtime   | Mean      | Error    | StdDev   | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|------------------- |-------------------- |---------- |----------:|---------:|---------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|----------:|------------:|
| CapturingLocal     | .NET 10.0           | .NET 10.0 |  25.21 ns | 0.073 ns | 0.109 ns |  25.03 ns |  25.50 ns |  25.32 ns |  1.00 |    0.00 | 0.0115 |     173 B |      96 B |        1.00 |
| StaticWithState    | .NET 10.0           | .NET 10.0 |  23.80 ns | 0.082 ns | 0.118 ns |  23.64 ns |  24.12 ns |  23.96 ns |  0.94 |    0.01 |      - |     170 B |         - |        0.00 |
| CapturingLoopLocal | .NET 10.0           | .NET 10.0 | 256.90 ns | 1.462 ns | 2.142 ns | 252.12 ns | 260.70 ns | 259.02 ns | 10.19 |    0.09 | 0.6733 |     161 B |    5632 B |       58.67 |
| CapturingEscaped   | .NET 10.0           | .NET 10.0 | 127.80 ns | 0.679 ns | 0.996 ns | 124.70 ns | 129.08 ns | 128.86 ns |  5.07 |    0.04 | 0.0114 |     194 B |      96 B |        1.00 |
|                    |                     |           |           |          |          |           |           |           |       |         |        |           |           |             |
| CapturingLocal     | MediumRun-.NET 11.0 | .NET 11.0 |  31.62 ns | 0.186 ns | 0.278 ns |  31.10 ns |  32.29 ns |  31.93 ns |  1.00 |    0.00 | 0.0105 |     173 B |      88 B |        1.00 |
| StaticWithState    | MediumRun-.NET 11.0 | .NET 11.0 |  23.92 ns | 0.076 ns | 0.109 ns |  23.75 ns |  24.14 ns |  24.08 ns |  0.76 |    0.01 |      - |     170 B |         - |        0.00 |
| CapturingLoopLocal | MediumRun-.NET 11.0 | .NET 11.0 | 251.57 ns | 2.706 ns | 3.966 ns | 246.36 ns | 262.14 ns | 255.98 ns |  7.96 |    0.14 | 0.6118 |     161 B |    5120 B |       58.18 |
| CapturingEscaped   | MediumRun-.NET 11.0 | .NET 11.0 | 129.56 ns | 0.724 ns | 1.062 ns | 127.67 ns | 131.49 ns | 130.99 ns |  4.10 |    0.05 | 0.0105 |     194 B |      88 B |        1.00 |

## Earlier record

- Verdict: the .NET 10 post's delegate stack allocation did NOT reproduce. A lambda capturing a loop-scoped variable still allocates 88 B per iteration (5,632 B = 64 x 88: 24 B display class + 64 B delegate), and the disassembly keeps two `CORINFO_HELP_NEWSFAST` calls per iteration
- Confirmed on the reference machine (x86-64-v4) after the B550H (x86-64-v3) provisional run: identical allocation counts (96 / 0 / 5,632 / 96 B) and code sizes (173 / 170 / 161 / 194 B) on both, so the result is a JIT fact, not a machine artifact
- A lambda capturing a method-scoped variable is cached by Roslyn in the display class: 96 B per call regardless of iteration count (31.4 ns)
- static lambda + explicit state: 0 B in every shape (compiler-cached delegate), 23.3 ns = 0.74x of the capturing form. The loop-scoped capture costs 8.18x (257.0 ns) and the escaped delegate 3.80x (119.4 ns)
- DSP-04's guidance stands unchanged: reach for static + TState; do not count on the JIT to remove the closure

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.9457/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.401
  [Host]              : .NET 10.0.12 (10.0.12, 10.0.1226.42308), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.12 (10.0.12, 10.0.1226.42308), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method             | Mean      | Error    | StdDev   | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|----------:|------------:|
| CapturingLocal     |  31.42 ns | 0.307 ns | 0.430 ns |  30.62 ns |  32.50 ns |  31.86 ns |  1.00 |    0.02 | 0.0114 |     173 B |      96 B |        1.00 |
| StaticWithState    |  23.32 ns | 0.240 ns | 0.337 ns |  23.05 ns |  24.36 ns |  23.89 ns |  0.74 |    0.01 |      - |     170 B |         - |        0.00 |
| CapturingLoopLocal | 257.00 ns | 2.890 ns | 3.859 ns | 245.17 ns | 262.66 ns | 261.72 ns |  8.18 |    0.16 | 0.6733 |     161 B |    5632 B |       58.67 |
| CapturingEscaped   | 119.41 ns | 0.763 ns | 1.118 ns | 117.64 ns | 121.26 ns | 120.91 ns |  3.80 |    0.06 | 0.0114 |     194 B |      96 B |        1.00 |
