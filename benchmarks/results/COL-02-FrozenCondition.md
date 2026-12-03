# COL-02: FrozenDictionary adoption conditions (string keys)

## Key type, value layout and count (2026-12-03, HX 370)

- Verdict: the value layout picks the implementation. With ints from 0 in sequence or an enum (based on `int`,
  values from 0) `FrozenDictionary` takes 0.32-0.36x of `Dictionary` at 4, 8, 32 and 256 entries on net10 and
  net11 (about 480 against 1,380-1,490 ns for 1,024 lookups), 0.49-0.58x under NativeAOT. With the sparse ints
  of `FrozenIntKeyBenchmark` (`(i * 7919) + 13`) it is 0.94-0.99x at 4, 1.28-1.32x at 8 and 1.02-1.06x at 32 and
  256 (NativeAOT 0.93 / 1.25 / 0.82 / 0.83x). Not a small-set effect: sparse keys at 4 and 8 do not win
- Composite keys: `(Type, Type?)` (20 BCL types, `(type, null)` first, then pairs of two types) is faster at
  every count: hit 0.36-0.40x at 4 and 0.76-0.85x at 16 and 64, miss 0.68-0.70x at 4 and 0.80-0.90x at 16 and
  64. `(int, int)` is faster only at 4 (hit 0.35-0.39x, miss 0.51-0.74x) and 0.89-1.02x from 16
- NativeAOT reverses the 4-entry `(Type, Type?)` case: hit 1.00x, miss 1.71x (31.6 against 18.5 us). From 16
  entries it is 0.77-0.87x. The `Dictionary` with `(Type, Type?)` keys is itself about 4x slower under NativeAOT
  (18.5-33.0 us against 4.6-7.4 us under the JIT)
- Build: `ToFrozenDictionary` costs 1.9-5.4x of `new Dictionary` for int and enum keys and 1.9-7.6x for
  composite keys
- Lookup order: 1,024 probes picked by a linear congruential generator seeded with 42 (misses from 64 keys
  outside the table); `FrozenIntKeyBenchmark` above looks up each key once in insertion order. Both tables are
  called through their concrete types; values are `int`; allocation is 0 B everywhere
- Summary columns: N10 / N11 = main project (.NET 10 / MediumRun .NET 11), J11 / AOT = AotHarness (JIT /
  NativeAOT); D and F are the means of `LookupDictionary` and `LookupFrozen` in ns, b is BuildFrozen / BuildDictionary

### Summary

```
===== FrozenKeyTypeBenchmark
 Enum     4 | N10 D  1450.5 F   478.2 0.33x b  3.0x | N11 D  1460.3 F   484.2 0.33x b  2.1x | J11 D  1493.3 F   481.6 0.32x b  2.1x | AOT D  2539.9 F  1282.3 0.50x b  2.7x
 Enum     8 | N10 D  1451.3 F   481.2 0.33x b  3.5x | N11 D  1437.8 F   482.7 0.34x b  2.3x | J11 D  1449.3 F   482.6 0.33x b  2.2x | AOT D  2548.7 F  1481.2 0.58x b  2.8x
 Enum    32 | N10 D  1462.7 F   483.9 0.33x b  3.2x | N11 D  1426.6 F   483.5 0.34x b  2.3x | J11 D  1407.8 F   483.1 0.34x b  2.3x | AOT D  2605.7 F  1288.0 0.49x b  2.8x
 Enum   256 | N10 D  1440.3 F   518.7 0.36x b  3.5x | N11 D  1427.0 F   481.3 0.34x b  2.4x | J11 D  1454.9 F   482.4 0.33x b  2.5x | AOT D  2553.9 F  1479.8 0.58x b  2.8x
IntSequential     4 | N10 D  1455.2 F   482.4 0.33x b  2.9x | N11 D  1389.7 F   479.3 0.34x b  2.2x | J11 D  1418.4 F   481.4 0.34x b  2.2x | AOT D  2587.3 F  1477.0 0.57x b  2.7x
IntSequential     8 | N10 D  1453.7 F   483.1 0.33x b  3.5x | N11 D  1381.7 F   483.1 0.35x b  2.2x | J11 D  1455.9 F   484.6 0.33x b  2.2x | AOT D  2558.1 F  1477.0 0.58x b  2.7x
IntSequential    32 | N10 D  1451.5 F   484.2 0.33x b  3.4x | N11 D  1419.3 F   485.4 0.34x b  1.9x | J11 D  1385.2 F   484.4 0.35x b  1.9x | AOT D  2583.5 F  1481.5 0.57x b  2.8x
IntSequential   256 | N10 D  1444.5 F   482.9 0.33x b  3.7x | N11 D  1430.8 F   486.9 0.34x b  2.1x | J11 D  1382.6 F   483.0 0.35x b  2.1x | AOT D  2567.0 F  1478.4 0.58x b  2.8x
IntSparse     4 | N10 D  1459.5 F  1370.4 0.94x b  3.4x | N11 D  1395.1 F  1352.5 0.97x b  2.6x | J11 D  1419.5 F  1405.6 0.99x b  2.6x | AOT D  2541.9 F  2371.8 0.93x b  3.8x
IntSparse     8 | N10 D  1446.0 F  1858.3 1.29x b  3.8x | N11 D  1384.0 F  1832.4 1.32x b  2.5x | J11 D  1447.2 F  1846.4 1.28x b  2.6x | AOT D  3031.6 F  3784.4 1.25x b  3.5x
IntSparse    32 | N10 D  1447.2 F  1525.3 1.05x b  5.1x | N11 D  1475.7 F  1510.8 1.02x b  3.3x | J11 D  1435.5 F  1504.2 1.05x b  3.3x | AOT D  2581.6 F  2110.5 0.82x b  3.7x
IntSparse   256 | N10 D  1461.7 F  1530.1 1.05x b  5.4x | N11 D  1431.1 F  1510.7 1.06x b  3.5x | J11 D  1422.2 F  1502.4 1.06x b  3.4x | AOT D  2554.6 F  2114.3 0.83x b  3.7x
===== FrozenCompositeKeyBenchmark
IntPair     4 False | N10 D  2763.3 F  2043.3 0.74x b  2.5x | N11 D  2800.4 F  1471.9 0.53x b  1.9x | J11 D  2873.9 F  1469.0 0.51x b  1.9x | AOT D  6963.8 F  2127.8 0.31x b  2.7x
IntPair     4  True | N10 D  3340.0 F  1306.4 0.39x b  2.6x | N11 D  3346.9 F  1209.9 0.36x b  1.9x | J11 D  3402.0 F  1203.4 0.35x b  1.9x | AOT D  5876.8 F  2008.7 0.34x b  2.5x
IntPair    16 False | N10 D  3138.1 F  2784.9 0.89x b  5.9x | N11 D  3084.9 F  2861.1 0.93x b  4.8x | J11 D  3043.8 F  2888.2 0.95x b  6.0x | AOT D  5285.0 F  4417.3 0.84x b  4.9x
IntPair    16  True | N10 D  3521.5 F  3472.0 0.99x b  6.6x | N11 D  3423.0 F  3465.0 1.01x b  6.3x | J11 D  3407.3 F  3461.3 1.02x b  6.6x | AOT D  5474.9 F  5097.3 0.93x b  5.0x
IntPair    64 False | N10 D  3032.0 F  2866.4 0.95x b  6.2x | N11 D  3057.8 F  2891.8 0.95x b  5.9x | J11 D  3089.4 F  2834.7 0.92x b  6.6x | AOT D  4896.6 F  4415.8 0.90x b  5.4x
IntPair    64  True | N10 D  3484.6 F  3511.3 1.01x b  7.6x | N11 D  3474.8 F  3512.3 1.01x b  6.8x | J11 D  3432.6 F  3480.5 1.01x b  6.2x | AOT D  5490.7 F  5350.0 0.97x b  5.5x
TypePair     4 False | N10 D  4672.7 F  3275.6 0.70x b  2.6x | N11 D  4577.7 F  3224.8 0.70x b  2.0x | J11 D  4769.9 F  3230.2 0.68x b  2.0x | AOT D 18477.5 F 31591.1 1.71x b  2.7x
TypePair     4  True | N10 D  6047.6 F  2435.7 0.40x b  2.6x | N11 D  6723.5 F  2467.3 0.37x b  2.1x | J11 D  6980.6 F  2546.3 0.36x b  2.0x | AOT D 28052.5 F 28064.2 1.00x b  2.3x
TypePair    16 False | N10 D  5207.5 F  4535.6 0.87x b  4.6x | N11 D  5063.6 F  4540.7 0.90x b  5.4x | J11 D  5172.4 F  4457.4 0.86x b  4.3x | AOT D 19373.4 F 16526.0 0.85x b  4.1x
TypePair    16  True | N10 D  6685.5 F  5570.4 0.83x b  5.4x | N11 D  7396.7 F  5624.5 0.76x b  4.8x | J11 D  6574.7 F  5561.4 0.85x b  5.7x | AOT D 32517.0 F 25049.3 0.77x b  3.7x
TypePair    64 False | N10 D  5536.3 F  4446.9 0.80x b  5.5x | N11 D  5128.1 F  4437.9 0.87x b  4.4x | J11 D  4954.2 F  4332.6 0.87x b  4.8x | AOT D 20086.6 F 16134.3 0.80x b  3.7x
TypePair    64  True | N10 D  7139.4 F  6005.7 0.84x b  6.0x | N11 D  7180.3 F  5910.4 0.82x b  4.6x | J11 D  7257.0 F  5987.9 0.83x b  5.1x | AOT D 32951.1 F 28648.0 0.87x b  4.0x
```

