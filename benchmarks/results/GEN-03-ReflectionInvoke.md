# GEN-03: Reflection invocation without the argument array (JIT and NativeAOT)

- Verdict: **adopted** on both runtimes. Prefer a typed `CreateDelegate<T>` where the signature is static, and
  `ConstructorInvoker` / `MethodInvoker` where it is not
- First measurement in this repository, on the reference environment (HX 370, x86-64-v4, .NET 11.0.0), JIT and
  NativeAOT 11.0
- Constructor, one argument - JIT: 9.43 ns / 56 B → invoker 5.25 ns / 24 B (0.56x) → typed delegate 3.21 ns /
  24 B (0.34x); NativeAOT: 17.99 ns / 56 B → 15.41 ns / 24 B (0.86x) → 3.58 ns / 24 B (0.20x)
- Setter - JIT: 6.40 ns / **0 B** → 4.91 ns (0.77x) → 2.03 ns (0.32x); NativeAOT: 20.40 ns / **32 B** →
  13.15 ns / 0 B (0.65x) → 3.71 ns / 0 B (0.18x)
- `SetValue` allocates only under NativeAOT, as expected
- The 24 B left on every constructor row is the constructed `AccessorTarget` itself: the benchmark boxes the
  argument once up front, so no box is measured
- With BenchmarkDotNet 0.16.0-preview.2 the `Ratio` of the NativeAOT rows is already against the NativeAOT
  baseline row (checked by hand: 15.405 / 17.986 = 0.857)
- Added 2026-11-30 (HX 370): parameterless methods (`ReflectionMethodBenchmark`, `ReflectionVoidMethodBenchmark`),
  `GetMethod.Invoke` in the getter benchmark (the getter table is now HX 370), parameterless creation in three
  configurations (`ReflectionCreateBenchmark`) and how to tell configurations ② and ③ apart

## ReflectionConstructBenchmark, JIT

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.58 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                       | Mean     | Error     | StdDev    | Min      | Max      | P90      | Ratio | RatioSD | Code Size | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |---------:|----------:|----------:|---------:|---------:|---------:|------:|--------:|----------:|-------:|----------:|------------:|
| InvokeWithArgumentArray      | 9.429 ns | 0.0803 ns | 0.1151 ns | 9.185 ns | 9.707 ns | 9.562 ns |  1.00 |    0.00 |   8,457 B | 0.0067 |      56 B |        1.00 |
| InvokeWithConstructorInvoker | 5.254 ns | 0.1585 ns | 0.2170 ns | 5.001 ns | 5.839 ns | 5.478 ns |  0.56 |    0.02 |   1,411 B | 0.0029 |      24 B |        0.43 |
| InvokeWithTypedDelegate      | 3.207 ns | 0.0320 ns | 0.0448 ns | 3.158 ns | 3.380 ns | 3.237 ns |  0.34 |    0.01 |      35 B | 0.0029 |      24 B |        0.43 |

## ReflectionAccessorBenchmark, JIT

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.58 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method               | Mean     | Error     | StdDev    | Min      | Max      | P90      | Ratio | Code Size | Allocated | Alloc Ratio |
|--------------------- |---------:|----------:|----------:|---------:|---------:|---------:|------:|----------:|----------:|------------:|
| SetWithSetValue      | 6.401 ns | 0.0415 ns | 0.0568 ns | 6.320 ns | 6.567 ns | 6.466 ns |  1.00 |  25,263 B |         - |          NA |
| SetWithMethodInvoker | 4.908 ns | 0.0224 ns | 0.0315 ns | 4.858 ns | 4.993 ns | 4.945 ns |  0.77 |   2,023 B |         - |          NA |
| SetWithTypedDelegate | 2.026 ns | 0.0159 ns | 0.0223 ns | 2.001 ns | 2.090 ns | 2.052 ns |  0.32 |      51 B |         - |          NA |

