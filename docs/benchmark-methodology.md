# 📐 Benchmarking Guidelines

[日本語](benchmark-methodology.ja.md) | **English**

The BenchmarkDotNet setup used to verify pattern effectiveness, plus how to avoid the pitfalls that make measurements meaningless.
The "measured examples" in [README](../README.md) assume measurements taken according to these guidelines.

## 🧰 Base configuration

- **Keep MemoryDiagnoser enabled at all times** — always judge speed and allocation together
- **Enable DisassemblyDiagnoser (printSource, exportDiff)** — to inspect generated code and code size. Even when the speed difference is at the measurement-noise level, code size can settle which variant is better (the impact on inlining shows up in code size)
- To look at generated code as a one-off without going through a benchmark, set the environment variable `DOTNET_JitDisasm="MethodName"` and run: the JIT assembly goes to stdout (a Release build plus `DOTNET_TieredCompilation=0` lets you inspect the final code directly)
- **By default, measure on the latest runtime (net11.0) alone**. Reserve running multiple runtimes side by side for verifications that specifically ask whether the effect changes across generations (optimizations that disappear in a newer generation, such as bounds-check-elimination idioms and the uint-cast trick)
- **Performance verdicts are made on .NET 10 and later only.** The supported targets are now `net11.0;net10.0`, so net9 and earlier are out of scope. Results measured on net8 / net9 in the past stay as a record but are not used as input to new verdicts, and generation comparisons run between net10 and net11
- **BDN exits with code 0 even when a benchmark fails.** After a run, compare the `--list flat` listing with the result files (`*-report-github.md`) and check for missing rows and `NA` rows

```csharp
public class BenchmarkConfig : ManualConfig
{
    public BenchmarkConfig()
    {
        AddExporter(MarkdownExporter.GitHub);
        AddDiagnoser(MemoryDiagnoser.Default);
        AddDiagnoser(new DisassemblyDiagnoser(new DisassemblyDiagnoserConfig(
            maxDepth: 3, printSource: true, exportDiff: true)));
        AddColumn(StatisticColumn.Min, StatisticColumn.Max, StatisticColumn.P90);
    }
}

// On the class: net11.0 only by default. Add a net10 job only on classes targeted for generation verification
[MediumRunJob(RuntimeMoniker.Net11_0)]
```

## 🅰️ Comparing against NativeAOT

Every measurement in this repository is taken under JIT. When a pattern's value depends on JIT-only machinery — speculative devirtualization, Dynamic PGO, tiered promotion — the JIT number does not carry over, and the only way to know is to measure. TYP-07 is the worked example: the ranking of its three variants **reverses** under NativeAOT.

Three things trip a naive attempt. The first two cost a full run to discover; the third goes unnoticed and the numbers are misread:

1. **`DisassemblyDiagnoser` is not supported on NativeAOT.** BDN rejects the job at validation and every AOT row comes out `NA` — with exit code 0, so it looks like a successful run. Since the base configuration above always carries the diagnoser, an AOT comparison needs a separate config without it (and therefore no Code Size column)
2. **`vswhere.exe` must be on `PATH`** for the ILCompiler link step (`C:\Program Files (x86)\Microsoft Visual Studio\Installer`). Without it the link fails inside `Microsoft.NETCore.Native.targets` and, again, every AOT row is `NA`
3. **BDN publishes for the instruction set of the measuring machine.** Unless told otherwise, its NativeAOT toolchain passes `native` as `IlcInstructionSet`. That is different code from a default `dotnet publish` (on x64 the equivalent of x86-64-v2: `Vector<T>` is 128 bits and `Vector256.IsHardwareAccelerated` is `false`), so numbers for anything that goes through SIMD do not apply to a default publish. To match it, pass `NativeAotSettings.Default with { InstructionSet = "x86-64-v2" }` to `CsProjNativeAotToolchain.From`. The gap is not small: against a default publish, `native` (x86-64-v4 on the HX 370) runs the `Vector<T>` sum, `IndexOf`, `SequenceEqual` and UTF-8 encoding at 0.36-0.51x and `LeadingZeroCount` at 0.50x (`AotHarness/Lab/InstructionSetBenchmark.cs`, VEC-01)

So an AOT comparison is run from the standalone harness `benchmarks/PerformancePatterns.AotHarness`. It does not copy the benchmark bodies: it links the classes that have an AOT comparison (`Lab/EscapeGenerationBenchmark.cs` / `ReflectionInvokeBenchmark.cs` / `StaticAbstractCallBenchmark.cs` / `TypeHashSourceBenchmark.cs` / `TypeKeyBenchmark.cs` / `TypeKeyDispatchBenchmark.cs` / `TypeKeyDispatchSweepBenchmark.cs`) with `<Compile Include>` and substitutes the `PerformancePatterns.Benchmarks.BenchmarkConfig` that their `[Config(typeof(BenchmarkConfig))]` binds to with a diagnoser-free version (which is why its `RootNamespace` matches the main project). To add a class, add one link line to the csproj and its `Verify()` call to `Program.cs`.

```csharp
// The harness's BenchmarkConfig: same name and namespace as the main one, minus DisassemblyDiagnoser.
// The linked classes keep [MediumRunJob(RuntimeMoniker.Net11_0)], which provides the JIT job,
// so the command line adds only the NativeAOT job with the same MediumRun settings.
public class BenchmarkConfig : ManualConfig
{
    public BenchmarkConfig()
    {
        AddExporter(MarkdownExporter.GitHub);
        AddColumn(StatisticColumn.Mean, StatisticColumn.Min, StatisticColumn.Max, StatisticColumn.P90, StatisticColumn.Error, StatisticColumn.StdDev);
        AddDiagnoser(MemoryDiagnoser.Default);
    }
}
```

```
cd benchmarks/PerformancePatterns.AotHarness
dotnet run -c Release -- --filter "*TypeKeyBenchmark*" --runtimes nativeaot11.0 --job medium
```

**Reading the result:** give `--runtimes` a single runtime (the other job comes from the class attribute). `Ratio` is then computed per job, so the AOT rows are relative to the AOT run's own baseline row. With two or more, BDN marks the job of the first runtime as the baseline, and every row becomes relative to the baseline **on the first runtime** (the same in 0.15.8 and 0.16.0-preview.2); when reading a result taken that way, re-derive the ratios against each runtime's own baseline row.

**Checking an assumption rather than a speed:** correctness tests can hide a broken assumption. TYP-07 shifts the type handle right by 3 because it is pointer-aligned; if that stopped holding, lookups would still be correct — the same shift applies at insert and at lookup — and only the bucket distribution would collapse. Assumptions like that need a direct probe, published with `PublishAot=true` and run as the native binary. Note that `dotnet run` on a project with `PublishAot=true` is **still a JIT run**: the property flips the feature switches, so `RuntimeFeature.IsDynamicCodeCompiled` already reads `false` and an AOT self-check will lie. Run `bin/Release/<tfm>/<rid>/publish/<name>.exe` directly.

**`dotnet run` of a `PublishAot` project differs in speed from both the JIT and NativeAOT.** For GEN-03's parameterless creation the invokers ran about 10x the plain JIT and 4-6x NativeAOT. BDN's InProcess can only measure the configuration of the process it starts in, so this configuration was measured by `dotnet run` of a temporary `PublishAot=true` harness with an `InProcessNoEmitToolchain` job. Check `RuntimeFeature.IsDynamicCodeCompiled == false` and `JitInfo.GetCompiledMethodCount() > 0` in `Main` and stop if either fails. This configuration and NativeAOT report the same `RuntimeFeature` values; tell them apart with `JitInfo.GetCompiledMethodCount()` (0 only under NativeAOT)

## ⚠️ Pitfalls that make measurements meaningless

### 1. The measurement target vanishing under optimization

If a result is pinned to the "empty loop floor", the JIT has eliminated that variant entirely and you are not comparing real costs. Prevent that by returning a value, applying `[MethodImpl(MethodImplOptions.NoInlining)]`, or using BenchmarkDotNet's Consumer. Conversely, the fact that it was eliminated is sometimes itself the conclusion — "that abstraction is zero-cost" — so be deliberate about which of the two you are measuring.

### 2. String interning short-circuiting the comparison

If you use string literals directly as keys, reference equality makes `string.Equals` short-circuit without comparing contents, so you are not measuring the comparison code at all. Production traffic brings external input (non-interned strings), so always build probe strings as copies and confirm they are non-interned before measuring.

```csharp
var probe = new string(literal.AsSpan());          // Create a non-interned copy
Debug.Assert(string.IsInterned(probe) is null || !ReferenceEquals(string.IsInterned(probe), probe));
```

### 3. Not verifying equivalence across variants

Before measuring, run a `Verify()` that confirms all variants return the same result (call it before `BenchmarkRunner.Run`). Measuring an implementation that is fast but wrong is pointless. Manual ref walking is especially prone to bugs (miscomputed end refs, forgetting to advance a ref in a dual walk, and so on). As a real example, a loop whose faulty end condition was "always true" had the whole condition removed by the JIT, producing an abnormally fast, bounds-check-free false result that was believed for a long time (after the fix, re-measurement dropped it from fastest to mid-pack).

**Versus BenchmarkDotNet's built-in `[ReturnValueValidator(failOnError: true)]`:** when every benchmark in a class returns **the same value**, the attribute alone catches a mismatch before the run (`Equals` comparison; `void` benchmarks are not covered). This catalog keeps its own `Verify()` because classes mix methods with **different expected values** (hit / miss in `TypeKeyBenchmark`: 496 and 0) and also check state that never reaches the return value (every key present in every map, etc.). Classes whose methods all agree may add the attribute as well