### FrozenKeyTypeBenchmark, .NET 10 and .NET 11

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 78.87 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method           | Job                 | Runtime   | Count | Key           | Mean        | Error     | StdDev    | Median      | Min         | Max         | P90         | Ratio | RatioSD | Gen0   | Code Size | Gen1   | Allocated | Alloc Ratio |
|----------------- |-------------------- |---------- |------ |-------------- |------------:|----------:|----------:|------------:|------------:|------------:|------------:|------:|--------:|-------:|----------:|-------:|----------:|------------:|
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **4**     | **IntSequential** | **1,455.21 ns** | **19.785 ns** | **29.001 ns** | **1,440.56 ns** | **1,425.56 ns** | **1,522.88 ns** | **1,496.98 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 4     | IntSequential |   482.39 ns |  2.949 ns |  4.414 ns |   481.34 ns |   477.40 ns |   496.95 ns |   486.61 ns |  0.33 |    0.01 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 4     | IntSequential |    19.50 ns |  0.158 ns |  0.227 ns |    19.51 ns |    19.15 ns |    19.91 ns |    19.79 ns |  0.01 |    0.00 | 0.0325 |   2,404 B |      - |     272 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 4     | IntSequential |    57.07 ns |  1.305 ns |  1.830 ns |    58.06 ns |    54.56 ns |    59.56 ns |    59.20 ns |  0.04 |    0.00 | 0.0641 |   5,546 B | 0.0001 |     536 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 4     | IntSequential | 1,389.73 ns |  6.370 ns |  8.719 ns | 1,388.61 ns | 1,376.14 ns | 1,410.65 ns | 1,399.83 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 4     | IntSequential |   479.29 ns |  1.972 ns |  2.764 ns |   479.15 ns |   473.44 ns |   485.12 ns |   483.27 ns |  0.34 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 4     | IntSequential |    18.77 ns |  0.087 ns |  0.130 ns |    18.75 ns |    18.54 ns |    19.03 ns |    18.94 ns |  0.01 |    0.00 | 0.0325 |   1,878 B |      - |     272 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 4     | IntSequential |    40.39 ns |  0.203 ns |  0.304 ns |    40.33 ns |    39.64 ns |    40.94 ns |    40.77 ns |  0.03 |    0.00 | 0.0507 |   3,886 B |      - |     424 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **4**     | **IntSparse**     | **1,459.45 ns** |  **7.407 ns** | **10.858 ns** | **1,456.75 ns** | **1,446.81 ns** | **1,489.86 ns** | **1,477.33 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 4     | IntSparse     | 1,370.37 ns |  7.706 ns | 11.295 ns | 1,372.33 ns | 1,340.82 ns | 1,391.19 ns | 1,381.23 ns |  0.94 |    0.01 |      - |     276 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 4     | IntSparse     |    19.70 ns |  0.107 ns |  0.156 ns |    19.71 ns |    19.42 ns |    19.99 ns |    19.87 ns |  0.01 |    0.00 | 0.0325 |   2,404 B |      - |     272 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 4     | IntSparse     |    66.41 ns |  0.295 ns |  0.441 ns |    66.43 ns |    65.26 ns |    67.23 ns |    66.93 ns |  0.05 |    0.00 | 0.0707 |   7,866 B |      - |     592 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 4     | IntSparse     | 1,395.09 ns | 14.369 ns | 20.608 ns | 1,387.97 ns | 1,370.35 ns | 1,453.68 ns | 1,425.96 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 4     | IntSparse     | 1,352.51 ns | 37.502 ns | 53.785 ns | 1,316.85 ns | 1,294.29 ns | 1,418.34 ns | 1,412.59 ns |  0.97 |    0.04 |      - |     266 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 4     | IntSparse     |    19.17 ns |  0.116 ns |  0.170 ns |    19.20 ns |    18.78 ns |    19.49 ns |    19.36 ns |  0.01 |    0.00 | 0.0325 |   2,379 B | 0.0000 |     272 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 4     | IntSparse     |    49.19 ns |  0.207 ns |  0.303 ns |    49.22 ns |    48.42 ns |    49.84 ns |    49.54 ns |  0.04 |    0.00 | 0.0573 |   6,405 B |      - |     480 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **4**     | **Enum**          | **1,450.54 ns** |  **8.028 ns** | **11.514 ns** | **1,451.39 ns** | **1,430.04 ns** | **1,471.82 ns** | **1,466.91 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 4     | Enum          |   478.19 ns |  1.649 ns |  2.417 ns |   478.12 ns |   473.73 ns |   482.82 ns |   481.75 ns |  0.33 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 4     | Enum          |    18.88 ns |  0.106 ns |  0.158 ns |    18.85 ns |    18.59 ns |    19.14 ns |    19.11 ns |  0.01 |    0.00 | 0.0325 |   3,128 B |      - |     272 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 4     | Enum          |    57.17 ns |  2.232 ns |  3.129 ns |    59.68 ns |    53.64 ns |    60.55 ns |    60.28 ns |  0.04 |    0.00 | 0.0641 |   5,597 B | 0.0001 |     536 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 4     | Enum          | 1,460.34 ns |  4.359 ns |  6.524 ns | 1,461.65 ns | 1,449.93 ns | 1,471.48 ns | 1,467.97 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 4     | Enum          |   484.23 ns |  1.631 ns |  2.339 ns |   484.02 ns |   480.67 ns |   490.53 ns |   486.96 ns |  0.33 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 4     | Enum          |    19.29 ns |  0.234 ns |  0.336 ns |    19.38 ns |    18.70 ns |    19.81 ns |    19.65 ns |  0.01 |    0.00 | 0.0325 |   1,229 B | 0.0000 |     272 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 4     | Enum          |    40.37 ns |  0.227 ns |  0.319 ns |    40.37 ns |    39.92 ns |    41.10 ns |    40.81 ns |  0.03 |    0.00 | 0.0507 |   3,764 B |      - |     424 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **8**     | **IntSequential** | **1,453.68 ns** |  **4.010 ns** |  **5.878 ns** | **1,452.60 ns** | **1,446.13 ns** | **1,470.00 ns** | **1,459.68 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 8     | IntSequential |   483.07 ns |  1.984 ns |  2.908 ns |   482.76 ns |   477.05 ns |   489.98 ns |   486.58 ns |  0.33 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 8     | IntSequential |    27.75 ns |  0.142 ns |  0.207 ns |    27.71 ns |    27.42 ns |    28.33 ns |    27.97 ns |  0.02 |    0.00 | 0.0421 |   2,404 B |      - |     352 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 8     | IntSequential |    95.85 ns |  0.854 ns |  1.225 ns |    95.93 ns |    93.64 ns |    99.25 ns |    97.05 ns |  0.07 |    0.00 | 0.1147 |   5,581 B | 0.0002 |     960 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 8     | IntSequential | 1,381.73 ns |  3.632 ns |  5.092 ns | 1,381.31 ns | 1,371.21 ns | 1,393.90 ns | 1,388.60 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 8     | IntSequential |   483.15 ns |  1.940 ns |  2.904 ns |   483.17 ns |   478.62 ns |   489.14 ns |   486.90 ns |  0.35 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 8     | IntSequential |    27.36 ns |  0.271 ns |  0.389 ns |    27.25 ns |    26.96 ns |    28.62 ns |    27.84 ns |  0.02 |    0.00 | 0.0421 |   2,382 B |      - |     352 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 8     | IntSequential |    60.31 ns |  0.380 ns |  0.568 ns |    60.31 ns |    59.33 ns |    61.36 ns |    61.04 ns |  0.04 |    0.00 | 0.0641 |   3,889 B | 0.0001 |     536 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **8**     | **IntSparse**     | **1,445.95 ns** |  **5.743 ns** |  **8.237 ns** | **1,443.51 ns** | **1,436.80 ns** | **1,468.23 ns** | **1,458.57 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 8     | IntSparse     | 1,858.35 ns | 13.339 ns | 17.807 ns | 1,859.74 ns | 1,826.77 ns | 1,882.13 ns | 1,878.99 ns |  1.29 |    0.01 |      - |     276 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 8     | IntSparse     |    27.88 ns |  0.141 ns |  0.206 ns |    27.86 ns |    27.58 ns |    28.29 ns |    28.18 ns |  0.02 |    0.00 | 0.0421 |   2,404 B | 0.0000 |     352 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 8     | IntSparse     |   105.07 ns |  0.534 ns |  0.765 ns |   105.08 ns |   103.36 ns |   106.29 ns |   105.97 ns |  0.07 |    0.00 | 0.1214 |   7,897 B | 0.0002 |    1016 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 8     | IntSparse     | 1,383.95 ns |  5.633 ns |  8.078 ns | 1,381.81 ns | 1,371.32 ns | 1,406.39 ns | 1,395.07 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 8     | IntSparse     | 1,832.44 ns |  8.456 ns | 12.657 ns | 1,834.50 ns | 1,809.76 ns | 1,858.93 ns | 1,848.03 ns |  1.32 |    0.01 |      - |     266 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 8     | IntSparse     |    27.32 ns |  0.236 ns |  0.346 ns |    27.29 ns |    26.70 ns |    28.07 ns |    27.74 ns |  0.02 |    0.00 | 0.0421 |   2,382 B |      - |     352 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 8     | IntSparse     |    67.70 ns |  0.309 ns |  0.454 ns |    67.67 ns |    66.61 ns |    68.61 ns |    68.18 ns |  0.05 |    0.00 | 0.0707 |   6,408 B |      - |     592 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **8**     | **Enum**          | **1,451.29 ns** |  **7.111 ns** |  **9.969 ns** | **1,451.65 ns** | **1,434.37 ns** | **1,469.95 ns** | **1,463.32 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 8     | Enum          |   481.18 ns |  1.717 ns |  2.516 ns |   480.79 ns |   477.27 ns |   487.16 ns |   484.72 ns |  0.33 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 8     | Enum          |    27.22 ns |  0.251 ns |  0.367 ns |    27.17 ns |    26.61 ns |    27.79 ns |    27.68 ns |  0.02 |    0.00 | 0.0421 |   3,128 B | 0.0000 |     352 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 8     | Enum          |    94.35 ns |  0.991 ns |  1.483 ns |    94.06 ns |    92.83 ns |    98.21 ns |    96.28 ns |  0.07 |    0.00 | 0.1147 |   5,634 B | 0.0002 |     960 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 8     | Enum          | 1,437.83 ns | 12.285 ns | 16.816 ns | 1,435.73 ns | 1,414.42 ns | 1,461.40 ns | 1,458.29 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 8     | Enum          |   482.68 ns |  2.309 ns |  3.311 ns |   482.03 ns |   478.61 ns |   492.07 ns |   486.82 ns |  0.34 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 8     | Enum          |    27.21 ns |  0.198 ns |  0.290 ns |    27.19 ns |    26.73 ns |    27.67 ns |    27.57 ns |  0.02 |    0.00 | 0.0421 |   2,382 B |      - |     352 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 8     | Enum          |    61.41 ns |  0.356 ns |  0.522 ns |    61.32 ns |    60.59 ns |    62.74 ns |    62.22 ns |  0.04 |    0.00 | 0.0640 |   3,767 B |      - |     536 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **32**    | **IntSequential** | **1,451.52 ns** |  **5.472 ns** |  **7.489 ns** | **1,452.65 ns** | **1,437.04 ns** | **1,463.22 ns** | **1,461.08 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 32    | IntSequential |   484.23 ns |  2.069 ns |  3.033 ns |   483.66 ns |   477.61 ns |   489.37 ns |   488.24 ns |  0.33 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 32    | IntSequential |    78.28 ns |  0.572 ns |  0.856 ns |    78.03 ns |    77.06 ns |    80.08 ns |    79.57 ns |  0.05 |    0.00 | 0.1042 |   2,404 B | 0.0002 |     872 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 32    | IntSequential |   262.43 ns |  1.029 ns |  1.508 ns |   262.76 ns |   259.07 ns |   264.67 ns |   264.20 ns |  0.18 |    0.00 | 0.2322 |   5,597 B | 0.0010 |    1944 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 32    | IntSequential | 1,419.33 ns | 26.044 ns | 37.352 ns | 1,418.34 ns | 1,378.74 ns | 1,466.05 ns | 1,463.35 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 32    | IntSequential |   485.35 ns |  2.498 ns |  3.583 ns |   485.69 ns |   478.53 ns |   493.53 ns |   489.55 ns |  0.34 |    0.01 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 32    | IntSequential |    94.82 ns |  0.688 ns |  0.987 ns |    94.73 ns |    93.18 ns |    97.73 ns |    96.04 ns |  0.07 |    0.00 | 0.1042 |   4,917 B | 0.0002 |     872 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 32    | IntSequential |   183.26 ns |  1.020 ns |  1.495 ns |   183.00 ns |   180.42 ns |   186.83 ns |   184.93 ns |  0.13 |    0.00 | 0.1490 |   3,891 B | 0.0005 |    1248 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **32**    | **IntSparse**     | **1,447.19 ns** |  **4.149 ns** |  **6.210 ns** | **1,447.21 ns** | **1,436.98 ns** | **1,462.70 ns** | **1,454.71 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 32    | IntSparse     | 1,525.35 ns |  7.336 ns | 10.754 ns | 1,523.71 ns | 1,510.99 ns | 1,557.57 ns | 1,542.27 ns |  1.05 |    0.01 |      - |     347 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 32    | IntSparse     |    78.31 ns |  0.624 ns |  0.915 ns |    78.19 ns |    76.92 ns |    80.31 ns |    79.50 ns |  0.05 |    0.00 | 0.1042 |   2,404 B | 0.0002 |     872 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 32    | IntSparse     |   402.18 ns |  1.932 ns |  2.891 ns |   402.12 ns |   396.99 ns |   408.67 ns |   405.53 ns |  0.28 |    0.00 | 0.3386 |  13,229 B | 0.0014 |    2832 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 32    | IntSparse     | 1,475.67 ns | 14.510 ns | 21.717 ns | 1,469.16 ns | 1,456.36 ns | 1,548.11 ns | 1,499.46 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 32    | IntSparse     | 1,510.78 ns |  5.700 ns |  8.531 ns | 1,510.43 ns | 1,497.44 ns | 1,532.39 ns | 1,522.42 ns |  1.02 |    0.02 |      - |     334 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 32    | IntSparse     |    95.69 ns |  1.103 ns |  1.617 ns |    95.34 ns |    93.92 ns |   100.79 ns |    96.75 ns |  0.06 |    0.00 | 0.1042 |   4,917 B | 0.0002 |     872 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 32    | IntSparse     |   316.17 ns |  1.857 ns |  2.722 ns |   316.48 ns |   311.69 ns |   320.89 ns |   319.78 ns |  0.21 |    0.00 | 0.2551 |   5,489 B | 0.0014 |    2136 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **32**    | **Enum**          | **1,462.73 ns** |  **4.088 ns** |  **5.595 ns** | **1,461.54 ns** | **1,452.07 ns** | **1,472.88 ns** | **1,471.69 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 32    | Enum          |   483.91 ns |  1.487 ns |  2.036 ns |   484.18 ns |   479.38 ns |   487.78 ns |   486.18 ns |  0.33 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 32    | Enum          |    79.49 ns |  0.653 ns |  0.957 ns |    79.78 ns |    77.56 ns |    80.87 ns |    80.52 ns |  0.05 |    0.00 | 0.1042 |   3,128 B | 0.0002 |     872 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 32    | Enum          |   253.80 ns |  2.081 ns |  2.918 ns |   254.92 ns |   249.41 ns |   259.15 ns |   257.39 ns |  0.17 |    0.00 | 0.2322 |   5,589 B | 0.0005 |    1944 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 32    | Enum          | 1,426.63 ns | 21.921 ns | 30.731 ns | 1,448.63 ns | 1,381.69 ns | 1,461.61 ns | 1,458.12 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 32    | Enum          |   483.54 ns |  2.148 ns |  3.081 ns |   483.42 ns |   477.88 ns |   493.01 ns |   486.99 ns |  0.34 |    0.01 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 32    | Enum          |    78.65 ns |  0.606 ns |  0.907 ns |    78.69 ns |    77.07 ns |    80.56 ns |    79.78 ns |  0.06 |    0.00 | 0.1042 |   2,382 B | 0.0002 |     872 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 32    | Enum          |   183.68 ns |  2.494 ns |  3.655 ns |   184.68 ns |   178.47 ns |   190.01 ns |   187.90 ns |  0.13 |    0.00 | 0.1490 |   3,895 B | 0.0005 |    1248 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **256**   | **IntSequential** | **1,444.54 ns** |  **3.624 ns** |  **5.080 ns** | **1,444.72 ns** | **1,435.72 ns** | **1,459.02 ns** | **1,449.51 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 256   | IntSequential |   482.89 ns |  1.480 ns |  2.122 ns |   482.63 ns |   479.74 ns |   488.46 ns |   485.87 ns |  0.33 |    0.00 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 256   | IntSequential |   549.30 ns | 10.396 ns | 15.561 ns |   544.76 ns |   532.68 ns |   595.36 ns |   575.35 ns |  0.38 |    0.01 | 0.7162 |   2,407 B | 0.0153 |    5992 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 256   | IntSequential | 2,051.63 ns | 15.291 ns | 21.930 ns | 2,051.20 ns | 2,016.58 ns | 2,106.41 ns | 2,078.92 ns |  1.42 |    0.02 | 2.1782 |   6,173 B | 0.0877 |   18232 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 256   | IntSequential | 1,430.82 ns | 34.070 ns | 44.301 ns | 1,429.99 ns | 1,381.88 ns | 1,479.30 ns | 1,477.35 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 256   | IntSequential |   486.91 ns |  2.117 ns |  3.168 ns |   486.71 ns |   481.36 ns |   494.39 ns |   491.40 ns |  0.34 |    0.01 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 256   | IntSequential |   635.03 ns |  4.290 ns |  6.420 ns |   636.58 ns |   624.70 ns |   644.80 ns |   642.65 ns |  0.44 |    0.01 | 0.7162 |   5,388 B | 0.0153 |    5992 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 256   | IntSequential | 1,322.02 ns | 12.722 ns | 19.042 ns | 1,317.84 ns | 1,295.59 ns | 1,367.28 ns | 1,351.03 ns |  0.92 |    0.03 | 0.9766 |   3,875 B | 0.0210 |    8160 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **256**   | **IntSparse**     | **1,461.71 ns** |  **7.448 ns** | **11.147 ns** | **1,462.84 ns** | **1,441.38 ns** | **1,484.93 ns** | **1,473.15 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 256   | IntSparse     | 1,530.07 ns |  5.056 ns |  7.251 ns | 1,530.13 ns | 1,516.88 ns | 1,543.76 ns | 1,540.33 ns |  1.05 |    0.01 |      - |     347 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 256   | IntSparse     |   554.55 ns |  3.664 ns |  5.370 ns |   553.61 ns |   545.90 ns |   568.53 ns |   560.30 ns |  0.38 |    0.00 | 0.7162 |   2,404 B | 0.0153 |    5992 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 256   | IntSparse     | 2,980.60 ns | 33.655 ns | 49.331 ns | 2,965.88 ns | 2,916.88 ns | 3,060.20 ns | 3,040.73 ns |  2.04 |    0.04 | 2.9297 |  14,018 B | 0.1373 |   24512 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 256   | IntSparse     | 1,431.07 ns | 29.429 ns | 42.206 ns | 1,435.82 ns | 1,382.23 ns | 1,479.61 ns | 1,474.86 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 256   | IntSparse     | 1,510.74 ns |  3.119 ns |  4.373 ns | 1,509.94 ns | 1,503.20 ns | 1,522.71 ns | 1,516.24 ns |  1.06 |    0.03 |      - |     334 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 256   | IntSparse     |   641.34 ns |  4.862 ns |  7.277 ns |   640.44 ns |   628.66 ns |   656.89 ns |   650.33 ns |  0.45 |    0.01 | 0.7162 |   5,398 B | 0.0153 |    5992 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 256   | IntSparse     | 2,233.98 ns | 17.367 ns | 25.456 ns | 2,226.19 ns | 2,197.44 ns | 2,313.28 ns | 2,264.17 ns |  1.56 |    0.05 | 1.7242 |  10,284 B | 0.0381 |   14440 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **256**   | **Enum**          | **1,440.35 ns** |  **4.608 ns** |  **6.608 ns** | **1,439.28 ns** | **1,431.20 ns** | **1,454.62 ns** | **1,450.71 ns** |  **1.00** |    **0.00** |      **-** |     **481 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 256   | Enum          |   518.71 ns | 35.680 ns | 52.300 ns |   495.71 ns |   478.00 ns |   682.26 ns |   588.38 ns |  0.36 |    0.04 |      - |     167 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 256   | Enum          |   547.95 ns |  4.673 ns |  6.994 ns |   548.10 ns |   536.93 ns |   565.28 ns |   556.17 ns |  0.38 |    0.01 | 0.7162 |   3,131 B | 0.0153 |    5992 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 256   | Enum          | 1,930.15 ns |  8.600 ns | 12.056 ns | 1,928.43 ns | 1,904.91 ns | 1,959.45 ns | 1,942.73 ns |  1.34 |    0.01 | 2.1782 |   5,638 B | 0.0877 |   18232 B |          NA |
|                  |                     |           |       |               |             |           |           |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 256   | Enum          | 1,426.95 ns | 30.719 ns | 44.057 ns | 1,430.03 ns | 1,378.26 ns | 1,482.16 ns | 1,473.53 ns |  1.00 |    0.00 |      - |     474 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 256   | Enum          |   481.26 ns |  1.632 ns |  2.341 ns |   480.72 ns |   476.94 ns |   486.29 ns |   484.75 ns |  0.34 |    0.01 |      - |      47 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 256   | Enum          |   546.78 ns |  2.418 ns |  3.468 ns |   546.51 ns |   540.48 ns |   555.45 ns |   550.83 ns |  0.38 |    0.01 | 0.7162 |   2,382 B | 0.0153 |    5992 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 256   | Enum          | 1,319.42 ns |  7.460 ns | 10.458 ns | 1,316.62 ns | 1,302.71 ns | 1,343.72 ns | 1,333.05 ns |  0.93 |    0.03 | 0.9766 |   3,893 B | 0.0210 |    8160 B |          NA |