## ReflectionConstructBenchmark, JIT and NativeAOT (AotHarness)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.45 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                       | Job                 | Runtime        | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| InvokeWithArgumentArray      | MediumRun-.NET 11.0 | .NET 11.0      |  9.363 ns | 0.0842 ns | 0.1124 ns |  9.386 ns |  9.163 ns |  9.530 ns |  9.500 ns |  1.00 |    0.00 | 0.0067 |      56 B |        1.00 |
| InvokeWithConstructorInvoker | MediumRun-.NET 11.0 | .NET 11.0      |  5.302 ns | 0.1228 ns | 0.1681 ns |  5.201 ns |  5.099 ns |  5.604 ns |  5.499 ns |  0.57 |    0.02 | 0.0029 |      24 B |        0.43 |
| InvokeWithTypedDelegate      | MediumRun-.NET 11.0 | .NET 11.0      |  3.198 ns | 0.0126 ns | 0.0168 ns |  3.200 ns |  3.167 ns |  3.236 ns |  3.220 ns |  0.34 |    0.00 | 0.0029 |      24 B |        0.43 |
|                              |                     |                |           |           |           |           |           |           |           |       |         |        |           |             |
| InvokeWithArgumentArray      | NativeAOT 11.0      | NativeAOT 11.0 | 17.986 ns | 0.3859 ns | 0.5152 ns | 17.791 ns | 17.581 ns | 19.921 ns | 18.513 ns |  1.00 |    0.00 | 0.0067 |      56 B |        1.00 |
| InvokeWithConstructorInvoker | NativeAOT 11.0      | NativeAOT 11.0 | 15.405 ns | 0.0894 ns | 0.1193 ns | 15.390 ns | 15.217 ns | 15.738 ns | 15.513 ns |  0.86 |    0.02 | 0.0029 |      24 B |        0.43 |
| InvokeWithTypedDelegate      | NativeAOT 11.0      | NativeAOT 11.0 |  3.583 ns | 0.0164 ns | 0.0219 ns |  3.582 ns |  3.535 ns |  3.615 ns |  3.609 ns |  0.20 |    0.01 | 0.0029 |      24 B |        0.43 |

## ReflectionAccessorBenchmark, JIT and NativeAOT (AotHarness)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.51 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method               | Job                 | Runtime        | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|-------:|----------:|------------:|
| SetWithSetValue      | MediumRun-.NET 11.0 | .NET 11.0      |  6.377 ns | 0.0313 ns | 0.0439 ns |  6.309 ns |  6.456 ns |  6.440 ns |  1.00 |      - |         - |          NA |
| SetWithMethodInvoker | MediumRun-.NET 11.0 | .NET 11.0      |  4.938 ns | 0.0493 ns | 0.0658 ns |  4.871 ns |  5.208 ns |  4.979 ns |  0.77 |      - |         - |          NA |
| SetWithTypedDelegate | MediumRun-.NET 11.0 | .NET 11.0      |  2.017 ns | 0.0104 ns | 0.0138 ns |  1.996 ns |  2.052 ns |  2.033 ns |  0.32 |      - |         - |          NA |
|                      |                     |                |           |           |           |           |           |           |       |        |           |             |
| SetWithSetValue      | NativeAOT 11.0      | NativeAOT 11.0 | 20.397 ns | 0.2656 ns | 0.3809 ns | 20.074 ns | 21.700 ns | 20.787 ns |  1.00 | 0.0038 |      32 B |        1.00 |
| SetWithMethodInvoker | NativeAOT 11.0      | NativeAOT 11.0 | 13.152 ns | 0.1273 ns | 0.1784 ns | 12.944 ns | 13.581 ns | 13.482 ns |  0.65 |      - |         - |        0.00 |
| SetWithTypedDelegate | NativeAOT 11.0      | NativeAOT 11.0 |  3.714 ns | 0.0427 ns | 0.0612 ns |  3.640 ns |  3.867 ns |  3.814 ns |  0.18 |      - |         - |        0.00 |