**Equal results are not the same as equal shape.** `Verify()` cannot catch a baseline that is called differently from its variants. In LAB-ColumnMatch the baseline was a direct call that the JIT inlined while every variant went through a `Func<string,int>` per element - worth **about 1.2 ns per element**, more than the difference under test, and it inverted the conclusion (the alternative reads as 2.0-2.1x slower when the real figure is a level 0.97-0.99x). Before reading any ratio, check that every variant pays the same call shape: same delegate or no delegate, same inlining outcome. The fix is to add the baseline *through the same harness* as a sixth variant, not to remove the harness.

**Check the registered count in `Verify()` too.** A non-capturing lambda is the same instance even when written inside a loop (the compiler caches it). Registering it 10 times with an API that collapses identical references leaves one entry, and a table meant for "n handlers" measures one. To measure n, create distinct instances and check the count after registering

### 4. Measuring only the best case

Measuring only ideal shapes such as declaration-order access leads you to pick an implementation that degrades in production. Parameterize the access shape (forward / reverse / partial access / mixed misses) and choose the implementation that is stable across shapes, not the one with the fastest average.

### 5. Exception paths mixed in or not separated

Measure success and failure cases separately via `[Params]`. A single exception throw costs on the order of several μs, which completely masks every other optimization difference (if the failure path throws, optimizing everything around it is meaningless).

### 6. Over-trusting microbenchmark results

We have measured cases where a 30x difference on an isolated primitive dilutes to roughly 1.1x once embedded in real processing (I/O, rendering, dominant computation). Make the final call with a benchmark shaped like the real workload, and use microbenchmarks to select which implementations are candidates.

### 7. Mixing TFM-dependent methods via #if (when running multiple runtimes)

If you mix benchmarks for APIs that exist only on newer runtimes into one class with `#if NET11_0_OR_GREATER` and the like, the child build for the older runtime cannot resolve the methods the host (latest TFM) discovered, and **every case on that runtime comes out NA**. Separate TFM-dependent comparisons into their own classes behind `#if`, and attach only the corresponding runtime's job to each class.

### 8. Setup work leaking into the measurement

Do preparation such as searching for colliding keys or generating data in `[GlobalSetup]` and keep it out of the measurement. `IterationSetup` degrades measurement accuracy, so design for GlobalSetup plus no need for state resets wherever possible.

### 9. Measuring a polymorphic call site only once per process

Dynamic PGO settles differently in each process, so on a **polymorphic** shape (several concrete types passing through one call site) the Tier1 code size swings by an order of magnitude and **even the sign of the ratio flips**. In TXT-11 the same code measured 0.91x, 0.97x and 1.05x across runs, and the baseline's Tier1 code size was observed anywhere from 1,777 B to 15,792 B. Either **confirm the sign across several processes** or restrict the comparison to a monomorphic shape, which stays stable under the same conditions.

### 10. Identical instruction streams can still differ 2x by placement (same code size ≠ same performance)

The decision rule "overlapping confidence intervals plus identical generated code means **no difference**" is correct, but **the reverse inference — "the code is identical, so the performance must be identical" — does not hold.** The VEC-02 verification is the counterexample: `Vector128.Shuffle` and `Ssse3.Shuffle` produce **byte-identical disassembly** (190 B, the same `vpshufb`) and still measured 121.53 vs 64.35 ns on x86-64-v3, a reproducible **1.76x**. The cause was where the hot loop landed: one fits inside a 64-byte instruction fetch window, the other straddles the boundary.

**Re-measuring the same code on a second machine settles it.** On x86-64-v4 the same two forms land 1-4% apart and the second run cannot resolve them at all — so the 121.53 ns was the anomaly, not the 64.35 ns. A placement effect does not survive a change of placement; an API effect does.

**Small spreads deserve the same suspicion.** `Unsafe.BitCast` vs `Unsafe.As` (7-7) compiles to identical code and the three concrete forms landed within 1-2% of each other — with **the ranking reversing between two processes on the same machine**, and a between-process drift of ~7% that dwarfs the within-run spread. **A few percent measured in a single process cannot be attributed to the code under test until a second process reproduces its sign.**

**How to separate the two:** when an unexpected difference appears and the disassembly matches, **add a byte-identical duplicate method and measure it**.

| Observation | Conclusion |
|---|---|
| The duplicate matches its original's time | Placement. Not an API or coding difference |
| The duplicate differs from its original | Placement as well (and unstable). Question the measurement setup |

**Swapping the declaration order does not separate them.** The JIT's code heap placement does not depend on declaration order, so reordering leaves the addresses unchanged (confirmed in VEC-02). Loop start addresses are readable from the DisassemblyDiagnoser output (`printInstructionAddresses`).

### 11. Calling a generation regression from one process per runtime

In the net11 re-verification (2026-11-19), 10 classes that looked slower on net11 in a single process were re-run. Five of them (BUF-08, VEC-02, MEM-04, ASY-03, JIT-06) did not hold up, and none was a code-generation regression. Three causes vary per process regardless of the runtime:

| Cause | How it shows up | Example |
|---|---|---|
| Code placement | Identical instruction streams; only the offset from a 64-byte boundary differs | VEC-02 shuffle: 58.95 / 59.58 ns at offset 32, 64.3-78.5 ns at offset 0 |
| Dynamic PGO | The block layout differs between processes of the same runtime | BUF-08 per-element `.Span`: two layouts under PGO; with `DOTNET_TieredPGO=0`, one layout on both generations and 1.00x |
| Far indirect call | net11 sometimes emits `mov rax,imm64` + `call [rax]` instead of `call [rel32]` (12 sites across all classes on net10, 1,894 on net11) | JIT-06 shared body: 1.11x / 1.05x in the two processes with the form, 1.00x in the three without it |

The far call form costs nothing measurable inside heavy library paths (ArrayPool and Channels kept the same ratio with 0 and 125 / 693 sites), but 5-11% in a tight ~1.8 ns call loop.

**How to separate them:** before reporting a generation difference, re-run it in a second process and diff the disassembly with addresses, label numbers and the call form normalized. If the code matches and the sign does not reproduce, drop the difference. If the code differs between processes of the same runtime, re-run with `DOTNET_TieredPGO=0` set in the host environment (`--envVars` applies only to jobs created from the command line, not to the `[MediumRunJob]` attribute job). The rejected technique is recorded as R-24 in [rejected-patterns.md](rejected-patterns.md).

### 12. Taking ratios in-process

`--inProcess` (InProcessEmitToolchain) measures inside the host process. STK-05's `BoxingCacheBenchmark` gave 0.69x and 0.77x out-of-process and 0.56x in-process on the same machine (the allocation, 24 B / 0 B, was the same). Take catalog numbers out-of-process (`BenchmarkConfig` sets no toolchain) and do not compare them with in-process results.

### 13. Running a zero-allocation test with tiered compilation on

A test that takes the difference of `GC.GetAllocatedBytesForCurrentThread()` counts the box in the first calls (Tier0) under the default settings and reads 0 B after promotion (a struct held as `IDisposable`: 24 → 0 B; the enumerator of an array held as `IEnumerable<int>`: 32 → 0 B). Put `<TieredCompilation>false</TieredCompilation>` in the test project and the number is the same every time. Removals that rely on PGO (that enumerator) do not happen then and stay at 32 B, so test only code that is 0 B without PGO.

### 14. Writing a loop compared across thread counts inside the `Parallel.For` lambda

The JIT may inline a loop in the lambda into an internal method of `Parallel.For`. In CON-06 it did so only with four threads, and the version-number read looked 1.35-1.46x slower than with one (1.09-1.10x with the loop in a `[MethodImpl(MethodImplOptions.NoInlining)]` method). In the lambda the captured variable was also re-read on every iteration, and even one thread came out 1.22-1.26x slower. Write the measured loop in a `NoInlining` method and pass the value as a parameter.

## ⚖️ Decision criteria

- Evaluate on **three axes: speed, allocation, and code size**. An improvement on one axis alone is weak justification for adoption
- Make the Ratio baseline "the straightforward implementation you have today" so the improvement reads off directly
- Record optimizations whose effect vanished in a newer generation as patterns that are "no longer needed" (judged across net10 and later) (move them to [rejected-patterns.md](rejected-patterns.md))

### Handling measurements that fall within measurement noise

**"A nanosecond-scale difference" is not measurement noise.** Nanosecond-scale differences are exactly what this repository is about, and a difference with non-overlapping CIs is recorded as a real difference even at 0.2 ns. A difference within 10% is recorded only when another run is also disjoint in the same direction. Call it "measurement noise" **only when the confidence intervals (error bars) overlap and the difference cannot be resolved statistically**. Even then, do not declare it "rejected" outright — **go down to the generated code and split the case in two**:

| Codegen check result | Record as |
|---|---|
| Differs (instruction sequence or code size differs) | Record it as **➖ measurement noise**. Do not reject it — a real difference exists below measurement resolution, so keep the numbers on record along with the room it has to pay off depending on code size, environment, and inlining context |
| Matches (identical instruction sequence) | **No difference** — move it to the rejected side. Record "the generated code matched" as the basis |

The check has two stages:

1. **First pass**: the Code Size column from DisassemblyDiagnoser. If the size differs between variants, the generated code differs
2. **Confirmation**: comparing instruction sequences with JitDisasm. DynamicMethod can be matched by name too

```
DOTNET_TieredCompilation=0 DOTNET_JitDisasm="*MethodName*" ./app.exe
```

Example: GEN-01's replacement of delegate Invoke with a `Call` measured as noise at 6.36 vs 6.46 ns, but the JitDisasm comparison showed **68 instructions / 229 bytes matching exactly**, which confirmed "no difference" (the load of the target field doubles as the null check, so the JIT removes the `callvirt` check).

---

## 🗂️ How pattern IDs are classified

Families come in two kinds.

