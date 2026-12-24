# CON-05: Spinning briefly before a handoff

## Which cores the two threads run on (2026-12-24, HX 370)

- Verdict: **the round trip changes several-fold with the cores the two threads land on** - every kind varies 2.5-4.4x
  between the four pinnings at a 0 µs reply
- Fastest on the two hardware threads of one Zen 5 core (smt), slowest across a Zen 5 and a Zen 5c core (mixed):
  `ManualResetEventSlim` default 0.125 → 0.512 µs, `SemaphoreSlim` 0.200 → 0.847 µs, `AutoResetEvent` 3.71 (zen5) →
  11.9 µs (mixed)
- The kernel waits are fastest on two Zen 5 cores (3.7-3.8 µs) rather than on one core (6.1-6.4 µs)
- The unpinned values of 2026-12-23 (0.13-0.17 µs for the default spin, 0.25-0.27 µs for `SemaphoreSlim`) lie between
  smt and zen5
- 2 passes x 3 launches per pinning; masks from `GetLogicalProcessorInformation`: smt 3, zen5 5, zen5c 1280, mixed 257.
  .NET SDK 11.0.101 / runtime 11.0.1

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 88.28 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Affinity=000000000000000000000011  Runtime=.NET 11.0  
IterationCount=5  IterationTime=150ms  LaunchCount=3  
WarmupCount=4  