## ReflectionGetterBenchmark, JIT and NativeAOT (AotHarness)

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
| Method                 | Job                 | Runtime        | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------- |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| GetWithGetValue        | MediumRun-.NET 11.0 | .NET 11.0      |  6.330 ns | 0.1024 ns | 0.1533 ns |  6.057 ns |  6.648 ns |  6.524 ns |  1.00 |    0.00 | 0.0029 |      24 B |        1.00 |
| GetWithMethodInvoker   | MediumRun-.NET 11.0 | .NET 11.0      |  5.581 ns | 0.0672 ns | 0.1006 ns |  5.402 ns |  5.738 ns |  5.716 ns |  0.88 |    0.03 | 0.0029 |      24 B |        1.00 |
| GetWithGetMethodInvoke | MediumRun-.NET 11.0 | .NET 11.0      |  6.138 ns | 0.0593 ns | 0.0887 ns |  5.994 ns |  6.283 ns |  6.255 ns |  0.97 |    0.03 | 0.0029 |      24 B |        1.00 |
| GetWithTypedDelegate   | MediumRun-.NET 11.0 | .NET 11.0      |  2.065 ns | 0.0189 ns | 0.0283 ns |  2.026 ns |  2.135 ns |  2.099 ns |  0.33 |    0.01 |      - |         - |        0.00 |
|                        |                     |                |           |           |           |           |           |           |       |         |        |           |             |
| GetWithGetValue        | NativeAOT 11.0      | NativeAOT 11.0 | 11.685 ns | 0.1403 ns | 0.2057 ns | 11.402 ns | 12.021 ns | 12.005 ns |  1.00 |    0.00 | 0.0029 |      24 B |        1.00 |
| GetWithMethodInvoker   | NativeAOT 11.0      | NativeAOT 11.0 | 11.628 ns | 0.1848 ns | 0.2767 ns | 11.135 ns | 12.216 ns | 11.999 ns |  1.00 |    0.03 | 0.0029 |      24 B |        1.00 |
| GetWithGetMethodInvoke | NativeAOT 11.0      | NativeAOT 11.0 | 13.203 ns | 0.1614 ns | 0.2416 ns | 12.753 ns | 13.772 ns | 13.470 ns |  1.13 |    0.03 | 0.0029 |      24 B |        1.00 |
| GetWithTypedDelegate   | NativeAOT 11.0      | NativeAOT 11.0 |  3.568 ns | 0.0278 ns | 0.0399 ns |  3.510 ns |  3.664 ns |  3.614 ns |  0.31 |    0.01 |      - |         - |        0.00 |

## ReflectionMethodBenchmark, JIT and NativeAOT (AotHarness)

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
| Method                  | Job                 | Runtime        | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| InvokeWithMethodInfo    | MediumRun-.NET 11.0 | .NET 11.0      |  6.176 ns | 0.0692 ns | 0.1036 ns |  5.967 ns |  6.411 ns |  6.279 ns |  1.00 |    0.00 | 0.0029 |      24 B |        1.00 |
| InvokeWithMethodInvoker | MediumRun-.NET 11.0 | .NET 11.0      |  5.717 ns | 0.0806 ns | 0.1206 ns |  5.465 ns |  5.951 ns |  5.852 ns |  0.93 |    0.02 | 0.0029 |      24 B |        1.00 |
| InvokeWithTypedDelegate | MediumRun-.NET 11.0 | .NET 11.0      |  2.055 ns | 0.0105 ns | 0.0151 ns |  2.025 ns |  2.084 ns |  2.077 ns |  0.33 |    0.01 |      - |         - |        0.00 |
|                         |                     |                |           |           |           |           |           |           |       |         |        |           |             |
| InvokeWithMethodInfo    | NativeAOT 11.0      | NativeAOT 11.0 | 13.283 ns | 0.1386 ns | 0.2074 ns | 12.874 ns | 13.677 ns | 13.477 ns |  1.00 |    0.00 | 0.0029 |      24 B |        1.00 |
| InvokeWithMethodInvoker | NativeAOT 11.0      | NativeAOT 11.0 | 11.512 ns | 0.1057 ns | 0.1550 ns | 11.259 ns | 11.816 ns | 11.663 ns |  0.87 |    0.02 | 0.0029 |      24 B |        1.00 |
| InvokeWithTypedDelegate | NativeAOT 11.0      | NativeAOT 11.0 |  3.571 ns | 0.0266 ns | 0.0391 ns |  3.523 ns |  3.678 ns |  3.628 ns |  0.27 |    0.01 |      - |         - |        0.00 |