- **Use-case based** - TXT / COL / SEQ / ASY / DAT / GEN / TYP / SYS (grouped by what is being worked on)
- **Mechanism based** - MEM / STK / BUF / JIT / DSP / BIT / VEC / CON (grouped by the technique used)

**The rule:** if a use-case family applies, **prefer it**; otherwise place the entry by mechanism. When an entry spans **several** use-case families, keep it in the family of its representative use case rather than inventing a new destination.

**Where the lines fall** (settled by actual decisions):

| Family | What belongs here | The confusing neighbour |
|---|---|---|
| TYP | Handling **types themselves as data** (Type-keyed maps, per-type caches, casts, accessors) | Boundary with JIT, below |
| JIT | **Writing code so the JIT emits specialized output** (attributes, generic constraints, branches that get constant-folded) | Even when a type parameter is the subject, it is JIT if it steers codegen rather than handling type data |
| DSP | **How the call itself is assembled** (sealed, delegate vs interface vs function pointer, handler lists, pipelines) | The same *outcome* (devirtualization) does not merge families if the technique sits at a different layer |
| BIT | **Folding keys into a bit representation / reducing to integer arithmetic** (lightweight hashes, masks, digests) | Even when the use case is lookup, it is BIT if the folding is the subject |
| COL | Collection search, conversion, and internal access | If the key is a `Type`, it is TYP (precedent: TYP-01 / TYP-07) |
| TXT | Producing and matching strings and text | Even when the mechanism is type dispatch, it is TXT if the subject is string production (precedent: TXT-11) |

**Decisions on record:** seven entries were reviewed on 2026-08-19 and **none were moved**.

| Entry | The question | Decision |
|---|---|---|
| BIT-05 order-preserving digest | Use case is search (COL), mechanism is bit manipulation | Stays in BIT (same line as BIT-01) |
| TYP-07 hash source for Type keys | Use case is lookup (COL) | Stays in TYP (paired with TYP-01; Type-keyed lookup is TYP) |
| JIT-02 IEquatable constraint | The outcome is devirtualization (DSP) | Stays in JIT (a declaration that steers codegen) |
| JIT-03 / JIT-05 | Generic specialization (TYP) | Stay in JIT (the constant-folding trio) |
| COL-03 GetAlternateLookup | Has no result file of its own | Stays in COL (one comparative benchmark referenced by several IDs is natural) |
| BIT-01 vs COL-04 | Two IDs over one artifact | Both stay (how to build the hash vs which implementation to pick - different subjects) |
| TXT-03 Try pattern | Not a text topic | Stays in TXT (spans several use-case families, so there is no destination) |
| JIT-06 static abstract calls (added 2026-09-21) | The outcome is a call shape (DSP) | Stays in JIT (same line as JIT-02: the type argument and constraint decide the codegen) |

---

## 🧪 Verification queue (record of adopt/reject decisions)

The following are candidates to be adopted or rejected once a sample has been built and benchmarks have been run. The decision flow:

1. For each candidate, build a verification benchmark (plus a minimal implementation if needed) and measure it on net10 / net11
2. **Effective** → document it in the main text as a pattern (with an implementation example and measurements)
3. **Ineffective** → record it in [docs/rejected-patterns.md](rejected-patterns.md) together with "which generation from net10 onward it stayed effective through"
4. **Conditional** → document it with the conditions for applying it spelled out
5. **Measurement within measurement noise** → go down to the generated code (disassembly) and split the case in two. **If the generated code differs, record it as "➖ measurement noise"** (do not reject it — a difference below measurement resolution really exists, so keep the numbers on record along with the room it has to pay off on a different axis or in a different environment). **If the generated code matches as well, it is "no difference" and gets rejected** (recorded with the code match as the basis). For the procedure, see the decision criteria above. Note that **a nanosecond-scale difference is not in itself measurement noise** — if the confidence intervals do not overlap, even 0.2 ns is treated as a real difference. It is "measurement noise" only when the confidence intervals overlap and the difference cannot be resolved statistically

### ➖ Record of measurement-noise / no-difference verdicts

Differences that measurement could not resolve, listed together with the result of the codegen check (applied cases of step 5 of the decision flow):