### FrozenCompositeKeyBenchmark, .NET 10 and .NET 11

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 78.87 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method           | Job                 | Runtime   | Count | Hit   | Key      | Mean        | Error      | StdDev     | Median      | Min         | Max         | P90         | Ratio | RatioSD | Gen0   | Code Size | Gen1   | Allocated | Alloc Ratio |
|----------------- |-------------------- |---------- |------ |------ |--------- |------------:|-----------:|-----------:|------------:|------------:|------------:|------------:|------:|--------:|-------:|----------:|-------:|----------:|------------:|
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **4**     | **False** | **TypePair** | **4,672.66 ns** |  **34.637 ns** |  **51.843 ns** | **4,665.16 ns** | **4,594.64 ns** | **4,804.56 ns** | **4,729.63 ns** | **1.000** |    **0.00** |      **-** |   **1,593 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 4     | False | TypePair | 3,275.64 ns |  12.447 ns |  18.630 ns | 3,274.72 ns | 3,247.70 ns | 3,327.43 ns | 3,297.02 ns | 0.701 |    0.01 |      - |     499 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 4     | False | TypePair |    40.35 ns |   0.337 ns |   0.505 ns |    40.33 ns |    39.53 ns |    41.31 ns |    41.01 ns | 0.009 |    0.00 | 0.0459 |   5,347 B | 0.0001 |     384 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 4     | False | TypePair |   104.42 ns |   0.988 ns |   1.449 ns |   104.92 ns |   102.19 ns |   107.22 ns |   106.27 ns | 0.022 |    0.00 | 0.0947 |   7,604 B | 0.0001 |     792 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 4     | False | TypePair | 4,577.71 ns |  29.831 ns |  42.783 ns | 4,577.24 ns | 4,507.70 ns | 4,674.12 ns | 4,632.83 ns | 1.000 |    0.00 |      - |   1,513 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 4     | False | TypePair | 3,224.84 ns |  14.048 ns |  21.027 ns | 3,216.43 ns | 3,195.43 ns | 3,273.80 ns | 3,252.24 ns | 0.705 |    0.01 |      - |     511 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 4     | False | TypePair |    42.26 ns |   0.343 ns |   0.514 ns |    42.33 ns |    41.21 ns |    43.07 ns |    42.85 ns | 0.009 |    0.00 | 0.0459 |   4,353 B | 0.0001 |     384 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 4     | False | TypePair |    83.87 ns |   0.459 ns |   0.673 ns |    83.83 ns |    82.43 ns |    85.34 ns |    84.65 ns | 0.018 |    0.00 | 0.0755 |   5,452 B | 0.0001 |     632 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **4**     | **False** | **IntPair**  | **2,763.34 ns** |  **12.622 ns** |  **18.501 ns** | **2,757.04 ns** | **2,738.77 ns** | **2,803.31 ns** | **2,788.55 ns** | **1.000** |    **0.00** |      **-** |     **670 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 4     | False | IntPair  | 2,043.35 ns |  33.198 ns |  49.689 ns | 2,047.79 ns | 1,913.38 ns | 2,129.41 ns | 2,097.87 ns | 0.739 |    0.02 |      - |     254 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 4     | False | IntPair  |    26.29 ns |   0.413 ns |   0.605 ns |    26.41 ns |    25.53 ns |    27.60 ns |    27.05 ns | 0.010 |    0.00 | 0.0392 |   3,449 B |      - |     328 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 4     | False | IntPair  |    66.01 ns |   0.213 ns |   0.306 ns |    66.07 ns |    65.33 ns |    66.72 ns |    66.29 ns | 0.024 |    0.00 | 0.0813 |   5,584 B | 0.0001 |     680 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 4     | False | IntPair  | 2,800.44 ns |  16.463 ns |  24.641 ns | 2,804.02 ns | 2,762.26 ns | 2,849.04 ns | 2,830.50 ns | 1.000 |    0.00 |      - |     653 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 4     | False | IntPair  | 1,471.86 ns |   4.110 ns |   5.762 ns | 1,471.56 ns | 1,462.11 ns | 1,483.42 ns | 1,478.68 ns | 0.526 |    0.00 |      - |     260 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 4     | False | IntPair  |    26.86 ns |   0.409 ns |   0.573 ns |    27.07 ns |    26.04 ns |    27.59 ns |    27.44 ns | 0.010 |    0.00 | 0.0392 |   2,774 B | 0.0000 |     328 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 4     | False | IntPair  |    49.77 ns |   1.673 ns |   2.452 ns |    51.82 ns |    46.88 ns |    52.51 ns |    52.21 ns | 0.018 |    0.00 | 0.0650 |   3,696 B | 0.0001 |     544 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **4**     | **True**  | **TypePair** | **6,047.59 ns** |  **78.266 ns** | **107.131 ns** | **6,032.88 ns** | **5,932.73 ns** | **6,310.25 ns** | **6,160.08 ns** | **1.000** |    **0.00** |      **-** |   **1,756 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 4     | True  | TypePair | 2,435.67 ns |  25.629 ns |  36.756 ns | 2,444.22 ns | 2,386.69 ns | 2,495.01 ns | 2,481.05 ns | 0.403 |    0.01 |      - |     496 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 4     | True  | TypePair |    40.78 ns |   0.646 ns |   0.947 ns |    40.44 ns |    39.41 ns |    42.30 ns |    41.95 ns | 0.007 |    0.00 | 0.0459 |   5,390 B | 0.0001 |     384 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 4     | True  | TypePair |   105.29 ns |   1.694 ns |   2.535 ns |   105.43 ns |   102.22 ns |   108.37 ns |   107.96 ns | 0.017 |    0.00 | 0.0947 |   7,425 B | 0.0001 |     792 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 4     | True  | TypePair | 6,723.49 ns |  51.855 ns |  77.614 ns | 6,714.53 ns | 6,620.83 ns | 6,935.50 ns | 6,817.55 ns | 1.000 |    0.00 |      - |   1,702 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 4     | True  | TypePair | 2,467.35 ns |  11.467 ns |  16.074 ns | 2,464.26 ns | 2,440.81 ns | 2,496.83 ns | 2,489.07 ns | 0.367 |    0.00 |      - |     509 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 4     | True  | TypePair |    41.11 ns |   0.239 ns |   0.343 ns |    41.11 ns |    40.55 ns |    42.02 ns |    41.39 ns | 0.006 |    0.00 | 0.0459 |   4,294 B | 0.0001 |     384 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 4     | True  | TypePair |    84.94 ns |   1.758 ns |   2.631 ns |    85.09 ns |    81.09 ns |    88.74 ns |    87.81 ns | 0.013 |    0.00 | 0.0755 |   5,460 B | 0.0001 |     632 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **4**     | **True**  | **IntPair**  | **3,339.96 ns** |  **51.528 ns** |  **72.235 ns** | **3,280.42 ns** | **3,262.85 ns** | **3,445.31 ns** | **3,421.45 ns** | **1.000** |    **0.00** |      **-** |     **601 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 4     | True  | IntPair  | 1,306.38 ns |   6.960 ns |  10.418 ns | 1,306.34 ns | 1,289.68 ns | 1,331.34 ns | 1,318.38 ns | 0.391 |    0.01 |      - |     248 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 4     | True  | IntPair  |    26.30 ns |   0.390 ns |   0.546 ns |    26.04 ns |    25.58 ns |    27.00 ns |    26.92 ns | 0.008 |    0.00 | 0.0392 |   3,542 B | 0.0000 |     328 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 4     | True  | IntPair  |    67.28 ns |   0.569 ns |   0.851 ns |    67.22 ns |    66.08 ns |    69.22 ns |    68.40 ns | 0.020 |    0.00 | 0.0813 |   5,518 B | 0.0001 |     680 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 4     | True  | IntPair  | 3,346.95 ns |  19.656 ns |  27.555 ns | 3,341.83 ns | 3,315.54 ns | 3,437.36 ns | 3,373.47 ns | 1.000 |    0.00 |      - |     597 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 4     | True  | IntPair  | 1,209.89 ns |   4.808 ns |   6.896 ns | 1,208.10 ns | 1,201.95 ns | 1,229.69 ns | 1,220.44 ns | 0.362 |    0.00 |      - |     237 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 4     | True  | IntPair  |    26.55 ns |   0.229 ns |   0.329 ns |    26.45 ns |    25.88 ns |    27.01 ns |    26.92 ns | 0.008 |    0.00 | 0.0392 |   2,774 B | 0.0000 |     328 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 4     | True  | IntPair  |    50.91 ns |   0.283 ns |   0.396 ns |    50.95 ns |    50.33 ns |    51.47 ns |    51.37 ns | 0.015 |    0.00 | 0.0650 |   3,645 B | 0.0001 |     544 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **16**    | **False** | **TypePair** | **5,207.48 ns** |  **72.171 ns** | **101.174 ns** | **5,161.17 ns** | **5,064.84 ns** | **5,344.05 ns** | **5,329.90 ns** |  **1.00** |    **0.00** |      **-** |   **1,593 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 16    | False | TypePair | 4,535.64 ns |  15.215 ns |  22.773 ns | 4,537.71 ns | 4,486.22 ns | 4,578.62 ns | 4,563.74 ns |  0.87 |    0.02 |      - |   1,092 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 16    | False | TypePair |   121.20 ns |   1.133 ns |   1.661 ns |   121.13 ns |   118.21 ns |   124.57 ns |   123.29 ns |  0.02 |    0.00 | 0.0889 |   5,400 B | 0.0002 |     744 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 16    | False | TypePair |   554.83 ns |  28.761 ns |  41.248 ns |   527.17 ns |   508.23 ns |   602.45 ns |   600.58 ns |  0.11 |    0.01 | 0.3767 |  11,594 B | 0.0019 |    3152 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 16    | False | TypePair | 5,063.61 ns |  61.937 ns |  90.787 ns | 5,104.03 ns | 4,951.69 ns | 5,223.69 ns | 5,167.72 ns |  1.00 |    0.00 |      - |   1,513 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 16    | False | TypePair | 4,540.68 ns |  18.109 ns |  24.175 ns | 4,533.47 ns | 4,505.51 ns | 4,614.52 ns | 4,570.96 ns |  0.90 |    0.02 |      - |   1,092 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 16    | False | TypePair |   121.80 ns |   0.996 ns |   1.460 ns |   121.22 ns |   119.41 ns |   125.64 ns |   123.54 ns |  0.02 |    0.00 | 0.0889 |   4,288 B |      - |     744 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 16    | False | TypePair |   658.83 ns |  16.045 ns |  21.963 ns |   673.75 ns |   628.78 ns |   684.28 ns |   681.51 ns |  0.13 |    0.00 | 0.4416 |   8,455 B | 0.0048 |    3696 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **16**    | **False** | **IntPair**  | **3,138.12 ns** |  **93.830 ns** | **134.569 ns** | **3,039.04 ns** | **2,991.39 ns** | **3,326.13 ns** | **3,280.20 ns** |  **1.00** |    **0.00** |      **-** |     **664 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 16    | False | IntPair  | 2,784.91 ns |   8.490 ns |  11.902 ns | 2,782.96 ns | 2,766.16 ns | 2,814.89 ns | 2,797.60 ns |  0.89 |    0.04 |      - |     479 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 16    | False | IntPair  |    77.99 ns |   1.495 ns |   2.046 ns |    78.92 ns |    75.20 ns |    81.20 ns |    80.21 ns |  0.02 |    0.00 | 0.0726 |   3,546 B | 0.0001 |     608 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 16    | False | IntPair  |   462.48 ns |  12.817 ns |  19.184 ns |   463.05 ns |   440.25 ns |   484.91 ns |   482.58 ns |  0.15 |    0.01 | 0.3200 |  11,568 B | 0.0005 |    2680 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 16    | False | IntPair  | 3,084.94 ns |   8.822 ns |  12.075 ns | 3,085.36 ns | 3,060.33 ns | 3,114.69 ns | 3,096.86 ns |  1.00 |    0.00 |      - |     647 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 16    | False | IntPair  | 2,861.10 ns |  62.172 ns |  82.997 ns | 2,794.49 ns | 2,769.78 ns | 2,970.19 ns | 2,950.53 ns |  0.93 |    0.03 |      - |     479 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 16    | False | IntPair  |    78.47 ns |   0.675 ns |   1.011 ns |    78.73 ns |    76.69 ns |    80.21 ns |    79.70 ns |  0.03 |    0.00 | 0.0726 |   1,532 B |      - |     608 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 16    | False | IntPair  |   375.40 ns |  37.240 ns |  53.409 ns |   333.72 ns |   320.45 ns |   436.03 ns |   433.15 ns |  0.12 |    0.02 | 0.2913 |   5,692 B | 0.0005 |    2440 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **16**    | **True**  | **TypePair** | **6,685.54 ns** |  **96.528 ns** | **144.479 ns** | **6,693.72 ns** | **6,485.72 ns** | **6,881.80 ns** | **6,846.10 ns** |  **1.00** |    **0.00** |      **-** |   **1,766 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 16    | True  | TypePair | 5,570.40 ns |  19.724 ns |  28.288 ns | 5,566.76 ns | 5,533.31 ns | 5,646.92 ns | 5,606.67 ns |  0.83 |    0.02 |      - |   1,309 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 16    | True  | TypePair |   123.32 ns |   0.955 ns |   1.430 ns |   123.14 ns |   120.62 ns |   126.98 ns |   125.29 ns |  0.02 |    0.00 | 0.0889 |   5,385 B | 0.0002 |     744 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 16    | True  | TypePair |   660.81 ns |  18.793 ns |  28.129 ns |   659.80 ns |   629.69 ns |   694.90 ns |   690.78 ns |  0.10 |    0.00 | 0.3939 |  12,394 B | 0.0010 |    3296 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 16    | True  | TypePair | 7,396.74 ns | 309.037 ns | 433.226 ns | 7,014.52 ns | 6,938.35 ns | 7,903.66 ns | 7,864.06 ns |  1.00 |    0.00 |      - |   1,680 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 16    | True  | TypePair | 5,624.54 ns |  27.551 ns |  39.512 ns | 5,621.27 ns | 5,566.59 ns | 5,738.05 ns | 5,668.15 ns |  0.76 |    0.04 |      - |   1,327 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 16    | True  | TypePair |   123.97 ns |   0.713 ns |   0.976 ns |   123.90 ns |   121.77 ns |   126.09 ns |   125.21 ns |  0.02 |    0.00 | 0.0889 |   4,291 B | 0.0002 |     744 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 16    | True  | TypePair |   594.21 ns |  10.208 ns |  14.310 ns |   592.26 ns |   574.01 ns |   629.25 ns |   612.27 ns |  0.08 |    0.00 | 0.3786 |   8,460 B | 0.0029 |    3168 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **16**    | **True**  | **IntPair**  | **3,521.52 ns** |  **18.426 ns** |  **27.579 ns** | **3,526.71 ns** | **3,480.84 ns** | **3,580.08 ns** | **3,552.62 ns** |  **1.00** |    **0.00** |      **-** |     **601 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 16    | True  | IntPair  | 3,472.03 ns |   6.257 ns |   8.565 ns | 3,471.56 ns | 3,455.31 ns | 3,495.58 ns | 3,482.92 ns |  0.99 |    0.01 |      - |     432 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 16    | True  | IntPair  |    77.08 ns |   0.373 ns |   0.523 ns |    76.92 ns |    76.44 ns |    78.92 ns |    77.74 ns |  0.02 |    0.00 | 0.0726 |   3,546 B | 0.0001 |     608 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 16    | True  | IntPair  |   508.64 ns |  13.325 ns |  19.110 ns |   508.58 ns |   486.39 ns |   532.54 ns |   529.23 ns |  0.14 |    0.01 | 0.3548 |  11,577 B |      - |    2968 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 16    | True  | IntPair  | 3,423.04 ns |  15.357 ns |  19.968 ns | 3,421.12 ns | 3,391.85 ns | 3,452.70 ns | 3,445.42 ns |  1.00 |    0.00 |      - |     597 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 16    | True  | IntPair  | 3,465.02 ns |  13.237 ns |  18.984 ns | 3,460.46 ns | 3,440.51 ns | 3,526.33 ns | 3,493.21 ns |  1.01 |    0.01 |      - |     432 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 16    | True  | IntPair  |    77.94 ns |   1.231 ns |   1.643 ns |    76.89 ns |    75.97 ns |    79.96 ns |    79.85 ns |  0.02 |    0.00 | 0.0726 |   2,862 B |      - |     608 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 16    | True  | IntPair  |   494.04 ns |  48.727 ns |  71.423 ns |   430.18 ns |   423.27 ns |   586.82 ns |   568.58 ns |  0.14 |    0.02 | 0.3948 |   7,142 B | 0.0038 |    3304 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **64**    | **False** | **TypePair** | **5,536.28 ns** | **213.740 ns** | **306.540 ns** | **5,532.70 ns** | **5,196.90 ns** | **5,881.33 ns** | **5,851.13 ns** |  **1.00** |    **0.00** |      **-** |   **1,603 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 64    | False | TypePair | 4,446.91 ns |   7.619 ns |  10.927 ns | 4,446.43 ns | 4,421.33 ns | 4,466.70 ns | 4,461.19 ns |  0.81 |    0.04 |      - |   1,092 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 64    | False | TypePair |   468.94 ns |   4.073 ns |   6.096 ns |   468.43 ns |   459.75 ns |   481.55 ns |   476.59 ns |  0.08 |    0.00 | 0.3214 |   5,385 B | 0.0029 |    2688 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 64    | False | TypePair | 2,576.92 ns |  76.878 ns | 107.773 ns | 2,505.07 ns | 2,460.55 ns | 2,715.03 ns | 2,688.89 ns |  0.47 |    0.03 | 1.7395 |  12,435 B | 0.0496 |   14560 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 64    | False | TypePair | 5,128.09 ns |  39.736 ns |  53.046 ns | 5,157.56 ns | 5,046.77 ns | 5,214.42 ns | 5,184.33 ns |  1.00 |    0.00 |      - |   1,513 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 64    | False | TypePair | 4,437.91 ns |  92.275 ns | 126.307 ns | 4,504.30 ns | 4,301.64 ns | 4,667.62 ns | 4,595.70 ns |  0.87 |    0.03 |      - |   1,092 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 64    | False | TypePair |   483.95 ns |   2.692 ns |   3.947 ns |   483.21 ns |   477.90 ns |   491.63 ns |   489.89 ns |  0.09 |    0.00 | 0.3214 |   4,291 B |      - |    2688 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 64    | False | TypePair | 2,110.50 ns | 175.111 ns | 233.769 ns | 1,909.01 ns | 1,877.98 ns | 2,373.34 ns | 2,357.55 ns |  0.41 |    0.04 | 1.3618 |   8,617 B | 0.0229 |   11400 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **64**    | **False** | **IntPair**  | **3,031.98 ns** |  **28.890 ns** |  **43.241 ns** | **3,039.30 ns** | **2,967.84 ns** | **3,090.61 ns** | **3,077.90 ns** |  **1.00** |    **0.00** |      **-** |     **670 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 64    | False | IntPair  | 2,866.45 ns |  60.669 ns |  88.927 ns | 2,940.85 ns | 2,764.21 ns | 2,960.54 ns | 2,955.93 ns |  0.95 |    0.03 |      - |     475 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 64    | False | IntPair  |   290.77 ns |   2.352 ns |   3.297 ns |   289.06 ns |   286.73 ns |   297.76 ns |   295.00 ns |  0.10 |    0.00 | 0.2532 |   3,546 B | 0.0019 |    2120 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 64    | False | IntPair  | 1,793.22 ns |  48.844 ns |  68.472 ns | 1,741.98 ns | 1,715.62 ns | 1,884.39 ns | 1,869.55 ns |  0.59 |    0.02 | 1.2531 |  11,757 B | 0.0229 |   10488 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 64    | False | IntPair  | 3,057.76 ns | 133.228 ns | 182.364 ns | 2,903.97 ns | 2,875.43 ns | 3,256.45 ns | 3,254.13 ns |  1.00 |    0.00 |      - |     653 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 64    | False | IntPair  | 2,891.82 ns |  77.143 ns | 110.637 ns | 2,889.44 ns | 2,772.86 ns | 3,030.47 ns | 3,013.60 ns |  0.95 |    0.07 |      - |     475 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 64    | False | IntPair  |   285.18 ns |   4.005 ns |   5.870 ns |   286.88 ns |   276.72 ns |   297.62 ns |   290.90 ns |  0.09 |    0.01 | 0.2532 |   2,358 B | 0.0019 |    2120 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 64    | False | IntPair  | 1,684.92 ns | 156.066 ns | 223.826 ns | 1,492.54 ns | 1,467.90 ns | 1,936.19 ns | 1,923.13 ns |  0.55 |    0.08 | 1.1711 |   7,163 B | 0.0076 |    9808 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **64**    | **True**  | **TypePair** | **7,139.40 ns** |  **25.548 ns** |  **37.448 ns** | **7,140.77 ns** | **7,073.20 ns** | **7,226.32 ns** | **7,182.08 ns** |  **1.00** |    **0.00** |      **-** |   **1,842 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 64    | True  | TypePair | 6,005.66 ns |  20.986 ns |  30.097 ns | 6,000.10 ns | 5,969.56 ns | 6,078.82 ns | 6,047.98 ns |  0.84 |    0.01 |      - |   1,370 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 64    | True  | TypePair |   476.50 ns |   5.636 ns |   8.436 ns |   476.61 ns |   463.30 ns |   489.77 ns |   487.93 ns |  0.07 |    0.00 | 0.3214 |   5,380 B | 0.0029 |    2688 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 64    | True  | TypePair | 2,873.07 ns |  30.366 ns |  44.510 ns | 2,872.36 ns | 2,818.74 ns | 2,995.99 ns | 2,931.90 ns |  0.40 |    0.01 | 1.6556 |  11,637 B | 0.0610 |   13840 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 64    | True  | TypePair | 7,180.28 ns |  30.896 ns |  43.312 ns | 7,175.91 ns | 7,111.28 ns | 7,282.36 ns | 7,230.38 ns |  1.00 |    0.00 |      - |   1,846 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 64    | True  | TypePair | 5,910.42 ns |  35.081 ns |  50.312 ns | 5,919.84 ns | 5,841.02 ns | 5,982.49 ns | 5,966.22 ns |  0.82 |    0.01 |      - |   1,399 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 64    | True  | TypePair |   484.77 ns |   3.506 ns |   5.139 ns |   484.60 ns |   473.38 ns |   494.57 ns |   492.07 ns |  0.07 |    0.00 | 0.3214 |   4,288 B |      - |    2688 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 64    | True  | TypePair | 2,248.69 ns |  67.558 ns |  99.026 ns | 2,201.72 ns | 2,128.59 ns | 2,376.52 ns | 2,352.64 ns |  0.31 |    0.01 | 1.3618 |   8,617 B | 0.0229 |   11400 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **64**    | **True**  | **IntPair**  | **3,484.63 ns** |  **15.744 ns** |  **22.070 ns** | **3,489.51 ns** | **3,450.24 ns** | **3,524.25 ns** | **3,511.73 ns** |  **1.00** |    **0.00** |      **-** |     **601 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 64    | True  | IntPair  | 3,511.31 ns |  21.059 ns |  29.522 ns | 3,503.96 ns | 3,471.00 ns | 3,589.80 ns | 3,552.82 ns |  1.01 |    0.01 |      - |     428 B |      - |         - |          NA |
| BuildDictionary  | .NET 10.0           | .NET 10.0 | 64    | True  | IntPair  |   282.59 ns |   2.982 ns |   4.371 ns |   284.03 ns |   275.97 ns |   289.60 ns |   287.95 ns |  0.08 |    0.00 | 0.2532 |   3,546 B |      - |    2120 B |          NA |
| BuildFrozen      | .NET 10.0           | .NET 10.0 | 64    | True  | IntPair  | 2,150.16 ns | 208.347 ns | 292.074 ns | 2,407.20 ns | 1,841.32 ns | 2,459.77 ns | 2,433.25 ns |  0.62 |    0.08 | 1.3103 |  11,795 B | 0.0248 |   10968 B |          NA |
|                  |                     |           |       |       |          |             |            |            |             |             |             |             |       |         |        |           |        |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 64    | True  | IntPair  | 3,474.81 ns |  16.634 ns |  24.382 ns | 3,486.69 ns | 3,439.04 ns | 3,513.52 ns | 3,501.27 ns |  1.00 |    0.00 |      - |     597 B |      - |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 64    | True  | IntPair  | 3,512.30 ns |  21.504 ns |  30.145 ns | 3,503.72 ns | 3,480.06 ns | 3,605.85 ns | 3,550.82 ns |  1.01 |    0.01 |      - |     428 B |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0 | 64    | True  | IntPair  |   289.12 ns |   6.039 ns |   9.040 ns |   289.01 ns |   277.98 ns |   300.34 ns |   298.82 ns |  0.08 |    0.00 | 0.2532 |   1,845 B |      - |    2120 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0 | 64    | True  | IntPair  | 1,977.99 ns |  13.913 ns |  20.394 ns | 1,977.69 ns | 1,933.35 ns | 2,025.14 ns | 2,004.39 ns |  0.57 |    0.01 | 1.1711 |   7,349 B | 0.0076 |    9808 B |          NA |

