# LAB: dispatch on a runtime Type (type chain, type-pattern switch, RuntimeTypeHandle dictionary)

## 2026-12-01, HX 370

- Verdict: there are count steps. Up to 16 types a chain of `type == typeof(Ti)` is as fast as or faster than
  a `Dictionary<RuntimeTypeHandle, int>`; at 64 the dictionary wins by 4.5x for the last type and a miss
- JIT: the chain takes 0.82-1.03 ns at 4 types against 2.71-2.82 ns for the dictionary, 3.17-3.19 ns at 16
  (last / miss) against 2.76-2.85 ns, and 12.56-12.60 ns at 64 against 2.81-3.31 ns
- NativeAOT: the dictionary is slower (4.56-5.07 ns), the chain 2.04-2.06 ns at 4, 3.20-3.32 ns at 16 and
  12.69-12.75 ns at 64, so the steps are the same
- A type-pattern `switch` over non-sealed classes is slower for the last type and a miss under the JIT
  (5.63-5.65 ns against 3.71-3.88 ns at 16, 21.73-21.78 ns against 13.27-13.29 ns at 64): each failed test of a
  non-sealed type calls the cast helper. Under NativeAOT the whole program is known and the two are equal
- `TypeEqualsChain` and `SwitchSealed` compare against the sealed types `DispatchSealed0`-`63`, `SwitchOpen`
  against the non-sealed `DispatchOpen0`-`63`; `HandleDictionary` returns the index stored for `type.TypeHandle`.
  `First` is index 0, `Last` is `Count - 1`, `Miss` is `DispatchOther`
- Run in AotHarness with `--runtimes nativeaot11.0 --job medium`; the `MediumRun-.NET 11.0` rows are the JIT