| Subject | Measurement | Codegen check | Verdict |
|---|---|---|---|
| GEN-01 `Call` / `Callvirt` swap for delegate Invoke | 6.36 vs 6.46 ns, overlapping CIs | JitDisasm comparison shows **68 instructions / 229 bytes matching exactly** | ❌ **No difference** (the target field load doubles as the null check, so the JIT removes the callvirt check) |
| BUF-03 Time on the growth path (4 KB) | 1,283 vs 1,427 ns, **non-overlapping CIs** | Code size 4,638 vs 997 B — different code | **Real difference** (0.90x), and adopted on the allocation axis as well (8,056 B → 0 B) |
| BUF-04 Wrapper vs raw Rent/Return time | 1.63 vs 1.65 μs, overlapping ranges | — | ➖ **Measurement noise** (time axis). The wrapper cost is below measurement resolution. Adopted on the safety and allocation axes |
| COL-06 `ToImmutable` vs `MoveToImmutable` time (256 elements) | 203 vs 171 ns, **non-overlapping CIs** | Code size 2,035 vs 891 B — different code | **Real difference** (MoveToImmutable faster). At 16 elements too (14.3 vs 11.3 ns), and allocation is always halved |
| STK-08 InlineArray vs stackalloc | 2.92 vs 2.87 ns, overlapping CIs | Code size 112 vs 134 B — **different code** | ➖ **Measurement noise** (time axis). InlineArray's value is that it can sit in a struct field; its code is slightly smaller |
| R-18 Hand-written unsigned range check | 210.9 vs 211.7 ns, overlapping CIs | **Effectively identical** at Tier1 (only the encoding differs — `sub r8d,100` vs `add r8d,-100` — 60 B) | ❌ **No difference** (the net10 JIT automatically fuses the two-comparison form into a single unsigned comparison) |
| JIT-01 AggressiveInlining attribute (helper containing a loop) | 0.943 vs 0.959 μs, overlapping CIs | Code at the call site is an **exact match** (100 B) | ❌ **No difference** (the default policy already inlines it. Only NoInlining shows a real difference, at +25% — which does prove the value of inlining itself) |
| STK-07 `new int[0]` vs `Array.Empty` | 0.137 vs 0.140 ns, overlapping CIs | **Identical code** (both a 12 B shared-reference load) | ❌ **No difference** (on net10 both allocate nothing and compile identically; `[]` remains the stylistic default) |
| DSP-01 sealed or not, through an interface reference | 220.7 vs 221.9 ns, overlapping CIs | Code size matches at 84 B (first pass) | ➖ **Measurement noise**. The concrete sealed type buys ~2% time and a 27 vs 84 B code-size win (its payoff is code size/AOT, not wall-clock) |
| COL-02 Frozen lookup (string keys, 16 / 256 entries) | 1.00 / 0.98x, overlapping CIs | — | ➖ **Measurement noise**. With no lookup gain, the 8-11x construction cost never amortizes, which meets the rejection condition |
| R-02 Switching range-guaranteed random access to refs | 245.2 vs 246.3 ns, overlapping CIs | Code size 55 vs 72 B | ➖ **Measurement noise**. The gain from bounds-check elimination is effectively zero (and the ref form costs 1.05x on a sequential walk by sign-extending its `int` index every pass) |
| R-02 manual ref for sampling access (3 positions in a Span) | Time below resolution | **Different** (the indexed form keeps one bounds check = an RNGCHKFAIL path, 128 vs 115 B, 56 vs 49 instructions) | ➖ **Measurement noise**. The manual form is kept on hot paths whose range is guaranteed by construction (SampledNameTable.CalculateHash) |
| R-01 static readonly cache for typeof | Exactly equal | At Tier1 both **collapse to the same immediate load** (11 B. Before promotion, the cached side still carries an init check at 48 B) | ❌ **No difference** (on a cold path the cached side is actually worse) |
| R-04 Loop syntax: for / while | Exactly equal | **Identical instruction sequence** (28 B) | ❌ **No difference** ("normalization" holds for these two forms) |
| R-04 do-while / descending for | Exactly equal | **Different code** (do-while keeps a bounds check inside the loop, 63 B; the descending form is cloned, 85 B) | ➖ **Measurement noise**. Default to for / while |
| R-04 foreach / for (array, Span) | 212.4 vs 212.6 ns for the array pair, the four Span forms within 0.5 ns | **Identical instruction sequence** (array 32 B / Span 54 B) | ❌ **No difference**. Pick for readability |
| R-04 for walking an array through a field | 1.13x on x86-64-v4, **CIs disjoint** (2.20x on x86-64-v3) | **Different code** (bounds check kept, reference reloaded, 67 B) | ✅ **Real difference**, but its size is core-dependent. Hoist the reference into a local |
| STK-03 foreach over a monomorphic `IEnumerable<int>` (.NET 10) | 1.09x of the array (234 vs 214 ns) | Enumerator stack-allocated (0 B, 206 B of code) | ✅ **Premise changed**. Polymorphic goes back to 8.9x / 36 B |
| DSP-04 loop-scoped capture (.NET 10) | 8.18x (257.0 vs 31.4 ns), static + TState 0.74x | **Not elided** (still 88 B per iteration, two `CORINFO_HELP_NEWSFAST` calls per iteration) | ❌ **Guidance unchanged**. Only static + TState reaches 0 B while passing state. With the delegate created inside the loop, the elision in the official post did not reproduce on either machine; created once before the loop and invoked in the same method, the delegate disappears (24 B, display class only) |
| R-09 Int32 decoding: Cast vs pointer | Cast 0.30 / pointer 0.35 (215.2 vs 249.0 ns, non-overlapping CIs; 0.26 / 0.52 on x86-64-v3) | Cast 54 B / pointer 97 B (inner loop 5 vs 6 instructions; the pointer form puts a `movsxd` on the dependent chain) | ✅ **Cast is faster** (1.16x, 2x on x86-64-v3). The outside pointer advantage (0.19) did not reproduce on either machine |
| R-15 index from another sequence's Length | Span 1.09x (337.7 vs 309.1 ns; 2.05x on x86-64-v3) | Eliminated for string/array (22 B), **kept for Span** (48 B, RNGCHKFAIL) — identical on both machines | ✅ **Asymmetry confirmed**. Take string/array on hot paths |
| R-22 Ankerl layout vs Dictionary | Lookup 1.48x slower (5.82 vs 3.93 us; with the same randomized hash Ankerl is 0.85x, so most of the gap is the hash), miss 1.58x, build 1.21x, all with non-overlapping CIs (1.26-1.66x on x86-64-v3 as well) | — | ❌ **Rejected**. An outlier baseline is behind the 3.8x; the sign agrees on both machines |
| R-23 InlineList (fits / spills) | 0.49x while it fits (4.3 vs 8.8 ns) / loses 1.76x to a sized List once it spills (44.1 vs 25.0 ns), both with non-overlapping CIs (x86-64-v3: 0.35x / 1.62x) | 0 B / 240 B (the sized List: 184 B) | ❌ **Rejected**. The only winning condition (known bound) is already covered by STK-08. The spill loss reproduces on both machines |
| R-04 indexed for over `List<T>` | 1.29x on x86-64-v4, **CIs disjoint** (within noise on x86-64-v3) | **Different code** (the indexer form keeps **two** bounds checks per step, Count then the array, 72 vs 71 B) | ✅ **Real difference**, size core-dependent. Prefer foreach, or `CollectionsMarshal.AsSpan` (0.85x) |
| R-10 Instance readonly field | 0.006-0.016 ns, below the measurable range | The load is **identical apart from the offset** (4 B) | ❌ **No difference** (instance readonly contributes nothing to JIT optimization; a non-inlined 64-byte type-argument struct is the exception and gets slower in some launches → MEM-04) |
| R-14 Replacing copies with CopyBlockUnaligned | Variable length 0.92-1.01x at 512 B+; constant 8 B 0.89x / 16 B 0.94x - all with overlapping CIs. At constant 64 B it is **1.07x slower** (non-overlapping) | The call shape differs (52-64 B vs 96-102 B), but both **reach the same Memmove** | ➖ **Measurement noise** where CIs overlap, and the sign reverses by 64 B. Code size is the only surviving advantage, which does not outweigh the safety loss |
| 7-1 `scoped` on span / ref parameters | 60.50 vs 60.83 ns / 1.511 vs 1.516 ns, CIs overlap (x86-64-v3: 69.22 vs 70.00 / 2.276 vs 2.296) | Caller and callee **instruction streams identical, and byte for byte the same figures on both machines** (89 / 35 B, 50 / 38 B) | ❌ **No difference** (a pure compile-time contract, ISA independent; documented in STK-01 as a safety tool) |
| 7-1 `[UnscopedRef]` ref-returning accessor | 0.3881 vs 0.3943 ns, CIs overlap (x86-64-v3: 0.5013 vs 0.5349) | **Different code**, same instruction count. Code size **flips sign between machines** (85 → 88 B on v3, 85 → 81 B on v4) and the flip is alignment padding: 71 vs 72 B of real code | ❌ **Rejected** (no axis improves on either machine → R-20) |
| 7-7 `Unsafe.BitCast` vs `Unsafe.As` | Within 1-2% of each other, and **the ranking reverses between two runs on the same machine** (`Unsafe.As` slowest at 222.9 ns in run 1, fastest at 230.5 ns in run 2). Between-process drift (~7%) exceeds the within-run spread | **Instruction streams identical** (57 B x3 concrete, 21 B x2 generic, both machines) | ❌ **No difference** — but **adopted on the safety axis** (identical code proves the switch is free) |
| 7-3 `GetValueRefOrNullRef` read path, **8 B value** | 0.99-1.04x, CIs overlap on both machines (a 1.04x with a 6 ns overlap did not survive re-measurement) | Identical instruction counts (200 vs 200); only basic-block placement differs | ❌ **No difference** for a single-field read |
| 7-3 `GetValueRefOrNullRef` read path, **32 B value / 2 fields read** | 0.93x and 0.94x on x86-64-v4, **CIs disjoint in both runs**; 1.00x on x86-64-v3 | 202 vs 201 instructions: the ref form folds each field read into `add rsi,[r13]` where `TryGetValue` emits `mov` + `add` | ✅ **Real** — the saving is one instruction per field read, so it resolves only when the loop reads several fields and the core is wide enough to expose it → COL-07 |
| 7-9 `Vector128.Shuffle` vs `Ssse3.Shuffle` | 121.53 vs 64.35 ns on x86-64-v3, **CIs disjoint**. On x86-64-v4 the same comparison is 62.51 vs 61.06 (run 1) and 64.69 vs 62.21 ns (run 2, **CIs overlap**) | **Instruction streams identical** (59 instructions / 190 B, both machines) | ⚠️ **Placement confirmed**, not an API difference. A second machine collapsed the 1.76x to 1-4%, so the 121.53 ns was the anomaly (see pitfall 10) |
| STK-11 inlined synchronous `using` (boxed vs struct) | 0.808 vs 0.803 ns, overlapping CIs, both 0 B | **Identical instruction sequences** (19 B, only a branch target address differs) | ❌ **No difference** (Tier1 escape analysis removes the box). A real difference where the box survives (non-inlined, async) |
| TYP-08 reusing the `GetConstructor` signature array | 36.21 vs 36.44 ns, overlapping CIs | Code size 17,797 vs 17,773 B, different | ➖ **Noise** (time axis). Allocation drops 128 → 96 B. The remaining 96 B is `GetConstructor`'s own allocation; caching the result is what pays (2.99 ns / 0 B) |
| A6 `checked((byte)value)` vs `unchecked` after a range guard | 296.6 vs 303.6 ns, overlapping CIs (net11) | **Identical instruction sequences** on net11 (23 instructions, 59 B); on net10 the `checked` side keeps an overflow branch (67 vs 60 B) | ❌ **No difference** (net11). `checked` after the guard is free |
| B3 `IEquatable<T>` constraint vs `EqualityComparer<T>.Default` (sealed class key) | 0.81 vs 0.80 ns, overlapping CIs (both generations) | Code size 30 vs 28 B, different | ➖ **Noise**. The constraint shows no advantage on the JIT or on NativeAOT (AOT 1.81 vs 1.81 ns) |
| E4 endianness reversal with two `Vector128.Reverse` vs `Vector128.Shuffle` | 59.04 vs 58.60 ns, overlapping CIs | Code size 101 vs 109 B, different | ➖ **Noise**. `ZipLower` / `ZipUpper` are instruction-identical to `Sse2.UnpackLow` / `UnpackHigh` (no difference) |
| G2 `span = span[..8]` before a fixed-length parse | 128.2 vs 128.9 ns, overlapping CIs (both generations) | **Identical instruction sequences** (43 instructions, both generations) | ❌ **No difference**. The length guard alone removes every constant-index check |
| R-24 net11 slowdowns seen in a single process (VEC-02 / BUF-08 / MEM-04 / ASY-03 / JIT-06) | 0.41-1.03x of net10 when re-measured in a second process (JIT-06: 1.00x in 3 of 5 processes). BUF-08 and ASY-03 1.00x with `DOTNET_TieredPGO=0` | VEC-02 / MEM-04: **identical instruction streams** apart from the call form. BUF-08 / ASY-03: code varies between processes of the same runtime under PGO and settles with PGO off. JIT-06: slow only with the far call form `mov rax,imm64` + `call [rax]` | ❌ **Not a generation difference** (placement, PGO layout or call form). See pitfall 11 |