## ReflectionVoidMethodBenchmark, JIT and NativeAOT (AotHarness)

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
| Method                  | Job                 | Runtime        | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | Allocated | Alloc Ratio |
|------------------------ |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|----------:|------------:|
| InvokeWithMethodInfo    | MediumRun-.NET 11.0 | .NET 11.0      |  4.852 ns | 0.0449 ns | 0.0672 ns |  4.757 ns |  5.037 ns |  4.932 ns |  1.00 |         - |          NA |
| InvokeWithMethodInvoker | MediumRun-.NET 11.0 | .NET 11.0      |  3.871 ns | 0.0213 ns | 0.0319 ns |  3.809 ns |  3.943 ns |  3.903 ns |  0.80 |         - |          NA |
| InvokeWithTypedDelegate | MediumRun-.NET 11.0 | .NET 11.0      |  2.074 ns | 0.0140 ns | 0.0205 ns |  2.040 ns |  2.115 ns |  2.104 ns |  0.43 |         - |          NA |
|                         |                     |                |           |           |           |           |           |           |       |           |             |
| InvokeWithMethodInfo    | NativeAOT 11.0      | NativeAOT 11.0 | 10.626 ns | 0.0803 ns | 0.1176 ns | 10.474 ns | 10.944 ns | 10.765 ns |  1.00 |         - |          NA |
| InvokeWithMethodInvoker | NativeAOT 11.0      | NativeAOT 11.0 |  8.978 ns | 0.0301 ns | 0.0422 ns |  8.852 ns |  9.062 ns |  9.020 ns |  0.85 |         - |          NA |
| InvokeWithTypedDelegate | NativeAOT 11.0      | NativeAOT 11.0 |  3.560 ns | 0.0221 ns | 0.0317 ns |  3.524 ns |  3.658 ns |  3.597 ns |  0.34 |         - |          NA |

## ReflectionCreateBenchmark, JIT

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 80.43 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                         | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|------------------------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|----------:|------------:|
| ActivatorCreateInstanceType    |  3.643 ns | 0.0370 ns | 0.0519 ns |  3.534 ns |  3.749 ns |  3.703 ns |  1.00 |    0.00 | 0.0029 |   2,680 B |      24 B |        1.00 |
| ActivatorCreateInstanceGeneric |  4.236 ns | 0.0224 ns | 0.0329 ns |  4.187 ns |  4.305 ns |  4.285 ns |  1.16 |    0.02 | 0.0029 |   2,104 B |      24 B |        1.00 |
| ConstructorInvokerInvoke       |  4.531 ns | 0.0866 ns | 0.1296 ns |  4.340 ns |  4.773 ns |  4.704 ns |  1.24 |    0.04 | 0.0029 |   1,381 B |      24 B |        1.00 |
| ConstructorInfoInvoke          |  5.319 ns | 0.0800 ns | 0.1197 ns |  5.111 ns |  5.683 ns |  5.458 ns |  1.46 |    0.04 | 0.0029 |   5,705 B |      24 B |        1.00 |
| ConstructorInfoInvokeDoNotWrap |  5.161 ns | 0.0403 ns | 0.0590 ns |  5.032 ns |  5.294 ns |  5.237 ns |  1.42 |    0.03 | 0.0029 |   5,708 B |      24 B |        1.00 |
| ActivatorCreateInstanceFlags   | 67.745 ns | 0.9819 ns | 1.4392 ns | 65.486 ns | 70.612 ns | 69.441 ns | 18.60 |    0.47 | 0.0334 |  10,452 B |     280 B |       11.67 |

