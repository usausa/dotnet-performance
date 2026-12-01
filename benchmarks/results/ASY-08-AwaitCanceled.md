# ASY-08: Awaiting cancellation without an exception (SuppressThrowing)

## 2026-12-01, HX 370

- Verdict: adopted. Awaiting a canceled `Task` with `ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing)` and
  checking `IsCanceled` removes the exception: 1,107-1,167 ns / 312 B against 6.4-10.1 ns / 0 B on net10 and net11
- `Completed*` awaits a static `Task.FromCanceled`; `Pending*` creates a `CancellationTokenSource` and
  `Task.Delay(Timeout.Infinite, token)`, cancels it with `CancelAsync` and awaits it: 1,875-2,934 ns against
  334-499 ns (0.17-0.22x), 856 against 544 B. `PendingTryCatch` on net11 was 2,934 ns in the main run and
  1,875 ns in the AotHarness run (the JIT rows of the second table)
- runtime-async on (environment variable `Features=runtime-async=on`, net11): the exception is not cheaper
  (`CompletedTryCatch` 1,674 ns, `CompletedSuppressThrowing` 7.2 ns)
- NativeAOT: the exception costs 547 ns / 256 B, `CompletedSuppressThrowing` 10.4 ns (0.02x); pending 2,167
  against 629 ns
- `Verify()` checks that every form detects the cancellation and that `Task<int>.ConfigureAwait(SuppressThrowing)`
  throws `ArgumentOutOfRangeException`

### AwaitCanceledBenchmark, .NET 10 and .NET 11

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 80.9 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                    | Job                 | Runtime   | Mean         | Error      | StdDev     | Median       | Min          | Max          | P90          | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|-------------------------- |-------------------- |---------- |-------------:|-----------:|-----------:|-------------:|-------------:|-------------:|-------------:|------:|--------:|-------:|----------:|----------:|------------:|
| CompletedTryCatch         | .NET 10.0           | .NET 10.0 | 1,167.182 ns | 11.2942 ns | 16.1979 ns | 1,167.827 ns | 1,138.002 ns | 1,191.691 ns | 1,187.202 ns | 1.000 |    0.00 | 0.0362 |   2,451 B |     312 B |        1.00 |
| CompletedSuppressThrowing | .NET 10.0           | .NET 10.0 |     6.516 ns |  0.0457 ns |  0.0655 ns |     6.505 ns |     6.373 ns |     6.636 ns |     6.599 ns | 0.006 |    0.00 |      - |   1,992 B |         - |        0.00 |
| PendingTryCatch           | .NET 10.0           | .NET 10.0 | 1,931.012 ns |  9.0120 ns | 12.9248 ns | 1,929.907 ns | 1,909.779 ns | 1,961.235 ns | 1,946.021 ns | 1.655 |    0.03 | 0.1030 |  13,822 B |     856 B |        2.74 |
| PendingSuppressThrowing   | .NET 10.0           | .NET 10.0 |   417.290 ns | 42.3214 ns | 62.0341 ns |   389.823 ns |   370.114 ns |   570.347 ns |   545.040 ns | 0.358 |    0.05 | 0.0648 |  13,661 B |     544 B |        1.74 |
|                           |                     |           |              |            |            |              |              |              |              |       |         |        |           |           |             |
| CompletedTryCatch         | MediumRun-.NET 11.0 | .NET 11.0 | 1,107.363 ns | 11.2237 ns | 15.3631 ns | 1,107.275 ns | 1,075.483 ns | 1,145.783 ns | 1,123.703 ns | 1.000 |    0.00 | 0.0362 |   3,390 B |     312 B |        1.00 |
| CompletedSuppressThrowing | MediumRun-.NET 11.0 | .NET 11.0 |    10.107 ns |  1.0268 ns |  1.4395 ns |     9.334 ns |     9.139 ns |    13.284 ns |    12.848 ns | 0.009 |    0.00 |      - |   2,913 B |         - |        0.00 |
| PendingTryCatch           | MediumRun-.NET 11.0 | .NET 11.0 | 2,934.020 ns | 16.2449 ns | 23.2979 ns | 2,939.950 ns | 2,895.312 ns | 2,964.377 ns | 2,959.080 ns | 2.650 |    0.04 | 0.1011 |  13,187 B |     855 B |        2.74 |
| PendingSuppressThrowing   | MediumRun-.NET 11.0 | .NET 11.0 |   499.025 ns |  2.4857 ns |  3.6434 ns |   498.655 ns |   493.455 ns |   509.454 ns |   503.190 ns | 0.451 |    0.01 | 0.0653 |  14,648 B |     544 B |        1.74 |