### FrozenKeyTypeBenchmark, JIT and NativeAOT (AotHarness)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 79.75 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method           | Job                 | Runtime        | Count | Key           | Mean        | Error      | StdDev     | Median      | Min         | Max         | P90         | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------- |-------------------- |--------------- |------ |-------------- |------------:|-----------:|-----------:|------------:|------------:|------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **IntSequential** | **1,418.39 ns** |  **28.219 ns** |  **39.559 ns** | **1,446.35 ns** | **1,372.29 ns** | **1,462.27 ns** | **1,458.65 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | IntSequential |   481.42 ns |   1.532 ns |   2.246 ns |   481.30 ns |   477.57 ns |   487.63 ns |   484.16 ns |  0.34 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 4     | IntSequential |    19.05 ns |   0.161 ns |   0.226 ns |    19.06 ns |    18.71 ns |    19.47 ns |    19.30 ns |  0.01 |    0.00 | 0.0325 | 0.0000 |     272 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 4     | IntSequential |    41.57 ns |   0.590 ns |   0.847 ns |    41.59 ns |    40.32 ns |    42.80 ns |    42.51 ns |  0.03 |    0.00 | 0.0507 |      - |     424 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | IntSequential | 2,587.27 ns |  35.315 ns |  49.506 ns | 2,557.09 ns | 2,528.60 ns | 2,664.36 ns | 2,641.63 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | IntSequential | 1,477.03 ns |   3.913 ns |   5.736 ns | 1,476.51 ns | 1,468.22 ns | 1,491.89 ns | 1,485.83 ns |  0.57 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | IntSequential |    30.57 ns |   0.129 ns |   0.193 ns |    30.58 ns |    30.22 ns |    30.91 ns |    30.87 ns |  0.01 |    0.00 | 0.0325 |      - |     272 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 4     | IntSequential |    82.30 ns |   0.754 ns |   1.081 ns |    82.48 ns |    80.40 ns |    84.12 ns |    83.63 ns |  0.03 |    0.00 | 0.0507 |      - |     424 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **IntSparse**     | **1,419.48 ns** |  **27.800 ns** |  **38.972 ns** | **1,448.57 ns** | **1,372.76 ns** | **1,460.30 ns** | **1,457.46 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | IntSparse     | 1,405.64 ns |   8.138 ns |  11.928 ns | 1,404.28 ns | 1,383.18 ns | 1,431.82 ns | 1,417.92 ns |  0.99 |    0.03 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 4     | IntSparse     |    19.21 ns |   0.229 ns |   0.314 ns |    19.14 ns |    18.78 ns |    20.29 ns |    19.42 ns |  0.01 |    0.00 | 0.0325 | 0.0000 |     272 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 4     | IntSparse     |    50.90 ns |   1.534 ns |   2.249 ns |    52.32 ns |    48.37 ns |    53.54 ns |    53.38 ns |  0.04 |    0.00 | 0.0573 |      - |     480 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | IntSparse     | 2,541.93 ns |   8.885 ns |  12.743 ns | 2,541.30 ns | 2,522.23 ns | 2,583.30 ns | 2,553.06 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | IntSparse     | 2,371.83 ns |   8.877 ns |  12.731 ns | 2,370.06 ns | 2,353.75 ns | 2,401.00 ns | 2,389.12 ns |  0.93 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | IntSparse     |    30.63 ns |   0.168 ns |   0.246 ns |    30.58 ns |    30.26 ns |    31.18 ns |    31.01 ns |  0.01 |    0.00 | 0.0325 |      - |     272 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 4     | IntSparse     |   115.54 ns |   0.706 ns |   0.990 ns |   115.65 ns |   113.63 ns |   117.22 ns |   116.89 ns |  0.05 |    0.00 | 0.0573 |      - |     480 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **Enum**          | **1,493.30 ns** |  **53.760 ns** |  **78.800 ns** | **1,460.18 ns** | **1,441.78 ns** | **1,761.06 ns** | **1,623.28 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | Enum          |   481.59 ns |   1.877 ns |   2.569 ns |   481.71 ns |   477.72 ns |   487.01 ns |   485.38 ns |  0.32 |    0.02 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 4     | Enum          |    19.12 ns |   0.139 ns |   0.195 ns |    19.07 ns |    18.82 ns |    19.60 ns |    19.39 ns |  0.01 |    0.00 | 0.0325 |      - |     272 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 4     | Enum          |    40.20 ns |   0.267 ns |   0.391 ns |    40.23 ns |    39.47 ns |    40.88 ns |    40.73 ns |  0.03 |    0.00 | 0.0507 |      - |     424 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Enum          | 2,539.94 ns |   5.533 ns |   7.757 ns | 2,539.82 ns | 2,526.39 ns | 2,556.37 ns | 2,549.98 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Enum          | 1,282.28 ns |   7.508 ns |  11.006 ns | 1,277.98 ns | 1,268.87 ns | 1,312.00 ns | 1,297.84 ns |  0.50 |    0.00 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Enum          |    30.71 ns |   0.186 ns |   0.272 ns |    30.77 ns |    30.22 ns |    31.22 ns |    31.04 ns |  0.01 |    0.00 | 0.0325 |      - |     272 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 4     | Enum          |    81.56 ns |   0.541 ns |   0.775 ns |    81.52 ns |    80.57 ns |    83.30 ns |    82.37 ns |  0.03 |    0.00 | 0.0507 |      - |     424 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **8**     | **IntSequential** | **1,455.86 ns** |   **3.056 ns** |   **4.284 ns** | **1,457.29 ns** | **1,445.95 ns** | **1,461.82 ns** | **1,461.05 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 8     | IntSequential |   484.56 ns |   2.174 ns |   3.117 ns |   483.95 ns |   479.79 ns |   494.37 ns |   488.64 ns |  0.33 |    0.00 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 8     | IntSequential |    27.38 ns |   0.131 ns |   0.183 ns |    27.38 ns |    27.11 ns |    27.84 ns |    27.59 ns |  0.02 |    0.00 | 0.0421 |      - |     352 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 8     | IntSequential |    60.47 ns |   0.451 ns |   0.647 ns |    60.56 ns |    59.41 ns |    61.77 ns |    61.24 ns |  0.04 |    0.00 | 0.0641 | 0.0001 |     536 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 8     | IntSequential | 2,558.05 ns |  10.423 ns |  14.949 ns | 2,560.92 ns | 2,529.20 ns | 2,585.52 ns | 2,574.96 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 8     | IntSequential | 1,477.04 ns |   7.431 ns |  10.418 ns | 1,475.19 ns | 1,465.31 ns | 1,518.75 ns | 1,485.36 ns |  0.58 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 8     | IntSequential |    44.13 ns |   0.228 ns |   0.342 ns |    44.08 ns |    43.58 ns |    44.87 ns |    44.57 ns |  0.02 |    0.00 | 0.0421 |      - |     352 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 8     | IntSequential |   120.89 ns |   0.921 ns |   1.321 ns |   120.68 ns |   118.43 ns |   124.01 ns |   122.79 ns |  0.05 |    0.00 | 0.0639 |      - |     536 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **8**     | **IntSparse**     | **1,447.15 ns** |   **4.158 ns** |   **5.829 ns** | **1,447.74 ns** | **1,436.83 ns** | **1,455.30 ns** | **1,453.97 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 8     | IntSparse     | 1,846.38 ns |  14.012 ns |  20.539 ns | 1,849.77 ns | 1,805.25 ns | 1,891.46 ns | 1,869.64 ns |  1.28 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 8     | IntSparse     |    27.44 ns |   0.238 ns |   0.334 ns |    27.37 ns |    26.96 ns |    28.31 ns |    27.80 ns |  0.02 |    0.00 | 0.0421 |      - |     352 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 8     | IntSparse     |    72.09 ns |   0.917 ns |   1.344 ns |    72.77 ns |    70.10 ns |    74.23 ns |    73.57 ns |  0.05 |    0.00 | 0.0707 |      - |     592 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 8     | IntSparse     | 3,031.62 ns | 343.409 ns | 492.507 ns | 3,031.85 ns | 2,532.97 ns | 3,522.97 ns | 3,518.45 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 8     | IntSparse     | 3,784.43 ns |  16.001 ns |  22.947 ns | 3,782.79 ns | 3,746.44 ns | 3,826.27 ns | 3,819.70 ns |  1.28 |    0.20 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 8     | IntSparse     |    44.56 ns |   0.289 ns |   0.415 ns |    44.62 ns |    43.80 ns |    45.31 ns |    45.03 ns |  0.02 |    0.00 | 0.0421 |      - |     352 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 8     | IntSparse     |   155.73 ns |   1.826 ns |   2.676 ns |   155.80 ns |   151.52 ns |   162.61 ns |   158.87 ns |  0.05 |    0.01 | 0.0706 |      - |     592 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **8**     | **Enum**          | **1,449.29 ns** |  **12.533 ns** |  **17.975 ns** | **1,457.16 ns** | **1,420.88 ns** | **1,471.73 ns** | **1,467.95 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 8     | Enum          |   482.57 ns |   1.072 ns |   1.537 ns |   482.80 ns |   478.91 ns |   485.44 ns |   484.53 ns |  0.33 |    0.00 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 8     | Enum          |    27.44 ns |   0.238 ns |   0.342 ns |    27.52 ns |    26.89 ns |    27.95 ns |    27.82 ns |  0.02 |    0.00 | 0.0421 |      - |     352 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 8     | Enum          |    60.45 ns |   0.341 ns |   0.500 ns |    60.35 ns |    59.36 ns |    61.72 ns |    61.04 ns |  0.04 |    0.00 | 0.0640 |      - |     536 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 8     | Enum          | 2,548.71 ns |   8.160 ns |  11.961 ns | 2,549.25 ns | 2,529.99 ns | 2,577.87 ns | 2,563.20 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 8     | Enum          | 1,481.16 ns |   7.114 ns |  10.647 ns | 1,478.25 ns | 1,469.79 ns | 1,509.15 ns | 1,498.15 ns |  0.58 |    0.00 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 8     | Enum          |    44.66 ns |   0.370 ns |   0.543 ns |    44.53 ns |    43.96 ns |    46.07 ns |    45.28 ns |  0.02 |    0.00 | 0.0421 |      - |     352 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 8     | Enum          |   123.03 ns |   1.243 ns |   1.822 ns |   122.64 ns |   120.70 ns |   127.21 ns |   125.86 ns |  0.05 |    0.00 | 0.0639 |      - |     536 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **32**    | **IntSequential** | **1,385.22 ns** |   **3.262 ns** |   **4.678 ns** | **1,385.87 ns** | **1,375.29 ns** | **1,394.03 ns** | **1,390.31 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 32    | IntSequential |   484.36 ns |   2.324 ns |   3.479 ns |   484.49 ns |   478.14 ns |   491.50 ns |   489.46 ns |  0.35 |    0.00 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 32    | IntSequential |    95.04 ns |   0.663 ns |   0.992 ns |    95.06 ns |    93.32 ns |    97.81 ns |    96.31 ns |  0.07 |    0.00 | 0.1042 | 0.0002 |     872 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 32    | IntSequential |   179.10 ns |   0.816 ns |   1.170 ns |   179.21 ns |   176.46 ns |   181.34 ns |   180.52 ns |  0.13 |    0.00 | 0.1490 | 0.0005 |    1248 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 32    | IntSequential | 2,583.53 ns |  19.069 ns |  27.348 ns | 2,582.36 ns | 2,547.96 ns | 2,639.57 ns | 2,626.12 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 32    | IntSequential | 1,481.46 ns |   3.388 ns |   4.965 ns | 1,481.11 ns | 1,472.56 ns | 1,492.52 ns | 1,488.50 ns |  0.57 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 32    | IntSequential |   133.92 ns |   0.578 ns |   0.865 ns |   133.89 ns |   131.88 ns |   135.61 ns |   135.06 ns |  0.05 |    0.00 | 0.1042 |      - |     872 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 32    | IntSequential |   379.79 ns |   2.711 ns |   3.888 ns |   380.37 ns |   373.44 ns |   388.54 ns |   383.95 ns |  0.15 |    0.00 | 0.1488 | 0.0005 |    1248 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **32**    | **IntSparse**     | **1,435.45 ns** |   **8.178 ns** |  **10.634 ns** | **1,436.43 ns** | **1,419.36 ns** | **1,447.71 ns** | **1,446.78 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 32    | IntSparse     | 1,504.20 ns |   4.102 ns |   5.883 ns | 1,503.42 ns | 1,491.06 ns | 1,517.24 ns | 1,512.61 ns |  1.05 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 32    | IntSparse     |    95.04 ns |   0.721 ns |   1.034 ns |    95.00 ns |    93.31 ns |    97.78 ns |    96.24 ns |  0.07 |    0.00 | 0.1042 | 0.0002 |     872 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 32    | IntSparse     |   315.49 ns |   1.434 ns |   2.102 ns |   315.29 ns |   312.02 ns |   319.34 ns |   318.26 ns |  0.22 |    0.00 | 0.2551 | 0.0010 |    2136 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 32    | IntSparse     | 2,581.60 ns |  23.920 ns |  35.802 ns | 2,569.65 ns | 2,545.85 ns | 2,687.07 ns | 2,632.55 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 32    | IntSparse     | 2,110.49 ns |   7.477 ns |  11.191 ns | 2,109.12 ns | 2,096.26 ns | 2,134.56 ns | 2,126.74 ns |  0.82 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 32    | IntSparse     |   133.26 ns |   0.753 ns |   1.103 ns |   132.83 ns |   131.68 ns |   135.78 ns |   134.63 ns |  0.05 |    0.00 | 0.1042 |      - |     872 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 32    | IntSparse     |   497.12 ns |   1.995 ns |   2.925 ns |   496.54 ns |   490.86 ns |   504.15 ns |   500.98 ns |  0.19 |    0.00 | 0.2546 | 0.0010 |    2136 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **32**    | **Enum**          | **1,407.76 ns** |  **17.242 ns** |  **24.171 ns** | **1,418.39 ns** | **1,373.55 ns** | **1,439.22 ns** | **1,434.88 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 32    | Enum          |   483.05 ns |   1.760 ns |   2.467 ns |   482.70 ns |   479.48 ns |   488.20 ns |   486.71 ns |  0.34 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 32    | Enum          |    78.08 ns |   0.562 ns |   0.841 ns |    78.30 ns |    76.26 ns |    79.61 ns |    78.96 ns |  0.06 |    0.00 | 0.1042 | 0.0002 |     872 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 32    | Enum          |   179.51 ns |   1.214 ns |   1.780 ns |   179.56 ns |   176.27 ns |   183.06 ns |   181.58 ns |  0.13 |    0.00 | 0.1490 | 0.0005 |    1248 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 32    | Enum          | 2,605.70 ns |  32.359 ns |  46.409 ns | 2,628.46 ns | 2,536.85 ns | 2,656.43 ns | 2,654.35 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 32    | Enum          | 1,288.00 ns |   7.416 ns |  10.635 ns | 1,286.51 ns | 1,271.39 ns | 1,313.10 ns | 1,302.60 ns |  0.49 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 32    | Enum          |   134.46 ns |   0.857 ns |   1.229 ns |   134.45 ns |   132.47 ns |   136.74 ns |   136.10 ns |  0.05 |    0.00 | 0.1042 |      - |     872 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 32    | Enum          |   373.98 ns |   2.496 ns |   3.658 ns |   373.66 ns |   366.47 ns |   383.60 ns |   377.27 ns |  0.14 |    0.00 | 0.1488 | 0.0005 |    1248 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **256**   | **IntSequential** | **1,382.58 ns** |   **3.394 ns** |   **4.758 ns** | **1,381.99 ns** | **1,374.87 ns** | **1,394.39 ns** | **1,388.30 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 256   | IntSequential |   482.97 ns |   1.057 ns |   1.516 ns |   482.95 ns |   479.87 ns |   486.14 ns |   484.90 ns |  0.35 |    0.00 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 256   | IntSequential |   632.09 ns |   4.357 ns |   6.249 ns |   631.82 ns |   619.55 ns |   646.79 ns |   640.08 ns |  0.46 |    0.00 | 0.7162 | 0.0153 |    5992 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 256   | IntSequential | 1,351.61 ns |  29.269 ns |  41.031 ns | 1,329.00 ns | 1,300.24 ns | 1,405.06 ns | 1,397.15 ns |  0.98 |    0.03 | 0.9766 | 0.0210 |    8160 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 256   | IntSequential | 2,566.97 ns |  15.506 ns |  22.238 ns | 2,560.69 ns | 2,535.39 ns | 2,628.62 ns | 2,592.64 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 256   | IntSequential | 1,478.37 ns |   4.324 ns |   6.062 ns | 1,477.60 ns | 1,468.09 ns | 1,491.27 ns | 1,485.43 ns |  0.58 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 256   | IntSequential |   891.94 ns |   6.143 ns |   8.810 ns |   891.98 ns |   875.77 ns |   909.56 ns |   903.13 ns |  0.35 |    0.00 | 0.7162 | 0.0076 |    5992 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 256   | IntSequential | 2,459.94 ns |  21.193 ns |  31.065 ns | 2,459.89 ns | 2,412.19 ns | 2,540.90 ns | 2,492.52 ns |  0.96 |    0.01 | 0.9727 | 0.0191 |    8160 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **256**   | **IntSparse**     | **1,422.25 ns** |  **27.942 ns** |  **40.073 ns** | **1,417.03 ns** | **1,375.11 ns** | **1,477.75 ns** | **1,466.79 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 256   | IntSparse     | 1,502.36 ns |   4.456 ns |   6.099 ns | 1,501.69 ns | 1,487.83 ns | 1,517.81 ns | 1,509.63 ns |  1.06 |    0.03 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 256   | IntSparse     |   645.82 ns |   3.816 ns |   5.593 ns |   646.85 ns |   634.91 ns |   656.55 ns |   651.08 ns |  0.45 |    0.01 | 0.7162 | 0.0153 |    5992 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 256   | IntSparse     | 2,221.34 ns |   8.200 ns |  10.946 ns | 2,220.72 ns | 2,203.95 ns | 2,245.84 ns | 2,234.70 ns |  1.56 |    0.04 | 1.7242 | 0.0381 |   14440 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 256   | IntSparse     | 2,554.60 ns |   8.526 ns |  12.497 ns | 2,553.24 ns | 2,539.14 ns | 2,591.36 ns | 2,569.83 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 256   | IntSparse     | 2,114.34 ns |  13.862 ns |  20.319 ns | 2,108.24 ns | 2,090.86 ns | 2,187.81 ns | 2,135.47 ns |  0.83 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 256   | IntSparse     |   889.33 ns |   4.894 ns |   7.325 ns |   891.26 ns |   874.83 ns |   902.97 ns |   896.62 ns |  0.35 |    0.00 | 0.7162 | 0.0076 |    5992 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 256   | IntSparse     | 3,267.50 ns |  13.083 ns |  19.582 ns | 3,271.50 ns | 3,233.86 ns | 3,315.03 ns | 3,287.24 ns |  1.28 |    0.01 | 1.7242 | 0.0877 |   14440 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **256**   | **Enum**          | **1,454.92 ns** |   **3.430 ns** |   **4.809 ns** | **1,455.00 ns** | **1,445.69 ns** | **1,464.21 ns** | **1,460.82 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 256   | Enum          |   482.35 ns |   2.256 ns |   3.235 ns |   483.30 ns |   477.53 ns |   486.99 ns |   486.31 ns |  0.33 |    0.00 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 256   | Enum          |   544.61 ns |   5.425 ns |   8.120 ns |   546.02 ns |   528.56 ns |   561.06 ns |   553.46 ns |  0.37 |    0.01 | 0.7162 | 0.0153 |    5992 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 256   | Enum          | 1,351.35 ns |  33.679 ns |  48.301 ns | 1,320.69 ns | 1,293.40 ns | 1,412.81 ns | 1,404.37 ns |  0.93 |    0.03 | 0.9766 | 0.0210 |    8160 B |          NA |
|                  |                     |                |       |               |             |            |            |             |             |             |             |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 256   | Enum          | 2,553.94 ns |   9.057 ns |  12.989 ns | 2,551.17 ns | 2,536.46 ns | 2,591.38 ns | 2,567.63 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 256   | Enum          | 1,479.79 ns |   4.272 ns |   6.126 ns | 1,480.75 ns | 1,468.43 ns | 1,488.61 ns | 1,486.73 ns |  0.58 |    0.00 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 256   | Enum          |   895.03 ns |   6.309 ns |   9.048 ns |   894.47 ns |   877.94 ns |   914.25 ns |   905.46 ns |  0.35 |    0.00 | 0.7162 | 0.0076 |    5992 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 256   | Enum          | 2,468.72 ns |  23.350 ns |  34.950 ns | 2,467.59 ns | 2,411.61 ns | 2,528.31 ns | 2,520.67 ns |  0.97 |    0.01 | 0.9727 | 0.0191 |    8160 B |          NA |