## ReflectionCreateBenchmark, JIT and NativeAOT (AotHarness)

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
| Method                         | Job                 | Runtime        | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ActivatorCreateInstanceType    | MediumRun-.NET 11.0 | .NET 11.0      |  3.731 ns | 0.0615 ns | 0.0902 ns |  3.559 ns |  3.868 ns |  3.852 ns |  1.00 |    0.00 | 0.0029 |      24 B |        1.00 |
| ActivatorCreateInstanceGeneric | MediumRun-.NET 11.0 | .NET 11.0      |  4.352 ns | 0.0453 ns | 0.0665 ns |  4.222 ns |  4.548 ns |  4.430 ns |  1.17 |    0.03 | 0.0029 |      24 B |        1.00 |
| ConstructorInvokerInvoke       | MediumRun-.NET 11.0 | .NET 11.0      |  4.640 ns | 0.0521 ns | 0.0731 ns |  4.488 ns |  4.840 ns |  4.720 ns |  1.24 |    0.04 | 0.0029 |      24 B |        1.00 |
| ConstructorInfoInvoke          | MediumRun-.NET 11.0 | .NET 11.0      |  5.252 ns | 0.0444 ns | 0.0651 ns |  5.152 ns |  5.420 ns |  5.333 ns |  1.41 |    0.04 | 0.0029 |      24 B |        1.00 |
| ConstructorInfoInvokeDoNotWrap | MediumRun-.NET 11.0 | .NET 11.0      |  5.268 ns | 0.0641 ns | 0.0898 ns |  5.154 ns |  5.562 ns |  5.375 ns |  1.41 |    0.04 | 0.0029 |      24 B |        1.00 |
| ActivatorCreateInstanceFlags   | MediumRun-.NET 11.0 | .NET 11.0      | 68.342 ns | 0.7261 ns | 1.0643 ns | 66.177 ns | 70.456 ns | 69.588 ns | 18.33 |    0.52 | 0.0334 |     280 B |       11.67 |
|                                |                     |                |           |           |           |           |           |           |       |         |        |           |             |
| ActivatorCreateInstanceType    | NativeAOT 11.0      | NativeAOT 11.0 | 30.593 ns | 0.2122 ns | 0.3111 ns | 30.006 ns | 31.192 ns | 31.053 ns |  1.00 |    0.00 | 0.0029 |      24 B |        1.00 |
| ActivatorCreateInstanceGeneric | NativeAOT 11.0      | NativeAOT 11.0 |  4.631 ns | 0.0369 ns | 0.0529 ns |  4.544 ns |  4.740 ns |  4.691 ns |  0.15 |    0.00 | 0.0029 |      24 B |        1.00 |
| ConstructorInvokerInvoke       | NativeAOT 11.0      | NativeAOT 11.0 | 11.670 ns | 0.1026 ns | 0.1504 ns | 11.492 ns | 12.192 ns | 11.821 ns |  0.38 |    0.01 | 0.0029 |      24 B |        1.00 |
| ConstructorInfoInvoke          | NativeAOT 11.0      | NativeAOT 11.0 |  8.852 ns | 0.1328 ns | 0.1987 ns |  8.541 ns |  9.280 ns |  9.186 ns |  0.29 |    0.01 | 0.0029 |      24 B |        1.00 |
| ConstructorInfoInvokeDoNotWrap | NativeAOT 11.0      | NativeAOT 11.0 |  8.701 ns | 0.1094 ns | 0.1604 ns |  8.462 ns |  9.050 ns |  8.889 ns |  0.28 |    0.01 | 0.0029 |      24 B |        1.00 |
| ActivatorCreateInstanceFlags   | NativeAOT 11.0      | NativeAOT 11.0 | 83.790 ns | 1.3500 ns | 1.9788 ns | 80.668 ns | 87.395 ns | 86.607 ns |  2.74 |    0.07 | 0.0315 |     264 B |       11.00 |

## Configuration ② (`dotnet run` of a `PublishAot` project), in-process

Configuration ② is `dotnet run` of a project with `PublishAot=true`: CoreCLR with the JIT, but with dynamic code
disabled. Out-of-process jobs cannot reproduce it, so a temporary harness (not committed) with `PublishAot=true`,
`RuntimeIdentifier=win-x64` and `InvariantGlobalization=true` compiled a copy of `ReflectionInvokeBenchmark.cs` and
ran it with `Job.MediumRun.WithToolchain(InProcessNoEmitToolchain.Default)`. `Main` checked
`RuntimeFeature.IsDynamicCodeCompiled == false` and `JitInfo.GetCompiledMethodCount() > 0` before running (3 at
start, 7,432 at the end). BenchmarkDotNet labels the runtime `NativeAOT 11.0` because `IsDynamicCodeSupported` is
false; it is CoreCLR (`coreclr.dll` is loaded).

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.6 GB Available
  [Host]                : .NET 11.0.0, X64 NativeAOT x86-64-v4
  Mode2-InProcessNoEmit : .NET 11.0.0, X64 NativeAOT x86-64-v4