### AwaitCanceledBenchmark, JIT and NativeAOT (AotHarness)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.72 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                    | Job                 | Runtime        | Mean         | Error      | StdDev     | Median       | Min          | Max          | P90          | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------- |-------------------- |--------------- |-------------:|-----------:|-----------:|-------------:|-------------:|-------------:|-------------:|------:|--------:|-------:|----------:|------------:|
| CompletedTryCatch         | MediumRun-.NET 11.0 | .NET 11.0      | 1,115.228 ns | 17.4466 ns | 25.0214 ns | 1,107.689 ns | 1,081.956 ns | 1,190.831 ns | 1,149.577 ns | 1.000 |    0.00 | 0.0362 |     312 B |        1.00 |
| CompletedSuppressThrowing | MediumRun-.NET 11.0 | .NET 11.0      |     6.406 ns |  0.0446 ns |  0.0639 ns |     6.395 ns |     6.300 ns |     6.555 ns |     6.483 ns | 0.006 |    0.00 |      - |         - |        0.00 |
| PendingTryCatch           | MediumRun-.NET 11.0 | .NET 11.0      | 1,874.612 ns | 43.4913 ns | 62.3739 ns | 1,908.237 ns | 1,787.432 ns | 1,968.414 ns | 1,942.451 ns | 1.682 |    0.07 | 0.1011 |     855 B |        2.74 |
| PendingSuppressThrowing   | MediumRun-.NET 11.0 | .NET 11.0      |   333.884 ns | 18.1183 ns | 25.9847 ns |   320.208 ns |   302.325 ns |   369.742 ns |   362.360 ns | 0.300 |    0.02 | 0.0648 |     544 B |        1.74 |
|                           |                     |                |              |            |            |              |              |              |              |       |         |        |           |             |
| CompletedTryCatch         | NativeAOT 11.0      | NativeAOT 11.0 |   546.948 ns |  4.7483 ns |  6.8099 ns |   546.761 ns |   535.040 ns |   563.940 ns |   552.312 ns |  1.00 |    0.00 | 0.0305 |     256 B |        1.00 |
| CompletedSuppressThrowing | NativeAOT 11.0      | NativeAOT 11.0 |    10.413 ns |  0.0761 ns |  0.1139 ns |    10.423 ns |    10.212 ns |    10.610 ns |    10.549 ns |  0.02 |    0.00 |      - |         - |        0.00 |
| PendingTryCatch           | NativeAOT 11.0      | NativeAOT 11.0 | 2,166.927 ns | 14.7493 ns | 21.6193 ns | 2,169.253 ns | 2,102.065 ns | 2,206.546 ns | 2,190.013 ns |  3.96 |    0.06 | 0.0954 |     797 B |        3.11 |
| PendingSuppressThrowing   | NativeAOT 11.0      | NativeAOT 11.0 |   628.959 ns |  9.6689 ns | 13.8668 ns |   633.216 ns |   588.911 ns |   649.514 ns |   638.344 ns |  1.15 |    0.03 | 0.0644 |     541 B |        2.11 |

### AwaitCanceledBenchmark, runtime-async on

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.9 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                    | Mean         | Error      | StdDev      | Min          | Max          | P90          | Ratio | RatioSD | Gen0   | Code Size | Allocated | Alloc Ratio |
|-------------------------- |-------------:|-----------:|------------:|-------------:|-------------:|-------------:|------:|--------:|-------:|----------:|----------:|------------:|
| CompletedTryCatch         | 1,673.915 ns |  9.0576 ns |  12.6975 ns | 1,652.591 ns | 1,703.650 ns | 1,689.667 ns | 1.000 |    0.00 | 0.0362 |         - |     312 B |        1.00 |
| CompletedSuppressThrowing |     7.169 ns |  0.0418 ns |   0.0573 ns |     7.072 ns |     7.359 ns |     7.222 ns | 0.004 |    0.00 |      - |         - |         - |        0.00 |
| PendingTryCatch           | 2,740.577 ns | 72.3272 ns | 108.2560 ns | 2,619.263 ns | 2,931.356 ns | 2,912.596 ns | 1.637 |    0.06 | 0.0954 |         - |     807 B |        2.59 |
| PendingSuppressThrowing   |   476.491 ns | 15.5709 ns |  23.3058 ns |   451.071 ns |   506.727 ns |   502.021 ns | 0.285 |    0.01 | 0.0596 |         - |     496 B |        1.59 |
