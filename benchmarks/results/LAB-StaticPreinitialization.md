# LAB: Static preinitialization and statics beside a static initializer

## Tables and thread statics (2026-12-22, HX 370)

- Verdict (tables): **adopted for NativeAOT** - a table that ILC bakes in gets an initialization check on every read when
  its type also holds a value initialized at run time. `ComputedTable` 1.038 and `TableWithNamesHolder` 1.038 ns against
  `RunTimeTable` 1.230 and `TableBesideNames` 1.229 ns (1.19x, disjoint). Under the JIT all four overlap at 1.19 ns
- Verdict (`[ThreadStatic]`): **refuted** - the expected cost of a value-type `[ThreadStatic]` in a type with a static
  initializer did not appear. `BesideValue` is faster than `SeparateValue` on the JIT: net11 1.018 vs 1.175 ns (0.87x),
  net10 1.050 vs 1.200 ns, and 1.034 vs 1.192 ns again in the JIT job of the NativeAOT run, while its code is larger
  (230 vs 64 B). NativeAOT overlaps for value types (1.446 vs 1.454 ns); reference types differ by 0.015 ns at most
- The catalog does not tell where to place `[ThreadStatic]` fields

### StaticInitializerBenchmark (JIT / NativeAOT)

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
| Method               | Job                 | Runtime        | Mean     | Error     | StdDev    | Median   | Min       | Max      | P90      | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------- |-------------------- |--------------- |---------:|----------:|----------:|---------:|----------:|---------:|---------:|------:|--------:|----------:|------------:|
| ComputedTable        | MediumRun-.NET 11.0 | .NET 11.0      | 1.195 ns | 0.0120 ns | 0.0179 ns | 1.201 ns | 1.1533 ns | 1.224 ns | 1.216 ns |  1.00 |    0.00 |         - |          NA |
| RunTimeTable         | MediumRun-.NET 11.0 | .NET 11.0      | 1.194 ns | 0.0117 ns | 0.0175 ns | 1.195 ns | 1.1432 ns | 1.219 ns | 1.213 ns |  1.00 |    0.02 |         - |          NA |
| TableBesideNames     | MediumRun-.NET 11.0 | .NET 11.0      | 1.192 ns | 0.0116 ns | 0.0174 ns | 1.195 ns | 1.1529 ns | 1.223 ns | 1.209 ns |  1.00 |    0.02 |         - |          NA |
| TableWithNamesHolder | MediumRun-.NET 11.0 | .NET 11.0      | 1.192 ns | 0.0137 ns | 0.0201 ns | 1.196 ns | 1.1477 ns | 1.231 ns | 1.215 ns |  1.00 |    0.02 |         - |          NA |
| SpanLiteral          | MediumRun-.NET 11.0 | .NET 11.0      | 1.087 ns | 0.0834 ns | 0.1196 ns | 1.169 ns | 0.8700 ns | 1.214 ns | 1.205 ns |  0.91 |    0.10 |         - |          NA |
|                      |                     |                |          |           |           |          |           |          |          |       |         |           |             |
| ComputedTable        | NativeAOT 11.0      | NativeAOT 11.0 | 1.038 ns | 0.0035 ns | 0.0049 ns | 1.036 ns | 1.0317 ns | 1.050 ns | 1.044 ns |  1.00 |    0.00 |         - |          NA |
| RunTimeTable         | NativeAOT 11.0      | NativeAOT 11.0 | 1.230 ns | 0.0035 ns | 0.0051 ns | 1.231 ns | 1.2217 ns | 1.238 ns | 1.237 ns |  1.19 |    0.01 |         - |          NA |
| TableBesideNames     | NativeAOT 11.0      | NativeAOT 11.0 | 1.229 ns | 0.0038 ns | 0.0057 ns | 1.229 ns | 1.2212 ns | 1.241 ns | 1.236 ns |  1.18 |    0.01 |         - |          NA |
| TableWithNamesHolder | NativeAOT 11.0      | NativeAOT 11.0 | 1.038 ns | 0.0034 ns | 0.0050 ns | 1.037 ns | 1.0315 ns | 1.050 ns | 1.044 ns |  1.00 |    0.01 |         - |          NA |
| SpanLiteral          | NativeAOT 11.0      | NativeAOT 11.0 | 1.044 ns | 0.0044 ns | 0.0064 ns | 1.042 ns | 1.0370 ns | 1.061 ns | 1.051 ns |  1.01 |    0.01 |         - |          NA |