Job=Mode2-InProcessNoEmit  Runtime=NativeAOT 11.0  Toolchain=InProcessNoEmitToolchain  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ActivatorCreateInstanceType    |  5.936 ns | 0.1883 ns | 0.2639 ns |  1.00 |    0.00 | 0.0029 |      24 B |        1.00 |
| ActivatorCreateInstanceGeneric |  6.107 ns | 0.0864 ns | 0.1294 ns |  1.03 |    0.05 | 0.0029 |      24 B |        1.00 |
| ConstructorInvokerInvoke       | 49.759 ns | 0.3763 ns | 0.5396 ns |  8.40 |    0.38 | 0.0029 |      24 B |        1.00 |
| ConstructorInfoInvoke          | 51.902 ns | 0.5063 ns | 0.7422 ns |  8.76 |    0.40 | 0.0029 |      24 B |        1.00 |
| ConstructorInfoInvokeDoNotWrap | 51.049 ns | 0.5573 ns | 0.8342 ns |  8.62 |    0.40 | 0.0029 |      24 B |        1.00 |
| ActivatorCreateInstanceFlags   | 86.516 ns | 0.8420 ns | 1.2342 ns | 14.60 |    0.67 | 0.0334 |     280 B |       11.67 |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.6 GB Available
  [Host]                : .NET 11.0.0, X64 NativeAOT x86-64-v4
  Mode2-InProcessNoEmit : .NET 11.0.0, X64 NativeAOT x86-64-v4

Job=Mode2-InProcessNoEmit  Runtime=NativeAOT 11.0  Toolchain=InProcessNoEmitToolchain  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                  | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| InvokeWithMethodInfo    | 53.201 ns | 1.1899 ns | 1.6681 ns |  1.00 |    0.00 | 0.0029 |      24 B |        1.00 |
| InvokeWithMethodInvoker | 49.538 ns | 0.6499 ns | 0.9320 ns |  0.93 |    0.03 | 0.0029 |      24 B |        1.00 |
| InvokeWithTypedDelegate |  2.532 ns | 0.0287 ns | 0.0420 ns |  0.05 |    0.00 |      - |         - |        0.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.6 GB Available
  [Host]                : .NET 11.0.0, X64 NativeAOT x86-64-v4
  Mode2-InProcessNoEmit : .NET 11.0.0, X64 NativeAOT x86-64-v4

Job=Mode2-InProcessNoEmit  Runtime=NativeAOT 11.0  Toolchain=InProcessNoEmitToolchain  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                  | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| InvokeWithMethodInfo    | 57.093 ns | 2.6978 ns | 3.8691 ns |  1.00 |    0.00 |         - |          NA |
| InvokeWithMethodInvoker | 50.457 ns | 0.2887 ns | 0.4047 ns |  0.89 |    0.06 |         - |          NA |
| InvokeWithTypedDelegate |  3.856 ns | 0.0201 ns | 0.0288 ns |  0.07 |    0.00 |         - |          NA |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.6 GB Available
  [Host]                : .NET 11.0.0, X64 NativeAOT x86-64-v4
  Mode2-InProcessNoEmit : .NET 11.0.0, X64 NativeAOT x86-64-v4

Job=Mode2-InProcessNoEmit  Runtime=NativeAOT 11.0  Toolchain=InProcessNoEmitToolchain  
IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                 | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| GetWithGetValue        | 77.813 ns | 2.2291 ns | 3.1969 ns |  1.00 |    0.00 | 0.0029 |      24 B |        1.00 |
| GetWithMethodInvoker   | 71.716 ns | 0.4208 ns | 0.5760 ns |  0.92 |    0.04 | 0.0029 |      24 B |        1.00 |
| GetWithGetMethodInvoke | 74.251 ns | 0.5263 ns | 0.7026 ns |  0.96 |    0.04 | 0.0029 |      24 B |        1.00 |
| GetWithTypedDelegate   |  3.830 ns | 0.0362 ns | 0.0519 ns |  0.05 |    0.00 |      - |         - |        0.00 |

## Telling the configurations apart

A temporary console printed the values at the top of `Main` and inside a static class initializer (both gave the
same picture).

