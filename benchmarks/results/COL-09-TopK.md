# COL-09: Top N with a fixed-size heap

## Launches of the bounded heap (2026-12-24, HX 370)

- Verdict: **no launch near 300 µs in 20** - every launch of `BoundedHeap` at 100,000 / 10 / Shuffled stayed on the
  fast side (69.6-88.4 µs, median 77.9 µs); the 300 µs launch of the first run was a single launch
- `BoundedHeap` 79.32 ± 2.12 µs, `BoundedPriorityQueue` 90.92 ± 1.42 µs (86.0-100.9 µs per launch); heap / queue
  median 0.85x, z = -4.9
- The launch medians spread between about 70 and 88 µs, lower than the 86.3 ± 2.4 µs of the 2026-12-22 re-run
- 20 launches x 5 iterations of 200 ms. .NET SDK 11.0.101 / runtime 11.0.1

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 89.08 GB Available
.NET SDK 11.0.101
  [Host]              : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=5  
IterationTime=200ms  LaunchCount=20  WarmupCount=10  

```

Per-launch medians (µs):

| Method | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | L9 | L10 | L11 | L12 | L13 | L14 | L15 | L16 | L17 | L18 | L19 | L20 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| BoundedPriorityQueue | 98.5 | 86.9 | 88.1 | 92.8 | 93.7 | 100.9 | 86.4 | 91.8 | 86.3 | 92.0 | 92.6 | 92.8 | 86.6 | 93.2 | 86.0 | 86.1 | 92.2 | 86.9 | 91.9 | 90.6 |
| BoundedHeap | 78.9 | 71.2 | 75.3 | 86.7 | 85.0 | 71.3 | 77.8 | 85.0 | 77.4 | 85.5 | 77.9 | 70.2 | 83.4 | 76.6 | 87.7 | 77.2 | 88.4 | 77.4 | 69.6 | 85.7 |

## Bounded heaps (2026-12-22, HX 370)

- Verdict: **adopted with a condition** - a min-heap of N items beats `OrderByDescending(...).Take(n)` on shuffled input
  (0.06-0.76x) and allocates only the heap; on input sorted toward the kept side (ascending) it is slower in most cases
- `PriorityQueue` against the hand-written heap is mixed: the heap is faster at 1,000 / 10 (660.8 vs 872.2 ns) and
  100,000 / 100 (96.4 vs 105.6 µs), `PriorityQueue` at 1,000 / 100 (3.617 vs 3.866 µs). The catalog shows `PriorityQueue`
- In the first run, `BoundedHeap` at 100,000 / 10 / Shuffled had StdDev 60 %: launch 1 stayed near 300 µs for all 15
  iterations and launch 2 near 86 µs. The re-run below (bounded methods only) gives 86.3 ± 2.4 µs, used in the catalog

### TopKBenchmark

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.19 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method               | Length | Take | Order     | Mean           | Error        | StdDev        | Median         | Min            | Max            | P90            | Ratio | RatioSD | Code Size | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|--------------------- |------- |----- |---------- |---------------:|-------------:|--------------:|---------------:|---------------:|---------------:|---------------:|------:|--------:|----------:|---------:|---------:|---------:|----------:|------------:|
| **OrderByTake**          | **1000**   | **10**   | **Shuffled**  |     **3,413.9 ns** |     **31.61 ns** |      **45.33 ns** |     **3,403.7 ns** |     **3,342.8 ns** |     **3,488.4 ns** |     **3,475.7 ns** |  **1.00** |    **0.00** |  **18,243 B** |   **2.4376** |        **-** |        **-** |   **20392 B** |       **1.000** |
| SortCopy             | 1000   | 10   | Shuffled  |    12,171.6 ns |    333.52 ns |     467.55 ns |    12,483.7 ns |    11,586.6 ns |    12,688.0 ns |    12,632.5 ns |  3.57 |    0.14 |   3,728 B |   0.9613 |   0.0153 |        - |    8128 B |       0.399 |
| BoundedPriorityQueue | 1000   | 10   | Shuffled  |       872.2 ns |      6.18 ns |       8.67 ns |       870.9 ns |       857.3 ns |       893.9 ns |       883.1 ns |  0.26 |    0.00 |   1,751 B |   0.0401 |        - |        - |     336 B |       0.016 |
| BoundedHeap          | 1000   | 10   | Shuffled  |       660.8 ns |      4.38 ns |       6.42 ns |       658.7 ns |       651.3 ns |       673.6 ns |       672.0 ns |  0.19 |    0.00 |     967 B |   0.0124 |        - |        - |     104 B |       0.005 |
|                      |        |      |           |                |              |               |                |                |                |                |       |         |           |          |          |          |           |             |
| **OrderByTake**          | **1000**   | **10**   | **Ascending** |     **3,416.4 ns** |     **62.34 ns** |      **91.38 ns** |     **3,364.2 ns** |     **3,302.3 ns** |     **3,555.1 ns** |     **3,542.8 ns** |  **1.00** |    **0.00** |  **17,096 B** |   **2.4376** |        **-** |        **-** |   **20392 B** |       **1.000** |
| SortCopy             | 1000   | 10   | Ascending |     9,649.5 ns |     55.63 ns |      76.15 ns |     9,640.7 ns |     9,532.8 ns |     9,822.8 ns |     9,738.3 ns |  2.83 |    0.08 |   3,712 B |   0.9613 |   0.0153 |        - |    8128 B |       0.399 |
| BoundedPriorityQueue | 1000   | 10   | Ascending |     5,648.5 ns |     31.76 ns |      43.47 ns |     5,658.8 ns |     5,552.3 ns |     5,710.6 ns |     5,690.5 ns |  1.65 |    0.05 |   1,717 B |   0.0381 |        - |        - |     336 B |       0.016 |
| BoundedHeap          | 1000   | 10   | Ascending |     6,051.0 ns |     86.86 ns |     127.31 ns |     6,022.7 ns |     5,885.8 ns |     6,383.1 ns |     6,219.2 ns |  1.77 |    0.06 |     933 B |   0.0076 |        - |        - |     104 B |       0.005 |
|                      |        |      |           |                |              |               |                |                |                |                |       |         |           |          |          |          |           |             |
| **OrderByTake**          | **1000**   | **100**  | **Shuffled**  |     **5,098.2 ns** |     **33.38 ns** |      **46.79 ns** |     **5,098.4 ns** |     **5,003.2 ns** |     **5,198.0 ns** |     **5,152.7 ns** |  **1.00** |    **0.00** |  **18,215 B** |   **2.5177** |        **-** |        **-** |   **21112 B** |        **1.00** |
| SortCopy             | 1000   | 100  | Shuffled  |    12,512.1 ns |    133.46 ns |     199.75 ns |    12,495.0 ns |    12,164.2 ns |    12,899.6 ns |    12,757.3 ns |  2.45 |    0.04 |   3,728 B |   1.0529 |        - |        - |    8848 B |        0.42 |
| BoundedPriorityQueue | 1000   | 100  | Shuffled  |     3,617.2 ns |     28.97 ns |      42.46 ns |     3,609.5 ns |     3,556.8 ns |     3,725.4 ns |     3,671.0 ns |  0.71 |    0.01 |   1,742 B |   0.2975 |        - |        - |    2496 B |        0.12 |
| BoundedHeap          | 1000   | 100  | Shuffled  |     3,865.8 ns |     41.87 ns |      61.37 ns |     3,874.3 ns |     3,781.1 ns |     4,004.6 ns |     3,938.3 ns |  0.76 |    0.01 |     937 B |   0.0916 |        - |        - |     824 B |        0.04 |
|                      |        |      |           |                |              |               |                |                |                |                |       |         |           |          |          |          |           |             |
| **OrderByTake**          | **1000**   | **100**  | **Ascending** |     **3,797.1 ns** |     **32.11 ns** |      **45.02 ns** |     **3,793.9 ns** |     **3,717.6 ns** |     **3,894.8 ns** |     **3,843.7 ns** |  **1.00** |    **0.00** |  **19,684 B** |   **2.5215** |        **-** |        **-** |   **21112 B** |        **1.00** |
| SortCopy             | 1000   | 100  | Ascending |    10,119.1 ns |     84.63 ns |     124.05 ns |    10,107.7 ns |     9,898.6 ns |    10,352.2 ns |    10,286.2 ns |  2.67 |    0.04 |   3,722 B |   1.0529 |        - |        - |    8848 B |        0.42 |
| BoundedPriorityQueue | 1000   | 100  | Ascending |    10,019.2 ns |     53.18 ns |      74.55 ns |    10,020.0 ns |     9,900.9 ns |    10,211.8 ns |    10,113.0 ns |  2.64 |    0.04 |   1,717 B |   0.2899 |        - |        - |    2496 B |        0.12 |
| BoundedHeap          | 1000   | 100  | Ascending |    10,985.3 ns |     59.35 ns |      88.83 ns |    10,994.5 ns |    10,856.6 ns |    11,158.3 ns |    11,084.6 ns |  2.89 |    0.04 |     949 B |   0.0916 |        - |        - |     824 B |        0.04 |
|                      |        |      |           |                |              |               |                |                |                |                |       |         |           |          |          |          |           |             |
| **OrderByTake**          | **100000** | **10**   | **Shuffled**  | **1,456,014.4 ns** | **49,283.89 ns** |  **73,765.81 ns** | **1,454,550.5 ns** | **1,311,036.3 ns** | **1,569,452.0 ns** | **1,550,258.8 ns** |  **1.00** |    **0.00** |  **13,774 B** | **494.1406** | **494.1406** | **494.1406** | **2001020 B** |       **1.000** |
| SortCopy             | 100000 | 10   | Shuffled  | 8,402,056.9 ns | 59,173.81 ns |  86,736.21 ns | 8,399,365.6 ns | 8,266,695.3 ns | 8,543,582.8 ns | 8,509,095.0 ns |  5.79 |    0.30 |   4,117 B | 234.3750 | 234.3750 | 234.3750 |  800432 B |       0.400 |
| BoundedPriorityQueue | 100000 | 10   | Shuffled  |    89,372.5 ns |  2,174.80 ns |   3,255.14 ns |    89,910.0 ns |    84,617.2 ns |    94,851.8 ns |    93,472.8 ns |  0.06 |    0.00 |   1,745 B |        - |        - |        - |     336 B |       0.000 |
| BoundedHeap          | 100000 | 10   | Shuffled  |   183,205.0 ns | 78,292.91 ns | 109,755.73 ns |    88,922.3 ns |    83,483.7 ns |   309,821.4 ns |   305,167.8 ns |  0.13 |    0.07 |     977 B |        - |        - |        - |     104 B |       0.000 |
|                      |        |      |           |                |              |               |                |                |                |                |       |         |           |          |          |          |           |             |
| **OrderByTake**          | **100000** | **10**   | **Ascending** |   **583,997.3 ns** | **10,058.35 ns** |  **14,100.40 ns** |   **581,090.7 ns** |   **559,396.5 ns** |   **623,022.5 ns** |   **599,829.0 ns** |  **1.00** |    **0.00** |  **13,595 B** | **280.2734** | **280.2734** | **280.2734** | **2001506 B** |       **1.000** |
| SortCopy             | 100000 | 10   | Ascending | 2,081,086.5 ns | 14,432.60 ns |  21,155.11 ns | 2,079,473.8 ns | 2,047,431.2 ns | 2,132,374.6 ns | 2,106,414.9 ns |  3.57 |    0.09 |   3,886 B | 246.0938 | 246.0938 | 246.0938 |  800447 B |       0.400 |
| BoundedPriorityQueue | 100000 | 10   | Ascending |   564,349.1 ns |  5,532.17 ns |   7,934.07 ns |   562,912.0 ns |   552,952.1 ns |   588,320.5 ns |   573,001.6 ns |  0.97 |    0.03 |   1,720 B |        - |        - |        - |     336 B |       0.000 |
| BoundedHeap          | 100000 | 10   | Ascending |   599,914.2 ns |  4,639.95 ns |   6,504.56 ns |   600,020.4 ns |   587,017.4 ns |   615,605.9 ns |   607,794.3 ns |  1.03 |    0.03 |     933 B |        - |        - |        - |     104 B |       0.000 |
|                      |        |      |           |                |              |               |                |                |                |                |       |         |           |          |          |          |           |             |
| **OrderByTake**          | **100000** | **100**  | **Shuffled**  | **1,389,333.8 ns** | **30,134.35 ns** |  **45,103.68 ns** | **1,379,575.6 ns** | **1,306,585.9 ns** | **1,474,252.5 ns** | **1,452,391.2 ns** |  **1.00** |    **0.00** |  **13,930 B** | **486.3281** | **486.3281** | **486.3281** | **2001787 B** |       **1.000** |
| SortCopy             | 100000 | 100  | Shuffled  | 8,344,418.5 ns | 60,065.62 ns |  88,043.41 ns | 8,309,339.1 ns | 8,237,423.4 ns | 8,554,753.1 ns | 8,469,470.0 ns |  6.01 |    0.20 |   3,905 B | 234.3750 | 234.3750 | 234.3750 |  801152 B |       0.400 |
| BoundedPriorityQueue | 100000 | 100  | Shuffled  |   105,620.6 ns |  1,004.83 ns |   1,472.87 ns |   105,748.3 ns |   102,737.2 ns |   109,065.3 ns |   107,292.4 ns |  0.08 |    0.00 |   1,733 B |   0.2441 |        - |        - |    2496 B |       0.001 |
| BoundedHeap          | 100000 | 100  | Shuffled  |    96,399.7 ns |  2,398.93 ns |   3,590.61 ns |    95,841.6 ns |    92,049.6 ns |   102,633.8 ns |   101,567.7 ns |  0.07 |    0.00 |     959 B |        - |        - |        - |     824 B |       0.000 |
|                      |        |      |           |                |              |               |                |                |                |                |       |         |           |          |          |          |           |             |
| **OrderByTake**          | **100000** | **100**  | **Ascending** |   **588,025.1 ns** |  **9,938.73 ns** |  **14,875.83 ns** |   **587,028.9 ns** |   **557,508.4 ns** |   **624,703.5 ns** |   **603,929.1 ns** |  **1.00** |    **0.00** |  **17,098 B** | **283.2031** | **283.2031** | **283.2031** | **2002264 B** |       **1.000** |
| SortCopy             | 100000 | 100  | Ascending | 2,095,880.1 ns | 21,746.90 ns |  31,188.75 ns | 2,091,626.2 ns | 2,051,168.8 ns | 2,179,108.2 ns | 2,133,623.0 ns |  3.57 |    0.10 |   3,894 B | 246.0938 | 246.0938 | 246.0938 |  801167 B |       0.400 |
| BoundedPriorityQueue | 100000 | 100  | Ascending | 1,247,654.7 ns |  7,749.65 ns |  11,114.31 ns | 1,246,286.6 ns | 1,228,442.8 ns | 1,264,300.6 ns | 1,262,000.8 ns |  2.12 |    0.06 |   1,717 B |        - |        - |        - |    2496 B |       0.001 |
| BoundedHeap          | 100000 | 100  | Ascending | 2,310,572.3 ns | 13,715.28 ns |  19,670.05 ns | 2,309,326.6 ns | 2,279,389.5 ns | 2,361,936.7 ns | 2,333,213.5 ns |  3.93 |    0.10 |     949 B |        - |        - |        - |     824 B |       0.000 |

### TopKBenchmark (re-run of the bounded methods)

```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
AMD Ryzen AI 9 HX 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 111.62 GB Total, 81.53 GB Available
.NET SDK 11.0.100
  [Host]              : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun-.NET 11.0 : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun-.NET 11.0  Runtime=.NET 11.0  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method               | Length | Take | Order     | Mean           | Error        | StdDev       | Min            | Max            | P90            | Code Size | Gen0   | Allocated |