### FrozenCompositeKeyBenchmark, JIT and NativeAOT (AotHarness)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 79.75 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  NativeAOT 11.0      : .NET 11.0.0, X64 NativeAOT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method           | Job                 | Runtime        | Count | Hit   | Key      | Mean         | Error        | StdDev       | Median       | Min          | Max          | P90          | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------- |-------------------- |--------------- |------ |------ |--------- |-------------:|-------------:|-------------:|-------------:|-------------:|-------------:|-------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **False** | **TypePair** |  **4,769.86 ns** |    **31.925 ns** |    **45.786 ns** |  **4,773.52 ns** |  **4,685.14 ns** |  **4,852.82 ns** |  **4,829.08 ns** | **1.000** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | False | TypePair |  3,230.24 ns |    11.796 ns |    17.291 ns |  3,227.14 ns |  3,200.56 ns |  3,270.15 ns |  3,251.45 ns | 0.677 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 4     | False | TypePair |     40.78 ns |     0.219 ns |     0.321 ns |     40.79 ns |     40.28 ns |     41.55 ns |     41.12 ns | 0.009 |    0.00 | 0.0459 | 0.0001 |     384 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 4     | False | TypePair |     82.92 ns |     0.457 ns |     0.669 ns |     82.84 ns |     81.68 ns |     84.07 ns |     83.75 ns | 0.017 |    0.00 | 0.0755 | 0.0001 |     632 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | False | TypePair | 18,477.52 ns |    86.913 ns |   127.396 ns | 18,517.34 ns | 18,205.10 ns | 18,684.41 ns | 18,609.00 ns | 1.000 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | False | TypePair | 31,591.13 ns |   262.679 ns |   385.031 ns | 31,541.30 ns | 30,994.51 ns | 32,275.09 ns | 32,051.74 ns | 1.710 |    0.02 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | False | TypePair |     61.46 ns |     0.316 ns |     0.473 ns |     61.49 ns |     60.71 ns |     62.57 ns |     61.90 ns | 0.003 |    0.00 | 0.0459 |      - |     384 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 4     | False | TypePair |    168.52 ns |    15.529 ns |    22.272 ns |    168.79 ns |    145.12 ns |    191.51 ns |    191.13 ns | 0.009 |    0.00 | 0.0753 |      - |     632 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **False** | **IntPair**  |  **2,873.95 ns** |   **103.561 ns** |   **145.178 ns** |  **2,759.54 ns** |  **2,726.26 ns** |  **3,050.06 ns** |  **3,023.26 ns** | **1.000** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | False | IntPair  |  1,469.03 ns |     6.779 ns |     9.937 ns |  1,465.55 ns |  1,457.82 ns |  1,493.42 ns |  1,485.46 ns | 0.512 |    0.03 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 4     | False | IntPair  |     26.39 ns |     0.097 ns |     0.140 ns |     26.35 ns |     26.15 ns |     26.65 ns |     26.61 ns | 0.009 |    0.00 | 0.0392 | 0.0000 |     328 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 4     | False | IntPair  |     51.12 ns |     0.891 ns |     1.334 ns |     51.22 ns |     49.32 ns |     52.76 ns |     52.59 ns | 0.018 |    0.00 | 0.0650 | 0.0001 |     544 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | False | IntPair  |  6,963.79 ns | 1,355.838 ns | 1,944.503 ns |  6,967.90 ns |  5,007.38 ns |  8,945.93 ns |  8,889.53 ns | 1.000 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | False | IntPair  |  2,127.80 ns |     6.767 ns |     9.486 ns |  2,126.94 ns |  2,106.74 ns |  2,144.31 ns |  2,140.71 ns | 0.330 |    0.09 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | False | IntPair  |     41.78 ns |     0.288 ns |     0.404 ns |     41.85 ns |     41.07 ns |     42.44 ns |     42.20 ns | 0.006 |    0.00 | 0.0392 |      - |     328 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 4     | False | IntPair  |    111.49 ns |     3.800 ns |     5.688 ns |    107.54 ns |    104.94 ns |    119.06 ns |    117.96 ns | 0.017 |    0.00 | 0.0650 |      - |     544 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **True**  | **TypePair** |  **6,980.65 ns** |   **695.053 ns** |   **974.368 ns** |  **7,835.06 ns** |  **5,972.61 ns** |  **7,956.87 ns** |  **7,934.45 ns** | **1.000** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | True  | TypePair |  2,546.26 ns |    43.186 ns |    61.937 ns |  2,514.30 ns |  2,469.07 ns |  2,625.55 ns |  2,614.53 ns | 0.372 |    0.05 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 4     | True  | TypePair |     40.75 ns |     0.477 ns |     0.713 ns |     40.67 ns |     39.63 ns |     42.57 ns |     41.70 ns | 0.006 |    0.00 | 0.0459 | 0.0001 |     384 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 4     | True  | TypePair |     82.36 ns |     0.661 ns |     0.989 ns |     82.44 ns |     80.56 ns |     83.87 ns |     83.74 ns | 0.012 |    0.00 | 0.0755 | 0.0001 |     632 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | True  | TypePair | 28,052.53 ns | 1,018.784 ns | 1,461.110 ns | 28,038.06 ns | 26,170.54 ns | 29,661.00 ns | 29,554.17 ns | 1.000 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | True  | TypePair | 28,064.16 ns |   105.087 ns |   150.713 ns | 28,052.33 ns | 27,729.12 ns | 28,370.87 ns | 28,229.09 ns | 1.003 |    0.05 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | True  | TypePair |     61.96 ns |     0.414 ns |     0.607 ns |     61.88 ns |     60.85 ns |     63.38 ns |     62.87 ns | 0.002 |    0.00 | 0.0459 |      - |     384 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 4     | True  | TypePair |    145.60 ns |     1.253 ns |     1.797 ns |    145.67 ns |    143.58 ns |    150.93 ns |    147.77 ns | 0.005 |    0.00 | 0.0753 |      - |     632 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **4**     | **True**  | **IntPair**  |  **3,401.98 ns** |    **56.319 ns** |    **77.090 ns** |  **3,396.96 ns** |  **3,315.69 ns** |  **3,485.09 ns** |  **3,483.26 ns** | **1.000** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 4     | True  | IntPair  |  1,203.42 ns |     2.974 ns |     4.071 ns |  1,203.16 ns |  1,197.92 ns |  1,212.56 ns |  1,207.73 ns | 0.354 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 4     | True  | IntPair  |     26.78 ns |     0.376 ns |     0.551 ns |     26.62 ns |     26.07 ns |     27.59 ns |     27.50 ns | 0.008 |    0.00 | 0.0392 | 0.0000 |     328 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 4     | True  | IntPair  |     50.26 ns |     1.394 ns |     1.954 ns |     51.51 ns |     47.87 ns |     52.93 ns |     52.42 ns | 0.015 |    0.00 | 0.0650 | 0.0001 |     544 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 4     | True  | IntPair  |  5,876.84 ns |   248.655 ns |   356.614 ns |  5,883.20 ns |  5,501.36 ns |  6,300.76 ns |  6,243.53 ns | 1.000 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 4     | True  | IntPair  |  2,008.66 ns |     4.825 ns |     7.222 ns |  2,008.79 ns |  1,989.70 ns |  2,021.15 ns |  2,017.21 ns | 0.343 |    0.02 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 4     | True  | IntPair  |     42.06 ns |     0.159 ns |     0.232 ns |     42.05 ns |     41.59 ns |     42.46 ns |     42.34 ns | 0.007 |    0.00 | 0.0392 |      - |     328 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 4     | True  | IntPair  |    106.67 ns |     1.268 ns |     1.858 ns |    105.71 ns |    104.06 ns |    109.86 ns |    108.90 ns | 0.018 |    0.00 | 0.0650 |      - |     544 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **16**    | **False** | **TypePair** |  **5,172.44 ns** |    **37.788 ns** |    **51.724 ns** |  **5,167.35 ns** |  **5,109.53 ns** |  **5,242.94 ns** |  **5,236.17 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 16    | False | TypePair |  4,457.45 ns |    10.164 ns |    14.577 ns |  4,459.71 ns |  4,421.96 ns |  4,479.96 ns |  4,474.98 ns |  0.86 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 16    | False | TypePair |    133.28 ns |     9.466 ns |    13.270 ns |    122.89 ns |    120.35 ns |    149.50 ns |    148.73 ns |  0.03 |    0.00 | 0.0889 |      - |     744 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 16    | False | TypePair |    567.94 ns |     4.070 ns |     5.706 ns |    568.16 ns |    556.95 ns |    579.14 ns |    574.47 ns |  0.11 |    0.00 | 0.3386 | 0.0010 |    2832 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 16    | False | TypePair | 19,373.43 ns |    83.761 ns |   120.128 ns | 19,355.66 ns | 19,167.40 ns | 19,721.92 ns | 19,512.04 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 16    | False | TypePair | 16,526.03 ns |    89.829 ns |   128.830 ns | 16,515.29 ns | 16,365.43 ns | 16,668.90 ns | 16,664.52 ns |  0.85 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 16    | False | TypePair |    197.17 ns |     4.448 ns |     6.657 ns |    198.46 ns |    188.06 ns |    204.68 ns |    204.40 ns |  0.01 |    0.00 | 0.0889 |      - |     744 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 16    | False | TypePair |    799.95 ns |    46.843 ns |    68.662 ns |    861.30 ns |    721.46 ns |    869.22 ns |    867.65 ns |  0.04 |    0.00 | 0.4091 |      - |    3424 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **16**    | **False** | **IntPair**  |  **3,043.81 ns** |    **33.572 ns** |    **45.954 ns** |  **3,042.00 ns** |  **2,987.90 ns** |  **3,127.53 ns** |  **3,097.07 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 16    | False | IntPair  |  2,888.24 ns |     6.161 ns |     9.031 ns |  2,886.76 ns |  2,871.87 ns |  2,903.15 ns |  2,900.51 ns |  0.95 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 16    | False | IntPair  |     78.46 ns |     0.554 ns |     0.795 ns |     78.77 ns |     77.15 ns |     79.76 ns |     79.34 ns |  0.03 |    0.00 | 0.0726 | 0.0001 |     608 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 16    | False | IntPair  |    472.91 ns |    25.777 ns |    36.135 ns |    441.09 ns |    436.53 ns |    515.95 ns |    511.77 ns |  0.16 |    0.01 | 0.2913 | 0.0005 |    2440 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 16    | False | IntPair  |  5,285.02 ns |   314.540 ns |   461.049 ns |  5,640.56 ns |  4,789.90 ns |  5,780.05 ns |  5,755.21 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 16    | False | IntPair  |  4,417.30 ns |     8.192 ns |    11.748 ns |  4,417.56 ns |  4,399.40 ns |  4,445.89 ns |  4,430.83 ns |  0.84 |    0.07 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 16    | False | IntPair  |    117.66 ns |     1.172 ns |     1.718 ns |    117.36 ns |    115.10 ns |    121.66 ns |    119.85 ns |  0.02 |    0.00 | 0.0726 |      - |     608 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 16    | False | IntPair  |    571.46 ns |     2.601 ns |     3.730 ns |    570.69 ns |    564.77 ns |    579.58 ns |    576.31 ns |  0.11 |    0.01 | 0.2909 | 0.0010 |    2440 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **16**    | **True**  | **TypePair** |  **6,574.72 ns** |    **19.052 ns** |    **27.926 ns** |  **6,579.63 ns** |  **6,506.74 ns** |  **6,628.69 ns** |  **6,604.43 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 16    | True  | TypePair |  5,561.38 ns |    24.893 ns |    34.074 ns |  5,570.75 ns |  5,513.26 ns |  5,611.27 ns |  5,603.92 ns |  0.85 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 16    | True  | TypePair |    119.00 ns |     0.765 ns |     1.122 ns |    119.10 ns |    117.17 ns |    120.88 ns |    120.25 ns |  0.02 |    0.00 | 0.0889 |      - |     744 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 16    | True  | TypePair |    678.76 ns |     2.651 ns |     3.967 ns |    678.63 ns |    671.20 ns |    686.27 ns |    683.80 ns |  0.10 |    0.00 | 0.4416 | 0.0010 |    3696 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 16    | True  | TypePair | 32,516.98 ns |    79.249 ns |   116.162 ns | 32,501.52 ns | 32,260.05 ns | 32,798.04 ns | 32,645.88 ns | 1.000 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 16    | True  | TypePair | 25,049.27 ns |    39.628 ns |    59.313 ns | 25,056.09 ns | 24,939.95 ns | 25,171.87 ns | 25,129.00 ns | 0.770 |    0.00 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 16    | True  | TypePair |    201.96 ns |     1.035 ns |     1.550 ns |    201.89 ns |    199.17 ns |    204.69 ns |    204.06 ns | 0.006 |    0.00 | 0.0889 |      - |     744 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 16    | True  | TypePair |    747.68 ns |     4.016 ns |     5.630 ns |    747.40 ns |    735.00 ns |    758.87 ns |    753.85 ns | 0.023 |    0.00 | 0.3204 | 0.0010 |    2688 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **16**    | **True**  | **IntPair**  |  **3,407.29 ns** |    **60.856 ns** |    **83.300 ns** |  **3,409.16 ns** |  **3,317.40 ns** |  **3,501.24 ns** |  **3,498.96 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 16    | True  | IntPair  |  3,461.35 ns |     8.868 ns |    12.719 ns |  3,459.78 ns |  3,442.07 ns |  3,494.51 ns |  3,479.17 ns |  1.02 |    0.02 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 16    | True  | IntPair  |     77.86 ns |     0.751 ns |     1.028 ns |     77.55 ns |     76.52 ns |     79.29 ns |     79.05 ns |  0.02 |    0.00 | 0.0726 |      - |     608 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 16    | True  | IntPair  |    512.33 ns |    39.474 ns |    55.337 ns |    557.63 ns |    452.12 ns |    575.55 ns |    568.19 ns |  0.15 |    0.02 | 0.3948 |      - |    3304 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 16    | True  | IntPair  |  5,474.85 ns |    27.238 ns |    39.925 ns |  5,470.80 ns |  5,414.49 ns |  5,552.07 ns |  5,523.45 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 16    | True  | IntPair  |  5,097.28 ns |    15.178 ns |    21.277 ns |  5,098.31 ns |  5,043.59 ns |  5,135.77 ns |  5,124.02 ns |  0.93 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 16    | True  | IntPair  |    116.53 ns |     0.884 ns |     1.210 ns |    116.70 ns |    114.50 ns |    118.28 ns |    117.96 ns |  0.02 |    0.00 | 0.0726 |      - |     608 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 16    | True  | IntPair  |    583.93 ns |    44.437 ns |    62.295 ns |    637.60 ns |    516.90 ns |    649.62 ns |    644.71 ns |  0.11 |    0.01 | 0.3624 | 0.0010 |    3032 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **64**    | **False** | **TypePair** |  **4,954.22 ns** |    **18.661 ns** |    **27.353 ns** |  **4,949.85 ns** |  **4,902.59 ns** |  **4,998.40 ns** |  **4,988.28 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 64    | False | TypePair |  4,332.61 ns |    18.251 ns |    26.752 ns |  4,336.99 ns |  4,290.11 ns |  4,373.99 ns |  4,364.42 ns |  0.87 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 64    | False | TypePair |    479.87 ns |     3.087 ns |     4.327 ns |    479.48 ns |    472.55 ns |    488.13 ns |    485.30 ns |  0.10 |    0.00 | 0.3214 |      - |    2688 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 64    | False | TypePair |  2,285.11 ns |    65.729 ns |    89.971 ns |  2,353.74 ns |  2,180.31 ns |  2,379.80 ns |  2,375.81 ns |  0.46 |    0.02 | 1.2741 | 0.0114 |   10680 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 64    | False | TypePair | 20,086.56 ns |    69.459 ns |   101.813 ns | 20,081.85 ns | 19,892.23 ns | 20,314.14 ns | 20,214.14 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 64    | False | TypePair | 16,134.29 ns |   119.313 ns |   174.888 ns | 16,082.70 ns | 15,923.90 ns | 16,420.93 ns | 16,349.22 ns |  0.80 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 64    | False | TypePair |    835.71 ns |     6.275 ns |     9.198 ns |    834.60 ns |    820.09 ns |    855.36 ns |    846.96 ns |  0.04 |    0.00 | 0.3214 |      - |    2688 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 64    | False | TypePair |  3,094.13 ns |    62.312 ns |    85.293 ns |  3,148.11 ns |  2,976.48 ns |  3,205.03 ns |  3,180.11 ns |  0.15 |    0.00 | 1.2016 | 0.0229 |   10056 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **64**    | **False** | **IntPair**  |  **3,089.42 ns** |    **68.626 ns** |    **98.422 ns** |  **3,099.37 ns** |  **2,979.26 ns** |  **3,196.22 ns** |  **3,190.99 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 64    | False | IntPair  |  2,834.69 ns |    37.124 ns |    53.242 ns |  2,849.92 ns |  2,766.33 ns |  2,894.90 ns |  2,891.62 ns |  0.92 |    0.03 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 64    | False | IntPair  |    284.81 ns |     1.357 ns |     2.031 ns |    284.78 ns |    281.26 ns |    289.03 ns |    287.35 ns |  0.09 |    0.00 | 0.2532 |      - |    2120 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 64    | False | IntPair  |  1,867.94 ns |    76.863 ns |   115.045 ns |  1,864.47 ns |  1,746.36 ns |  2,013.09 ns |  1,992.50 ns |  0.61 |    0.04 | 1.0853 |      - |    9088 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 64    | False | IntPair  |  4,896.63 ns |    16.168 ns |    23.699 ns |  4,897.95 ns |  4,852.21 ns |  4,941.76 ns |  4,926.91 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 64    | False | IntPair  |  4,415.76 ns |    18.371 ns |    25.753 ns |  4,413.47 ns |  4,385.11 ns |  4,506.12 ns |  4,440.32 ns |  0.90 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 64    | False | IntPair  |    440.60 ns |    12.182 ns |    17.856 ns |    454.03 ns |    419.08 ns |    460.11 ns |    459.69 ns |  0.09 |    0.00 | 0.2532 |      - |    2120 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 64    | False | IntPair  |  2,400.95 ns |    19.766 ns |    29.584 ns |  2,407.06 ns |  2,351.53 ns |  2,440.16 ns |  2,436.88 ns |  0.49 |    0.01 | 1.2779 | 0.0191 |   10688 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **64**    | **True**  | **TypePair** |  **7,256.96 ns** |    **77.506 ns** |   **113.607 ns** |  **7,225.63 ns** |  **7,110.62 ns** |  **7,444.16 ns** |  **7,384.52 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 64    | True  | TypePair |  5,987.88 ns |    22.457 ns |    32.208 ns |  5,981.81 ns |  5,941.96 ns |  6,063.92 ns |  6,028.60 ns |  0.83 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 64    | True  | TypePair |    467.20 ns |     3.427 ns |     5.023 ns |    467.39 ns |    457.22 ns |    477.76 ns |    472.97 ns |  0.06 |    0.00 | 0.3214 |      - |    2688 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 64    | True  | TypePair |  2,391.32 ns |   103.363 ns |   144.901 ns |  2,298.89 ns |  2,221.66 ns |  2,559.96 ns |  2,547.34 ns |  0.33 |    0.02 | 1.4648 |      - |   12280 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 64    | True  | TypePair | 32,951.06 ns |   114.728 ns |   164.540 ns | 32,961.47 ns | 32,677.42 ns | 33,246.77 ns | 33,154.87 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 64    | True  | TypePair | 28,648.03 ns |   118.173 ns |   176.876 ns | 28,629.14 ns | 28,372.27 ns | 29,188.27 ns | 28,863.57 ns |  0.87 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 64    | True  | TypePair |    840.02 ns |     5.172 ns |     7.742 ns |    839.76 ns |    826.22 ns |    855.67 ns |    852.51 ns |  0.03 |    0.00 | 0.3214 |      - |    2688 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 64    | True  | TypePair |  3,362.88 ns |    46.490 ns |    66.674 ns |  3,362.60 ns |  3,281.45 ns |  3,464.74 ns |  3,441.65 ns |  0.10 |    0.00 | 1.4648 | 0.0114 |   12280 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| **LookupDictionary** | **MediumRun-.NET 11.0** | **.NET 11.0**      | **64**    | **True**  | **IntPair**  |  **3,432.57 ns** |    **10.023 ns** |    **15.002 ns** |  **3,432.09 ns** |  **3,407.49 ns** |  **3,464.47 ns** |  **3,452.02 ns** |  **1.00** |    **0.00** |      **-** |      **-** |         **-** |          **NA** |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0      | 64    | True  | IntPair  |  3,480.52 ns |    18.345 ns |    25.718 ns |  3,468.33 ns |  3,443.17 ns |  3,512.63 ns |  3,509.33 ns |  1.01 |    0.01 |      - |      - |         - |          NA |
| BuildDictionary  | MediumRun-.NET 11.0 | .NET 11.0      | 64    | True  | IntPair  |    295.87 ns |     4.643 ns |     6.509 ns |    297.51 ns |    286.94 ns |    306.83 ns |    303.59 ns |  0.09 |    0.00 | 0.2532 |      - |    2120 B |          NA |
| BuildFrozen      | MediumRun-.NET 11.0 | .NET 11.0      | 64    | True  | IntPair  |  1,825.08 ns |   115.193 ns |   172.415 ns |  1,823.61 ns |  1,641.61 ns |  2,026.01 ns |  2,004.50 ns |  0.53 |    0.05 | 1.2779 |      - |   10688 B |          NA |
|                  |                     |                |       |       |          |              |              |              |              |              |              |              |       |         |        |        |           |             |
| LookupDictionary | NativeAOT 11.0      | NativeAOT 11.0 | 64    | True  | IntPair  |  5,490.67 ns |    32.866 ns |    48.175 ns |  5,484.52 ns |  5,419.19 ns |  5,589.83 ns |  5,545.04 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| LookupFrozen     | NativeAOT 11.0      | NativeAOT 11.0 | 64    | True  | IntPair  |  5,350.04 ns |   115.287 ns |   157.806 ns |  5,460.74 ns |  5,152.06 ns |  5,535.13 ns |  5,504.81 ns |  0.97 |    0.03 |      - |      - |         - |          NA |
| BuildDictionary  | NativeAOT 11.0      | NativeAOT 11.0 | 64    | True  | IntPair  |    423.57 ns |     1.828 ns |     2.680 ns |    424.48 ns |    418.03 ns |    428.12 ns |    426.54 ns |  0.08 |    0.00 | 0.2532 |      - |    2120 B |          NA |
| BuildFrozen      | NativeAOT 11.0      | NativeAOT 11.0 | 64    | True  | IntPair  |  2,327.22 ns |    45.879 ns |    65.798 ns |  2,367.45 ns |  2,240.68 ns |  2,405.52 ns |  2,400.14 ns |  0.42 |    0.01 | 1.1711 |      - |    9808 B |          NA |

