# MEM-04: Struct argument passing (by value vs in)

## Split launches of the readonly call (2026-12-24, HX 370)

- Verdict: **the 4 ns launches of `ReadonlyCall64` most likely come from the instruction that writes the 64-byte copy in
  one go** - with `DOTNET_EnableAVX512=0` (x86-64-v3) the method grows from 117 to 118 B and none of 20 launches lands at
  4 ns
- 5 passes x 4 launches each; `ReadonlyCall64` launches at 1.6 / 1.9 / 4 ns (below 1.75, 1.75-2.1, above 4.1 ns):
  unpinned 10 / 8 / 2, Zen 5 only 10 / 5 / 5, PGO off 6 / 6 / 8, AVX-512 off 9 / 11 / 0
- The 1.6 / 1.9 ns split is not specific to `readonly`: `MutableCall64` (unpinned 11 / 9) and `ReadonlyAsRefCall64`
  (10 / 10) split the same way and never reach 4 ns
- `ReadonlyCall16` against `MutableCall16`: unpinned median 0.92x, z = 0.1, slower in 2 of 5 passes; Zen 5 only 0.86x,
  z = -0.8, slower in 1 of 5. **No difference** (|z| < 3.3 and the passes disagree). Code 87 → 97 B
- With PGO off `ReadonlyCall64` / `MutableCall64` is 1.23x, z = 3.8, slower in all 5 passes (8 of its 20 launches at
  4 ns)
- .NET SDK 11.0.101 / runtime 11.0.1. The environment header below is the AVX-512-off job (the job line reads
  x86-64-v3); the other groups read x86-64-v4

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 89.35 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun-.NET 11.0  EnvironmentVariables=DOTNET_EnableAVX512=0  Runtime=.NET 11.0  
IterationCount=3  IterationTime=100ms  LaunchCount=4  
WarmupCount=4  