| Configuration | `IsDynamicCodeSupported` | `IsDynamicCodeCompiled` | `JitInfo.GetCompiledMethodCount()` | `coreclr.dll` |
|---|---|---|---:|---|
| ① `dotnet run` | true | true | 14-15 | loaded |
| ② `dotnet run` with `PublishAot=true` | false | false | 2-3 | loaded |
| ③ published NativeAOT | false | false | 0 | not loaded |
| ① published with `PublishReadyToRun=true` (framework-dependent, self-contained, composite) | true | true | 12-36 | loaded |
| ReadyToRun with `DOTNET_TieredCompilation=0` | true | true | 12 | loaded |

## Basis for the verdict

1. **Time:** every step has disjoint intervals on both runtimes. The typed delegate is the clear winner under
   NativeAOT (0.18-0.20x), where reflection itself is 2-3x slower than under JIT
2. **Allocation:** the argument array (32 B for one argument) disappears with both replacements. The setter
   only shows it under NativeAOT; under JIT `SetValue` already allocates nothing
3. **Generated code (JIT):** 8,457 B / 25,263 B for the reflection calls against 1,411 B / 2,023 B for the
   invokers and 35 B / 51 B for the typed delegates. NativeAOT has no disassembly diagnoser
4. **Invoker versus delegate:** under NativeAOT the invoker recovers less than under JIT (0.86x against
   0.56x on the constructor), so the invoker is the fallback for dynamic signatures, not the default
5. **Against the Zen 3 reference (NativeAOT):** same direction, smaller invoker gain - 0.86x against 0.64x on
   the constructor and 0.65x against 0.51x on the setter. The sixteen-argument constructor is not part of this
   benchmark
6. **The getter (HX 370, replaces the Zen 3 table):** `MethodInvoker` is 0.87x of `PropertyInfo.GetValue` under
   JIT (6.594 → 5.706 ns; 0.88x in the AotHarness JIT row, a second process) and ties under NativeAOT
   (11.685 vs 11.628 ns). `GetValue` against `GetMethod.Invoke` is 6.59 vs 6.25 ns under JIT (within noise) and
   11.69 vs 13.20 ns under NativeAOT, so only NativeAOT gives `GetValue` a faster path. The typed delegate stays
   the clear winner (2.08 / 3.57 ns, no box). Earlier Zen 3 figures (1.18x / 1.21x slower) did not reproduce
7. **Parameterless methods:** the invoker beats `MethodInfo.Invoke(target, null)` with disjoint intervals on both
   runtimes - returning `int` 0.92x / 0.87x (JIT / NativeAOT), `void` 0.83x / 0.85x - although there is no
   argument array to remove. `Verify()` checks that argument conversion (int to a `long` parameter, an enum to its
   underlying `int`, and the `ArgumentException` for a mismatch) is identical through `MethodInfo.Invoke` with
   `DoNotWrapExceptions` and `MethodInvoker`
8. **Parameterless creation ranks differently per configuration:** ① `Activator.CreateInstance(Type)` is
   fastest (3.64 ns); ② the invokers and `ConstructorInfo.Invoke` run about 10x ① (49.8-51.9 ns) while the two
   `Activator` forms stay near ① (5.94 / 6.11 ns); ③ `Activator.CreateInstance(Type)` takes 30.6 ns, 3.5x
   `ConstructorInfo.Invoke` (8.85 ns), and `Activator.CreateInstance<T>()` is fastest (4.63 ns). The flagged
   `Activator.CreateInstance(Type, BindingFlags, ...)` is the slowest everywhere (67.7 / 86.5 / 83.8 ns,
   264-280 B). `DoNotWrapExceptions` itself is within noise in all three
9. **Wrapping (checked by `Verify()`):** `Activator.CreateInstance(Type)`, `Activator.CreateInstance<T>()` and
   `new T()` wrap the constructor exception in `TargetInvocationException`; the flagged `Activator`,
   `ConstructorInfo.Invoke(BindingFlags.DoNotWrapExceptions, ...)` and `ConstructorInvoker` do not
10. **Telling ② from ③:** `RuntimeFeature` gives the same values; `JitInfo.GetCompiledMethodCount()` reads 0 only
    under ③, and a ReadyToRun app never read 0