## int keys and FrozenSet<string> (2026-12-01, HX 370, net11)

- Verdict: the old bullet "lookups 2-4x faster, construction 15-20x slower" does not hold for int keys either.
  `FrozenIntKeyBenchmark` looks up every key once: Frozen is 1.04 / 1.10 / 1.12x of `Dictionary` (16 / 256 / 1024
  entries) and building costs 4.3 / 3.5 / 2.8x
- `StringSetBenchmark` probes 64 non-interned strings. Against `HashSet<string>(StringComparer.Ordinal)`,
  `FrozenSet<string>` hits take 1.06 / 0.96 / 0.96 / 0.94x (4 / 16 / 64 / 256 entries) and misses 0.52 / 1.06 / 0.66 /
  1.22x. Building and probing once costs 0.79-1.07x at 4 entries and 2.9-7.4x from 16
- A compile-time `switch` takes 0.29 / 0.37 / 0.63 / 0.58x on hits and 0.60 / 0.65 / 0.99 / 1.13x on misses;
  `StringSetOrChainBenchmark` shows that an `||` chain of 4 equals ties the `switch` (0.26x hit, 0.53x miss)

### FrozenIntKeyBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 80 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method           | Count | Mean        | Error     | StdDev    | Min         | Max         | P90         | Ratio | RatioSD | Gen0   | Code Size | Gen1   | Allocated | Alloc Ratio |
|----------------- |------ |------------:|----------:|----------:|------------:|------------:|------------:|------:|--------:|-------:|----------:|-------:|----------:|------------:|
| **LookupDictionary** | **16**    |    **21.90 ns** |  **0.136 ns** |  **0.195 ns** |    **21.57 ns** |    **22.29 ns** |    **22.14 ns** |  **1.00** |    **0.00** |      **-** |     **430 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | 16    |    22.84 ns |  0.111 ns |  0.160 ns |    22.53 ns |    23.18 ns |    23.04 ns |  1.04 |    0.01 |      - |     275 B |      - |         - |          NA |
| BuildDictionary  | 16    |    41.88 ns |  0.351 ns |  0.525 ns |    40.76 ns |    42.78 ns |    42.47 ns |  1.91 |    0.03 | 0.0564 |   1,280 B |      - |     472 B |          NA |
| BuildFrozen      | 16    |   179.39 ns |  1.191 ns |  1.708 ns |   176.02 ns |   183.24 ns |   180.84 ns |  8.19 |    0.11 | 0.1404 |   7,529 B | 0.0002 |    1176 B |          NA |
|                  |       |             |           |           |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **256**   |   **340.55 ns** |  **2.007 ns** |  **2.814 ns** |   **334.82 ns** |   **345.56 ns** |   **344.03 ns** |  **1.00** |    **0.00** |      **-** |     **440 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | 256   |   374.51 ns |  3.381 ns |  4.740 ns |   366.05 ns |   384.07 ns |   380.17 ns |  1.10 |    0.02 |      - |     289 B |      - |         - |          NA |
| BuildDictionary  | 256   |   605.80 ns |  4.178 ns |  6.124 ns |   594.91 ns |   619.36 ns |   613.92 ns |  1.78 |    0.02 | 0.7162 |   1,227 B | 0.0153 |    5992 B |          NA |
| BuildFrozen      | 256   | 2,134.08 ns | 20.769 ns | 31.086 ns | 2,072.79 ns | 2,203.40 ns | 2,170.77 ns |  6.27 |    0.10 | 1.7204 |   7,611 B | 0.0381 |   14408 B |          NA |
|                  |       |             |           |           |             |             |             |       |         |        |           |        |           |             |
| **LookupDictionary** | **1024**  | **1,331.71 ns** |  **6.548 ns** |  **9.179 ns** | **1,312.04 ns** | **1,350.33 ns** | **1,341.30 ns** |  **1.00** |    **0.00** |      **-** |     **425 B** |      **-** |         **-** |          **NA** |
| LookupFrozen     | 1024  | 1,486.49 ns |  9.743 ns | 14.282 ns | 1,460.94 ns | 1,520.72 ns | 1,505.88 ns |  1.12 |    0.01 |      - |     289 B |      - |         - |          NA |
| BuildDictionary  | 1024  | 2,779.86 ns | 31.379 ns | 45.003 ns | 2,696.06 ns | 2,896.08 ns | 2,838.93 ns |  2.09 |    0.04 | 2.6512 |   1,249 B | 0.2022 |   22192 B |          NA |
| BuildFrozen      | 1024  | 7,726.71 ns | 51.140 ns | 76.544 ns | 7,606.20 ns | 7,895.16 ns | 7,827.41 ns |  5.80 |    0.07 | 6.8588 |   4,519 B | 0.7553 |   57392 B |          NA |

### StringSetBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 80 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                 | Count | Hit   | Mean        | Error     | StdDev    | Median      | Min          | Max         | P90         | Ratio | RatioSD | Gen0   | Code Size | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------ |------ |------------:|----------:|----------:|------------:|-------------:|------------:|------------:|------:|--------:|-------:|----------:|-------:|----------:|------------:|
| **HashSetContains**        | **4**     | **False** |    **245.8 ns** |   **0.94 ns** |   **1.35 ns** |    **245.9 ns** |    **243.25 ns** |    **248.9 ns** |    **247.7 ns** |  **1.00** |    **0.00** |      **-** |     **493 B** |      **-** |         **-** |          **NA** |
| FrozenSetContains      | 4     | False |    127.4 ns |   1.44 ns |   2.02 ns |    127.9 ns |    124.24 ns |    131.4 ns |    129.7 ns |  0.52 |    0.01 |      - |     815 B |      - |         - |          NA |
| SwitchContains         | 4     | False |    146.2 ns |   0.98 ns |   1.40 ns |    146.2 ns |    144.14 ns |    149.0 ns |    148.1 ns |  0.59 |    0.01 |      - |     321 B |      - |         - |          NA |
| HashSetBuildAndProbe   | 4     | False |    295.5 ns |   2.55 ns |   3.41 ns |    295.3 ns |    290.99 ns |    305.3 ns |    299.2 ns |  1.20 |    0.02 | 0.0305 |   6,865 B |      - |     256 B |          NA |
| FrozenSetBuildAndProbe | 4     | False |    317.5 ns |   2.49 ns |   3.41 ns |    316.9 ns |    313.97 ns |    326.8 ns |    321.4 ns |  1.29 |    0.02 | 0.0496 |   6,992 B |      - |     416 B |          NA |
|                        |       |       |             |           |           |             |              |             |             |       |         |        |           |        |           |             |
| **HashSetContains**        | **4**     | **True**  |    **436.7 ns** |   **2.37 ns** |   **3.39 ns** |    **436.4 ns** |    **429.83 ns** |    **443.3 ns** |    **441.5 ns** |  **1.00** |    **0.00** |      **-** |   **1,191 B** |      **-** |         **-** |          **NA** |
| FrozenSetContains      | 4     | True  |    463.7 ns |  12.40 ns |  17.78 ns |    460.8 ns |    445.26 ns |    507.2 ns |    496.2 ns |  1.06 |    0.04 |      - |     792 B |      - |         - |          NA |
| SwitchContains         | 4     | True  |    125.4 ns |   0.56 ns |   0.77 ns |    125.2 ns |    124.53 ns |    127.3 ns |    126.5 ns |  0.29 |    0.00 |      - |     325 B |      - |         - |          NA |
| HashSetBuildAndProbe   | 4     | True  |    496.9 ns |   2.35 ns |   3.21 ns |    496.8 ns |    489.36 ns |    504.6 ns |    500.4 ns |  1.14 |    0.01 | 0.0305 |   7,705 B |      - |     256 B |          NA |
| FrozenSetBuildAndProbe | 4     | True  |    392.4 ns |   1.86 ns |   2.79 ns |    392.2 ns |    386.47 ns |    398.2 ns |    395.9 ns |  0.90 |    0.01 | 0.0496 |   7,002 B |      - |     416 B |          NA |
|                        |       |       |             |           |           |             |              |             |             |       |         |        |           |        |           |             |
| **HashSetContains**        | **16**    | **False** |    **174.4 ns** |   **0.89 ns** |   **1.33 ns** |    **174.1 ns** |    **172.37 ns** |    **177.0 ns** |    **176.0 ns** |  **1.00** |    **0.00** |      **-** |     **495 B** |      **-** |         **-** |          **NA** |
| FrozenSetContains      | 16    | False |    185.6 ns |   0.96 ns |   1.43 ns |    185.6 ns |    182.55 ns |    188.1 ns |    187.3 ns |  1.06 |    0.01 |      - |     384 B |      - |         - |          NA |
| SwitchContains         | 16    | False |    112.6 ns |   7.99 ns |  10.94 ns |    118.8 ns |     99.37 ns |    124.9 ns |    123.7 ns |  0.65 |    0.06 |      - |   1,283 B |      - |         - |          NA |
| HashSetBuildAndProbe   | 16    | False |    261.9 ns |   1.74 ns |   2.61 ns |    261.5 ns |    256.10 ns |    267.4 ns |    265.3 ns |  1.50 |    0.02 | 0.0544 |   6,838 B |      - |     456 B |          NA |
| FrozenSetBuildAndProbe | 16    | False |  1,055.0 ns |   8.00 ns |  11.48 ns |  1,056.5 ns |  1,033.72 ns |  1,077.2 ns |  1,067.7 ns |  6.05 |    0.08 | 0.2632 |   7,138 B |      - |    2208 B |          NA |
|                        |       |       |             |           |           |             |              |             |             |       |         |        |           |        |           |             |
| **HashSetContains**        | **16**    | **True**  |    **302.8 ns** |   **2.74 ns** |   **4.09 ns** |    **302.6 ns** |    **296.96 ns** |    **312.3 ns** |    **307.7 ns** |  **1.00** |    **0.00** |      **-** |   **1,193 B** |      **-** |         **-** |          **NA** |
| FrozenSetContains      | 16    | True  |    289.9 ns |   2.58 ns |   3.79 ns |    289.8 ns |    283.79 ns |    296.9 ns |    294.8 ns |  0.96 |    0.02 |      - |   1,128 B |      - |         - |          NA |
| SwitchContains         | 16    | True  |    112.8 ns |   5.47 ns |   7.49 ns |    107.1 ns |    104.94 ns |    121.4 ns |    121.0 ns |  0.37 |    0.02 |      - |     961 B |      - |         - |          NA |
| HashSetBuildAndProbe   | 16    | True  |    394.5 ns |   2.74 ns |   4.10 ns |    394.5 ns |    387.92 ns |    402.2 ns |    400.3 ns |  1.30 |    0.02 | 0.0544 |   7,686 B |      - |     456 B |          NA |
| FrozenSetBuildAndProbe | 16    | True  |  1,159.5 ns |   9.41 ns |  14.09 ns |  1,159.5 ns |  1,134.26 ns |  1,190.1 ns |  1,176.2 ns |  3.83 |    0.07 | 0.2632 |  29,689 B |      - |    2208 B |          NA |
|                        |       |       |             |           |           |             |              |             |             |       |         |        |           |        |           |             |
| **HashSetContains**        | **64**    | **False** |    **180.3 ns** |   **0.72 ns** |   **1.04 ns** |    **180.4 ns** |    **178.43 ns** |    **183.1 ns** |    **181.6 ns** |  **1.00** |    **0.00** |      **-** |     **495 B** |      **-** |         **-** |          **NA** |
| FrozenSetContains      | 64    | False |    119.9 ns |   0.83 ns |   1.19 ns |    119.5 ns |    118.46 ns |    123.5 ns |    121.6 ns |  0.67 |    0.01 |      - |     385 B |      - |         - |          NA |
| SwitchContains         | 64    | False |    179.2 ns |   0.85 ns |   1.21 ns |    179.1 ns |    176.97 ns |    181.2 ns |    180.7 ns |  0.99 |    0.01 |      - |   3,057 B |      - |         - |          NA |
| HashSetBuildAndProbe   | 64    | False |    507.1 ns |   5.95 ns |   8.73 ns |    506.2 ns |    496.52 ns |    532.7 ns |    516.6 ns |  2.81 |    0.05 | 0.1831 |   6,834 B | 0.0010 |    1536 B |          NA |
| FrozenSetBuildAndProbe | 64    | False |  2,730.1 ns |  20.27 ns |  29.06 ns |  2,732.7 ns |  2,662.56 ns |  2,793.3 ns |  2,759.2 ns | 15.14 |    0.18 | 0.9232 |   7,148 B | 0.0038 |    7728 B |          NA |
|                        |       |       |             |           |           |             |              |             |             |       |         |        |           |        |           |             |
| **HashSetContains**        | **64**    | **True**  |    **308.4 ns** |   **2.41 ns** |   **3.61 ns** |    **309.2 ns** |    **301.07 ns** |    **314.2 ns** |    **313.2 ns** |  **1.00** |    **0.00** |      **-** |   **1,188 B** |      **-** |         **-** |          **NA** |
| FrozenSetContains      | 64    | True  |    294.7 ns |   2.37 ns |   3.47 ns |    294.1 ns |    289.91 ns |    304.8 ns |    299.0 ns |  0.96 |    0.02 |      - |   1,129 B |      - |         - |          NA |
| SwitchContains         | 64    | True  |    194.1 ns |   1.55 ns |   2.27 ns |    194.1 ns |    189.35 ns |    198.1 ns |    196.7 ns |  0.63 |    0.01 |      - |   6,258 B |      - |         - |          NA |
| HashSetBuildAndProbe   | 64    | True  |    633.1 ns |   4.64 ns |   6.65 ns |    632.0 ns |    623.75 ns |    646.9 ns |    642.4 ns |  2.05 |    0.03 | 0.1831 |   7,667 B | 0.0010 |    1536 B |          NA |
| FrozenSetBuildAndProbe | 64    | True  |  2,884.2 ns |  16.74 ns |  24.00 ns |  2,887.6 ns |  2,832.21 ns |  2,927.8 ns |  2,908.9 ns |  9.35 |    0.13 | 0.9232 |  29,720 B | 0.0038 |    7728 B |          NA |
|                        |       |       |             |           |           |             |              |             |             |       |         |        |           |        |           |             |
| **HashSetContains**        | **256**   | **False** |    **166.1 ns** |   **0.60 ns** |   **0.89 ns** |    **166.1 ns** |    **164.01 ns** |    **168.1 ns** |    **167.2 ns** |  **1.00** |    **0.00** |      **-** |     **495 B** |      **-** |         **-** |          **NA** |
| FrozenSetContains      | 256   | False |    202.9 ns |   0.95 ns |   1.37 ns |    202.8 ns |    200.62 ns |    205.6 ns |    204.9 ns |  1.22 |    0.01 |      - |     384 B |      - |         - |          NA |
| SwitchContains         | 256   | False |    186.9 ns |   0.99 ns |   1.46 ns |    187.0 ns |    183.77 ns |    190.0 ns |    188.5 ns |  1.13 |    0.01 |      - |  11,897 B |      - |         - |          NA |
| HashSetBuildAndProbe   | 256   | False |  1,464.3 ns |  12.94 ns |  19.37 ns |  1,466.1 ns |  1,424.90 ns |  1,505.6 ns |  1,486.6 ns |  8.82 |    0.12 | 0.7133 |   7,362 B | 0.0153 |    5976 B |          NA |
| FrozenSetBuildAndProbe | 256   | False | 10,872.7 ns | 532.61 ns | 797.19 ns | 10,816.3 ns |  9,926.48 ns | 12,034.0 ns | 11,786.3 ns | 65.47 |    4.73 | 3.6926 |  27,755 B | 0.0916 |   30912 B |          NA |
|                        |       |       |             |           |           |             |              |             |             |       |         |        |           |        |           |             |
| **HashSetContains**        | **256**   | **True**  |    **338.4 ns** |   **2.57 ns** |   **3.84 ns** |    **338.7 ns** |    **331.32 ns** |    **345.6 ns** |    **342.5 ns** |  **1.00** |    **0.00** |      **-** |   **1,199 B** |      **-** |         **-** |          **NA** |
| FrozenSetContains      | 256   | True  |    317.3 ns |   2.40 ns |   3.51 ns |    317.7 ns |    310.50 ns |    326.7 ns |    320.5 ns |  0.94 |    0.01 |      - |   1,126 B |      - |         - |          NA |
| SwitchContains         | 256   | True  |    196.3 ns |   2.53 ns |   3.78 ns |    196.7 ns |    189.62 ns |    203.6 ns |    201.5 ns |  0.58 |    0.01 |      - |  15,591 B |      - |         - |          NA |
| HashSetBuildAndProbe   | 256   | True  |  1,616.2 ns |   6.79 ns |   9.29 ns |  1,617.6 ns |  1,599.86 ns |  1,640.1 ns |  1,625.4 ns |  4.78 |    0.06 | 0.7133 |   8,160 B | 0.0153 |    5976 B |          NA |
| FrozenSetBuildAndProbe | 256   | True  | 11,741.1 ns | 136.45 ns | 204.23 ns | 11,694.2 ns | 11,473.07 ns | 12,323.8 ns | 11,989.7 ns | 34.70 |    0.71 | 3.6926 |  27,692 B | 0.0916 |   30912 B |          NA |

### StringSetOrChainBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 80 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method            | Hit   | Mean      | Error    | StdDev   | Min       | Max       | P90       | Ratio | Code Size | Allocated | Alloc Ratio |
|------------------ |------ |----------:|---------:|---------:|----------:|----------:|----------:|------:|----------:|----------:|------------:|
| **HashSetContains**   | **False** | **159.80 ns** | **1.007 ns** | **1.507 ns** | **157.15 ns** | **163.02 ns** | **161.50 ns** |  **1.00** |     **464 B** |         **-** |          **NA** |
| FrozenSetContains | False |  86.27 ns | 0.432 ns | 0.633 ns |  85.32 ns |  87.78 ns |  86.93 ns |  0.54 |     769 B |         - |          NA |
| SwitchContains    | False |  86.39 ns | 0.756 ns | 1.131 ns |  84.47 ns |  89.58 ns |  87.95 ns |  0.54 |     251 B |         - |          NA |
| OrChainContains   | False |  84.21 ns | 0.416 ns | 0.623 ns |  83.14 ns |  85.53 ns |  84.82 ns |  0.53 |     251 B |         - |          NA |
|                   |       |           |          |          |           |           |           |       |           |           |             |
| **HashSetContains**   | **True**  | **274.21 ns** | **1.623 ns** | **2.429 ns** | **268.51 ns** | **278.02 ns** | **277.35 ns** |  **1.00** |   **1,142 B** |         **-** |          **NA** |
| FrozenSetContains | True  | 306.33 ns | 2.086 ns | 3.122 ns | 300.47 ns | 312.09 ns | 310.08 ns |  1.12 |     746 B |         - |          NA |
| SwitchContains    | True  |  74.74 ns | 0.395 ns | 0.567 ns |  73.81 ns |  76.10 ns |  75.48 ns |  0.27 |     255 B |         - |          NA |
| OrChainContains   | True  |  71.80 ns | 0.305 ns | 0.446 ns |  70.88 ns |  72.82 ns |  72.36 ns |  0.26 |     255 B |         - |          NA |

## net11 / net10 re-verification of the build side (2026-11-18, HX 370)

- Verdict: unchanged. Building a `FrozenDictionary` is not cheaper on net11
- Build ratio against `Dictionary`: 9.4 / 7.6 / 5.4x on net10 and 10.7 / 8.3 / 5.5x on net11 (16 / 256 / 1024 entries);
  allocation is identical on both (2,584 / 35,416 / 122,344 B)