```

Per-launch medians (ns):

| Method | Group | Pass 1 | Pass 2 | Pass 3 | Pass 4 | Pass 5 |
|---|---|---|---|---|---|---|
| MutableCall16 | plain | 2.076 1.945 1.649 1.940 | 1.628 1.630 1.632 1.936 | 1.938 1.887 1.965 1.675 | 1.804 1.625 1.944 1.798 | 1.910 1.671 1.628 1.621 |
| ReadonlyCall16 | plain | 1.647 1.670 1.748 1.982 | 1.656 2.056 1.983 1.659 | 1.628 1.627 1.625 1.632 | 1.646 2.002 2.011 2.028 | 1.642 1.638 1.636 2.027 |
| MutableCall64 | plain | 1.798 2.058 1.857 1.632 | 1.619 1.622 1.878 1.615 | 1.765 1.739 1.626 1.726 | 1.873 1.727 1.644 1.774 | 1.630 1.866 1.844 1.628 |
| ReadonlyCall64 | plain | 1.661 1.650 1.683 2.015 | 4.154 1.639 1.634 1.819 | 1.965 4.209 1.964 1.641 | 1.948 1.653 1.653 1.633 | 1.905 1.756 1.643 1.969 |
| ReadonlyAsRefCall64 | plain | 1.832 1.717 1.840 1.872 | 1.626 1.829 1.631 1.740 | 1.723 1.913 1.891 1.872 | 1.613 1.747 1.819 1.924 | 1.667 1.876 1.653 1.636 |
| MutableCall16 | zen5 | 1.886 1.635 2.022 1.977 | 2.012 1.890 1.984 1.623 | 1.626 1.994 1.951 1.971 | 1.623 1.930 1.998 1.884 | 1.963 1.950 1.630 1.632 |
| ReadonlyCall16 | zen5 | 1.634 1.657 1.650 1.892 | 1.920 1.631 1.626 1.661 | 1.628 1.973 1.985 1.630 | 2.008 2.024 1.654 1.625 | 1.676 1.635 2.039 1.913 |
| MutableCall64 | zen5 | 1.638 1.854 1.763 1.624 | 1.618 1.618 1.941 1.801 | 1.633 1.898 1.856 1.895 | 1.773 1.787 1.765 1.621 | 1.644 1.735 1.798 1.632 |
| ReadonlyCall64 | zen5 | 4.146 1.670 1.653 1.653 | 4.154 1.977 1.640 1.900 | 1.972 1.805 1.642 4.168 | 1.657 1.644 1.647 1.913 | 4.181 4.177 1.635 1.640 |
| ReadonlyAsRefCall64 | zen5 | 1.781 1.799 1.626 1.874 | 1.772 1.621 1.787 1.616 | 1.832 1.613 1.820 1.639 | 1.635 1.792 1.783 1.956 | 1.627 1.967 1.846 1.841 |
| MutableCall16 | nopgo | 1.872 1.624 1.952 1.637 | 1.630 1.634 1.625 1.622 | 1.996 1.619 1.900 1.939 | 1.654 1.978 2.007 1.960 | 1.644 1.965 1.911 1.896 |
| ReadonlyCall16 | nopgo | 1.680 1.662 1.972 2.019 | 1.950 1.946 1.951 1.653 | 1.955 1.632 1.995 2.014 | 1.658 2.019 1.961 1.823 | 1.638 1.652 1.895 1.623 |
| MutableCall64 | nopgo | 1.967 1.925 1.635 1.984 | 1.633 1.628 1.628 1.620 | 1.893 1.643 1.626 1.809 | 1.628 1.626 1.973 1.619 | 1.879 1.950 1.619 1.614 |
| ReadonlyCall64 | nopgo | 1.961 4.148 4.142 1.654 | 1.952 1.650 1.642 4.160 | 1.650 4.170 1.654 1.953 | 2.026 4.173 4.155 1.978 | 1.642 4.167 2.033 4.152 |
| ReadonlyAsRefCall64 | nopgo | 1.617 1.618 2.005 1.781 | 1.623 1.632 1.869 1.616 | 1.838 1.983 1.859 1.624 | 1.621 1.949 1.631 1.618 | 1.623 1.882 1.631 1.848 |
| MutableCall16 | noavx512 | 1.970 1.866 1.621 2.005 | 1.636 1.951 1.923 1.648 | 1.634 1.931 1.630 1.637 | 1.892 1.972 2.016 1.622 | 1.649 1.650 1.964 2.011 |
| ReadonlyCall16 | noavx512 | 1.635 1.994 2.008 1.634 | 1.642 1.942 1.624 1.638 | 1.943 1.628 1.629 1.644 | 1.972 1.633 1.631 1.647 | 2.010 1.997 1.632 1.992 |
| MutableCall64 | noavx512 | 1.828 1.625 1.627 1.763 | 1.781 1.621 1.634 1.870 | 1.833 1.723 1.901 1.621 | 1.921 1.618 1.762 1.617 | 1.792 1.629 1.898 1.615 |
| ReadonlyCall64 | noavx512 | 1.744 1.634 1.780 1.652 | 1.907 1.899 1.641 1.663 | 1.836 1.923 1.821 1.638 | 1.923 1.882 1.650 1.800 | 1.642 1.647 1.798 1.993 |
| ReadonlyAsRefCall64 | noavx512 | 1.629 1.619 1.719 1.829 | 1.703 1.844 1.913 1.836 | 1.749 1.623 1.620 1.644 | 1.619 1.810 1.784 1.625 | 1.615 1.795 1.788 1.613 |

## NativeAOT, second run (2026-12-24, HX 370)

- Verdict: **same direction** - on NativeAOT `ReadonlyCall64` is again slower than `MutableCall64`: 1.830 → 1.889 ns
  (+0.06 ns, disjoint; the 2026-12-23 run gave +0.04 ns), and `ReadonlyAsRefCall64` comes back to 1.832 ns
- `ReadonlyCall16` 1.663 ns against `MutableCall16` 1.642 ns (+0.02 ns, disjoint; +0.01 ns before)
- The JIT job of the same run shows the 4 ns launches again (`ReadonlyCall64` 2.955 ± 0.795 ns, StdDev 39 %)
- .NET SDK 11.0.101 / runtime 11.0.1

### StrategyFieldBenchmark (JIT / NativeAOT)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 87.96 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.1, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method              | Job                 | Runtime        | Mean     | Error     | StdDev    | Median   | Min      | Max      | P90      | Allocated |
|-------------------- |-------------------- |--------------- |---------:|----------:|----------:|---------:|---------:|---------:|---------:|----------:|
| MutableCall16       | MediumRun-.NET 11.0 | .NET 11.0      | 1.787 ns | 0.1061 ns | 0.1555 ns | 1.861 ns | 1.623 ns | 1.993 ns | 1.966 ns |         - |
| ReadonlyCall16      | MediumRun-.NET 11.0 | .NET 11.0      | 1.642 ns | 0.0120 ns | 0.0160 ns | 1.652 ns | 1.620 ns | 1.661 ns | 1.659 ns |         - |
| MutableCall64       | MediumRun-.NET 11.0 | .NET 11.0      | 1.622 ns | 0.0048 ns | 0.0072 ns | 1.620 ns | 1.613 ns | 1.637 ns | 1.633 ns |         - |
| ReadonlyCall64      | MediumRun-.NET 11.0 | .NET 11.0      | 2.955 ns | 0.7954 ns | 1.1407 ns | 1.969 ns | 1.854 ns | 4.202 ns | 4.165 ns |         - |
| ReadonlyAsRefCall64 | MediumRun-.NET 11.0 | .NET 11.0      | 1.847 ns | 0.0183 ns | 0.0274 ns | 1.856 ns | 1.781 ns | 1.898 ns | 1.871 ns |         - |
| MutableCall16       | NativeAOT 11.0      | NativeAOT 11.0 | 1.642 ns | 0.0054 ns | 0.0079 ns | 1.641 ns | 1.633 ns | 1.664 ns | 1.649 ns |         - |
| ReadonlyCall16      | NativeAOT 11.0      | NativeAOT 11.0 | 1.663 ns | 0.0044 ns | 0.0067 ns | 1.663 ns | 1.652 ns | 1.677 ns | 1.672 ns |         - |
| MutableCall64       | NativeAOT 11.0      | NativeAOT 11.0 | 1.830 ns | 0.0026 ns | 0.0036 ns | 1.831 ns | 1.824 ns | 1.838 ns | 1.834 ns |         - |
| ReadonlyCall64      | NativeAOT 11.0      | NativeAOT 11.0 | 1.889 ns | 0.0151 ns | 0.0196 ns | 1.891 ns | 1.867 ns | 1.911 ns | 1.910 ns |         - |
| ReadonlyAsRefCall64 | NativeAOT 11.0      | NativeAOT 11.0 | 1.832 ns | 0.0070 ns | 0.0096 ns | 1.831 ns | 1.822 ns | 1.869 ns | 1.837 ns |         - |

## Type-argument struct in a readonly field (2026-12-23, HX 370)

- Verdict: **adopted for 64-byte structs** - a non-inlined call on a type-argument struct held in a `readonly` field takes
  a defensive copy; `Unsafe.AsRef(in field)` or a non-readonly field avoids it. 16-byte structs show no consistent
  difference; inlined calls overlap
- Per-launch medians across three JIT runs (6 launches): `MutableCall64` 1.653 / 1.650 / 1.643 / 1.642 / 1.627 / 1.828,
  `ReadonlyCall64` 1.682 / 4.171 / 1.958 / 1.967 / 1.649 / 4.162 ns. `ReadonlyAsRefCall64` 1.649 and 1.640 ns.
  Code 94 → 117 B
- `MutableCall16` 1.911 / 1.934 / 1.708 / 1.964 / 1.632 / 1.919, `ReadonlyCall16` 1.651 / 1.668 / 2.005 / 2.005 / 1.634 /
  1.633 ns: the order changes per launch. Code 87 → 97 B
- NativeAOT: Call16 1.653 → 1.664, Call64 1.845 → 1.886, AsRef 1.841 ns
- The first run's `ReadonlyCall64` has StdDev 44 % (launch 1 at 1.68 ns, launch 2 at 4.17 ns); the second run is the
  re-measure

### StrategyFieldBenchmark (first run)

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
| Method              | Mean     | Error     | StdDev    | Median   | Min       | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|-------------------- |---------:|----------:|----------:|---------:|----------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| MutableInline64     | 1.136 ns | 0.0542 ns | 0.0811 ns | 1.161 ns | 0.9829 ns | 1.221 ns | 1.214 ns |  1.00 |    0.00 |      78 B |         - |          NA |
| ReadonlyInline64    | 1.166 ns | 0.0311 ns | 0.0465 ns | 1.180 ns | 1.0738 ns | 1.221 ns | 1.217 ns |  1.03 |    0.09 |      79 B |         - |          NA |
| MutableCall16       | 1.921 ns | 0.0184 ns | 0.0263 ns | 1.928 ns | 1.8589 ns | 1.961 ns | 1.951 ns |  1.70 |    0.13 |      87 B |         - |          NA |
| ReadonlyCall16      | 1.663 ns | 0.0117 ns | 0.0172 ns | 1.657 ns | 1.6365 ns | 1.698 ns | 1.688 ns |  1.47 |    0.11 |      97 B |         - |          NA |
| MutableCall64       | 1.655 ns | 0.0119 ns | 0.0174 ns | 1.653 ns | 1.6328 ns | 1.702 ns | 1.679 ns |  1.46 |    0.11 |      94 B |         - |          NA |
| ReadonlyCall64      | 2.840 ns | 0.8797 ns | 1.2617 ns | 1.711 ns | 1.6609 ns | 4.182 ns | 4.178 ns |  2.51 |    1.12 |     117 B |         - |          NA |
| ReadonlyAsRefCall64 | 1.649 ns | 0.0050 ns | 0.0067 ns | 1.648 ns | 1.6362 ns | 1.666 ns | 1.655 ns |  1.46 |    0.11 |      94 B |         - |          NA |

### StrategyFieldBenchmark (second run)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 80.48 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method              | Mean     | Error     | StdDev    | Min       | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|-------------------- |---------:|----------:|----------:|----------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| MutableInline64     | 1.157 ns | 0.0892 ns | 0.1335 ns | 0.8217 ns | 1.223 ns | 1.221 ns |  1.00 |    0.00 |      78 B |         - |          NA |
| ReadonlyInline64    | 1.202 ns | 0.0116 ns | 0.0163 ns | 1.1717 ns | 1.233 ns | 1.220 ns |  1.06 |    0.16 |      79 B |         - |          NA |
| MutableCall16       | 1.822 ns | 0.0912 ns | 0.1336 ns | 1.6358 ns | 2.025 ns | 1.989 ns |  1.60 |    0.26 |      87 B |         - |          NA |
| ReadonlyCall16      | 2.005 ns | 0.0140 ns | 0.0210 ns | 1.9568 ns | 2.036 ns | 2.031 ns |  1.76 |    0.26 |      97 B |         - |          NA |
| MutableCall64       | 1.643 ns | 0.0066 ns | 0.0099 ns | 1.6283 ns | 1.666 ns | 1.658 ns |  1.45 |    0.21 |      94 B |         - |          NA |
| ReadonlyCall64      | 1.958 ns | 0.0189 ns | 0.0277 ns | 1.8953 ns | 2.013 ns | 1.993 ns |  1.72 |    0.25 |     117 B |         - |          NA |
| ReadonlyAsRefCall64 | 1.640 ns | 0.0079 ns | 0.0116 ns | 1.6247 ns | 1.669 ns | 1.654 ns |  1.44 |    0.21 |      94 B |         - |          NA |

### StrategyFieldBenchmark (JIT / NativeAOT)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.4 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method              | Job                 | Runtime        | Mean     | Error     | StdDev    | Median   | Min       | Max      | P90      | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------- |-------------------- |--------------- |---------:|----------:|----------:|---------:|----------:|---------:|---------:|------:|--------:|----------:|------------:|
| MutableInline64     | MediumRun-.NET 11.0 | .NET 11.0      | 1.055 ns | 0.0420 ns | 0.0615 ns | 1.057 ns | 0.9135 ns | 1.178 ns | 1.130 ns |  1.00 |    0.00 |         - |          NA |
| ReadonlyInline64    | MediumRun-.NET 11.0 | .NET 11.0      | 1.077 ns | 0.0304 ns | 0.0455 ns | 1.087 ns | 0.9512 ns | 1.167 ns | 1.122 ns |  1.02 |    0.07 |         - |          NA |
| MutableCall16       | MediumRun-.NET 11.0 | .NET 11.0      | 1.777 ns | 0.0992 ns | 0.1423 ns | 1.829 ns | 1.6152 ns | 1.963 ns | 1.934 ns |  1.69 |    0.17 |         - |          NA |
| ReadonlyCall16      | MediumRun-.NET 11.0 | .NET 11.0      | 1.633 ns | 0.0042 ns | 0.0062 ns | 1.633 ns | 1.6211 ns | 1.643 ns | 1.641 ns |  1.55 |    0.09 |         - |          NA |
| MutableCall64       | MediumRun-.NET 11.0 | .NET 11.0      | 1.725 ns | 0.0714 ns | 0.1068 ns | 1.682 ns | 1.6166 ns | 1.922 ns | 1.861 ns |  1.64 |    0.14 |         - |          NA |
| ReadonlyCall64      | MediumRun-.NET 11.0 | .NET 11.0      | 2.951 ns | 0.9134 ns | 1.2805 ns | 4.144 ns | 1.6398 ns | 4.179 ns | 4.169 ns |  2.81 |    1.21 |         - |          NA |
| ReadonlyAsRefCall64 | MediumRun-.NET 11.0 | .NET 11.0      | 1.628 ns | 0.0069 ns | 0.0102 ns | 1.624 ns | 1.6173 ns | 1.651 ns | 1.645 ns |  1.55 |    0.09 |         - |          NA |
|                     |                     |                |          |           |           |          |           |          |          |       |         |           |             |
| MutableInline64     | NativeAOT 11.0      | NativeAOT 11.0 | 1.030 ns | 0.0052 ns | 0.0078 ns | 1.029 ns | 1.0193 ns | 1.047 ns | 1.041 ns |  1.00 |    0.00 |         - |          NA |
| ReadonlyInline64    | NativeAOT 11.0      | NativeAOT 11.0 | 1.022 ns | 0.0039 ns | 0.0057 ns | 1.021 ns | 1.0145 ns | 1.034 ns | 1.029 ns |  0.99 |    0.01 |         - |          NA |
| MutableCall16       | NativeAOT 11.0      | NativeAOT 11.0 | 1.653 ns | 0.0060 ns | 0.0080 ns | 1.653 ns | 1.6429 ns | 1.681 ns | 1.661 ns |  1.61 |    0.01 |         - |          NA |
| ReadonlyCall16      | NativeAOT 11.0      | NativeAOT 11.0 | 1.664 ns | 0.0030 ns | 0.0041 ns | 1.665 ns | 1.6555 ns | 1.669 ns | 1.668 ns |  1.62 |    0.01 |         - |          NA |
| MutableCall64       | NativeAOT 11.0      | NativeAOT 11.0 | 1.845 ns | 0.0043 ns | 0.0065 ns | 1.847 ns | 1.8337 ns | 1.856 ns | 1.853 ns |  1.79 |    0.01 |         - |          NA |
| ReadonlyCall64      | NativeAOT 11.0      | NativeAOT 11.0 | 1.886 ns | 0.0054 ns | 0.0081 ns | 1.884 ns | 1.8746 ns | 1.904 ns | 1.897 ns |  1.83 |    0.02 |         - |          NA |
| ReadonlyAsRefCall64 | NativeAOT 11.0      | NativeAOT 11.0 | 1.841 ns | 0.0034 ns | 0.0048 ns | 1.841 ns | 1.8316 ns | 1.852 ns | 1.847 ns |  1.79 |    0.01 |         - |          NA |

## net11 / net10 re-verification (2026-11-18, HX 370)

- Verdict: unchanged - adopted. `in` stays at 1.0-1.4 ns at every size on both generations, while by-value at 256 B costs 3.0-4.1 ns

### StructPassBenchmark

net10 → net11 per row:

| Method | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|
| Size8ByValue | 1.1680 ns | 1.2194 ns | 1.04 | - → - | 49 B → 49 B |
| Size8ByIn | 1.2037 ns | 1.2112 ns | 1.01 | - → - | 51 B → 51 B |
| Size16ByValue | 1.3245 ns | 1.4234 ns | 1.07 | - → - | 65 B → 65 B |
| Size16ByIn | 1.2102 ns | 1.2087 ns | 1.00 | - → - | 55 B → 55 B |
| Size32ByValue | 1.2366 ns | 1.3356 ns | 1.08 | - → - | 76 B → 76 B |
| Size32ByIn | 1.2139 ns | 1.2069 ns | 0.99 | - → - | 63 B → 63 B |
| Size64ByValue | 2.5922 ns | 2.2199 ns | 0.86 | - → - | 99 B → 99 B |
| Size64ByIn | 0.9925 ns | 1.1460 ns | 1.15 | - → - | 79 B → 79 B |
| Size128ByValue | 1.4786 ns | 2.4001 ns | 1.62 | - → - | 119 B → 119 B |
| Size128ByIn | 1.2129 ns | 1.2110 ns | 1.00 | - → - | 66 B → 66 B |
| Size256ByValue | 2.9986 ns | 3.8073 ns | 1.27 | - → - | 161 B → 161 B |
| Size256ByIn | 1.1962 ns | 1.2197 ns | 1.02 | - → - | 84 B → 84 B |
| InWithReadonlyMember | 1.1958 ns | 1.1845 ns | 0.99 | - → - | 112 B → 112 B |
| InWithMutableMember | 1.9618 ns | 1.8630 ns | 0.95 | - → - | 219 B → 219 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.82 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method               | Job                 | Runtime   | Mean      | Error     | StdDev    | Median   | Min       | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|--------------------- |-------------------- |---------- |----------:|----------:|----------:|---------:|----------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| Size8ByValue         | .NET 10.0           | .NET 10.0 | 1.1680 ns | 0.0436 ns | 0.0653 ns | 1.202 ns | 1.0078 ns | 1.236 ns | 1.227 ns |  1.00 |    0.00 |      49 B |         - |          NA |
| Size8ByIn            | .NET 10.0           | .NET 10.0 | 1.2037 ns | 0.0285 ns | 0.0426 ns | 1.208 ns | 1.1161 ns | 1.278 ns | 1.248 ns |  1.03 |    0.07 |      51 B |         - |          NA |
| Size16ByValue        | .NET 10.0           | .NET 10.0 | 1.3245 ns | 0.0692 ns | 0.1036 ns | 1.317 ns | 1.1788 ns | 1.452 ns | 1.440 ns |  1.14 |    0.11 |      65 B |         - |          NA |
| Size16ByIn           | .NET 10.0           | .NET 10.0 | 1.2102 ns | 0.0178 ns | 0.0267 ns | 1.218 ns | 1.1342 ns | 1.242 ns | 1.237 ns |  1.04 |    0.06 |      55 B |         - |          NA |
| Size32ByValue        | .NET 10.0           | .NET 10.0 | 1.2366 ns | 0.0137 ns | 0.0205 ns | 1.240 ns | 1.1909 ns | 1.268 ns | 1.261 ns |  1.06 |    0.06 |      76 B |         - |          NA |
| Size32ByIn           | .NET 10.0           | .NET 10.0 | 1.2139 ns | 0.0190 ns | 0.0279 ns | 1.220 ns | 1.1483 ns | 1.280 ns | 1.240 ns |  1.04 |    0.06 |      63 B |         - |          NA |
| Size64ByValue        | .NET 10.0           | .NET 10.0 | 2.5922 ns | 0.9205 ns | 1.3777 ns | 2.597 ns | 1.2027 ns | 3.973 ns | 3.955 ns |  2.23 |    1.17 |      99 B |         - |          NA |
| Size64ByIn           | .NET 10.0           | .NET 10.0 | 0.9925 ns | 0.0277 ns | 0.0397 ns | 1.005 ns | 0.9227 ns | 1.070 ns | 1.037 ns |  0.85 |    0.06 |      79 B |         - |          NA |
| Size128ByValue       | .NET 10.0           | .NET 10.0 | 1.4786 ns | 0.0095 ns | 0.0136 ns | 1.479 ns | 1.4479 ns | 1.502 ns | 1.494 ns |  1.27 |    0.07 |     119 B |         - |          NA |
| Size128ByIn          | .NET 10.0           | .NET 10.0 | 1.2129 ns | 0.0133 ns | 0.0199 ns | 1.214 ns | 1.1638 ns | 1.249 ns | 1.237 ns |  1.04 |    0.06 |      66 B |         - |          NA |
| Size256ByValue       | .NET 10.0           | .NET 10.0 | 2.9986 ns | 0.6226 ns | 0.8929 ns | 3.796 ns | 2.0481 ns | 3.840 ns | 3.825 ns |  2.58 |    0.77 |     161 B |         - |          NA |
| Size256ByIn          | .NET 10.0           | .NET 10.0 | 1.1962 ns | 0.0169 ns | 0.0253 ns | 1.195 ns | 1.1597 ns | 1.248 ns | 1.228 ns |  1.03 |    0.06 |      84 B |         - |          NA |
| InWithReadonlyMember | .NET 10.0           | .NET 10.0 | 1.1958 ns | 0.0220 ns | 0.0329 ns | 1.195 ns | 1.1349 ns | 1.265 ns | 1.229 ns |  1.03 |    0.07 |     112 B |         - |          NA |
| InWithMutableMember  | .NET 10.0           | .NET 10.0 | 1.9618 ns | 0.0654 ns | 0.0978 ns | 1.962 ns | 1.8567 ns | 2.070 ns | 2.065 ns |  1.68 |    0.13 |     219 B |         - |          NA |
|                      |                     |           |           |           |           |          |           |          |          |       |         |           |           |             |
| Size8ByValue         | MediumRun-.NET 11.0 | .NET 11.0 | 1.2194 ns | 0.0112 ns | 0.0168 ns | 1.222 ns | 1.1785 ns | 1.244 ns | 1.240 ns |  1.00 |    0.00 |      49 B |         - |          NA |
| Size8ByIn            | MediumRun-.NET 11.0 | .NET 11.0 | 1.2112 ns | 0.0221 ns | 0.0331 ns | 1.224 ns | 1.1203 ns | 1.250 ns | 1.242 ns |  0.99 |    0.03 |      51 B |         - |          NA |
| Size16ByValue        | MediumRun-.NET 11.0 | .NET 11.0 | 1.4234 ns | 0.0224 ns | 0.0336 ns | 1.431 ns | 1.3191 ns | 1.476 ns | 1.450 ns |  1.17 |    0.03 |      65 B |         - |          NA |
| Size16ByIn           | MediumRun-.NET 11.0 | .NET 11.0 | 1.2087 ns | 0.0194 ns | 0.0290 ns | 1.214 ns | 1.1401 ns | 1.254 ns | 1.244 ns |  0.99 |    0.03 |      55 B |         - |          NA |
| Size32ByValue        | MediumRun-.NET 11.0 | .NET 11.0 | 1.3356 ns | 0.0704 ns | 0.1054 ns | 1.319 ns | 1.2118 ns | 1.458 ns | 1.452 ns |  1.10 |    0.09 |      76 B |         - |          NA |
| Size32ByIn           | MediumRun-.NET 11.0 | .NET 11.0 | 1.2069 ns | 0.0233 ns | 0.0348 ns | 1.214 ns | 1.1112 ns | 1.253 ns | 1.245 ns |  0.99 |    0.03 |      63 B |         - |          NA |
| Size64ByValue        | MediumRun-.NET 11.0 | .NET 11.0 | 2.2199 ns | 0.6158 ns | 0.8633 ns | 1.491 ns | 1.3719 ns | 3.179 ns | 3.170 ns |  1.82 |    0.70 |      99 B |         - |          NA |
| Size64ByIn           | MediumRun-.NET 11.0 | .NET 11.0 | 1.1460 ns | 0.0550 ns | 0.0806 ns | 1.187 ns | 1.0091 ns | 1.236 ns | 1.227 ns |  0.94 |    0.07 |      79 B |         - |          NA |
| Size128ByValue       | MediumRun-.NET 11.0 | .NET 11.0 | 2.4001 ns | 0.6618 ns | 0.9700 ns | 1.496 ns | 1.4314 ns | 3.407 ns | 3.392 ns |  1.97 |    0.78 |     119 B |         - |          NA |
| Size128ByIn          | MediumRun-.NET 11.0 | .NET 11.0 | 1.2110 ns | 0.0118 ns | 0.0177 ns | 1.210 ns | 1.1751 ns | 1.244 ns | 1.236 ns |  0.99 |    0.02 |      66 B |         - |          NA |
| Size256ByValue       | MediumRun-.NET 11.0 | .NET 11.0 | 3.8073 ns | 0.0045 ns | 0.0067 ns | 3.808 ns | 3.7947 ns | 3.820 ns | 3.816 ns |  3.12 |    0.04 |     161 B |         - |          NA |
| Size256ByIn          | MediumRun-.NET 11.0 | .NET 11.0 | 1.2197 ns | 0.0107 ns | 0.0161 ns | 1.222 ns | 1.1801 ns | 1.244 ns | 1.240 ns |  1.00 |    0.02 |      84 B |         - |          NA |
| InWithReadonlyMember | MediumRun-.NET 11.0 | .NET 11.0 | 1.1845 ns | 0.0139 ns | 0.0199 ns | 1.184 ns | 1.1345 ns | 1.222 ns | 1.207 ns |  0.97 |    0.02 |     112 B |         - |          NA |
| InWithMutableMember  | MediumRun-.NET 11.0 | .NET 11.0 | 1.8630 ns | 0.0038 ns | 0.0055 ns | 1.862 ns | 1.8554 ns | 1.873 ns | 1.870 ns |  1.53 |    0.02 |     219 B |         - |          NA |

## Earlier record

- Verdict: adopted - the win grows with struct size and is decisive from 64 bytes up
- in vs by-value (non-inlined call): 8 B 1.01x / 16 B **0.84x** / 32 B 0.94x / 64 B **0.34x** / 128 B **0.48x** / 256 B **0.32x**
- **in is flat (~1.1-1.25 ns) at every size**; the by-value side grows with size and is alignment-sensitive - Size128ByValue is bimodal across launches (1.5-3.5 ns, RatioSD 0.78). Predictability is itself an argument for in
- The defensive copy remains the hazard: in + non-readonly member 1.85 ns = 1.51x of in + readonly member, code size 219 B vs 112 B
- All variants allocation-free; in also trims code size at every size (51-84 B vs 49-161 B)
- Guidance: pass readonly structs of 16 B+ by in; from 64 B it is a 2-3x win, and below that it never costs anything

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method               | Mean     | Error     | StdDev    | Min       | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|--------------------- |---------:|----------:|----------:|----------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| Size8ByValue         | 1.227 ns | 0.0095 ns | 0.0140 ns | 1.1945 ns | 1.253 ns | 1.240 ns |  1.00 |    0.02 |      49 B |         - |          NA |
| Size8ByIn            | 1.237 ns | 0.0207 ns | 0.0310 ns | 1.1585 ns | 1.276 ns | 1.268 ns |  1.01 |    0.03 |      51 B |         - |          NA |
| Size16ByValue        | 1.481 ns | 0.0180 ns | 0.0270 ns | 1.4511 ns | 1.558 ns | 1.512 ns |  1.21 |    0.03 |      65 B |         - |          NA |
| Size16ByIn           | 1.251 ns | 0.0082 ns | 0.0118 ns | 1.2349 ns | 1.281 ns | 1.265 ns |  1.02 |    0.01 |      55 B |         - |          NA |
| Size32ByValue        | 1.314 ns | 0.0192 ns | 0.0287 ns | 1.2667 ns | 1.361 ns | 1.350 ns |  1.07 |    0.03 |      76 B |         - |          NA |
| Size32ByIn           | 1.241 ns | 0.0062 ns | 0.0091 ns | 1.2250 ns | 1.255 ns | 1.254 ns |  1.01 |    0.01 |      63 B |         - |          NA |
| Size64ByValue        | 3.222 ns | 0.0089 ns | 0.0133 ns | 3.2013 ns | 3.252 ns | 3.240 ns |  2.63 |    0.03 |      99 B |         - |          NA |
| Size64ByIn           | 1.099 ns | 0.0213 ns | 0.0319 ns | 1.0279 ns | 1.168 ns | 1.142 ns |  0.90 |    0.03 |      79 B |         - |          NA |
| Size128ByValue       | 2.485 ns | 0.6513 ns | 0.9748 ns | 1.5102 ns | 3.485 ns | 3.470 ns |  2.03 |    0.78 |     119 B |         - |          NA |
| Size128ByIn          | 1.186 ns | 0.0548 ns | 0.0820 ns | 0.9062 ns | 1.239 ns | 1.236 ns |  0.97 |    0.07 |      66 B |         - |          NA |
| Size256ByValue       | 3.790 ns | 0.0047 ns | 0.0071 ns | 3.7783 ns | 3.802 ns | 3.798 ns |  3.09 |    0.04 |     161 B |         - |          NA |
| Size256ByIn          | 1.202 ns | 0.0456 ns | 0.0682 ns | 0.9474 ns | 1.246 ns | 1.240 ns |  0.98 |    0.06 |      84 B |         - |          NA |
| InWithReadonlyMember | 1.185 ns | 0.0421 ns | 0.0631 ns | 1.0630 ns | 1.256 ns | 1.252 ns |  0.97 |    0.05 |     112 B |         - |          NA |
| InWithMutableMember  | 1.847 ns | 0.0058 ns | 0.0087 ns | 1.8375 ns | 1.865 ns | 1.861 ns |  1.51 |    0.02 |     219 B |         - |          NA |