### TypeDispatchBenchmark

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
| Method           | Job                 | Runtime        | Count | Position | Mean       | Error     | StdDev    | Min        | Max        | P90        | Ratio | RatioSD | Allocated | Alloc Ratio |
|----------------- |-------------------- |--------------- |------ |--------- |-----------:|----------:|----------:|-----------:|-----------:|-----------:|------:|--------:|----------:|------------:|
| **TypeEqualsChain**  | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **First**    |  **0.8677 ns** | **0.0354 ns** | **0.0530 ns** |  **0.8177 ns** |  **0.9814 ns** |  **0.9549 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| SwitchSealed     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | First    |  1.6496 ns | 0.0072 ns | 0.0103 ns |  1.6340 ns |  1.6715 ns |  1.6629 ns |  1.91 |    0.11 |         - |          NA |
| SwitchOpen       | MediumRun-.NET 11.0 | .NET 11.0      | 4     | First    |  1.6578 ns | 0.0060 ns | 0.0084 ns |  1.6425 ns |  1.6783 ns |  1.6672 ns |  1.92 |    0.11 |         - |          NA |
| HandleDictionary | MediumRun-.NET 11.0 | .NET 11.0      | 4     | First    |  2.8113 ns | 0.0127 ns | 0.0173 ns |  2.7847 ns |  2.8444 ns |  2.8320 ns |  3.25 |    0.19 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| TypeEqualsChain  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | First    |  1.8662 ns | 0.0108 ns | 0.0148 ns |  1.8438 ns |  1.8993 ns |  1.8857 ns |  1.00 |    0.00 |         - |          NA |
| SwitchSealed     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | First    |  2.0747 ns | 0.0312 ns | 0.0466 ns |  2.0293 ns |  2.2103 ns |  2.1528 ns |  1.11 |    0.03 |         - |          NA |
| SwitchOpen       | NativeAOT 11.0      | NativeAOT 11.0 | 4     | First    |  2.0765 ns | 0.0178 ns | 0.0267 ns |  2.0356 ns |  2.1540 ns |  2.1074 ns |  1.11 |    0.02 |         - |          NA |
| HandleDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | First    |  4.8289 ns | 0.0379 ns | 0.0531 ns |  4.7404 ns |  4.9835 ns |  4.8759 ns |  2.59 |    0.03 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| **TypeEqualsChain**  | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **Last**     |  **1.0325 ns** | **0.0093 ns** | **0.0127 ns** |  **1.0087 ns** |  **1.0505 ns** |  **1.0474 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| SwitchSealed     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | Last     |  2.0864 ns | 0.0286 ns | 0.0391 ns |  2.0298 ns |  2.1786 ns |  2.1315 ns |  2.02 |    0.04 |         - |          NA |
| SwitchOpen       | MediumRun-.NET 11.0 | .NET 11.0      | 4     | Last     |  2.2720 ns | 0.0179 ns | 0.0256 ns |  2.2250 ns |  2.3250 ns |  2.3028 ns |  2.20 |    0.04 |         - |          NA |
| HandleDictionary | MediumRun-.NET 11.0 | .NET 11.0      | 4     | Last     |  2.8179 ns | 0.0211 ns | 0.0296 ns |  2.7581 ns |  2.8871 ns |  2.8577 ns |  2.73 |    0.04 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| TypeEqualsChain  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Last     |  2.0553 ns | 0.0123 ns | 0.0176 ns |  2.0246 ns |  2.1005 ns |  2.0781 ns |  1.00 |    0.00 |         - |          NA |
| SwitchSealed     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Last     |  2.1230 ns | 0.0230 ns | 0.0315 ns |  2.0626 ns |  2.1926 ns |  2.1649 ns |  1.03 |    0.02 |         - |          NA |
| SwitchOpen       | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Last     |  2.1431 ns | 0.0274 ns | 0.0394 ns |  2.0708 ns |  2.2244 ns |  2.1953 ns |  1.04 |    0.02 |         - |          NA |
| HandleDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Last     |  5.0127 ns | 0.0330 ns | 0.0494 ns |  4.9293 ns |  5.1096 ns |  5.0774 ns |  2.44 |    0.03 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| **TypeEqualsChain**  | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **Miss**     |  **1.0329 ns** | **0.0104 ns** | **0.0153 ns** |  **1.0134 ns** |  **1.0759 ns** |  **1.0522 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| SwitchSealed     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | Miss     |  2.2591 ns | 0.0180 ns | 0.0258 ns |  2.2203 ns |  2.3267 ns |  2.2875 ns |  2.19 |    0.04 |         - |          NA |
| SwitchOpen       | MediumRun-.NET 11.0 | .NET 11.0      | 4     | Miss     |  2.2564 ns | 0.0162 ns | 0.0242 ns |  2.2285 ns |  2.3045 ns |  2.2921 ns |  2.18 |    0.04 |         - |          NA |
| HandleDictionary | MediumRun-.NET 11.0 | .NET 11.0      | 4     | Miss     |  2.7085 ns | 0.0157 ns | 0.0225 ns |  2.6687 ns |  2.7476 ns |  2.7373 ns |  2.62 |    0.04 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| TypeEqualsChain  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Miss     |  2.0410 ns | 0.0129 ns | 0.0185 ns |  2.0147 ns |  2.0967 ns |  2.0600 ns |  1.00 |    0.00 |         - |          NA |
| SwitchSealed     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Miss     |  2.2600 ns | 0.0186 ns | 0.0266 ns |  2.2278 ns |  2.3222 ns |  2.2958 ns |  1.11 |    0.02 |         - |          NA |
| SwitchOpen       | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Miss     |  2.3797 ns | 0.0739 ns | 0.1083 ns |  2.2610 ns |  2.6483 ns |  2.5455 ns |  1.17 |    0.05 |         - |          NA |
| HandleDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Miss     |  5.0718 ns | 0.1757 ns | 0.2576 ns |  4.7991 ns |  5.9199 ns |  5.3654 ns |  2.49 |    0.13 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| **TypeEqualsChain**  | **MediumRun-.NET 11.0** | **.NET 11.0**      | **16**    | **First**    |  **0.8242 ns** | **0.0038 ns** | **0.0054 ns** |  **0.8153 ns** |  **0.8352 ns** |  **0.8328 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| SwitchSealed     | MediumRun-.NET 11.0 | .NET 11.0      | 16    | First    |  1.6311 ns | 0.0044 ns | 0.0064 ns |  1.6167 ns |  1.6436 ns |  1.6370 ns |  1.98 |    0.01 |         - |          NA |
| SwitchOpen       | MediumRun-.NET 11.0 | .NET 11.0      | 16    | First    |  1.6390 ns | 0.0065 ns | 0.0095 ns |  1.6181 ns |  1.6550 ns |  1.6496 ns |  1.99 |    0.02 |         - |          NA |
| HandleDictionary | MediumRun-.NET 11.0 | .NET 11.0      | 16    | First    |  2.7933 ns | 0.0143 ns | 0.0205 ns |  2.7544 ns |  2.8450 ns |  2.8190 ns |  3.39 |    0.03 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| TypeEqualsChain  | NativeAOT 11.0      | NativeAOT 11.0 | 16    | First    |  2.0449 ns | 0.0097 ns | 0.0143 ns |  2.0253 ns |  2.0753 ns |  2.0682 ns |  1.00 |    0.00 |         - |          NA |
| SwitchSealed     | NativeAOT 11.0      | NativeAOT 11.0 | 16    | First    |  2.2474 ns | 0.0129 ns | 0.0189 ns |  2.2270 ns |  2.3005 ns |  2.2732 ns |  1.10 |    0.01 |         - |          NA |
| SwitchOpen       | NativeAOT 11.0      | NativeAOT 11.0 | 16    | First    |  2.2435 ns | 0.0081 ns | 0.0119 ns |  2.2214 ns |  2.2687 ns |  2.2572 ns |  1.10 |    0.01 |         - |          NA |
| HandleDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 16    | First    |  4.8044 ns | 0.0483 ns | 0.0723 ns |  4.7106 ns |  5.0128 ns |  4.9163 ns |  2.35 |    0.04 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| **TypeEqualsChain**  | **MediumRun-.NET 11.0** | **.NET 11.0**      | **16**    | **Last**     |  **3.1665 ns** | **0.0072 ns** | **0.0106 ns** |  **3.1515 ns** |  **3.1883 ns** |  **3.1836 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| SwitchSealed     | MediumRun-.NET 11.0 | .NET 11.0      | 16    | Last     |  3.8839 ns | 0.0605 ns | 0.0887 ns |  3.7583 ns |  4.0840 ns |  3.9957 ns |  1.23 |    0.03 |         - |          NA |
| SwitchOpen       | MediumRun-.NET 11.0 | .NET 11.0      | 16    | Last     |  5.6344 ns | 0.0137 ns | 0.0201 ns |  5.5962 ns |  5.6729 ns |  5.6600 ns |  1.78 |    0.01 |         - |          NA |
| HandleDictionary | MediumRun-.NET 11.0 | .NET 11.0      | 16    | Last     |  2.8484 ns | 0.0440 ns | 0.0659 ns |  2.7494 ns |  2.9578 ns |  2.9225 ns |  0.90 |    0.02 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| TypeEqualsChain  | NativeAOT 11.0      | NativeAOT 11.0 | 16    | Last     |  3.1986 ns | 0.0666 ns | 0.0976 ns |  3.0762 ns |  3.3156 ns |  3.3043 ns |  1.00 |    0.00 |         - |          NA |
| SwitchSealed     | NativeAOT 11.0      | NativeAOT 11.0 | 16    | Last     |  4.1050 ns | 0.0240 ns | 0.0359 ns |  4.0432 ns |  4.1790 ns |  4.1519 ns |  1.28 |    0.04 |         - |          NA |
| SwitchOpen       | NativeAOT 11.0      | NativeAOT 11.0 | 16    | Last     |  3.9639 ns | 0.0337 ns | 0.0483 ns |  3.8859 ns |  4.0853 ns |  4.0196 ns |  1.24 |    0.04 |         - |          NA |
| HandleDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 16    | Last     |  4.5625 ns | 0.0288 ns | 0.0431 ns |  4.5062 ns |  4.6760 ns |  4.6171 ns |  1.43 |    0.04 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| **TypeEqualsChain**  | **MediumRun-.NET 11.0** | **.NET 11.0**      | **16**    | **Miss**     |  **3.1871 ns** | **0.0200 ns** | **0.0280 ns** |  **3.1470 ns** |  **3.2449 ns** |  **3.2176 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| SwitchSealed     | MediumRun-.NET 11.0 | .NET 11.0      | 16    | Miss     |  3.7128 ns | 0.0828 ns | 0.1188 ns |  3.5396 ns |  3.8998 ns |  3.8802 ns |  1.17 |    0.04 |         - |          NA |
| SwitchOpen       | MediumRun-.NET 11.0 | .NET 11.0      | 16    | Miss     |  5.6495 ns | 0.0235 ns | 0.0352 ns |  5.5923 ns |  5.7185 ns |  5.6993 ns |  1.77 |    0.02 |         - |          NA |
| HandleDictionary | MediumRun-.NET 11.0 | .NET 11.0      | 16    | Miss     |  2.7636 ns | 0.0429 ns | 0.0615 ns |  2.6934 ns |  2.9184 ns |  2.8644 ns |  0.87 |    0.02 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| TypeEqualsChain  | NativeAOT 11.0      | NativeAOT 11.0 | 16    | Miss     |  3.3151 ns | 0.0176 ns | 0.0263 ns |  3.2795 ns |  3.3799 ns |  3.3510 ns |  1.00 |    0.00 |         - |          NA |
| SwitchSealed     | NativeAOT 11.0      | NativeAOT 11.0 | 16    | Miss     |  3.5711 ns | 0.0257 ns | 0.0385 ns |  3.4950 ns |  3.6506 ns |  3.6154 ns |  1.08 |    0.01 |         - |          NA |
| SwitchOpen       | NativeAOT 11.0      | NativeAOT 11.0 | 16    | Miss     |  3.5468 ns | 0.0290 ns | 0.0397 ns |  3.4897 ns |  3.6516 ns |  3.5869 ns |  1.07 |    0.01 |         - |          NA |
| HandleDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 16    | Miss     |  4.8183 ns | 0.0376 ns | 0.0514 ns |  4.7521 ns |  4.9594 ns |  4.8812 ns |  1.45 |    0.02 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| **TypeEqualsChain**  | **MediumRun-.NET 11.0** | **.NET 11.0**      | **64**    | **First**    |  **1.6353 ns** | **0.0062 ns** | **0.0088 ns** |  **1.6199 ns** |  **1.6487 ns** |  **1.6475 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| SwitchSealed     | MediumRun-.NET 11.0 | .NET 11.0      | 64    | First    |  1.6481 ns | 0.0129 ns | 0.0186 ns |  1.6177 ns |  1.6985 ns |  1.6733 ns |  1.01 |    0.01 |         - |          NA |
| SwitchOpen       | MediumRun-.NET 11.0 | .NET 11.0      | 64    | First    |  1.6562 ns | 0.0078 ns | 0.0117 ns |  1.6362 ns |  1.6771 ns |  1.6708 ns |  1.01 |    0.01 |         - |          NA |
| HandleDictionary | MediumRun-.NET 11.0 | .NET 11.0      | 64    | First    |  2.7904 ns | 0.0113 ns | 0.0163 ns |  2.7538 ns |  2.8217 ns |  2.8073 ns |  1.71 |    0.01 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| TypeEqualsChain  | NativeAOT 11.0      | NativeAOT 11.0 | 64    | First    |  1.8714 ns | 0.0070 ns | 0.0103 ns |  1.8534 ns |  1.8965 ns |  1.8829 ns |  1.00 |    0.00 |         - |          NA |
| SwitchSealed     | NativeAOT 11.0      | NativeAOT 11.0 | 64    | First    |  2.0655 ns | 0.0095 ns | 0.0136 ns |  2.0393 ns |  2.0904 ns |  2.0812 ns |  1.10 |    0.01 |         - |          NA |
| SwitchOpen       | NativeAOT 11.0      | NativeAOT 11.0 | 64    | First    |  2.0744 ns | 0.0149 ns | 0.0223 ns |  2.0414 ns |  2.1248 ns |  2.1073 ns |  1.11 |    0.01 |         - |          NA |
| HandleDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 64    | First    |  4.7870 ns | 0.0331 ns | 0.0496 ns |  4.7202 ns |  4.9394 ns |  4.8441 ns |  2.56 |    0.03 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| **TypeEqualsChain**  | **MediumRun-.NET 11.0** | **.NET 11.0**      | **64**    | **Last**     | **12.5982 ns** | **0.0462 ns** | **0.0663 ns** | **12.4730 ns** | **12.7338 ns** | **12.7001 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| SwitchSealed     | MediumRun-.NET 11.0 | .NET 11.0      | 64    | Last     | 13.2656 ns | 0.0620 ns | 0.0890 ns | 13.0392 ns | 13.3852 ns | 13.3786 ns |  1.05 |    0.01 |         - |          NA |
| SwitchOpen       | MediumRun-.NET 11.0 | .NET 11.0      | 64    | Last     | 21.7801 ns | 0.0382 ns | 0.0522 ns | 21.6637 ns | 21.8905 ns | 21.8340 ns |  1.73 |    0.01 |         - |          NA |
| HandleDictionary | MediumRun-.NET 11.0 | .NET 11.0      | 64    | Last     |  2.8082 ns | 0.0258 ns | 0.0378 ns |  2.7575 ns |  2.9282 ns |  2.8470 ns |  0.22 |    0.00 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| TypeEqualsChain  | NativeAOT 11.0      | NativeAOT 11.0 | 64    | Last     | 12.6942 ns | 0.0250 ns | 0.0367 ns | 12.6105 ns | 12.7844 ns | 12.7254 ns |  1.00 |    0.00 |         - |          NA |
| SwitchSealed     | NativeAOT 11.0      | NativeAOT 11.0 | 64    | Last     | 13.9042 ns | 0.0586 ns | 0.0821 ns | 13.7795 ns | 14.1505 ns | 14.0178 ns |  1.10 |    0.01 |         - |          NA |
| SwitchOpen       | NativeAOT 11.0      | NativeAOT 11.0 | 64    | Last     | 13.9220 ns | 0.0540 ns | 0.0791 ns | 13.7826 ns | 14.1050 ns | 14.0218 ns |  1.10 |    0.01 |         - |          NA |
| HandleDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 64    | Last     |  4.5960 ns | 0.0220 ns | 0.0329 ns |  4.5280 ns |  4.6560 ns |  4.6407 ns |  0.36 |    0.00 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| **TypeEqualsChain**  | **MediumRun-.NET 11.0** | **.NET 11.0**      | **64**    | **Miss**     | **12.5582 ns** | **0.0385 ns** | **0.0552 ns** | **12.4697 ns** | **12.6886 ns** | **12.6225 ns** |  **1.00** |    **0.00** |         **-** |          **NA** |
| SwitchSealed     | MediumRun-.NET 11.0 | .NET 11.0      | 64    | Miss     | 13.2872 ns | 0.0718 ns | 0.1074 ns | 13.1451 ns | 13.5895 ns | 13.3984 ns |  1.06 |    0.01 |         - |          NA |
| SwitchOpen       | MediumRun-.NET 11.0 | .NET 11.0      | 64    | Miss     | 21.7305 ns | 0.0480 ns | 0.0688 ns | 21.6234 ns | 21.8806 ns | 21.8105 ns |  1.73 |    0.01 |         - |          NA |
| HandleDictionary | MediumRun-.NET 11.0 | .NET 11.0      | 64    | Miss     |  3.3121 ns | 0.3371 ns | 0.4614 ns |  2.8391 ns |  3.8869 ns |  3.8351 ns |  0.26 |    0.04 |         - |          NA |
|                  |                     |                |       |          |            |           |           |            |            |            |       |         |           |             |
| TypeEqualsChain  | NativeAOT 11.0      | NativeAOT 11.0 | 64    | Miss     | 12.7503 ns | 0.0315 ns | 0.0461 ns | 12.6755 ns | 12.8399 ns | 12.8150 ns |  1.00 |    0.00 |         - |          NA |
| SwitchSealed     | NativeAOT 11.0      | NativeAOT 11.0 | 64    | Miss     | 13.8207 ns | 0.0653 ns | 0.0978 ns | 13.6770 ns | 14.0296 ns | 13.9570 ns |  1.08 |    0.01 |         - |          NA |
| SwitchOpen       | NativeAOT 11.0      | NativeAOT 11.0 | 64    | Miss     | 13.8119 ns | 0.0523 ns | 0.0750 ns | 13.6512 ns | 13.9042 ns | 13.8923 ns |  1.08 |    0.01 |         - |          NA |
| HandleDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 64    | Miss     |  4.8258 ns | 0.0263 ns | 0.0369 ns |  4.7548 ns |  4.9138 ns |  4.8614 ns |  0.38 |    0.00 |         - |          NA |