| Batch | Candidate | Summary / question under test | Related | Status |
|:---:|---|---|---|:---:|
| ① | RuntimeHelpers.IsReferenceOrContainsReferences\<T\> branch | Skip clear/copy work for a T that holds no references. Does the JIT fold it to a constant and remove the branch entirely? | JIT-03 | ✅ Documented ([JIT-05](../README.md#️-jit-05-skipping-work-with-isreferenceorcontainsreferences)) |
| ① | Unsafe.CopyBlockUnaligned | Pin down the conditions under which it beats Span.CopyTo / Array.Copy (only when a constant length expands into a mov sequence?) | MEM-03 / SEQ-02 | ❌ Moved to the rejected list |
| ① | Bounds-check elimination by touching the last element first | Pre-touching with `_ = array[length - 1]`, and reverse unrolling. Re-confirm that it worked on .NET 8 and that the difference is gone on .NET 10 (rejection expected) | MEM-01 | ❌ Moved to the rejected list |
| ① | GC.AllocateUninitializedArray\<T\> | Skipping zero-initialization for large arrays. Pin down the size threshold at which it pays off | BUF-01 / BUF-05 | ✅ Documented conditionally ([BUF-06](../README.md#-buf-06-skipping-zero-init-with-gcallocateuninitializedarray)) |
| ① | Constant-size stackalloc | Cost difference between a constant allocation plus slicing and a variable size (the localloc instruction) | BUF-03 / BUF-05 | ✅ Documented ([STK-06](../README.md#-stk-06-constant-size-stackalloc)) |
| ② | CollectionsMarshal.SetCount (.NET 8+) | An Add loop (N capacity checks) vs SetCount plus direct Span writes. With a warning about the exposed uninitialized region | COL-01 | ✅ Documented (COL-01 extension, 0.22-0.26x) |
| ② | Concrete-type branching on an IEnumerable\<T\> argument | The LINQ-internal idiom of escaping to a Span path via `is T[]` / `is List<T>` / TryGetNonEnumeratedCount | COL-04 / STK-02 | ✅ Documented conditionally ([COL-05](../README.md#️-col-05-concrete-type-dispatch-for-ienumerable-parameters). 1.8x for List; no gain for arrays thanks to GDV) |
| ② | Implementation examples for COL-01, re-measured on our own environment | AsSpan / GetValueRefOrAddDefault (building implementation examples for an already-documented pattern) | COL-01 | ✅ Verified (AsSpan 0.52 / ref form 0.66) |
| ③ | Constant comparison of a byte sequence read as an int | Deciding short ASCII tokens (HTTP methods and the like) with a single uint/ulong constant comparison vs `SequenceEqual("..."u8)` | BIT-01 / TXT-01 | ✅ Documented ([TXT-04](../README.md#-txt-04-matching-byte-sequence-tokens-directly). Avoiding the string conversion is the real win; uint and SequenceEqual are equally fast) |
| ③ | Utf8.TryWrite (.NET 8+) | Formatting straight into a Span\<byte\> via the UTF-8 interpolation handler. Compared against the TXT-01 table approach | TXT-01 / BUF-02 | ✅ Documented ([TXT-05](../README.md#-txt-05-direct-utf-8-formatting-with-utf8trywrite), 0.54x / 0B) |
| ③ | ASCII-specialized processing | Fast paths that assume ASCII, via the Ascii class (.NET 8) / char.IsAsciiXxx / uppercasing with `& 0x5F` | BIT-01 / TXT-01 | ✅ Documented ([TXT-06](../README.md#-txt-06-ascii-specialized-comparison), Ascii 0.77x on net10; reversed on net11, where `string.Equals` wins and Ascii is 2.16x. With a warning that hand-written normalization collides with punctuation) |
| ③ | Implementation example for BUF-02 (wired straight to I/O) | Accumulating in a MemoryStream vs ArrayBufferWriter vs a hand-rolled PooledBufferWriter (demonstrating an already-documented pattern) | BUF-02 | ✅ Implemented (PooledBufferWriter. Allocation 2,976B → 32B) |
| ④ | Eliminating the async state machine | Returning the Task directly for a plain forward vs async/await. With a warning that the throw site and the using scope change | TXT-03 / ValueTask expansion candidate | ✅ Documented ([ASY-01](../README.md#-asy-01-eliding-the-async-state-machine), 0.16x / 73B → 0B) |
| ④ | Environment.TickCount64 / Stopwatch.GetTimestamp | Reading the time or elapsed time while avoiding DateTime.UtcNow (a dozen-plus ns). For cache TTLs and timeouts | — | ✅ Documented ([SYS-01](../README.md#️-sys-01-low-cost-time-and-elapsed-time-reads), TickCount64 is 22x) |
| ④ | Pinned buffers (GC.AllocateArray(pinned: true)) | Avoiding pinning cost with I/O buffers resident in the POH | BUF-01 / BUF-02 | ❌ Moved to the rejected list for performance purposes (fixed measures as free. The POH is strictly a countermeasure for long-lived fragmentation) |
| ④ | Putting BitOperations to work | Removing scan/compute loops with TrailingZeroCount / PopCount / Log2 | BIT-02 | ✅ Documented ([BIT-03](../README.md#-bit-03-bit-scanning-and-counting-with-bitoperations), scanning 7.6x / PopCount 67x) |
| ⑤ | SIMD implementation examples (Vector128/256) | Explicit SIMD for sum, search, and conversion. Comparing scalar, `Vector<T>`, and intrinsics | JIT-02 / BIT | ✅ Documented ([VEC-01](../README.md#-vec-01-explicit-simd-vectort--vector256), Vector256 8.9x. With guidance to prefer BCL APIs that already do this) |
| ⑤ | ref struct design built on ref fields (C# 11) | Cost comparison for holding the cursor as a ref T rather than a Span plus index | STK-01 | ❌ Iteration use moved to the rejected list (1.00x against for, so no gain) |
| ⑤ | Speeding up P/Invoke | Effects and constraints of \[LibraryImport\] plus passing Spans plus \[SuppressGCTransition\] (skipping the GC transition for short native calls) | BUF-05 | ❌ Moved to the rejected list (R-19. LibraryImport is the standard declaration, not an optimization; SuppressGCTransition shows no measurable win) |
| ⑤ | System.Threading.Channels | Producer-consumer queues. Effect of the Bounded/Unbounded and SingleReader/SingleWriter options | DSP-03 | ✅ Documented ([ASY-02](../README.md#-asy-02-producerconsumer-with-systemthreadingchannels), ~45ns/element. Bounded is 2x) |
| ⑤ | System.IO.Pipelines | I/O pipelines via PipeReader/PipeWriter. Compared against processing a Stream directly | BUF-02 | ✅ Documented conditionally ([ASY-03](../README.md#-asy-03-systemiopipelines), 1.63x on small data / 1/80 the allocation. Watch out for the 64KB deadlock) |
| ⑤ | The cost of IAsyncEnumerable | Per-element overhead of await foreach (vs IEnumerable / Channel), and the conventions around \[EnumeratorCancellation\] | SEQ-03 | ✅ Documented ([ASY-04](../README.md#-asy-04-knowing-the-cost-of-iasyncenumerable-and-when-to-use-it), being aware of the 11.6x per-element cost) |
| ⑥ | net11 generation watch | Re-measure after net11 GA: (1) enum boxing through Equals disappears via JIT specialization (add a generation note to STK-05's implicit-boxing list), (2) LINQ Min/Max vectorization (backs VEC-01's prefer-BCL-APIs guidance; **the guidance does not change, so this is not measured** and it is absent from A-G) → further items in "Items to re-verify at net11 GA" below (A1-G2) | STK-05 / VEC-01 and others | 🔬 Re-measure in P4 (GA shipped) |
| ⑦ | `scoped` / `[UnscopedRef]` (C# 11) | Does it show in codegen? Does a ref-returning accessor beat a get/set pair? | STK-01 | ❌ No difference / rejected (R-20). `scoped` documented in STK-01 |
| ⑦ | ref field cursor for structured reads | Does it beat the indexed form in the field-granular shape R-12 named? | STK-01 / R-12 | ✅ Adopted ([STK-10](../README.md), 0.81x on x86-64-v4 / 0.75x on v3, identical codegen) |
| ⑦ | `GetValueRefOrNullRef` + `IsNullRef` | Can an existence-checked update collapse into one probe? | COL-01 | ✅ Adopted ([COL-07](../README.md), update 0.44-0.59x. Read path: no difference for a single-field read, 0.93x for a 32 B value read through two fields on x86-64-v4) |
| ⑦ | Struct layout (size and field order) | Does 32 → 24 bytes show in traversal and argument passing? | MEM-02 / MEM-04 | ✅ Conditionally adopted ([MEM-05](../README.md)). The condition is a cache-capacity boundary, not the byte count: scattered 0.67-0.71x on x86-64-v3 (512 KB vs 384 KB across a 512 KB L2) and no difference on x86-64-v4 (1 MB L2). By-value passing reverses between the machines |
| ⑦ | False sharing / cache line padding | How large is the penalty? Is 64 bytes enough? | CON-01 | ✅ Adopted ([CON-03](../README.md), 4-29.7x). Padding is unconditional, the size is not: 128 bytes required on x86-64-v3, 64 bytes sufficient on v4 — pick by prefetch granularity |
| ⑦ | `Memory<T>` `.Span` cost and array interop | Hoisting, backing-store dependence, `TryGetArray` | BUF-04 | ✅ Adopted ([BUF-08](../README.md), 2.96-3.11x per element; the cost is per `.Span` resolution, so 1 per 16-byte chunk is only 1.05x) |
| ⑦ | `Unsafe.BitCast` (.NET 8+) | Does it cost anything over `Unsafe.As<TFrom,TTo>`? | JIT-03 / SEQ-02 | ✅ Adopted (identical codegen → made the safe default in TYP-05 / JIT-03 / SEQ-02) |
| ⑦ | `MemoryMarshal.Cast` cost and traps | Against manual reinterpretation; truncation and alignment | BIT-04 / R-09 | ✅ Adopted as notes (quick reference, BIT-04, R-09 conditions) |
| ⑦ | Fixed-width intrinsics (shuffle) | Effect of a lane permutation `Vector<T>` cannot express | VEC-01 | ✅ Adopted ([VEC-02](../README.md), 0.29x on x86-64-v4). The raw-ISA advantage is disproved as placement — confirmed again on a second machine, where the 1.76x gap collapses to 1-4% |
| ⑦ | `MemoryManager<T>` / `NativeMemory` | Cost of exposing an unmanaged region as `Memory<T>` | BUF-04 / R-13 | ✅ Adopted (lives in BUF-08) |
| ⑦ | `AreSame` / `ByteOffset` / `Overlaps` | Index recovery from a ref; cost of alias checking | R-02 | ❌ Index recovery rejected (R-21). Alias checking moved to the quick reference |
| ⑦ | `Unsafe.Unbox<T>` | Can an existing box be updated without reallocating? | STK-05 | ✅ Adopted (STK-05 extension, 0.17-0.18x and zero allocation; the ratio is machine independent because what is removed is an allocation) |
| ⑦ | `MemoryMarshal.TryGetArray` | Copy-free bridge to `byte[]`-based APIs | BUF-04 | ✅ Adopted (lives in BUF-08, 4,120 → 0 B allocated) |
| ⑧ | Normalising the probe to enable an ordinal switch (column-name matching) | Does upper-casing the probe first beat `Equals(OrdinalIgnoreCase)` / the sampling-hash switch? | TXT-10 / GEN-02 | ⚠️ **Split verdict.** The conversion is **rejected** - it loses in 12 of 12 conditions (2.4-4.0x at 8 columns, 1.9-2.9x at 24) and costs 3.3-4.2 ns per column even with SIMD. Where case sensitivity is acceptable the **un-converted** ordinal switch is enough: level with the chain at 8 (0.97-0.99x) and ahead of the sampling-hash switch at 24 (0.69-0.71x, code 2,034 vs 3,422 B). Measured like for like only after adding a harness-matched baseline - see pitfall 3 → [LAB-ColumnMatch](../benchmarks/results/LAB-ColumnMatch.md) |
| ⑧ | Key type for a Type-keyed dictionary (`Type` vs `RuntimeTypeHandle`) | TYP-07 compared hash sources inside a hand-written table. For code that stays on the BCL `Dictionary`, does keying by `RuntimeTypeHandle` alone help, and does the gap to the hand-written table remain? | TYP-07 / TYP-01 / R-22 | ✅ Recorded (TYP-07 supplement). HX 370 / JIT: the `RuntimeTypeHandle` key is 0.72x on hit / 0.81x on miss (CIs disjoint, code 1,037 → 797 B), and a class comparer over `TypeHandle.Value` ties it (0.72 / 0.81). The hand-written table over `TypeHandle.Value` sits 2.8x further ahead at 0.26x. On `ConcurrentDictionary` the key change is 0.85x on hit / 1.07x on miss. `ConcurrentDictionary<Type>` beating `Dictionary<Type>` (2.22 vs 2.91 ns) reproduced on both machines and is confirmed. The 2.24x flip of the `RuntimeTypeHandle` key when the lookup feeds a dispatch (`TypeKeyDispatchBenchmark`, B550H) **did not reproduce on Zen 5: 0.82x** (0.77-0.88x across a 1-5 target sweep), and the real `ServiceRegistry.Activate` gave 0.83x — Zen 3-specific. B550H isolated the cause (Run 4b): the trigger is the `TryGetHashCode` FCall in the same iteration as a 5-target indirect delegate call; adding one FCall to the `IntPtr`-keyed loop moves it from 0.57x to 1.52x (target counts up to 3 and the presence of a delegate guard do not matter). NativeAOT: the `RuntimeTypeHandle` key gains more (hit 0.50x, dispatch shape 0.79x) while the class comparer does nothing (0.94x / 1.11x). **The two decisions are independent** |

---

### 🔭 Items to re-verify at net11 GA (limited to those that change how library code is written)

Source: [Performance Improvements in .NET 11](https://devblogs.microsoft.com/dotnet/performance-improvements-in-net-11/) (.NET Blog, 2026-09). **Items that merely make a feature faster are not listed.** Only changes that make a hand-written workaround unnecessary or that could change a catalog guideline qualify; LINQ improvements are out of scope. Each row reads "what changed in net11 → which catalog text it touches → what to measure → which result rewrites the catalog".

**Common verdict policy:** decide on **generated code (presence of RNGCHKFAIL, code size) and allocated bytes**, not on time — the R-04 ratios turned out to be core-dependent. Existing benchmarks re-run by adding a `RuntimeMoniker.Net11_0` job.The result columns are the net11 / net10 re-verification on the reference environment (HX 370, 2026-11-18); the presence of bounds, overflow and covariance checks was settled with `DOTNET_JitDisasm`.

#### A. Wider bounds-check elimination — the "exceptions" for manual ref / unsafe shrink

| # | net11 change (PR) | Catalog text affected | What to measure | Rewrite condition | Result (HX 370, 2026-11-18) |
|---|---|---|---|---|---|
| A1 | Consecutive constant-index accesses collapse into one guard (#127439 / #124705): `values[0]..values[15]` becomes a single check at the highest index. Sum16 0.62x | R-15 (touching the last element first), outside article "patterns where the check disappears" #5 | Re-run `LAB-BoundsCheckHint` on net11 | If the hand-written pre-touch is **slower / larger**, upgrade R-15 from "unnecessary" to "harmful" | ➖ Unchanged - the tail-touch form compiles to the same code on both generations (78 B, one check) at the same time. R-15 stays "not needed" → [LAB-BoundsCheckHint](../benchmarks/results/LAB-BoundsCheckHint.md) |
| A2 | A lookahead guard `(uint)(i + n) < (uint)span.Length` proves `span[i]..span[i+n]` (#124242 / #125235) | R-02 exception (2) "sampling access whose range is guaranteed by construction" = the manual ref in `SampledNameTable.CalculateHash` | Re-measure indexed vs manual ref in `SampledNameTable` on net11 | If RNGCHKFAIL disappears from the indexed form, **revert the manual ref to indexing and delete R-02 exception (2)** | ➖ Unchanged - the index form keeps one bounds check (76 B on both, 1.08x). The manual ref and R-02 stay → [A2](../benchmarks/results/NET11-Revalidation.md#a2-sampledhashindexbenchmark) |
| A3 | Fixed-width read after `Slice(Length - n)` (#127488, 73 → 28 B) and tracking of slice-advancing loops (#122040 / #127117) | SEQ-02 (tail reads via `BinaryPrimitives`), VEC-01 chunk loops (`data = data.Slice(16)`) | Code size and RNGCHKFAIL of both shapes | If the checks disappear, add "the Slice form is fine; no need to unroll into index arithmetic" to SEQ-02 / VEC-01 | ✅ Changed - tail read 68 B with 2 throw helpers → 23 B with none; Slice advance 130 → 85 B with none. The index-arithmetic form gains a check back on net11. Noted in SEQ-02 / VEC-01 → [A3](../benchmarks/results/NET11-Revalidation.md#a3-slicetailreadbenchmark) |
| A4 | Result ranges of `BitOperations.LeadingZeroCount / TrailingZeroCount / PopCount` recognized (#128620, 0.85x); OR-operand bounds combined (#122263) | BIT-03, TXT-01 (table indexing), R-09 | Code size of `table[BitOperations.Log2(v)]` and Base64-style `(a << 4) \| (b >> 4)` indexing | If gone, add "indices derived from bit operations need no unsafe" to BIT-03 / TXT-01 | ✅ Changed - the checks on `LeadingZeroCount` / `PopCount` / OR-composed indexes disappear (75 → 58 B, 97 → 80 B). `Log2` was already clean on net10. Noted in BIT-03 / TXT-01 → [A4](../benchmarks/results/NET11-Revalidation.md#a4-bitderivedindexbenchmark) |
| A5 | The `(uint)i < (uint)span.Length` guard now also records `i >= 0` (#125056) | R-18 (hand-written uint cast) | Compare with and without the uint guard in a shape containing `span[i - 1]` | If a shape is found where the uint guard helps **in time**, qualify R-18's "pointless" | ⚠️ Conditional - the check disappears (104 → 85 B). The uint guard is also faster on both generations (0.86 / 0.76x), but because the `> 0` lower bound is not fused. Condition added to R-18 → [A5](../benchmarks/results/NET11-Revalidation.md#a5-unsignedguardoffsetbenchmark) |
| A6 | Overflow branches of `checked(...)` removed after a guard (#124147 / #124184, 64 → 44 B, 52 → 24 B) | (not yet covered) the habit of avoiding `checked` on hot paths | Code size of guarded `checked(length * 10)` / `checked((byte)value)` | If gone, add a new note "after a range guard, `checked` is free" (a safety-side gain) | ✅ Changed - the overflow branch disappears and the narrowing form is instruction-identical. The 1.15x left on the multiply is one `movsxd` and placement. Recorded in the README net11 automation table → [A6](../benchmarks/results/NET11-Revalidation.md#a6-checkedafterguardbenchmark) |
| A7 | Loop cloning for `!=` terminators (#129268 / #129303) | R-04 (recommends ascending `<`) | Add `for (i = 0; i != n; i++)` to `LoopFormBenchmark` | If identical to `<`, relax R-04's recommendation to "`<` or `!=`" | ✅ Changed - net10 keeps a check in the loop (63 / 69 B), net11 removes it and matches `<` (33 / 54 B; not an identical sequence). R-04 relaxed to "`<` or `!=` (net11)" → [R-04](../benchmarks/results/R-04-LoopForm.md) |

#### B. Wider escape analysis — hand-written allocation avoidance becomes unnecessary

| # | net11 change (PR) | Catalog text affected | What to measure | Rewrite condition | Result (HX 370, 2026-11-18) |
|---|---|---|---|---|---|
| B1 | Conditional escape analysis recognizes delegating `GetEnumerator()` chains (#122946). `ReadOnlyInstance` 13.874 → 2.674 ns, 32 → 0 B | **STK-03, and the wrapper paragraph in R-04** | Re-run `ReadOnlyCollectionLoopBenchmark` / `EnumerableEscapeBenchmark` on net11 | If foreach over the wrapper reaches 0 B, demote R-04's "wrappers stay on the indexer" to net10-only and narrow STK-03 further. It would also confirm that the net10 "did not reproduce" was a generation gap | ❌ Did not reproduce - `foreach` over `ReadOnlyCollection<T>` is still 32 B on net11 (field, static readonly and in-method wrapper). Time 1.32 → 1.15x. R-04's "index wrappers" stays. The `IEnumerable<T>` side is equal on both generations → [LAB-ReadOnlyCollectionLoop](../benchmarks/results/LAB-ReadOnlyCollectionLoop.md) |
| B2 | `Nullable<T>` boxing expanded by the JIT and exposed to escape analysis (#122167, 0.21x, 24 → 0 B) | STK-05 (implicit boxing list), item (1) of row ⑥ above | Add a `T?` path to STK-05's implicit boxing cases and re-measure | Drop the cases that disappear from the list with a "not needed from net11" generation note | ✅ Changed - interface check and explicit cast both go 5.9 ns / 24 B → 0.92 ns / 0 B. The outside RC3 result "the explicit cast stays at 24 B" did not reproduce in this shape, where the box does not leave the method. Generation note in STK-05 → [B2](../benchmarks/results/NET11-Revalidation.md#b2-nullableboxingbenchmark) |
| B3 | Receiver of `EqualityComparer<T>.Default.Equals` loaded directly instead of through an address (#121918, 0.46x, 24 → 0 B) | JIT-02 (`IEquatable<T>` constraint) | Re-measure JIT-02 as "with constraint" vs "`EqualityComparer<T>.Default` called directly" | If the gap closes, qualify JIT-02 as "the constraint is for AOT / older generations" | ⚠️ Conditional - the constrained call and `Default` were already equal on net10 (0.81 / 0.80 ns). The per-call instance goes 24 → 0 B in both. NativeAOT is equal too (1.81 / 1.81 ns, the instance stays 24 B in both). JIT-02 conditioned to "no constraint advantage for a sealed class key on either the JIT or AOT" → [B3](../benchmarks/results/NET11-Revalidation.md#b3-comparerdevirtbenchmark) |

#### C. Wider devirtualization

| # | net11 change (PR) | Catalog text affected | What to measure | Rewrite condition | Result (HX 370, 2026-11-18) |
|---|---|---|---|---|---|
| C1 | Generic virtual methods (GVM) devirtualized and inlined (#122023 / #128702, 0.25x, 24 → 0 B) | (not yet covered) around DSP-01 / JIT-02 | New benchmark: `T Get<T>()` on an interface, called through a sealed implementation | If net11 turns it into a direct call, note in DSP-01 that "avoid GVMs on hot paths" is no longer needed | ✅ Changed - 3.34 ns / 272 B → 0.80 ns / 4 B; an in-method instance 24 → 0 B. Noted in DSP-01 → [C1](../benchmarks/results/NET11-Revalidation.md#c1-genericvirtualdevirtbenchmark) |

#### D. Runtime async (opt-in)

| # | net11 change | Catalog text affected | What to measure | Rewrite condition | Result (HX 370, 2026-11-18) |
|---|---|---|---|---|---|
| D1 | `<Features>runtime-async=on</Features>` moves async lowering from the C# compiler to the JIT. Two-layer chain 21.2 → 6.2 ns, 144 → 0 B; 10-layer exception propagation 0.30x; binary 0.52x | ASY-01 (async elision), ASY-05 (ValueTask), ASY-04 | Re-measure the existing ASY-01 / ASY-05 benchmarks with two jobs, flag on and off | If `return await` stops allocating with the flag on, qualify ASY-01 as "flag off or net10 and earlier". Re-judge the motive for `ValueTask` (avoiding allocation on synchronous completion) as well | ✅ Changed (opt-in) - with the flag on, `return await` goes 6.77 ns / 73 B → 2.49 ns / 0 B and the Task / ValueTask allocation gap disappears. Off (the default) is unchanged. net10 cannot build it (SYSLIB5007). The harness is runtime-async too, so no Code Size. A library's `lib/net11.0` throws `PlatformNotSupportedException` on Mono (Blazor WebAssembly) while ① and ③ run it. Check that the flag took effect by counting 0x2000 methods with PEReader (a value with different casing and an incremental build that only changes `-p:Features` silently give 0). The `Features` environment variable reaches the child build. Caller / callee combinations come from the same source built into two projects each, fixed off and on (`PerformancePatterns.RuntimeAsync.CallerOff` / `CallerOn` / `CalleeOff` / `CalleeOn`, namespaces split by a constant), so one process measures all four (ASY-09) → [ASY-01](../benchmarks/results/ASY-01-AsyncElision.md) / [ASY-05](../benchmarks/results/ASY-05-ValueTask.md) |

#### E. New core-library APIs — replace hand-written code with the BCL

| # | net11 change (PR) | Catalog text affected | What to measure | Rewrite condition | Result (HX 370, 2026-11-18) |
|---|---|---|---|---|---|
| E1 | `MemoryExtensions` gains `ContainsAnyWhiteSpace` / `IndexOfAnyWhiteSpace` / `IndexOfAnyExceptWhiteSpace` / `LastIndexOfAny(Except)WhiteSpace` (#111439), backed by one shared `SearchValues<char>` | TXT-08 (hand-built whitespace `SearchValues`), trimming and parser code | Time and code size of a hand-built `SearchValues.Create(" \t\r\n…")` versus the new API. The article itself notes that **for inputs with almost nothing to trim a scalar loop can win**, so measure that shape too | If equal or better, add "do not keep your own whitespace SearchValues; use the BCL API" to TXT-08. Record the short-input condition where scalar wins, if one appears | ✅ Noted - `IndexOfAnyWhiteSpace` equals a hand-built `SearchValues` (19.0 ns, 725 B). The leading-trim shape is 2.3x faster as a scalar loop. Both noted in TXT-08 → [E1](../benchmarks/results/NET11-Revalidation.md#e1-whitespacesearchbenchmark) |
| E2 | `Span<T>.Sort<T, TComparer>` specializes on a struct comparer **without boxing it** (#116109). 0.30x, 88 → 0 B | **R-06 / JIT-02** ("pass the comparer as a struct via a generic constraint"). **Up to net10 that guidance was not effective for `Span.Sort`** (boxed plus interface calls) | Allocated bytes of `Span.Sort` with a struct comparer on net10 and net11 | If net10 shows 88 B, add a generation note to R-06: "struct comparers on `Span.Sort` take effect from net11". Revisit JIT-02's stated scope as well | ✅ Changed - net10 4,014 ns / 88 B (5.5x the default comparison), net11 603 ns / 0 B. Generation note in R-06, reflected in JIT-02 → [E2](../benchmarks/results/NET11-Revalidation.md#e2-spansortcomparerbenchmark) |
| E3 | `DeflateEncoder/Decoder`, `ZLibEncoder/Decoder`, `GZipEncoder/Decoder` made public (#123145), following `BrotliEncoder`; callers own or pool the input and output buffers | BUF-05 / ASY-07, Rester's `CompressedContent` (GZipStream / DeflateStream) | Allocation and time via `GZipStream` versus `GZipEncoder` over pooled buffers | If the allocation disappears, add "Span compression without a Stream wrapper" to the BUF family and mark Rester as a candidate | ❌ No new pattern - same time. Allocation: `GZipEncoder` 144 B, reused `MemoryStream` 232 B, new `MemoryStream` 58,072 B. It does not reach 0 B; reusing the output buffer is what matters → [E3](../benchmarks/results/NET11-Revalidation.md#e3-gzipencoderbenchmark) |
| E4 | Portable lane-manipulation APIs (#129627): sequence construction (`[1, 2, 4, 8]`), half-vector concatenation, interleave / de-interleave, reverse; the JIT picks the instruction | **VEC-02** (`Ssse3` vs `Vector128.Shuffle`), VEC-01 | Codegen and time of the VEC-02 shuffle rewritten with the new APIs | If the instruction sequences match, add "platform-specific APIs can be replaced by the portable ones" to VEC-02 | ✅ Noted - `ZipLower` / `ZipUpper` are instruction-identical to `Sse2.UnpackLow` / `UnpackHigh`. Reversal with two `Reverse` calls is 101 vs 109 B with indistinguishable time (➖). Noted in VEC-02 → [E4](../benchmarks/results/NET11-Revalidation.md#e4-vectorlaneapibenchmark) |
| E5 | User-defined structs that are `Unsafe.BitCast` to SIMD types are excluded from struct promotion so they keep their vector representation (#129563) | LAB-BitCast, VEC-01 (value types like `Vector2Double`) | Whether the spill disappears when round-tripping a two-`double` struct through `Vector128<double>` | If it does, add "domain types may be BitCast to SIMD for arithmetic" to VEC-01 | ✅ Changed - net10 spills to the stack, 4,447 ns (7.6x fieldwise); net11 has no spills, 562 ns (0.96x). Noted in VEC-01 → [E5](../benchmarks/results/NET11-Revalidation.md#e5-bitcaststructvectorbenchmark) |

#### F. Changes that move an existing verdict's numbers

| # | net11 change (PR) | Catalog text affected | What to measure | Rewrite condition | Result (HX 370, 2026-11-18) |
|---|---|---|---|---|---|
| F1 | The temporary `Dictionary` built while constructing a `FrozenDictionary` is now pre-sized from the source count (#128300) | **COL-02 / R-08** (the main reason for rejection is "construction costs 5-20x a `Dictionary`") | Re-measure COL-02's build benchmark on net11 | If the build ratio shrinks, relax COL-02's adoption condition. The lookup side is unchanged, so "1.19x slower at 1024 entries" stays | ➖ Unchanged - build ratio 9.4 / 7.6 / 5.4x on net10 and 10.7 / 8.3 / 5.5x on net11, identical allocation. The pre-sizing applies only to a count-known sequence of `KeyValuePair` passed without selectors (803 → 495 KB, 0.88x at 4,096); the selector form already allocated that little on net10, and an unknown-count sequence is unchanged → [COL-02](../benchmarks/results/COL-02-FrozenCondition.md) |
| F2 | `Enum.Equals` in a generic `T : Enum` context folds to a direct comparison of the underlying integers (#122779); it used to box twice and make a virtual call | Item (1) of row ⑥ above, STK-05 (implicit boxing list) | Re-measure STK-05's enum comparison case on net11 | If it reaches 0 B, drop it from the STK-05 list with a "not needed from net11" note; the `EqualityComparer<T>.Default` and `Unsafe.As` workarounds become unnecessary too | ✅ Changed - 5.42 ns / 48 B → 0.80 ns / 0 B, the same as the `EqualityComparer<T>.Default` workaround. Generation note in STK-05 → [F2](../benchmarks/results/NET11-Revalidation.md#f2-genericenumequalsbenchmark) |
| F3 | The covariance check on stores into reference-type arrays is removed when the JIT knows the exact array type (#126547) | MEM-02, DSP-01 (sealed) | Stores into `object[]` versus an array of a sealed element type versus a locally created array | If the condition under which the check disappears is confirmed, add "avoids the covariance check on array stores" to DSP-01's benefits | ➖ Unchanged on net11 - `object[]` and arrays of a non-sealed element type keep the check on both (the helper got 0.72-0.80x faster). Sealed element types and in-method arrays have none on both. Noted in DSP-01 → [F3](../benchmarks/results/NET11-Revalidation.md#f3-arraycovariancebenchmark) |

#### G. Notes only (not measurable in this environment, or applicable without waiting for net11)

| # | Item | Handling | Result (HX 370, 2026-11-18) |
|---|---|---|---|
| G1 | `volatile` on fields already protected by a lock, `Interlocked`, or one-time initialization is redundant (#125274 removed them across the BCL). No extra instructions on x64, but **fences on Arm** | Record as a CON-family guideline. State explicitly that it cannot be measured on x64 and the verdict rests on the article | 📝 Note only - not measured. Noted in CON-01 on the article's word |
| G2 | In fixed-format parsing and formatting, **slicing to the exact length up front** (`span = span[..N]`) lets the JIT drop every later constant-index bounds check (#119254 applied it to `Decimal` / `Guid` / `IPAddress`) | **Verifiable on net10 without waiting.** Measure first as a candidate for TXT-09 (fixed-width formatting idioms) | ❌ No difference - the length guard alone and the `span[..8]` form are instruction-identical on both generations (43 instructions). Not a TXT-09 candidate → [G2](../benchmarks/results/NET11-Revalidation.md#g2-fixedlengthparsebenchmark) |

**External measurements (reference only, not ours):** [davepcallan/Dotnet11Benchmarks](https://github.com/davepcallan/Dotnet11Benchmarks) (the article's benchmarks run against net10 and net11). It uses **.NET 11 RC3, EPYC 7763, x86-64-v3 and `SimpleJob`**, so it matches neither our reference environment (HX 370, x86-64-v4, `MediumRunJob`) nor the GA runtime; treat it as an expectation, not as input to the P4 verdicts. Four rows have a counterpart.

| Their benchmark | Our row | Their measurement (net10 → net11) | Difference from this row's text |
|---|---|---|---|
| `SpanSortStructComparer` | E2 | 15,197 → 2,751 ns (0.18x), 88 → 0 B | Larger than the article's 0.30x; the zero allocation agrees |
| `ToFrozenDictionary` (4,096 entries) | F1 | 89.45 → 31.79 μs (0.36x), 347 → 127 KB | Construction costs under a third, which relaxes COL-02's adoption condition |
| `FormatNullableInt` / `BoxNullableValue` | B2 | 21.6 → 4.0 ns (0.19x), 24 → **0 B** / 19.6 → 6.8 ns (0.35x), **still 24 B** | The allocation disappears through `T is IFormattable` but **not through an explicit `(object?)` cast**. Measure the two shapes separately for B2 |
| `EqualityComparerDefaultEquals` | B3 | 6.56 → 2.82 ns (0.43x), 24 → **0 B** | Agrees with the article's 0.46x; escape analysis removes the argument instance itself |

Their remaining benchmarks — `HashSet.UnionWith` (into an empty set, 0.04x), `Array.FindAll` (small result, 0.45x, 112 → 40 B), `DateTime.Now` (0.46x), the IgnoreCase `Regex` cases (0.01-0.02x), `Json`, `Numerics`, `Uri` and `string.Concat` — are all speedups that do not change how code is written, so by the exclusion rule above they stay out of this table.

**Excluded (faster, but the way code is written does not change):** the 8 B delegate shrink (#99200 — DSP-04's table numbers move, the guidance does not), same-block assertion tracking (#121527), bounds checks in list patterns (#121273), relaxed inlining budget for intrinsic types (#127433), class-handle preservation across spills (#128485), better register passing of small structs (#112740 — MEM-04's numbers move), R2R / NativeAOT GVM devirtualization, Arm64 codegen in general (paired loads, shrn, ubfx, …), SVE (experimental), Tier0 Nullable boxing, the `string.Concat` / `string.Split` / `Ascii.Equals` speedups, the value-type-key optimization in `Dictionary.Remove` (#125884 — it only reinforces R-22's "Dictionary is already fast"), internal improvements to `HashSet.UnionWith` / `Array.FindAll` / `ImmutableArray`, the `[NoInlining]` on `Random` (#131714 — the article itself calls it a stopgap until the JIT if-converts inside loops), BigInteger / TensorPrimitives / TimeZoneInfo / Regex / Networking / Diagnostics, LINQ in general.

**Coverage:** selected after reading the full article (Benchmarking Setup through What's Next, 379 KB). A-D come from the JIT section; E-G from the Vectorization / Threading / Numerics / Strings and Spans / Collections sections.

### 🧹 Patterns taken from a review of shipped libraries (first measurement)

The six patterns taken from the review that produced [docs/waste-review-checklist.md](waste-review-checklist.md) (seven shipped libraries, 2026-11). Their reference numbers (Zen 3 machine, .NET 10 JIT) have been replaced by a first measurement on the reference environment (HX 370, net11, 2026-11-18). This is a first measurement rather than a re-verification, so it is tracked separately from A-G.

| Pattern | Benchmark | What to watch while measuring | Result (HX 370, net11) |
|---|---|---|---|
| MEM-06 | `ArrayRangeCopyBenchmark` (`TotalBytes` = 64 KB / 1 MB), `ArraySliceStyleBenchmark` | The gen2 collection count is the point. At 1 MB a single `CopyTo` runs 2x slower depending on **the difference of source and destination modulo 4096** (the same class of effect as pitfall 10), so record the `Gen2Collections` column too | ✅ Adopted - at 1 MB 74.1 → 23.0 µs (0.31x), gen2 collections 176 → 0 per 1,000 runs. Measured twice; the 1 MB rows agree within 1.5%, so the modulo effect did not show → [MEM-06](../benchmarks/results/MEM-06-ArrayRangeCopy.md) |
| TYP-08 | `CacheLookupOrderBenchmark`, `TypeMetadataLookupBenchmark`, `InterfaceProbeBenchmark` | The point is that `LookupFirstCapturingLambda` **allocates even on the hit path**. If the allocation reads 0 B, Tier1 escape analysis is removing it, so add a `[MethodImpl(NoInlining)]` variant to separate the two | ✅ Adopted - a hit went 33.4 ns / 368 B → 4.15 ns / 0 B. The capturing lambda keeps 32 B on a hit and Tier1 does not remove it (no NoInline variant was needed). `Nullable.GetUnderlyingType` no longer allocates on net11, so caching it pays on net10 only. `GetInterfaces` on a type without interfaces is 0 B and the cache is slower (2.6 vs 3.2 ns, the same on net10). With a type argument, a generic static class takes 0.80 ns on net11, faster than calling every time (2.5 ns) → [TYP-08](../benchmarks/results/TYP-08-CacheLookupOrder.md) |
| SEQ-06 | `StreamOverrideBenchmark` | The default async members go through the thread pool, so they **swing widely under load from other processes**. Measure on an idle machine | ✅ Adopted - all five member groups have disjoint intervals (`WriteAsync` 0.014x, `ReadByte` 0.13x). Measured on an idle machine. BDN had rejected the `sealed` class (with exit code 0); fixed before measuring → [SEQ-06](../benchmarks/results/SEQ-06-StreamOverride.md) |
| GEN-03 | `ReflectionConstructBenchmark`, `ReflectionAccessorBenchmark`, `ReflectionCreateBenchmark`, `ReflectionMethodBenchmark`, `ReflectionVoidMethodBenchmark` | Measure under **both JIT and NativeAOT** (both are registered in AotHarness). The `SetValue` difference does not appear on CoreCLR, only under AOT | ✅ Adopted - the typed delegate reads 0.32-0.34x under JIT and 0.18-0.20x under AOT. The 32 B of `SetValue` appeared under AOT only. The invoker gains less under AOT (0.65-0.86x). A parameterless method also gains from the invoker (JIT 0.83-0.92x, AOT 0.85-0.87x); the getter reads 0.87x under JIT and ties under AOT. Parameterless creation ranks differently per configuration (under NativeAOT `Activator.CreateInstance(Type)` is 3.5x `ci.Invoke`; under `dotnet run` of a `PublishAot` project the invokers are about 10x the JIT) → [GEN-03](../benchmarks/results/GEN-03-ReflectionInvoke.md) |
| STK-11 | `ScopeBoxingBenchmark` | The synchronous `using` is expected to read 0 B on Tier1. Confirm that **`BoxedScopeAsync` and `BoxedScopeNoInline` do show 24 B** before comparing against the struct form | ✅ Adopted - the synchronous `using` reads 0 B with matching instruction sequences (no difference). The NoInline form goes 24 B → 0 B (0.42x), and the async form loses the 24 B box → [STK-11](../benchmarks/results/STK-11-ScopeBoxing.md) |
| COL-08 | `NegativeCacheBenchmark` | The steady state (`MissWith*`) and the first call (`ColdMisses*`) are **separate decision axes**. Keep the number for the heavier first call in the catalog too | ⚖️ Conditional - steady state 63.1 → 4.4 ns (0.07x), first call 1.87x and 13,168 B. Asking for the same key twice pays it back; requires a closed key set → [COL-08](../benchmarks/results/COL-08-NegativeCache.md) |
