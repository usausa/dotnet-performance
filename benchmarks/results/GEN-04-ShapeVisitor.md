# GEN-04: Generated code that unrolls into a struct visitor

## Shape visitor (2026-12-23, HX 370)

- Verdict: **adopted** - a struct visitor over a generated member sequence matches hand-written code under the JIT and is
  0.33x of an interface visitor on NativeAOT
- net11: hand-written 1.638, struct visitor 1.674 (overlap; 160 vs 157 B of code), interface visitor 2.699, four kinds
  8.243, getter table 17.48 ns / 120 B
- NativeAOT: 1.864 / 3.093 / 9.511 / 12.525 / 17.730 ns / 120 B. The struct visitor is 1.66x of hand-written code
- The JIT rows of the NativeAOT run agree (1.509 / 1.571 / 2.651 / 8.292 / 16.754 ns)

### ShapeVisitorBenchmark (net11)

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
| Method                    | Mean      | Error     | StdDev    | Min       | Max       | P90       | Ratio | RatioSD | Code Size | Gen0   | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|----------:|-------:|----------:|------------:|
| HandWritten               |  1.638 ns | 0.0339 ns | 0.0497 ns |  1.501 ns |  1.691 ns |  1.675 ns |  1.00 |    0.00 |     160 B |      - |         - |          NA |
| StructShapeStructVisitor  |  1.674 ns | 0.0157 ns | 0.0225 ns |  1.608 ns |  1.711 ns |  1.699 ns |  1.02 |    0.04 |     157 B |      - |         - |          NA |
| InterfaceVisitor          |  2.699 ns | 0.0295 ns | 0.0442 ns |  2.624 ns |  2.792 ns |  2.749 ns |  1.65 |    0.06 |     463 B |      - |         - |          NA |
| InterfaceVisitorFourKinds |  8.243 ns | 0.0813 ns | 0.1139 ns |  8.047 ns |  8.394 ns |  8.370 ns |  5.04 |    0.17 |     522 B |      - |         - |          NA |
| GetterTable               | 17.480 ns | 0.3252 ns | 0.4867 ns | 16.727 ns | 18.350 ns | 18.149 ns | 10.68 |    0.45 |     342 B | 0.0143 |     120 B |          NA |

### ShapeVisitorBenchmark (JIT / NativeAOT)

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
| Method                    | Job                 | Runtime        | Mean      | Error     | StdDev    | Median    | Min       | Max       | P90       | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------- |-------------------- |--------------- |----------:|----------:|----------:|----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| HandWritten               | MediumRun-.NET 11.0 | .NET 11.0      |  1.509 ns | 0.0061 ns | 0.0087 ns |  1.507 ns |  1.496 ns |  1.527 ns |  1.519 ns |  1.00 |    0.00 |      - |         - |          NA |
| StructShapeStructVisitor  | MediumRun-.NET 11.0 | .NET 11.0      |  1.571 ns | 0.0478 ns | 0.0701 ns |  1.621 ns |  1.490 ns |  1.647 ns |  1.644 ns |  1.04 |    0.05 |      - |         - |          NA |
| InterfaceVisitor          | MediumRun-.NET 11.0 | .NET 11.0      |  2.651 ns | 0.0096 ns | 0.0144 ns |  2.653 ns |  2.628 ns |  2.679 ns |  2.670 ns |  1.76 |    0.01 |      - |         - |          NA |
| InterfaceVisitorFourKinds | MediumRun-.NET 11.0 | .NET 11.0      |  8.292 ns | 0.1075 ns | 0.1541 ns |  8.266 ns |  8.036 ns |  8.537 ns |  8.462 ns |  5.50 |    0.11 |      - |         - |          NA |
| GetterTable               | MediumRun-.NET 11.0 | .NET 11.0      | 16.754 ns | 0.4255 ns | 0.6237 ns | 17.046 ns | 16.004 ns | 17.777 ns | 17.457 ns | 11.10 |    0.41 | 0.0143 |     120 B |          NA |
|                           |                     |                |           |           |           |           |           |           |           |       |         |        |           |             |
| HandWritten               | NativeAOT 11.0      | NativeAOT 11.0 |  1.864 ns | 0.0082 ns | 0.0115 ns |  1.863 ns |  1.845 ns |  1.893 ns |  1.878 ns |  1.00 |    0.00 |      - |         - |          NA |
| StructShapeStructVisitor  | NativeAOT 11.0      | NativeAOT 11.0 |  3.093 ns | 0.0110 ns | 0.0158 ns |  3.089 ns |  3.072 ns |  3.133 ns |  3.115 ns |  1.66 |    0.01 |      - |         - |          NA |
| InterfaceVisitor          | NativeAOT 11.0      | NativeAOT 11.0 |  9.511 ns | 0.0478 ns | 0.0715 ns |  9.504 ns |  9.371 ns |  9.669 ns |  9.608 ns |  5.10 |    0.05 |      - |         - |          NA |
| InterfaceVisitorFourKinds | NativeAOT 11.0      | NativeAOT 11.0 | 12.525 ns | 0.2623 ns | 0.3925 ns | 12.488 ns | 12.042 ns | 13.006 ns | 12.969 ns |  6.72 |    0.21 |      - |         - |          NA |
| GetterTable               | NativeAOT 11.0      | NativeAOT 11.0 | 17.730 ns | 0.0609 ns | 0.0892 ns | 17.741 ns | 17.575 ns | 17.937 ns | 17.844 ns |  9.51 |    0.07 | 0.0143 |     120 B |          NA |