|--------------------- |------- |----- |---------- |---------------:|-------------:|-------------:|---------------:|---------------:|---------------:|----------:|-------:|----------:|
| **BoundedPriorityQueue** | **1000**   | **10**   | **Shuffled**  |       **882.6 ns** |     **11.26 ns** |     **15.79 ns** |       **862.8 ns** |       **923.9 ns** |       **900.8 ns** |   **1,757 B** | **0.0401** |     **336 B** |
| BoundedHeap          | 1000   | 10   | Shuffled  |       770.3 ns |     10.97 ns |     16.41 ns |       749.2 ns |       820.8 ns |       790.2 ns |     965 B | 0.0124 |     104 B |
| **BoundedPriorityQueue** | **1000**   | **10**   | **Ascending** |     **5,822.7 ns** |    **130.64 ns** |    **187.36 ns** |     **5,579.6 ns** |     **6,305.1 ns** |     **6,119.6 ns** |   **1,720 B** | **0.0381** |     **336 B** |
| BoundedHeap          | 1000   | 10   | Ascending |     6,146.4 ns |    156.72 ns |    214.53 ns |     5,938.1 ns |     6,690.3 ns |     6,519.0 ns |     968 B | 0.0076 |     104 B |
| **BoundedPriorityQueue** | **1000**   | **100**  | **Shuffled**  |     **3,597.3 ns** |     **27.15 ns** |     **39.80 ns** |     **3,526.4 ns** |     **3,687.8 ns** |     **3,645.4 ns** |   **1,746 B** | **0.2975** |    **2496 B** |
| BoundedHeap          | 1000   | 100  | Shuffled  |     3,828.1 ns |     70.03 ns |    100.43 ns |     3,703.3 ns |     3,966.5 ns |     3,942.7 ns |     940 B | 0.0916 |     824 B |
| **BoundedPriorityQueue** | **1000**   | **100**  | **Ascending** |     **9,917.9 ns** |     **34.27 ns** |     **46.91 ns** |     **9,837.9 ns** |    **10,056.1 ns** |     **9,973.4 ns** |   **1,717 B** | **0.2899** |    **2496 B** |
| BoundedHeap          | 1000   | 100  | Ascending |    10,793.1 ns |    113.31 ns |    166.09 ns |    10,547.5 ns |    11,040.0 ns |    10,975.5 ns |     949 B | 0.0916 |     824 B |
| **BoundedPriorityQueue** | **100000** | **10**   | **Shuffled**  |    **90,616.7 ns** |    **614.29 ns** |    **919.45 ns** |    **89,552.5 ns** |    **92,549.8 ns** |    **91,947.6 ns** |   **1,745 B** |      **-** |     **336 B** |
| BoundedHeap          | 100000 | 10   | Shuffled  |    86,335.1 ns |  2,355.71 ns |  3,525.92 ns |    73,787.5 ns |    91,208.0 ns |    89,887.3 ns |     977 B |      - |     104 B |
| **BoundedPriorityQueue** | **100000** | **10**   | **Ascending** |   **573,016.0 ns** |  **9,568.34 ns** | **13,413.48 ns** |   **554,438.6 ns** |   **590,738.2 ns** |   **588,614.8 ns** |   **1,720 B** |      **-** |     **336 B** |
| BoundedHeap          | 100000 | 10   | Ascending |   602,578.6 ns |  5,762.50 ns |  8,625.04 ns |   590,812.0 ns |   621,490.4 ns |   614,301.8 ns |     965 B |      - |     104 B |
| **BoundedPriorityQueue** | **100000** | **100**  | **Shuffled**  |   **106,121.3 ns** |  **1,155.74 ns** |  **1,729.86 ns** |   **103,223.6 ns** |   **108,997.6 ns** |   **108,639.3 ns** |   **1,734 B** | **0.2441** |    **2496 B** |
| BoundedHeap          | 100000 | 100  | Shuffled  |    88,248.0 ns |  3,614.52 ns |  5,298.12 ns |    82,535.3 ns |    97,577.7 ns |    96,738.8 ns |     955 B |      - |     824 B |
| **BoundedPriorityQueue** | **100000** | **100**  | **Ascending** | **1,292,802.9 ns** | **36,148.91 ns** | **54,106.00 ns** | **1,224,952.9 ns** | **1,360,265.6 ns** | **1,353,772.4 ns** |   **1,717 B** |      **-** |    **2496 B** |
| BoundedHeap          | 100000 | 100  | Ascending | 2,340,289.9 ns | 12,755.85 ns | 18,697.35 ns | 2,297,489.1 ns | 2,376,419.1 ns | 2,365,214.2 ns |     969 B |      - |     824 B |