### ThreadStaticHolderBenchmark (net10 / net11)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 79.82 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method            | Job                 | Runtime   | Mean     | Error     | StdDev    | Min       | Max      | P90      | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|------------------ |-------------------- |---------- |---------:|----------:|----------:|----------:|---------:|---------:|------:|--------:|----------:|----------:|------------:|
| SeparateValue     | .NET 10.0           | .NET 10.0 | 1.200 ns | 0.0151 ns | 0.0226 ns | 1.1202 ns | 1.231 ns | 1.223 ns |  1.00 |    0.00 |      64 B |         - |          NA |
| BesideValue       | .NET 10.0           | .NET 10.0 | 1.050 ns | 0.0289 ns | 0.0424 ns | 0.9985 ns | 1.162 ns | 1.098 ns |  0.88 |    0.04 |     230 B |         - |          NA |
| SeparateReference | .NET 10.0           | .NET 10.0 | 1.240 ns | 0.0048 ns | 0.0072 ns | 1.2273 ns | 1.257 ns | 1.248 ns |  1.03 |    0.02 |     451 B |         - |          NA |
| BesideReference   | .NET 10.0           | .NET 10.0 | 1.240 ns | 0.0067 ns | 0.0098 ns | 1.2278 ns | 1.266 ns | 1.255 ns |  1.03 |    0.02 |     451 B |         - |          NA |
|                   |                     |           |          |           |           |           |          |          |       |         |           |           |             |
| SeparateValue     | MediumRun-.NET 11.0 | .NET 11.0 | 1.175 ns | 0.0172 ns | 0.0258 ns | 1.0955 ns | 1.216 ns | 1.205 ns |  1.00 |    0.00 |      64 B |         - |          NA |
| BesideValue       | MediumRun-.NET 11.0 | .NET 11.0 | 1.018 ns | 0.0242 ns | 0.0348 ns | 0.9617 ns | 1.093 ns | 1.062 ns |  0.87 |    0.03 |     230 B |         - |          NA |
| SeparateReference | MediumRun-.NET 11.0 | .NET 11.0 | 1.240 ns | 0.0058 ns | 0.0081 ns | 1.2234 ns | 1.256 ns | 1.249 ns |  1.06 |    0.02 |     477 B |         - |          NA |
| BesideReference   | MediumRun-.NET 11.0 | .NET 11.0 | 1.243 ns | 0.0061 ns | 0.0089 ns | 1.2273 ns | 1.268 ns | 1.252 ns |  1.06 |    0.02 |     477 B |         - |          NA |

### ThreadStaticHolderBenchmark (JIT / NativeAOT)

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
| Method            | Job                 | Runtime        | Mean     | Error     | StdDev    | Min       | Max      | P90      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------ |-------------------- |--------------- |---------:|----------:|----------:|----------:|---------:|---------:|------:|--------:|----------:|------------:|
| SeparateValue     | MediumRun-.NET 11.0 | .NET 11.0      | 1.192 ns | 0.0162 ns | 0.0243 ns | 1.1482 ns | 1.224 ns | 1.219 ns |  1.00 |    0.00 |         - |          NA |
| BesideValue       | MediumRun-.NET 11.0 | .NET 11.0      | 1.034 ns | 0.0270 ns | 0.0395 ns | 0.9369 ns | 1.110 ns | 1.083 ns |  0.87 |    0.04 |         - |          NA |
| SeparateReference | MediumRun-.NET 11.0 | .NET 11.0      | 1.240 ns | 0.0055 ns | 0.0079 ns | 1.2225 ns | 1.260 ns | 1.250 ns |  1.04 |    0.02 |         - |          NA |
| BesideReference   | MediumRun-.NET 11.0 | .NET 11.0      | 1.238 ns | 0.0061 ns | 0.0090 ns | 1.2222 ns | 1.253 ns | 1.248 ns |  1.04 |    0.02 |         - |          NA |
|                   |                     |                |          |           |           |           |          |          |       |         |           |             |
| SeparateValue     | NativeAOT 11.0      | NativeAOT 11.0 | 1.446 ns | 0.0062 ns | 0.0087 ns | 1.4362 ns | 1.469 ns | 1.456 ns |  1.00 |    0.00 |         - |          NA |
| BesideValue       | NativeAOT 11.0      | NativeAOT 11.0 | 1.454 ns | 0.0053 ns | 0.0073 ns | 1.4433 ns | 1.471 ns | 1.464 ns |  1.01 |    0.01 |         - |          NA |
| SeparateReference | NativeAOT 11.0      | NativeAOT 11.0 | 1.468 ns | 0.0049 ns | 0.0073 ns | 1.4608 ns | 1.491 ns | 1.479 ns |  1.02 |    0.01 |         - |          NA |
| BesideReference   | NativeAOT 11.0      | NativeAOT 11.0 | 1.483 ns | 0.0044 ns | 0.0064 ns | 1.4711 ns | 1.500 ns | 1.489 ns |  1.03 |    0.01 |         - |          NA |