```

Median of the launch medians (min-max), µs:

| Kind | smt (one Zen 5 core, 2 threads) | zen5 (2 Zen 5 cores) | zen5c (2 Zen 5c cores) | mixed (Zen 5 + Zen 5c) | Max / min |
|---|---:|---:|---:|---:|---:|
| KernelEvent | 6.139 (5.462-6.317) | 3.713 (3.665-3.772) | 6.332 (5.725-7.802) | 11.932 (4.068-14.900) | 3.21x |
| Semaphore | 0.200 (0.187-0.210) | 0.326 (0.319-0.337) | 0.485 (0.451-0.527) | 0.847 (0.735-1.001) | 4.23x |
| SlimNoSpin | 6.364 (6.169-6.601) | 3.838 (3.804-4.005) | 9.346 (5.899-9.919) | 12.742 (7.287-14.938) | 3.32x |
| SlimDefault | 0.125 (0.122-0.128) | 0.218 (0.198-0.237) | 0.298 (0.282-0.323) | 0.512 (0.466-0.647) | 4.10x |
| SlimLongSpin | 0.125 (0.121-0.132) | 0.212 (0.180-0.214) | 0.284 (0.271-0.329) | 0.554 (0.484-0.673) | 4.44x |
| BurstSpin | 0.280 (0.252-0.336) | 0.290 (0.242-0.296) | 0.368 (0.343-0.394) | 0.692 (0.463-0.751) | 2.47x |

Per-launch medians (µs):

| Method | Pinning | Pass 1 | Pass 2 |
|---|---|---|---|
| KernelEvent | smt | 6.205 6.246 6.317 | 6.073 6.065 5.462 |
| Semaphore | smt | 0.187 0.205 0.210 | 0.196 0.194 0.204 |
| SlimNoSpin | smt | 6.496 6.601 6.459 | 6.218 6.269 6.169 |
| SlimDefault | smt | 0.124 0.124 0.122 | 0.128 0.127 0.126 |
| SlimLongSpin | smt | 0.129 0.124 0.126 | 0.124 0.121 0.132 |
| BurstSpin | smt | 0.315 0.280 0.252 | 0.336 0.262 0.280 |
| KernelEvent | zen5 | 3.713 3.772 3.665 | 3.714 3.704 3.754 |
| Semaphore | zen5 | 0.327 0.337 0.324 | 0.319 0.332 0.323 |
| SlimNoSpin | zen5 | 3.825 3.958 4.005 | 3.833 3.842 3.804 |
| SlimDefault | zen5 | 0.216 0.220 0.202 | 0.227 0.237 0.198 |
| SlimLongSpin | zen5 | 0.180 0.211 0.214 | 0.214 0.214 0.192 |
| BurstSpin | zen5 | 0.287 0.296 0.288 | 0.293 0.242 0.293 |
| KernelEvent | zen5c | 5.819 6.483 7.593 | 5.725 6.181 7.802 |
| Semaphore | zen5c | 0.527 0.474 0.507 | 0.451 0.489 0.482 |
| SlimNoSpin | zen5c | 9.567 9.541 9.103 | 9.919 9.152 5.899 |
| SlimDefault | zen5c | 0.282 0.319 0.295 | 0.298 0.299 0.323 |
| SlimLongSpin | zen5c | 0.293 0.286 0.274 | 0.329 0.271 0.282 |
| BurstSpin | zen5c | 0.390 0.343 0.394 | 0.389 0.343 0.347 |
| KernelEvent | mixed | 12.819 4.068 11.045 | 14.900 9.960 14.665 |
| Semaphore | mixed | 0.838 1.001 0.866 | 0.855 0.796 0.735 |
| SlimNoSpin | mixed | 14.938 12.653 12.831 | 7.287 14.172 7.335 |
| SlimDefault | mixed | 0.519 0.466 0.647 | 0.470 0.539 0.506 |
| SlimLongSpin | mixed | 0.594 0.546 0.563 | 0.514 0.673 0.484 |
| BurstSpin | mixed | 0.713 0.463 0.751 | 0.670 0.730 0.544 |

## Handoff spin (2026-12-23, HX 370)

- Verdict: **adopted** - for replies of a few µs, every spin-then-sleep form is 0.22-0.23x of `AutoResetEvent`; for
  20 µs replies only the default `ManualResetEventSlim` spin runs out (25.6 µs against 20.2-20.4 µs)
- Reply 2 µs: `AutoResetEvent` 10.26, `SemaphoreSlim` 2.36, MRES no spin 11.20, MRES default 2.29, MRES 2,047 spins 2.30,
  time-bounded 2.27 µs
- Reply 20 µs: 28.39 / 20.41 / 28.82 / 25.59 / 20.24 / 20.36 µs
- Reply 0 µs: `SemaphoreSlim` (SD 21 % and 25 %) and MRES default (SD 33 %, then 7 %) jitter; the CPU mixes Zen 5 and
  Zen 5c cores. Measured twice; the catalog gives the range of the two runs (0.249 / 0.269 µs and 0.175 / 0.128 µs)

### HandoffSpinBenchmark (first run)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 79.23 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method    | Kind         | ReplyDelayMicroseconds | Mean        | Error     | StdDev    | Median      | Min          | Max         | P90         | Code Size | Allocated |
|---------- |------------- |----------------------- |------------:|----------:|----------:|------------:|-------------:|------------:|------------:|----------:|----------:|
| **RoundTrip** | **KernelEvent**  | **0**                      |  **7,073.8 ns** |  **51.54 ns** |  **77.14 ns** |  **7,058.8 ns** |  **6,893.75 ns** |  **7,194.8 ns** |  **7,163.2 ns** |  **11,096 B** |         **-** |
| **RoundTrip** | **KernelEvent**  | **2**                      | **10,254.9 ns** | **221.61 ns** | **331.70 ns** | **10,229.3 ns** |  **9,646.70 ns** | **10,862.1 ns** | **10,635.7 ns** |  **11,092 B** |         **-** |
| **RoundTrip** | **KernelEvent**  | **20**                     | **28,390.1 ns** | **203.71 ns** | **304.90 ns** | **28,413.9 ns** | **27,683.92 ns** | **28,949.6 ns** | **28,747.0 ns** |  **11,092 B** |         **-** |
| **RoundTrip** | **Semaphore**    | **0**                      |    **249.3 ns** |  **34.71 ns** |  **51.95 ns** |    **235.5 ns** |    **186.97 ns** |    **310.0 ns** |    **304.8 ns** |  **18,531 B** |         **-** |
| **RoundTrip** | **Semaphore**    | **2**                      |  **2,362.3 ns** |  **41.98 ns** |  **61.53 ns** |  **2,401.8 ns** |  **2,239.12 ns** |  **2,424.3 ns** |  **2,415.6 ns** |  **16,236 B** |         **-** |
| **RoundTrip** | **Semaphore**    | **20**                     | **20,409.5 ns** |  **17.73 ns** |  **26.53 ns** | **20,403.1 ns** | **20,366.07 ns** | **20,470.3 ns** | **20,447.9 ns** |  **15,388 B** |         **-** |
| **RoundTrip** | **SlimNoSpin**   | **0**                      |  **6,827.9 ns** | **450.07 ns** | **645.48 ns** |  **6,706.7 ns** |  **4,973.24 ns** |  **7,576.5 ns** |  **7,491.6 ns** |  **22,988 B** |         **-** |
| **RoundTrip** | **SlimNoSpin**   | **2**                      | **11,201.8 ns** | **133.52 ns** | **199.84 ns** | **11,244.9 ns** | **10,771.56 ns** | **11,532.7 ns** | **11,451.5 ns** |  **21,282 B** |         **-** |
| **RoundTrip** | **SlimNoSpin**   | **20**                     | **28,822.6 ns** | **266.71 ns** | **399.20 ns** | **28,968.1 ns** | **28,182.57 ns** | **29,364.3 ns** | **29,282.5 ns** |  **22,264 B** |         **-** |
| **RoundTrip** | **SlimDefault**  | **0**                      |    **174.8 ns** |  **39.38 ns** |  **57.73 ns** |    **188.1 ns** |     **88.33 ns** |    **240.2 ns** |    **227.1 ns** |  **17,846 B** |         **-** |
| **RoundTrip** | **SlimDefault**  | **2**                      |  **2,288.8 ns** |  **21.10 ns** |  **30.26 ns** |  **2,277.3 ns** |  **2,235.27 ns** |  **2,321.5 ns** |  **2,319.2 ns** |  **20,060 B** |         **-** |
| **RoundTrip** | **SlimDefault**  | **20**                     | **25,587.3 ns** | **208.30 ns** | **311.78 ns** | **25,590.1 ns** | **24,968.98 ns** | **26,040.8 ns** | **25,980.1 ns** |  **21,949 B** |         **-** |
| **RoundTrip** | **SlimLongSpin** | **0**                      |    **213.9 ns** |  **10.97 ns** |  **16.42 ns** |    **217.4 ns** |    **169.37 ns** |    **236.4 ns** |    **229.0 ns** |  **13,461 B** |         **-** |
| **RoundTrip** | **SlimLongSpin** | **2**                      |  **2,295.5 ns** |  **14.02 ns** |  **19.65 ns** |  **2,289.5 ns** |  **2,257.87 ns** |  **2,317.7 ns** |  **2,315.1 ns** |  **14,478 B** |         **-** |
| **RoundTrip** | **SlimLongSpin** | **20**                     | **20,241.9 ns** |   **8.78 ns** |  **13.13 ns** | **20,239.0 ns** | **20,224.01 ns** | **20,274.4 ns** | **20,260.9 ns** |  **15,568 B** |         **-** |
| **RoundTrip** | **BurstSpin**    | **0**                      |    **272.2 ns** |  **14.72 ns** |  **21.57 ns** |    **276.0 ns** |    **241.48 ns** |    **301.5 ns** |    **301.2 ns** |   **6,302 B** |         **-** |
| **RoundTrip** | **BurstSpin**    | **2**                      |  **2,274.0 ns** |  **21.15 ns** |  **31.65 ns** |  **2,286.1 ns** |  **2,148.98 ns** |  **2,310.4 ns** |  **2,297.6 ns** |   **6,628 B** |         **-** |
| **RoundTrip** | **BurstSpin**    | **20**                     | **20,356.7 ns** |  **11.23 ns** |  **16.46 ns** | **20,354.3 ns** | **20,333.27 ns** | **20,389.4 ns** | **20,381.6 ns** |   **6,310 B** |         **-** |

### HandoffSpinBenchmark (second run)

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
| Method    | Kind         | ReplyDelayMicroseconds | Mean        | Error     | StdDev      | Median      | Min          | Max         | P90         | Code Size | Allocated |
|---------- |------------- |----------------------- |------------:|----------:|------------:|------------:|-------------:|------------:|------------:|----------:|----------:|
| **RoundTrip** | **KernelEvent**  | **0**                      |  **6,951.0 ns** |  **67.30 ns** |    **98.65 ns** |  **6,964.7 ns** |  **6,720.31 ns** |  **7,089.9 ns** |  **7,042.6 ns** |  **11,096 B** |         **-** |
| **RoundTrip** | **KernelEvent**  | **2**                      |  **9,613.6 ns** | **949.34 ns** | **1,420.93 ns** | **10,337.6 ns** |  **7,207.07 ns** | **11,121.7 ns** | **10,967.8 ns** |  **11,046 B** |         **-** |
| **RoundTrip** | **KernelEvent**  | **20**                     | **25,797.5 ns** | **281.90 ns** |   **413.20 ns** | **25,738.9 ns** | **25,196.02 ns** | **26,697.0 ns** | **26,360.1 ns** |  **11,046 B** |         **-** |
| **RoundTrip** | **Semaphore**    | **0**                      |    **268.7 ns** |  **45.47 ns** |    **68.05 ns** |    **285.3 ns** |    **181.50 ns** |    **338.8 ns** |    **336.4 ns** |  **18,840 B** |         **-** |
| **RoundTrip** | **Semaphore**    | **2**                      |  **2,376.7 ns** |   **5.00 ns** |     **7.17 ns** |  **2,379.1 ns** |  **2,361.44 ns** |  **2,388.6 ns** |  **2,383.6 ns** |  **16,230 B** |         **-** |
| **RoundTrip** | **Semaphore**    | **20**                     | **20,397.8 ns** |  **28.46 ns** |    **42.60 ns** | **20,386.9 ns** | **20,336.79 ns** | **20,513.5 ns** | **20,465.0 ns** |  **17,596 B** |         **-** |
| **RoundTrip** | **SlimNoSpin**   | **0**                      |  **7,549.7 ns** | **180.40 ns** |   **264.43 ns** |  **7,493.1 ns** |  **7,161.15 ns** |  **8,283.9 ns** |  **7,900.6 ns** |  **23,103 B** |         **-** |
| **RoundTrip** | **SlimNoSpin**   | **2**                      | **11,018.9 ns** | **151.51 ns** |   **226.77 ns** | **11,033.2 ns** | **10,464.81 ns** | **11,482.1 ns** | **11,310.6 ns** |  **21,668 B** |         **-** |
| **RoundTrip** | **SlimNoSpin**   | **20**                     | **26,200.9 ns** | **363.58 ns** |   **521.43 ns** | **26,281.1 ns** | **25,005.20 ns** | **27,596.1 ns** | **26,676.5 ns** |  **21,609 B** |         **-** |
| **RoundTrip** | **SlimDefault**  | **0**                      |    **128.2 ns** |   **6.33 ns** |     **8.87 ns** |    **130.4 ns** |    **103.72 ns** |    **139.9 ns** |    **134.5 ns** |  **20,848 B** |         **-** |
| **RoundTrip** | **SlimDefault**  | **2**                      |  **2,312.7 ns** |   **5.60 ns** |     **8.21 ns** |  **2,311.9 ns** |  **2,296.57 ns** |  **2,334.6 ns** |  **2,320.4 ns** |  **20,740 B** |         **-** |
| **RoundTrip** | **SlimDefault**  | **20**                     | **24,963.1 ns** | **116.13 ns** |   **162.80 ns** | **24,926.1 ns** | **24,697.52 ns** | **25,380.2 ns** | **25,166.2 ns** |  **21,927 B** |         **-** |
| **RoundTrip** | **SlimLongSpin** | **0**                      |    **126.9 ns** |  **14.86 ns** |    **21.79 ns** |    **124.3 ns** |     **90.35 ns** |    **173.5 ns** |    **165.4 ns** |  **13,640 B** |         **-** |
| **RoundTrip** | **SlimLongSpin** | **2**                      |  **2,279.5 ns** |  **12.39 ns** |    **18.16 ns** |  **2,269.9 ns** |  **2,261.38 ns** |  **2,330.1 ns** |  **2,305.2 ns** |  **13,643 B** |         **-** |
| **RoundTrip** | **SlimLongSpin** | **20**                     | **20,284.2 ns** |  **10.11 ns** |    **15.14 ns** | **20,283.5 ns** | **20,254.47 ns** | **20,330.6 ns** | **20,304.5 ns** |  **13,917 B** |         **-** |
| **RoundTrip** | **BurstSpin**    | **0**                      |    **305.1 ns** |  **15.28 ns** |    **22.40 ns** |    **300.2 ns** |    **276.64 ns** |    **352.9 ns** |    **338.7 ns** |   **6,583 B** |         **-** |
| **RoundTrip** | **BurstSpin**    | **2**                      |  **2,301.5 ns** |   **6.16 ns** |     **9.03 ns** |  **2,300.9 ns** |  **2,280.35 ns** |  **2,318.0 ns** |  **2,312.1 ns** |   **6,305 B** |         **-** |
| **RoundTrip** | **BurstSpin**    | **20**                     | **20,213.3 ns** |  **11.87 ns** |    **17.40 ns** | **20,211.5 ns** | **20,144.88 ns** | **20,239.4 ns** | **20,230.5 ns** |   **6,311 B** |         **-** |