- The net11 pre-sizing of the temporary dictionary (#128300) applies to one source shape only: a count-known
  sequence of `KeyValuePair` passed without selectors (803 → 495 KB and 217 → 191 μs at 4,096 entries). The selector
  overload used by `FrozenBuildBenchmark` already allocated that little on net10, and a sequence of unknown count
  (an iterator) is unchanged. See "Build by source shape" below
- The lookup side was not re-measured; "1.19x slower lookup at 1024" below stands

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 69.27 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method          | Job                 | Runtime   | Count | Mean         | Error      | StdDev     | Min          | Max          | P90          | Ratio | RatioSD | Code Size | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |-------------------- |---------- |------ |-------------:|-----------:|-----------:|-------------:|-------------:|-------------:|------:|--------:|----------:|--------:|-------:|----------:|------------:|
| **BuildDictionary** | **.NET 10.0**           | **.NET 10.0** | **16**    |     **83.02 ns** |   **0.679 ns** |   **0.952 ns** |     **81.24 ns** |     **84.64 ns** |     **84.11 ns** |  **1.00** |    **0.00** |   **4,946 B** |  **0.0631** |      **-** |     **528 B** |        **1.00** |
| BuildFrozen     | .NET 10.0           | .NET 10.0 | 16    |    779.57 ns |   5.970 ns |   8.750 ns |    765.41 ns |    801.18 ns |    791.75 ns |  9.39 |    0.15 |  13,657 B |  0.3080 |      - |    2584 B |        4.89 |
|                 |                     |           |       |              |            |            |              |              |              |       |         |           |         |        |           |             |
| BuildDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 16    |     82.78 ns |   0.420 ns |   0.602 ns |     82.04 ns |     84.12 ns |     83.70 ns |  1.00 |    0.00 |   5,481 B |  0.0631 |      - |     528 B |        1.00 |
| BuildFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 16    |    886.91 ns |   7.101 ns |  10.628 ns |    872.35 ns |    918.06 ns |    897.91 ns | 10.71 |    0.15 |  14,034 B |  0.3080 | 0.0010 |    2584 B |        4.89 |
|                 |                     |           |       |              |            |            |              |              |              |       |         |           |         |        |           |             |
| **BuildDictionary** | **.NET 10.0**           | **.NET 10.0** | **256**   |  **1,350.88 ns** |   **9.452 ns** |  **13.854 ns** |  **1,326.81 ns** |  **1,387.32 ns** |  **1,368.49 ns** |  **1.00** |    **0.00** |   **5,313 B** |  **0.9880** | **0.0038** |    **8256 B** |        **1.00** |
| BuildFrozen     | .NET 10.0           | .NET 10.0 | 256   | 10,329.55 ns | 198.110 ns | 284.124 ns |  9,962.16 ns | 10,675.37 ns | 10,656.62 ns |  7.65 |    0.22 |  14,417 B |  4.2267 | 0.2441 |   35416 B |        4.29 |
|                 |                     |           |       |              |            |            |              |              |              |       |         |           |         |        |           |             |
| BuildDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 256   |  1,360.82 ns |   5.985 ns |   8.958 ns |  1,346.67 ns |  1,382.20 ns |  1,372.88 ns |  1.00 |    0.00 |   5,833 B |  0.9880 | 0.0038 |    8256 B |        1.00 |
| BuildFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 256   | 11,266.02 ns |  49.089 ns |  65.532 ns | 11,176.84 ns | 11,486.40 ns | 11,337.83 ns |  8.28 |    0.07 |  14,946 B |  4.2267 |      - |   35416 B |        4.29 |
|                 |                     |           |       |              |            |            |              |              |              |       |         |           |         |        |           |             |
| **BuildDictionary** | **.NET 10.0**           | **.NET 10.0** | **1024**  |  **5,883.97 ns** |  **19.527 ns** |  **28.005 ns** |  **5,819.93 ns** |  **5,935.54 ns** |  **5,916.66 ns** |  **1.00** |    **0.00** |   **4,956 B** |  **3.6850** |      **-** |   **30936 B** |        **1.00** |
| BuildFrozen     | .NET 10.0           | .NET 10.0 | 1024  | 31,702.82 ns | 133.637 ns | 182.924 ns | 31,369.38 ns | 32,104.58 ns | 31,982.79 ns |  5.39 |    0.04 |  13,592 B | 14.5874 | 1.4038 |  122344 B |        3.95 |
|                 |                     |           |       |              |            |            |              |              |              |       |         |           |         |        |           |             |
| BuildDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 1024  |  5,971.99 ns |  26.196 ns |  37.570 ns |  5,903.48 ns |  6,053.27 ns |  6,018.62 ns |  1.00 |    0.00 |   5,485 B |  3.6850 |      - |   30936 B |        1.00 |
| BuildFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 1024  | 33,143.49 ns | 287.081 ns | 402.447 ns | 32,436.01 ns | 33,870.61 ns | 33,610.75 ns |  5.55 |    0.07 |  13,992 B | 14.5874 | 1.5869 |  122344 B |        3.95 |

### Build by source shape (FrozenBuildSourceBenchmark)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 69.55 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method                | Job                 | Runtime   | Count | Mean       | Error     | StdDev     | Median     | Min        | Max        | P90        | Ratio | RatioSD | Code Size | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------- |-------------------- |---------- |------ |-----------:|----------:|-----------:|-----------:|-----------:|-----------:|-----------:|------:|--------:|----------:|--------:|--------:|--------:|----------:|------------:|
| **ArrayWithSelectors**    | **.NET 10.0**           | **.NET 10.0** | **256**   |  **10.318 μs** | **0.2884 μs** |  **0.4227 μs** |  **10.068 μs** |   **9.770 μs** |  **10.946 μs** |  **10.801 μs** |  **1.00** |    **0.00** |  **14,451 B** |  **4.2267** |  **0.2441** |       **-** |  **34.59 KB** |        **1.00** |
| ArrayOfPairs          | .NET 10.0           | .NET 10.0 | 256   |  10.801 μs | 0.0773 μs |  0.1084 μs |  10.812 μs |  10.643 μs |  11.001 μs |  10.938 μs |  1.05 |    0.04 |   5,687 B |  5.9052 |  0.3357 |       - |  48.23 KB |        1.39 |
| IteratorWithSelectors | .NET 10.0           | .NET 10.0 | 256   |  13.723 μs | 0.2035 μs |  0.2853 μs |  13.685 μs |  13.333 μs |  14.641 μs |  13.954 μs |  1.33 |    0.06 |  10,155 B |  5.9052 |  0.3815 |       - |   48.3 KB |        1.40 |
| IteratorOfPairs       | .NET 10.0           | .NET 10.0 | 256   |  10.981 μs | 0.1291 μs |  0.1892 μs |  10.903 μs |  10.717 μs |  11.281 μs |  11.259 μs |  1.07 |    0.05 |   5,901 B |  5.9052 |  0.3357 |       - |  48.23 KB |        1.39 |
| FromDictionary        | .NET 10.0           | .NET 10.0 | 256   |   8.970 μs | 0.1267 μs |  0.1858 μs |   8.998 μs |   8.734 μs |   9.411 μs |   9.237 μs |  0.87 |    0.04 |   4,030 B |  3.2196 |  0.1221 |       - |   26.4 KB |        0.76 |
|                       |                     |           |       |            |           |            |            |            |            |            |       |         |           |         |         |         |           |             |
| ArrayWithSelectors    | MediumRun-.NET 11.0 | .NET 11.0 | 256   |  10.243 μs | 0.0486 μs |  0.0665 μs |  10.248 μs |  10.124 μs |  10.339 μs |  10.325 μs |  1.00 |    0.00 |   5,730 B |  4.2267 |       - |       - |  34.59 KB |        1.00 |
| ArrayOfPairs          | MediumRun-.NET 11.0 | .NET 11.0 | 256   |  10.775 μs | 0.2074 μs |  0.2908 μs |  10.957 μs |  10.380 μs |  11.129 μs |  11.086 μs |  1.05 |    0.03 |   5,166 B |  4.2267 |  0.2441 |       - |  34.59 KB |        1.00 |
| IteratorWithSelectors | MediumRun-.NET 11.0 | .NET 11.0 | 256   |  13.158 μs | 0.0605 μs |  0.0906 μs |  13.159 μs |  13.008 μs |  13.317 μs |  13.274 μs |  1.28 |    0.01 |   9,627 B |  5.9052 |       - |       - |   48.3 KB |        1.40 |
| IteratorOfPairs       | MediumRun-.NET 11.0 | .NET 11.0 | 256   |  11.412 μs | 0.0756 μs |  0.1108 μs |  11.420 μs |  11.183 μs |  11.630 μs |  11.531 μs |  1.11 |    0.01 |   5,698 B |  5.9052 |       - |       - |   48.3 KB |        1.40 |
| FromDictionary        | MediumRun-.NET 11.0 | .NET 11.0 | 256   |   9.259 μs | 0.1832 μs |  0.2686 μs |   9.438 μs |   8.875 μs |   9.607 μs |   9.545 μs |  0.90 |    0.03 |   1,181 B |  3.2349 |       - |       - |   26.4 KB |        0.76 |
|                       |                     |           |       |            |           |            |            |            |            |            |       |         |           |         |         |         |           |             |
| **ArrayWithSelectors**    | **.NET 10.0**           | **.NET 10.0** | **4096**  | **185.782 μs** | **2.1131 μs** |  **2.9623 μs** | **186.108 μs** | **180.826 μs** | **191.101 μs** | **189.833 μs** |  **1.00** |    **0.00** |  **13,624 B** | **73.7305** | **36.8652** | **36.8652** | **495.46 KB** |        **1.00** |
| ArrayOfPairs          | .NET 10.0           | .NET 10.0 | 4096  | 217.128 μs | 3.6190 μs |  5.3047 μs | 215.405 μs | 209.488 μs | 225.692 μs | 223.514 μs |  1.17 |    0.03 |   4,654 B | 90.8203 | 90.8203 | 90.8203 | 803.34 KB |        1.62 |
| IteratorWithSelectors | .NET 10.0           | .NET 10.0 | 4096  | 268.968 μs | 2.8363 μs |  4.0678 μs | 267.355 μs | 263.951 μs | 281.492 μs | 273.387 μs |  1.45 |    0.03 |   9,889 B | 90.8203 | 90.8203 | 90.8203 | 803.41 KB |        1.62 |
| IteratorOfPairs       | .NET 10.0           | .NET 10.0 | 4096  | 224.484 μs | 1.1060 μs |  1.5505 μs | 224.280 μs | 221.681 μs | 227.868 μs | 226.199 μs |  1.21 |    0.02 |   4,895 B | 90.8203 | 90.8203 | 90.8203 | 803.34 KB |        1.62 |
| FromDictionary        | .NET 10.0           | .NET 10.0 | 4096  | 115.730 μs | 0.8124 μs |  1.1651 μs | 115.507 μs | 114.028 μs | 119.588 μs | 116.821 μs |  0.62 |    0.01 |   3,671 B | 44.1895 | 11.7188 |       - |  362.3 KB |        0.73 |
|                       |                     |           |       |            |           |            |            |            |            |            |       |         |           |         |         |         |           |             |
| ArrayWithSelectors    | MediumRun-.NET 11.0 | .NET 11.0 | 4096  | 184.222 μs | 1.4743 μs |  2.1144 μs | 183.811 μs | 181.524 μs | 189.291 μs | 187.373 μs |  1.00 |    0.00 |   7,419 B | 73.7305 | 36.8652 | 36.8652 | 495.46 KB |        1.00 |
| ArrayOfPairs          | MediumRun-.NET 11.0 | .NET 11.0 | 4096  | 191.164 μs | 1.1369 μs |  1.6665 μs | 190.970 μs | 188.505 μs | 195.349 μs | 193.200 μs |  1.04 |    0.01 |   5,147 B | 73.7305 | 36.8652 | 36.8652 | 495.46 KB |        1.00 |
| IteratorWithSelectors | MediumRun-.NET 11.0 | .NET 11.0 | 4096  | 268.605 μs | 1.1125 μs |  1.5596 μs | 268.140 μs | 266.647 μs | 272.897 μs | 270.631 μs |  1.46 |    0.02 |  10,369 B | 90.8203 | 90.8203 | 90.8203 | 803.41 KB |        1.62 |
| IteratorOfPairs       | MediumRun-.NET 11.0 | .NET 11.0 | 4096  | 254.541 μs | 7.3656 μs | 10.5635 μs | 253.483 μs | 239.579 μs | 268.598 μs | 267.077 μs |  1.38 |    0.06 |   6,143 B | 90.8203 | 90.8203 | 90.8203 | 803.41 KB |        1.62 |
| FromDictionary        | MediumRun-.NET 11.0 | .NET 11.0 | 4096  | 126.972 μs | 2.1018 μs |  3.0143 μs | 127.850 μs | 122.804 μs | 132.339 μs | 131.137 μs |  0.69 |    0.02 |   4,366 B | 44.1895 | 11.7188 |       - |  362.3 KB |        0.73 |

### Lookup side (FrozenLookupBenchmark)

- `Dictionary` got 5-8% faster on net11 and `FrozenDictionary` did not, so Frozen is 1.06 / 1.05 / **1.22x** of Dictionary at 16 / 256 / 1024 entries (1.03 / 0.99 / 1.12x on net10). The rejection reason gets stronger

#### FrozenLookupBenchmark

net10 → net11 per row:

| Method | Count | net10 | net11 | net11/net10 | Alloc net10 → net11 | Code net10 → net11 |
|---|---|---|---|---|---|---|
| LookupDictionary | 16 | 72.75 ns | 68.70 ns | 0.94 | - → - | 1,200 B → 1,159 B |
| LookupFrozen | 16 | 74.85 ns | 72.90 ns | 0.97 | - → - | 956 B → 905 B |
| LookupDictionary | 256 | 1,282.11 ns | 1,219.11 ns | 0.95 | - → - | 1,203 B → 1,181 B |
| LookupFrozen | 256 | 1,273.76 ns | 1,281.95 ns | 1.01 | - → - | 945 B → 905 B |
| LookupDictionary | 1024 | 5,118.06 ns | 4,709.55 ns | 0.92 | - → - | 1,186 B → 1,154 B |
| LookupFrozen | 1024 | 5,720.62 ns | 5,729.87 ns | 1.00 | - → - | 948 B → 908 B |

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 95.62 GB Total, 70.81 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  .NET 10.0           : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method           | Job                 | Runtime   | Count | Mean        | Error     | StdDev    | Min         | Max         | P90         | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |-------------------- |---------- |------ |------------:|----------:|----------:|------------:|------------:|------------:|------:|--------:|----------:|----------:|------------:|
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **16**    |    **72.75 ns** |  **0.516 ns** |  **0.772 ns** |    **71.16 ns** |    **74.38 ns** |    **73.77 ns** |  **1.00** |    **0.00** |   **1,200 B** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 16    |    74.85 ns |  0.840 ns |  1.149 ns |    72.93 ns |    76.63 ns |    76.07 ns |  1.03 |    0.02 |     956 B |         - |          NA |
|                  |                     |           |       |             |           |           |             |             |             |       |         |           |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 16    |    68.70 ns |  0.288 ns |  0.414 ns |    67.90 ns |    69.70 ns |    69.14 ns |  1.00 |    0.00 |   1,159 B |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 16    |    72.90 ns |  0.451 ns |  0.661 ns |    72.07 ns |    74.92 ns |    73.66 ns |  1.06 |    0.01 |     905 B |         - |          NA |
|                  |                     |           |       |             |           |           |             |             |             |       |         |           |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **256**   | **1,282.11 ns** | **16.669 ns** | **24.949 ns** | **1,249.76 ns** | **1,335.75 ns** | **1,316.59 ns** |  **1.00** |    **0.00** |   **1,203 B** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 256   | 1,273.76 ns |  6.719 ns | 10.056 ns | 1,260.21 ns | 1,305.20 ns | 1,285.58 ns |  0.99 |    0.02 |     945 B |         - |          NA |
|                  |                     |           |       |             |           |           |             |             |             |       |         |           |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 256   | 1,219.11 ns |  4.012 ns |  5.355 ns | 1,206.35 ns | 1,226.31 ns | 1,224.19 ns |  1.00 |    0.00 |   1,181 B |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 256   | 1,281.95 ns |  7.866 ns | 11.774 ns | 1,265.65 ns | 1,304.10 ns | 1,299.98 ns |  1.05 |    0.01 |     905 B |         - |          NA |
|                  |                     |           |       |             |           |           |             |             |             |       |         |           |           |             |
| **LookupDictionary** | **.NET 10.0**           | **.NET 10.0** | **1024**  | **5,118.06 ns** | **30.208 ns** | **44.278 ns** | **5,040.66 ns** | **5,218.52 ns** | **5,197.27 ns** |  **1.00** |    **0.00** |   **1,186 B** |         **-** |          **NA** |
| LookupFrozen     | .NET 10.0           | .NET 10.0 | 1024  | 5,720.62 ns | 29.095 ns | 42.647 ns | 5,649.06 ns | 5,795.08 ns | 5,775.08 ns |  1.12 |    0.01 |     948 B |         - |          NA |
|                  |                     |           |       |             |           |           |             |             |             |       |         |           |           |             |
| LookupDictionary | MediumRun-.NET 11.0 | .NET 11.0 | 1024  | 4,709.55 ns | 25.533 ns | 37.426 ns | 4,661.26 ns | 4,822.71 ns | 4,746.97 ns |  1.00 |    0.00 |   1,154 B |         - |          NA |
| LookupFrozen     | MediumRun-.NET 11.0 | .NET 11.0 | 1024  | 5,729.87 ns | 24.720 ns | 36.234 ns | 5,660.10 ns | 5,798.92 ns | 5,765.44 ns |  1.22 |    0.01 |     908 B |         - |          NA |

## Earlier record

- Verdict: conditional - and for string keys the condition is NOT met at any measured size (16 / 256 / 1024)
- Build: 10.0x slower at 16 entries (82 -> 817 ns), 8.5x at 256 (1,309 -> 11,091 ns), 5.3x at 1024 (6.2 -> 32.5 us, allocation 122 KB)
- Lookup (non-interned probes): 1.07x at 16, 0.97x at 256 (CIs overlap = no measurable advantage); **1.19x SLOWER at 1024** (5,970 vs 5,031 ns, non-overlapping CIs)
- Scale does not rescue the trade-off: the larger the table, the worse the lookup side gets relative to Dictionary
- With no lookup win anywhere, the 5-10x build cost never amortizes: keep Dictionary for string keys, or use a domain-specific table (COL-04 sampled hash: 0.60-0.62x)
- Consistent with R-08 (unconditional Frozen adoption rejected)

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method          | Count | Mean         | Error      | StdDev     | Min          | Max          | P90          | Ratio | RatioSD | Gen0    | Code Size | Gen1   | Allocated | Alloc Ratio |
|---------------- |------ |-------------:|-----------:|-----------:|-------------:|-------------:|-------------:|------:|--------:|--------:|----------:|-------:|----------:|------------:|
| **BuildDictionary** | **16**    |     **81.82 ns** |   **0.677 ns** |   **1.013 ns** |     **78.25 ns** |     **83.16 ns** |     **83.01 ns** |  **1.00** |    **0.02** |  **0.0726** |   **7,225 B** |      **-** |     **608 B** |        **1.00** |
| BuildFrozen     | 16    |    817.16 ns |   6.097 ns |   9.125 ns |    797.06 ns |    828.53 ns |    827.13 ns |  9.99 |    0.17 |  0.3080 |  43,353 B |      - |    2584 B |        4.25 |
|                 |       |              |            |            |              |              |              |       |         |         |           |        |           |             |
| **BuildDictionary** | **256**   |  **1,308.81 ns** |  **12.711 ns** |  **19.025 ns** |  **1,253.77 ns** |  **1,338.71 ns** |  **1,327.04 ns** |  **1.00** |    **0.02** |  **0.9956** |   **7,376 B** |      **-** |    **8336 B** |        **1.00** |
| BuildFrozen     | 256   | 11,091.43 ns | 256.323 ns | 367.611 ns | 10,700.36 ns | 12,104.41 ns | 11,583.95 ns |  8.48 |    0.30 |  4.2267 |  38,593 B |      - |   35416 B |        4.25 |
|                 |       |              |            |            |              |              |              |       |         |         |           |        |           |             |
| **BuildDictionary** | **1024**  |  **6,169.14 ns** |  **35.580 ns** |  **52.153 ns** |  **6,065.40 ns** |  **6,286.64 ns** |  **6,220.98 ns** |  **1.00** |    **0.01** |  **3.6850** |   **4,167 B** |      **-** |   **30936 B** |        **1.00** |
| BuildFrozen     | 1024  | 32,474.19 ns | 167.957 ns | 251.390 ns | 31,787.40 ns | 32,954.37 ns | 32,825.48 ns |  5.26 |    0.06 | 14.5874 |  41,903 B | 1.6479 |  122344 B |        3.95 |

```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8894/25H2/2025Update/HudsonValley2)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
.NET SDK 10.0.302
  [Host]              : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4
  MediumRun-.NET 10.0 : .NET 10.0.10 (10.0.10, 10.0.1026.32716), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 10.0  Runtime=.NET 10.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method           | Count | Mean        | Error     | StdDev    | Min         | Max         | P90         | Ratio | RatioSD | Code Size | Allocated | Alloc Ratio |
|----------------- |------ |------------:|----------:|----------:|------------:|------------:|------------:|------:|--------:|----------:|----------:|------------:|
| **LookupDictionary** | **16**    |    **70.92 ns** |  **1.390 ns** |  **2.081 ns** |    **69.57 ns** |    **77.34 ns** |    **74.50 ns** |  **1.00** |    **0.04** |   **1,091 B** |         **-** |          **NA** |
| LookupFrozen     | 16    |    75.58 ns |  0.699 ns |  1.003 ns |    74.16 ns |    77.68 ns |    76.82 ns |  1.07 |    0.03 |   1,135 B |         - |          NA |
|                  |       |             |           |           |             |             |             |       |         |           |           |             |
| **LookupDictionary** | **256**   | **1,371.54 ns** | **17.468 ns** | **26.146 ns** | **1,319.88 ns** | **1,407.57 ns** | **1,396.12 ns** |  **1.00** |    **0.03** |   **1,127 B** |         **-** |          **NA** |
| LookupFrozen     | 256   | 1,326.54 ns | 19.418 ns | 28.462 ns | 1,271.76 ns | 1,367.46 ns | 1,357.24 ns |  0.97 |    0.03 |   1,140 B |         - |          NA |
|                  |       |             |           |           |             |             |             |       |         |           |           |             |
| **LookupDictionary** | **1024**  | **5,030.77 ns** | **38.582 ns** | **55.334 ns** | **4,914.05 ns** | **5,116.71 ns** | **5,098.15 ns** |  **1.00** |    **0.02** |   **1,119 B** |         **-** |          **NA** |
| LookupFrozen     | 1024  | 5,970.29 ns | 55.431 ns | 82.966 ns | 5,816.49 ns | 6,125.00 ns | 6,075.30 ns |  1.19 |    0.02 |   1,140 B |         - |          NA |
