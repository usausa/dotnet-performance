# 🔬zero-csharp を読んで出た項目の計測プラン(HX 370)

- 2026-12-22 に B550H(Ryzen 9 5900X / Zen 3、x86-64-v3)で作成。元は [OnurGumus/zero-csharp](https://github.com/OnurGumus/zero-csharp)(コミット 86957b8)
- ベンチマークと `Verify()` は入れてある。HX 370 でやるのは計測・判定・反映だけ
- **数字はすべて B550H の参考値**(短い実行で、ほかの作業と並行)。カタログには写さない
- **小さい差でも、信頼区間が重ならなければ記録する**(docs/benchmark-methodology.ja.md の判断基準)。小さいことを理由に見送らない
- 🗑️ 済んだらこの文書は消す

## 📊進捗サマリ

- 2026-12-22 時点。次にやること: HX 370 で `git pull` → §🧰準備 → §🏃計測のコマンドの A から順に流す
- ⬜ Z1〜Z30(30 件)
- 👤 利用者: コミットとプッシュ(HX 370 へ届けるため)、§🆔の新しい ID の確認、反映後のコミット

---

## 🔖凡例

| 印 | 意味 |
| --- | --- |
| ⬜ | まだ |
| 🔄 | 測った。反映がまだ |
| ✅ | 反映した |
| 🚫 | 反映しない(再現しなかった) |
| ⚖️ | 判定表にない結果。聞いて答えを待つ |
| ◎ ○ △ | 入れる価値(大・中・小) |
| ① ③ | JIT・Native AOT |

---

## 🆔新しいパターン ID の案

判定で「足す」となったものだけを、この表のとおりに足す。

| ID | 名前 | 一覧の「目的」の欄 | 項目 |
| --- | --- | --- | --- |
| MEM-07 | 倍々コピーによる模様の塗り | `Span.Fill` がベクトル化しない大きさの型を塗る | Z19 |
| BUF-09 | 世代番号による掃除と二重返却の検査 | 消す・確かめる処理を整数 1 つの比較にする | Z6・Z20 |
| DSP-07 | 型引数で組む処理の連鎖 | 段の間の呼び出しをインライン化させる | Z23 |
| BIT-06 | 小さな整数の組のハッシュ | `HashCode.Combine` より軽い混ぜ方 | Z27 |
| VEC-03 | 足し先を分ける合計 | 加算の待ち時間を並べて隠す | Z4 |
| SEQ-07 | 小さいファイルの読み込み | 読み方と確保の選び方 | Z12 |
| COL-09 | 上位 N 件は大きさを決めたヒープで | 全体の並べ替えと写しを避ける | Z9 |
| COL-10 | 時刻印による LRU | 当たりのたびの連結リストの付け替えをなくす | Z17 |
| TXT-12 | `double` の整数値・小数 2 桁の先回り整形 | 最短表現の計算を整数の整形に替える | Z1 |
| TXT-13 | 固定桁数の数字列の一括解析 | 8 桁を 1 回の読み込みで解く | Z11 |
| ASY-10 | `AsyncLocal` は入れ物を 1 度だけ入れる | 書き込みのたびの確保をなくす | Z28 |
| CON-04 | `Parallel` はまとまりで分ける | 要素ごとのデリゲート呼び出しをなくす | Z8 |
| CON-05 | 受け渡しの前に短く待つ | カーネルの待機と起床の往復を避ける | Z10 |
| CON-06 | 読みが多い値のスナップショット | 読む側のロックをなくす | Z26 |
| SYS-02 | 聞き手がいないときは測らない | 時刻の取得と記録の呼び出しを省く | Z25 |
| GEN-04 | 構造体のビジターに展開させる生成コード | 生成するのはメンバーの並びだけにする | Z13 |

---

## 🎯対象

| # | 状態 | 確かめること | 今のカタログ | 入れ先 | 群 | 価値 |
| --- | :---: | --- | --- | --- | --- | :---: |
| Z1 | ⬜ | `double` の整数値と小数 2 桁を、整数の整形で先回りする | なし | TXT-12 | B・C | ◎ |
| Z2 | ⬜ | 静的初期化子と同じ型に置いた `[ThreadStatic]` と表は、読むたびに確認が残る | AOTS-11 に仕組みだけ | BUF-05・BUF-07・AOTS-11・TYP-04 | B・C | ◎ |
| Z3 | ⬜ | AOT の既定の命令セットでの落ち幅と、`IlcInstructionSet` での戻り | VEC-01 に幅の説明だけ | VEC-01・BIT-03 | D | ○ |
| Z4 | ⬜ | 合計を 4 つに分けて足す、固定の幅、溢れの検査 | VEC-01 は足し先が 1 つ | VEC-03・VEC-01 | A | ◎ |
| Z5 | ⬜ | 標本ハッシュの偏り(`Column{n}` の名前)と、掛けてずらす索引 | BIT-01・BIT-02 に注意だけ | BIT-01・BIT-02・COL-04 | F | ○ |
| Z6 | ⬜ | 貸し出しの戻り値の型と、世代番号で二重返却を防ぐ費用 | STK-11 は using の戻り値だけ | STK-11・BUF-04・BUF-07・BUF-09 | B・C | ◎ |
| Z7 | ⬜ | 待機ループの待ち方 4 種 | ASY-06 に差し替えの数字だけ | ASY-06 | A | ◎ |
| Z8 | ⬜ | `Parallel` を要素ごとでなくまとまりで分ける | なし | CON-04 | G | ○ |
| Z9 | ⬜ | 上位 N 件を、大きさを決めたヒープで取る | なし | COL-09 | A | ◎ |
| Z10 | ⬜ | 受け渡しの前に短く待つ | なし | CON-05 | G | ○ |
| Z11 | ⬜ | 固定桁数の数字列の一括解析 | なし(TXT-09 は整形だけ) | TXT-13 | F | ○ |
| Z12 | ⬜ | 小さいファイルの読み方 4 種 | なし | SEQ-07 | G | ○ |
| Z13 | ⬜ | メンバーの並びを構造体のビジターに展開させる | GEN-02 は指針だけ | GEN-04 | F・C | ○ |
| Z14 | ⬜ | 型の初期化子に入れるものを、使うときまで分ける | generated-code-patterns §2 に規則がない | 同 §2・GEN-02・TYP-04 | A・E | ◎ |
| Z15 | ⬜ | 行と桁を、誤りのときだけ数える | なし | SEQ-01 | F | ○ |
| Z16 | ⬜ | 数えてから 1 回で作る文字列 | TXT-07 は長さが分かる場合だけ | TXT-07 | F | △ |
| Z17 | ⬜ | LRU を時刻印で作る | なし | COL-10 | F | ○ |
| Z18 | ⬜ | 一時領域をスレッドごとに 1 つ持つ | BUF-05 の注意に 1 行 | BUF-05 | F | ○ |
| Z19 | ⬜ | 3 バイト・24 バイトの型を倍々コピーで塗る | なし | MEM-07 | F | ○ |
| Z20 | ⬜ | 「訪れた」印を世代番号で消す | なし | BUF-09 | F | ○ |
| Z21 | ⬜ | めったに通らない `stackalloc` を別のメソッドへ | JIT-04 は throw と拡張だけ | JIT-04・STK-06 | F・C | ○ |
| Z22 | ⬜ | 型引数の構造体を `readonly` フィールドに持つと写しが入る条件 | R-10「差なし」 | MEM-04・R-10 | F・C | ○ |
| Z23 | ⬜ | 処理の連鎖を型引数で組む | DSP-05・DSP-06 はデリゲートと索引 | DSP-07 | B・C | ○ |
| Z24 | ⬜ | 交換の前に読む | CON-01 は `Exchange` だけ | CON-01・W-02 | A | ◎ |
| Z25 | ⬜ | 聞き手がいないときは時刻も取らない | W-03 は引数だけ | SYS-02・W-03 | F | ○ |
| Z26 | ⬜ | 読みが多い値の持ち方(ロック・番号・差し替え) | なし | CON-06 | G | ○ |
| Z27 | ⬜ | 小さな整数の組のハッシュ | なし | BIT-06・TYP-02 | A | ◎ |
| Z28 | ⬜ | `AsyncLocal` に入れ物を 1 度だけ入れる | なし | ASY-10 | F | ○ |
| Z29 | ⬜ | 整数のキーの線形探索の表 | COL-04・R-22 は文字列のキー | COL-04・COL-02・R-22 | F | ○ |
| Z30 | ⬜ | 空の列挙子を共有する | STK-07 は空配列だけ | STK-07 | B・C | ○ |

---

## 📏運用ルール

- 結果は `benchmarks/results/` に英語で書く(`## 日付, HX 370` → `- Verdict: …` → 環境のヘッダー付きの BDN の表)
- 新しい ID を足すときは、一覧の行・節・逆引きの行・results を、README の ja と en の両方に入れる。実装例は Lab のコードから取る
- **README.ja.md と README.md、docs の ja と en は、行数と見出しの行番号をそろえる**
- 改行は既存のまま。新しいファイルは CRLF。`dotnet build dotnet-performance.slnx -c Release` で警告 0。警告の抑止が要るなら先に聞く
- 判定表の「速い・遅い」は、信頼区間(Error の列、99.9 %)が重ならないこと。**倍率の大きさでは分けない**。「重なる」ときは生成コードとコードサイズを比べ、違えば ➖ として書き、同じなら「差なし」と書く
- 順位が参考値と逆になったら、もう 1 度測ってから書く。判定表にない結果が出たら、その項目だけ止めて聞く
- StdDev が平均の 20 % を超えた行(E を除く)は、そのまま「重なる」と判定しない。ログの `WorkloadActual` を起動ごとに比べ、片方の起動だけが外れていれば測り直す(B550H の AOT で、1.7 ns の行が、片方の起動だけ 8 回とも 16 ns になった)
- カタログに入れる数字は HX 370 の値だけ
- 計測は 1 つずつ流す(同じプロジェクトで 2 つ流すと、作業フォルダー `.bdn` がぶつかる)。計測中は、同じ機械でビルドや重い処理をしない
- `--runtimes` に書くのは 1 つだけ(2 つ以上だと、`Ratio` が最初のランタイムのジョブとの比になる)
- BDN は失敗しても終了コードが 0。群が終わるごとに、抜けた行と `NA` の行がないことを確かめる(`Alloc Ratio` の `NA` は、基準が 0 B のときの表示)
- 行番号は 2026-12-22 時点(README の ja と en は同じ)。ずれていたら見出しで探す
- コミットしない(usausa が行う)

---

## 🤖そのまま貼れるプロンプト

```
dotnet-performance リポジトリで、docs/zero-csharp-feedback-plan.ja.md の手順に従って HX 370 側の作業を行なってください。

背景: OnurGumus/zero-csharp を読んで出た 30 項目(Z1〜Z30)のベンチマークを、B550H(Zen 3)でリポジトリに入れました。
動くことは確かめてありますが、文書の数字は短い実行の参考値です。基準環境の HX 370 で測り、判定表で文言を決めてカタログへ
書いてください。

やること:
1. git pull のあと §🧰準備
2. §🏃計測のコマンドを A から順に、1 つずつ流す(合計で約 6 時間半)。群が終わるごとに、抜けた行と NA の行がないことを確かめる
3. Z1〜Z30 を判定表で「有効 / 条件つき / 差なし / 反証」に分ける
4. 「反映先」へ書く。新しいパターン ID は §🆔の表のとおりに足す
5. 判定表にない結果が出たら、その項目だけ止めて聞く。ほかの項目は進める
6. §✅完了条件を満たす(最後にこの文書を消す)
7. 完了報告は、Z1〜Z30 の判定と倍率の表から書く

ルール: 小さい差でも、信頼区間が重ならなければ記録する(小さいことを理由に見送らない)。カタログの数字は HX 370 の値だけ。
コミットしない(usausa が行う)。AGENTS.md(警告 0、警告の抑止は聞く、改行コードを変えない)。
計測中は同じ機械でビルドや他の重い処理をしない。自分で起こしたプロセスは PID で止める。
```

---

## 🧰準備

- [ ] `git pull`
- [ ] `dotnet build dotnet-performance.slnx -c Release` で警告 0
- [ ] .NET 10 と .NET 11 のランタイムがある。計測の途中で SDK を更新しない
- [ ] `C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe` がある(C・D・E)
- [ ] `Verify()` が通る: `benchmarks/PerformancePatterns.Benchmarks` で `dotnet run -c Release -f net11.0 -- --list flat` と `-f net10.0`、`benchmarks/PerformancePatterns.AotHarness` で `dotnet run -c Release -- --list flat`
- [ ] 測る前に、1 コア以上を使っているプロセスがないことを `Get-Counter '\Process(*)\% Processor Time'` で確かめる

---

## 🏃計測のコマンド

A・B・F・G は `benchmarks/PerformancePatterns.Benchmarks` で、C・D・E は `benchmarks/PerformancePatterns.AotHarness` で流す。C・D・E は同じ PowerShell で続けて流す(`PATH` を足すのは C の 1 行目だけ)。結果は `artifacts/z-<群>/results` に残る(git の管理外)。

**A: ◎、net11(Z4・Z7・Z9・Z14・Z24・Z27、約 1 時間)**

```powershell
dotnet run -c Release -f net11.0 -- --artifacts ../../artifacts/z-a --filter "*VectorWidthBenchmark*" "*FloatSumBenchmark*" "*SchedulerWaitBenchmark*" "*TopKBenchmark*" "*TypeInitGranularityBenchmark*" "*ConditionalExchange*" "*HashCombine*"
```

**B: net10 と net11(Z1・Z2・Z6・Z23・Z30、約 1 時間 10 分)**

```powershell
dotnet run -c Release -f net11.0 -- --runtimes net10.0 --job medium --artifacts ../../artifacts/z-b --filter "*DoubleFormatterBenchmark*" "*DoubleTwoDecimalsBenchmark*" "*ThreadStaticHolderBenchmark*" "*PooledLeaseBenchmark*" "*StructQueryBenchmark*" "*StructChainBenchmark*" "*EmptyEnumeratorBenchmark*"
```

**C: ③(Z1・Z2・Z6・Z13・Z21・Z22・Z23・Z30、約 1 時間 40 分)**

```powershell
$env:PATH += ';C:\Program Files (x86)\Microsoft Visual Studio\Installer'
dotnet run -c Release -- --runtimes nativeaot11.0 --job medium --artifacts ../../artifacts/z-c --filter "*DoubleFormatterBenchmark*" "*DoubleTwoDecimalsBenchmark*" "*StaticInitializerBenchmark*" "*ThreadStaticHolderBenchmark*" "*PooledLeaseBenchmark*" "*ShapeVisitorBenchmark*" "*ColdStackallocBenchmark*" "*StrategyFieldBenchmark*" "*StructQueryBenchmark*" "*StructChainBenchmark*" "*EmptyEnumeratorBenchmark*"
```

**D: ③ 命令セット 4 種(Z3、約 20 分)** — ジョブはクラスに書いてあるので `--runtimes` は付けない

```powershell
dotnet run -c Release -- --artifacts ../../artifacts/z-d --filter "*InstructionSetBenchmark*"
```

**E: ③ 起動(Z14、数分)**

```powershell
dotnet run -c Release -- --runtimes nativeaot11.0 --strategy ColdStart --launchCount 30 --iterationCount 1 --invocationCount 1 --unrollFactor 1 --artifacts ../../artifacts/z-e --filter "*TypeInitGranularityBenchmark*"
```

**F: ○、net11、1 スレッド(Z5・Z11・Z13・Z15〜Z22・Z25・Z28・Z29、約 1 時間 30 分)**

```powershell
dotnet run -c Release -f net11.0 -- --artifacts ../../artifacts/z-f --filter "*SampledHashSkewBenchmark*" "*FixedDigitsBenchmark*" "*ShapeVisitorBenchmark*" "*ErrorPositionBenchmark*" "*CountThenCreateBenchmark*" "*LruHitBenchmark*" "*LruInsertBenchmark*" "*ThreadScratchBenchmark*" "*PatternFill3Benchmark*" "*PatternFill24Benchmark*" "*VisitedMarkBenchmark*" "*ColdStackallocBenchmark*" "*StrategyFieldBenchmark*" "*MetricsGateBenchmark*" "*AsyncLocalWriteBenchmark*" "*IntKeyTableBenchmark*"
```

**G: ○、net11、並列と I/O(Z8・Z10・Z12・Z26、約 50 分)**

```powershell
dotnet run -c Release -f net11.0 -- --artifacts ../../artifacts/z-g --filter "*ParallelSumBenchmark*" "*ParallelComputeBenchmark*" "*HandoffSpinBenchmark*" "*SmallFileReadBenchmark*" "*SnapshotReadBenchmark*" "*SnapshotReadContendedBenchmark*"
```

---

## 🧪項目ごとの判定と反映先

参考値は B550H の net11 の JIT(断りのないもの)で、並びはベンチの行の順(左端が基準)。

### 🔤Z1 `double` の先回り整形(◎、B・C)

- ベンチ: `Txt/DoubleFormatterBenchmark.cs`(2 クラス)。実装: `src/PerformancePatterns/Txt/DoubleFormatter.cs`(テストあり)
- 参考値(既定の書式。標準 → 先回り): 整数値 133 → 6.4 ns、小数 2 桁 85.5 → 13.1 ns(net10 90.9 → 11.3)、桁がいっぱいの値 138 → 123 ns。整数だけの先回りは 3.7 ns。`"0.##"` は 216 / 141 / 120 → 7.0 / 10.4 / 9.6 ns。AOT の小数 2 桁は、既定の書式 123 → 17.8 ns、`"0.##"` 181 → 17.4 ns
- 800 万個の値で、標準と同じ文字列(書式 2 つ、net10 と net11)

| 観測 | 書くこと |
| --- | --- |
| 整数値と小数 2 桁が速い | TXT-12 を足す(倍率は値の種類ごとに書く) |
| 桁がいっぱいの値が遅い | TXT-12 に、得になる割合の条件(3 つの値から計算する)を付ける |
| net10 か AOT で順位が変わる | 分けて書く |

- 反映先: README 一覧・TXT-11(L3563〜)の後ろに TXT-12・逆引き、results/TXT-12-DoubleFormatter.md

### 🧊Z2 静的初期化子と同じ型に置いた static(◎、B・C)

- ベンチ: `Lab/StaticInitializerBenchmark.cs`(表の読み出しは `StaticInitializerBenchmark`、`[ThreadStatic]` は `ThreadStaticHolderBenchmark`)
- 表の形: `ComputedTable`(発行時に焼き込まれる)・`RunTimeTable`(`^` を使うので実行時になる)・`TableBesideNames`(焼き込める表を `string[]` と同じ型に置く)・`TableWithNamesHolder`(`string[]` を入れ子の型へ)・`SpanLiteral`
- `[ThreadStatic]` の形: `Separate` は初期化子のない型、`Beside` は `string[]` の初期化子と同じ型。`Value` は `int`、`Reference` は `int[]`
- 参考値(表。上の並び): ① は 5 つとも 1.6〜1.9 ns。③ は最小値で 1.75 / 2.05 / 2.05 / 1.64 / 1.59 ns(平均は揺れて重なる)
- 参考値(`[ThreadStatic]`、`Separate` → `Beside`): ① の値型は net11 1.23 ± 0.03 → 1.86 ± 0.38、net10 1.33 ± 0.07 → 1.60 ± 0.12 ns で、コードサイズは 64 → 230 B。参照型は net11 2.40 → 2.46、net10 2.41 → 2.43 ns で重なり、コードサイズも同じ。③ は値型 2.65 → 2.75、参照型 3.23 → 3.63 ns で重なる
- ① の仕組み: CoreCLR は、値型の `[ThreadStatic]` を、型に静的初期化子がないか初期化が済んでいるときだけ、スレッドのデータに直に置く(プロセス全体で 48 バイトまで。`src/coreclr/vm/threadstatics.cpp`、.NET 10 と 11 で同じ)

| 観測 | 書くこと |
| --- | --- |
| `BesideValue` が `SeparateValue` より遅い | BUF-05 の `[ThreadStatic]` の箇条に「値型は、静的初期化子のない型に置く」と、遅かった方(①・③)の数字。① はコードサイズも |
| `BesideReference` も `SeparateReference` より遅い | その文を参照型にも広げ、BUF-07 に 1 行 |
| ③で、`RunTimeTable`・`TableBesideNames` が `ComputedTable`・`TableWithNamesHolder` より遅い | AOTS-11 に数字、TYP-04 に「実行時の初期化子と分ける」 |
| ③で、表がどれも重なる | AOTS-11 に「読むたびの確認は測れない大きさ」 |

- 反映先: README BUF-05(L1054〜、`[ThreadStatic]` の箇条は L1110)・BUF-07(L1147〜)・TYP-04(L1966〜)、docs/aot-compatibility AOTS-11(L434〜)、results/LAB-StaticPreinitialization.md

### 🧮Z3 AOT の命令セット(○、D)

- ベンチ: `AotHarness/Lab/InstructionSetBenchmark.cs`。ジョブは x86-64-v2(発行の既定に当たる。基準)・v3・v4・native
- 参考値(4,096 要素。v2 / v3 / native): `VectorSum` 435 / 254 / 207 ns、`SpanIndexOf` 140 / 75 / 60 ns、`SpanSequenceEqual` 276 / 81 / 68 ns、`Utf8Encode` 275 / 124 / 138 ns、`LeadingZeros` 7.3 / 1.7 / 2.0 µs、`PopCounts` 2.0 / 1.8 / 1.9 µs

| 観測 | 書くこと |
| --- | --- |
| `VectorSum`・`SpanIndexOf`・`SpanSequenceEqual`・`Utf8Encode` のどれかが v3 で速い | VEC-01 の AOT の段落と、methodology の AOT の節の項 3 に倍率 |
| `LeadingZeros` が v3 で速い | BIT-03 に 1 行(既定の発行では `lzcnt` を使わない) |
| v4・native が v3 より速い | 「配布先が決まっているなら v4」の条件つきで書く |
| どれも重なる | VEC-01 に「既定のままで差はない」 |

- 反映先: README VEC-01(L2425〜)・BIT-03(L2298〜)、docs/benchmark-methodology の AOT の節(L34〜)、results/VEC-01-VectorSum.md

### 🧮Z4 足し先を分ける合計(◎、A)

- ベンチ: `Lab/VectorWidthBenchmark.cs`(`VectorWidthBenchmark` は `int`、`FloatSumBenchmark` は `double`。どちらも 64・4096 要素)
- 参考値(`int` 4096): `VectorT` 204、`Fixed128` 418、`Fixed256` 235、`Fixed512` 150、`Fixed256FourSums` 119、`Fixed256Checked` 567、`Enumerable.Sum` 304 ns
- 参考値(`double` 4096): スカラー 2,880、スカラー 4 分割 1,069、ベクトル 740、ベクトル 4 分割 257、`Enumerable.Sum` 2,919 ns

| 観測 | 書くこと |
| --- | --- |
| 4,096 要素で 4 分割が速い | VEC-03 を足す(`int` と `double` の倍率を別に書く) |
| 64 要素で速くない | VEC-03 に長さの条件 |
| `Fixed512` が `Fixed256` より速い | VEC-01 の表を作り直し、「`Vector<T>` は 256 ビットのままなので、512 は明示して書く」 |
| `Fixed512` が速くない | VEC-01 に「512 ビットに広げる得はない」 |
| `Fixed256Checked` が `Enumerable.Sum` より遅い | VEC-01 に「溢れの検査が要るなら `Enumerable.Sum`」 |

- 注意として書く: 浮動小数点の合計は、足す順が変わると結果が変わる
- 反映先: README VEC-02(L2471〜)の後ろに VEC-03・VEC-01 の表(L2425〜)、results/VEC-03-SplitSum.md

### 🔢Z5 標本ハッシュの偏り(○、F)

- ベンチ: `Lab/SampledHashSkewBenchmark.cs`(`Column{n}` 32・64・128 個、業務の列名 32 個)
- 参考値(辞書・マスク・掛けてずらす): `Column` 32 個 当たり 339 / 299 / 304、外れ 201 / 257 / 411 ns。64 個 当たり 607 / 849 / 767、外れ 356 / 874 / 731 ns。128 個 当たり 1,347 / 2,630 / 2,160、外れ 841 / 3,607 / 1,553 ns。業務 32 個 当たり 285 / 235 / 182、外れ 232 / 194 / 132 ns

使うバケットの数と、当たり 1 回の比較の数(機械によらない):

| 名前 | マスク | 掛けてずらす |
| --- | --- | --- |
| `Column` 16 個 | 10、1.375 | 16、1.0 |
| `Column` 32 個 | 10、2.125 | 20、1.4375 |
| `Column` 64 個 | 10、3.719 | 20、2.875 |
| `Column` 128 個 | 20、5.984 | 29、4.227 |
| 業務 32 個 | 18、1.97 | 25、1.25 |

| 観測 | 書くこと |
| --- | --- |
| `Column` のどれかの個数で、標本の表が辞書より遅い | BIT-01 と COL-04 に条件「連番の付いた名前は、その個数から辞書」 |
| 掛けてずらす方が、4 つの名前の当たりのどれでも遅くない | `src/PerformancePatterns/Col/SampledNameTable.cs` の索引を替え、`*SampledNameTableBenchmark*` で COL-04 を測り直す。外れが遅くなる名前があれば、その数字も書く |
| 名前によって速い・遅いが分かれる | 実装は替えず、BIT-02 の注意に上の表と数字 |

- 反映先: README BIT-01(L2195〜)・BIT-02(L2259〜)・COL-04(L2913〜)、results/COL-04-SampledNameTable.md

### 🧺Z6 貸し出しの型と二重返却の検査(◎、B・C)

- ベンチ: `Lab/PooledLeaseBenchmark.cs`(クラス・素の構造体・世代番号・世代番号を `Interlocked` で・クラスの async・世代番号の async)
- 参考値: 10.7 ns/32 B・5.8・4.6・5.2・23.7/104 B・27.7/72 B。net10 は 9.6・4.3・4.2・4.3。AOT は 15.8・8.3・8.5・8.9・32.5・29.0
- 素の構造体は、写しから 2 度返せる(`Verify()` にある)

| 観測 | 書くこと |
| --- | --- |
| 構造体がクラスより速く、確保が 0 B | STK-11 と BUF-04 に、プールの貸し出しの例として |
| 世代番号と素の構造体が重なる | BUF-07 の注意に「二重返却は世代番号で防ぐ。費用は測れない」、BUF-09 |
| 世代番号が遅い | 差の ns を付けて BUF-09 |
| `Interlocked` が遅い | 「別のスレッドが返すことがあるときだけ」と差の ns |
| async で構造体の得が消える | STK-11 に「`await` をまたぐと確保が減るだけ」 |

- 反映先: README STK-11(L883〜)・BUF-04(L1024〜)・BUF-07(L1147〜)・BUF-08(L1200〜)の後ろに BUF-09、results/BUF-09-Generation.md(Z20 と同じファイル)

### 🔄Z7 待機ループの待ち方(◎、A)

- ベンチ: `Lab/SchedulerWaitBenchmark.cs`。4 つとも、待つ前に起こしてある(スレッドの行き来は含まない)
- 参考値: `WhenAny` + `Delay` 1,057 ns/896 B、`WaitAsync` 164 ns/264 B、`SemaphoreSlim` 1,051 ns/719 B、使い回しのタイマー 93 ns/0 B

| 観測 | 書くこと |
| --- | --- |
| `WaitAsync` が `WhenAnyDelay` より速い | ASY-06 の「`WaitAsync` で待つ」の箇条に数字 |
| `ReusedTimer` が `WaitAsync` より速く、確保が 0 B | ASY-06 に、起こす回数が多いときの形として `WakeSource` |
| `SemaphoreWait` が `WaitAsync` より遅い | ASY-06 に「時間つきの `SemaphoreSlim.WaitAsync` は使わない」 |

- 注意として書く: `WakeSource` を待てるのは 1 つのループだけ。前の待ちの時間切れが遅れて届くと、次の待ちが早く終わることがあるので、起きるたびに時刻を確かめる
- 反映先: README ASY-06(L3757〜)、results/ASY-06-SchedulerPrimitive.md

### 🔒Z8 `Parallel` の分け方(○、G)

- ベンチ: `Lab/ParallelSumBenchmark.cs`(`ParallelSumBenchmark` は軽い合計、`ParallelComputeBenchmark` は 1 件が 14 ns ほどの計算)
- 参考値(合計 100 万件。逐次・要素ごと・まとまり・PLINQ): 62 / 497 / 39 / 243 µs。まとまりは 10 万件で 2.0 倍遅く、1,000 万件で 0.17 倍
- 参考値(計算 1 万件。逐次・要素ごと・`Partitioner`・まとまり): 142 / 47.9 / 55.1 / 70.1 µs。1,000 件では 1.37 倍遅く、10 万件で 0.16 倍

| 観測 | 書くこと |
| --- | --- |
| 軽い合計で、まとまりが逐次より速い長さがある | CON-04 を足す(勝ち始める長さと、要素ごとの倍率を付ける) |
| 計算では要素ごとも速い | CON-04 の条件に「1 件の仕事が軽いほど、まとまりで分ける」 |
| どの長さでも逐次が速い | CON-04 に「メモリの読み出しで頭打ちになる合計は並べない」 |

- 反映先: README CON-03(L4045〜)の後ろに CON-04、results/CON-04-ParallelChunk.md

### 🗃️Z9 上位 N 件(◎、A)

- ベンチ: `Lab/TopKBenchmark.cs`(1,000・10 万件から 10・100 件。並びはばらばらと昇順)
- 参考値(1,000 件から 10 件、ばらばら): `OrderBy.Take` 12.2 µs/20,392 B、写して並べ替え 43.9 µs、`PriorityQueue` 2.70 µs/336 B、ヒープ 1.90 µs/104 B。昇順(毎回入れ替わる並び)では、ヒープと `PriorityQueue` が 1.07〜4.85 倍遅い

| 観測 | 書くこと |
| --- | --- |
| ばらばらの並びで、ヒープか `PriorityQueue` が速い | COL-09 を足す |
| ヒープが `PriorityQueue` より速い | COL-09 に両方の数字。既定は標準の `PriorityQueue`、その差まで取りたい所だけヒープ |
| 昇順で基準より遅い | COL-09 の条件に「取る側へ並んだ入力では `OrderBy.Take`」 |

- 反映先: README COL-08(L3118〜)の後ろに COL-09、results/COL-09-TopK.md

### 🔒Z10 受け渡しの前に短く待つ(○、G)

- ベンチ: `Lab/HandoffSpinBenchmark.cs`(2 スレッドの往復。返事を作る時間は 0・2・20 µs)。`BurstSpin` は、前の待ちから 50 µs 以内なら 25 µs まで回ってから眠る
- 参考値(`KernelEvent`・`Semaphore`・`SlimNoSpin`・`SlimDefault`・`SlimLongSpin`・`BurstSpin`): 返事 2 µs で 13.7 / 2.68 / 14.4 / 2.49 / 2.53 / 2.81 µs。0 µs で 9.8 / 0.18 / 15.2 / 0.13 / 0.10 / 0.28 µs。20 µs で 32.4 / 20.4 / 32.4 / 26.7 / 20.4 / 20.4 µs

| 観測 | 書くこと |
| --- | --- |
| 返事 2 µs で、回ってから眠る形が `KernelEvent` より速い | CON-05 を足す(既定は `SemaphoreSlim` か `ManualResetEventSlim`) |
| 返事 20 µs で `SlimDefault` だけ遅い | CON-05 に「返事が長いときは、時間で上限を決めて回る」 |
| StdDev が平均の 20 % を超える | Zen 5 と Zen 5c の混在による揺れ。もう 1 度測り、同じなら範囲で書く |

- 注意として書く: 回っている間は 1 コアを使う
- 反映先: README CON-04 の後ろに CON-05、results/CON-05-HandoffSpin.md

### 🔤Z11 固定桁数の数字列(○、F)

- ベンチ: `Lab/FixedDigitsBenchmark.cs`(UTF-8 の 8 桁)
- 参考値: `int.TryParse` 11.4、1 桁ずつで早い終了 6.7、1 桁ずつで失敗を集める 9.2、8 桁を 1 回 4.5 ns

| 観測 | 書くこと |
| --- | --- |
| 8 桁を 1 回が最も速い | TXT-13 を足す |
| 早い終了の形と重なる | TXT-09 に「固定桁は 1 桁ずつのループで足りる」と倍率 |

- 注意として書く: `int.TryParse` は末尾の NUL を許す(`NumberStyles.None` でも)。手書きの形は通さない。8 桁を 1 回の形はリトルエンディアンが前提
- 反映先: README TXT-12 の後ろに TXT-13(または TXT-09 L3438〜)、results/TXT-13-FixedDigits.md

### 📜Z12 小さいファイル(○、G)

- ベンチ: `Lab/SmallFileReadBenchmark.cs`(1・16・256 KB)
- 参考値(16 KB): `ReadAllBytesAsync` 88.8 µs/17,194 B、`ReadAllBytes` 67.3 µs、プール + `FileStream` の非同期 87.2 µs/689 B、プール + `RandomAccess.Read` 53.2 µs/97 B

| 観測 | 書くこと |
| --- | --- |
| 16 KB で `RandomAccess` が速く、確保が 1 KB 未満 | SEQ-07 を足す |
| 大きさで順位が変わる | 大きさごとの行にする |

- 注意として書く: `RandomAccess.Read` と `ReadAllBytes` は読み終わるまでスレッドを止める。手元のファイルに限る
- 反映先: README SEQ-06(L2770〜)の後ろに SEQ-07、results/SEQ-07-SmallFileRead.md

### 🏭Z13 構造体のビジター(○、F・C)

- ベンチ: `Lab/ShapeVisitorBenchmark.cs`(手書き・構造体のビジター・インターフェースのビジター・同じく 4 種類・取得関数の表)
- 参考値: 2.38 / 2.58 / 5.90 / 16.8 / 48.1 ns + 120 B。AOT は 3.3 / 6.2 / 19.8 / 39.1 / 48.7 ns

| 観測 | 書くこと |
| --- | --- |
| 構造体のビジターが手書きと重なり、インターフェースより速い | GEN-04 を足す |
| AOT では手書きより遅い | GEN-04 に AOT の行 |
| 取得関数の表が最も遅く、確保がある | GEN-04 に「値を `object` で受ける表は作らない」 |

- 反映先: README GEN-03(L4290〜)の後ろに GEN-04、docs/generated-code-patterns に 1 行、results/GEN-04-ShapeVisitor.md

### 🏭Z14 型の初期化子の分け方(◎、A・E)

- ベンチ: `Lab/TypeInitGranularityBenchmark.cs`(36 型の登録。`ColdStart` で 30 回起動)
- 参考値: 7.081 ± 0.438 → 3.540 ± 0.340 ms(0.50 倍)。AOT は中央値で 57.5 → 26.7 µs(30 回のうち 1 回ほど大きく外れるので、AOT は中央値で比べる)

| 観測 | 書くこと |
| --- | --- |
| 分けた方が速い | generated-code-patterns §2 に「型の初期化子に置くのは最初に要るものだけ。残りは入れ子の型へ」、GEN-02 と TYP-04 に 1 行ずつ |
| AOT(E)でも速い | 同じ所に AOT の数字 |

- 反映先: docs/generated-code-patterns §2(L85〜)、README GEN-02(L4257〜)・TYP-04(L1966〜)、results/LAB-TypeInitGranularity.md

### 📜Z15 行と桁は誤りのときだけ(○、F)

- ベンチ: `Lab/ErrorPositionBenchmark.cs`(100 行の字句の切り出し)
- 参考値: 数えながら 3,209、位置だけ 2,915、位置だけ + `IndexOfAnyExcept` 4,404、最後に 1 回数える 166 ns。コードサイズは 254 / 219 B(数えながら / 位置だけ)

| 観測 | 書くこと |
| --- | --- |
| 位置だけが速い | SEQ-01 に「行と桁は、誤りのときに `Count('\n')` と `LastIndexOf('\n')` で出す」 |
| 重なる | 同じ文を ➖ とコードサイズで |
| `IndexOfAnyExcept` が遅い | SEQ-01 に「8 文字ほどの空白の読み飛ばしには使わない」 |

- 反映先: README SEQ-01(L2548〜)、results/SEQ-01-SpanTokenizer.md

### 🔤Z16 数えてから作る文字列(△、F)

- ベンチ: `Lab/CountThenCreateBenchmark.cs`(4 件はスタックに収まり、32 件は収まらない)
- 参考値(`StringBuilder`・プールで伸ばす・数えてから作る): 4 件 98.7 / 76.9 / 69.0 ns、32 件 520 / 514 / 878 ns

| 観測 | 書くこと |
| --- | --- |
| 4 件で速く、32 件で遅い | TXT-07 に「スタックに収まるときだけ得。2 回書く形はプールで伸ばすより遅い」 |
| どちらでも速い | TXT-07 に実装例として足す |
| どちらでも速くない | TXT-07 の注意に「数えてから作る形は得がない」と数字 |

- 反映先: README TXT-07(L3336〜)、results/TXT-07-StringCreate.md

### 🗃️Z17 時刻印の LRU(○、F)

- ベンチ: `Lab/LruTouchBenchmark.cs`(`LruHitBenchmark` は 1,024 件、`LruInsertBenchmark` は 128・1,024 件)
- 参考値: 当たり 27.8 → 6.8 ns。満杯での追加(1,024 件)は、連結リスト 34.1 ns/48 B、時刻印を全部見る 502 ns、8 個だけ見る 68.7 ns/0 B

| 観測 | 書くこと |
| --- | --- |
| 当たりが速い | COL-10 を足す |
| 全部見る追加が遅い | COL-10 の条件に「当たりが多い使い方」。追加も多いなら 8 個だけ見る |

- 注意として書く: 8 個だけ見る形は、正確な LRU ではない
- 反映先: README COL-09 の後ろに COL-10、results/COL-10-StampedLru.md

### 🧺Z18 スレッドごとの一時領域(○、F)

- ベンチ: `Lab/ThreadScratchBenchmark.cs`(256・4,096 バイトを 3 つ)
- 参考値(4,096): プールから 3 回 101.5、プールから 1 回 21.2、スレッドの領域から 3 回 12.2 ns

| 観測 | 書くこと |
| --- | --- |
| スレッドの領域が、プール 3 回より速い | BUF-05 の `[ThreadStatic]` の箇条に、位置を戻す形と数字 |
| プール 1 回が、プール 3 回より速い | BUF-05 と BUF-01 に「まとめて 1 回借りて切り分ける」 |

- 反映先: README BUF-05(L1054〜、`[ThreadStatic]` の箇条は L1110)、results/BUF-05-TemporaryBuffer.md

### 💾Z19 模様の塗り(○、F)

- ベンチ: `Lab/PatternFillBenchmark.cs`(3 バイトと 24 バイトの型、16・64・256・4,096 要素)
- 参考値(`Span.Fill` → 倍々コピー): 3 バイトは 16 要素 9 → 19、256 要素 138 → 39.6、4,096 要素 1,592 → 141 ns。24 バイトは 10 → 24、171 → 73、2,819 → 1,268 ns

| 観測 | 書くこと |
| --- | --- |
| 速い長さがある | MEM-07 を足す(速くなる長さを付ける) |
| 16 要素で遅い | MEM-07 の条件に「短い範囲は `Span.Fill`」 |

- 注意として書く: `Span.Fill` は、参照を含まず、大きさが 2 の累乗で `Vector<byte>` 以下の型ならベクトル化する。倍々コピーを使うのは、それ以外の大きさだけ
- 反映先: README MEM-06(L380〜)の後ろに MEM-07、results/MEM-07-PatternFill.md

### 🧺Z20 世代番号で消す印(○、F)

- ベンチ: `Lab/VisitedMarkBenchmark.cs`(256・16,384 要素の表に 16 か所の印)
- 参考値(全部消す・触った所だけ消す・世代番号・`HashSet`): 16,384 で 152 / 21.9 / 14.9 / 86.6 ns、256 で 17 / 23 / 21 / 54 ns

| 観測 | 書くこと |
| --- | --- |
| 16,384 で、世代番号か触った所だけ消す形が速い | BUF-09(Z6 と同じ節) |
| 256 で全部消すのが最も速い | BUF-09 の条件に「小さい表は `Array.Clear`」 |

- 注意として書く: 番号が一周したら全部消す
- 反映先: README BUF-08(L1200〜)の後ろに BUF-09、results/BUF-09-Generation.md

### ⚙️Z21 めったに通らない `stackalloc`(○、F・C)

- ベンチ: `Lab/ColdStackallocBenchmark.cs`
- 参考値: 2.98 → 1.23 ns、コードサイズ 1,720 → 163 B。AOT は 5.58 → 1.63 ns

| 観測 | 書くこと |
| --- | --- |
| 別のメソッドにした方が速い | JIT-04 の対象に「めったに通らない `stackalloc`」、STK-06 に 1 行 |
| 重なる | JIT-04 に ➖ とコードサイズ |

- 反映先: README JIT-04(L1422〜)・STK-06(L652〜)、results/JIT-04-ColdPathSplit.md

### 💾Z22 型引数の構造体と `readonly` フィールド(○、F・C)

- ベンチ: `Lab/StrategyFieldBenchmark.cs`。`Inline64` は中身がインライン化される 64 バイトの構造体、`Call16`・`Call64` はインライン化されない 16・64 バイトの構造体
- 参考値(素のフィールド → `readonly`): インライン 1.364 → 1.368、`Call16` 2.155 → 2.994、`Call64` 1.995 → 3.069 ns。`Unsafe.AsRef(in field)` で呼ぶと 2.014 ns

| 観測 | 書くこと |
| --- | --- |
| `Call` の 2 つで `readonly` が遅く、`AsRef` で戻る | MEM-04 に「型引数の構造体を `readonly` フィールドに持つと、インライン化されない呼び出しのたびに全体を写す」 |
| インラインの 2 つは重なる | R-10 の「差なし」に、条件「呼び出しがインライン化されるとき」と、MEM-04 への参照 |
| `Call` でも重なる | R-10 は今のまま。MEM-04 に生成コードの違いだけ ➖ で |

- 注意として書く: 状態を持つ構造体を `readonly` フィールドに置くと、呼び出しは写しに対して行なわれ、状態が進まない。IDE0044 は `readonly` を勧めてくるが、主コンストラクターの引数をそのまま使えば出ない
- 反映先: README MEM-04(L259〜)・不採用の一覧の R-10、docs/rejected-patterns R-10(L213〜)、docs/benchmark-methodology の R-10 の行、results/MEM-04-StructPass.md

### 🚦Z23 型引数で組む連鎖(○、B・C)

- ベンチ: `Lab/StructChainBenchmark.cs`(4 段の連鎖)、`Lab/StructQueryBenchmark.cs`(絞り込みと変換と合計、16・1,024 件)
- 参考値(連鎖。手書き・デリゲート・インターフェースの配列・構造体): 0.63 / 11.95 / 11.30 / 1.05 ns。AOT は 0.62 / 7.6 / 2.3 / 1.0 ns。構造体も 1 つのループに展開される。手書きとの差は、段の設定値をフィールドから読む分(手書きは定数)
- 参考値(1,024 件。ループ・LINQ・デリゲート・構造体): 625 / 1,361 + 48 B / 1,061 / 976 ns。net10 は 641 / 931 / 798 / 647 ns。AOT は 894 / 12,223 + 88 B / 3,310 / 912 ns

| 観測 | 書くこと |
| --- | --- |
| 連鎖で、構造体がデリゲートとインターフェースの配列より速い | DSP-07 を足す |
| 1,024 件で、構造体がデリゲートより速い | DSP-07 に 2 つ目の例 |
| 1,024 件で重なる | DSP-07 に「要素ごとの仕事が軽いループでは差が出ない」 |
| ③で、LINQ・デリゲートとの差が ① より大きい | DSP-07 に AOT の行と、README の「AOT では前提が変わる項目」の表に行 |

- 注意として書く: 型の組み合わせの数だけコードが増える。組み方が実行時に決まるなら DSP-05・DSP-06。連鎖の構造体には `readonly` を付けない(付けると、段がインライン化されないときに呼ぶたびに写す → Z22)
- 反映先: README DSP-06(L1767〜)の後ろに DSP-07、「AOT では前提が変わる項目」の表(L4388〜)、results/DSP-07-StructChain.md

### 🔒Z24 交換の前に読む(◎、A)

- ベンチ: `Lab/ConditionalExchangeBenchmark.cs`(1 スレッドと 4 スレッド)
- 参考値: 2.02 → 0.48 ns。4 スレッドで 39.7 → 1.69 ns

| 観測 | 書くこと |
| --- | --- |
| 読んでからの方が速い | CON-01 に「済んだ後も何度も呼ばれるなら、先に読む」と 2 つの数字、W-02 に 1 行 |

- 反映先: README CON-01(L3921〜)、docs/waste-review-checklist W-02(L45〜)、results/CON-01-DisposeGuard.md

### 🖥️Z25 聞き手がいないときは測らない(○、F)

- ベンチ: `Lab/MetricsGateBenchmark.cs`(`Histogram<double>.Enabled` を先に見る)
- 参考値(いつも測る・見てから測る・仕事だけ): 聞き手なし 52.6 / 3.4 / 2.3 ns、聞き手あり 56.2 / 56.3 ns

| 観測 | 書くこと |
| --- | --- |
| 聞き手なしで速く、聞き手ありで重なる | SYS-02 を足す、W-03 に「時刻の取得も同じ」 |
| 聞き手ありで遅い | SYS-02 に差の ns |

- 反映先: README SYS-01(L4103〜)の後ろに SYS-02、docs/waste-review-checklist W-03(L52〜)、results/SYS-02-MetricsGate.md

### 🔒Z26 読みが多い値の持ち方(○、G)

- ベンチ: `Lab/SnapshotReadBenchmark.cs`(`long` 4 つの値。`SnapshotReadContendedBenchmark` は 4 スレッド)
- 参考値(ロック・番号・差し替え): 読み 7.9 / 2.6 / 1.9 ns、書き 8.3 / 8.3 / 11.9 ns + 48 B、4 スレッドの読み 142 / 7.9 / 4.5 ns

| 観測 | 書くこと |
| --- | --- |
| 1 スレッドか 4 スレッドの読みで、番号か差し替えがロックより速い | CON-06 を足す |
| 書きで差し替えだけ確保がある | CON-06 の選び方に「まれに書くなら差し替え、書くときに確保したくないなら番号」 |

- 注意として書く: 番号の形は `Volatile.ReadBarrier`・`WriteBarrier`(.NET 10 から)を使う。番号を確かめるまで、読んだ値を使わない
- 反映先: README CON-05 の後ろに CON-06、results/CON-06-SnapshotRead.md

### 🔢Z27 整数の組のハッシュ(◎、A)

- ベンチ: `Lab/HashCombineBenchmark.cs`(ハッシュだけと、8×8・64×64 の組の辞書)
- 参考値(`HashCode.Combine`・掛けて xor・掛けてずらす・`record struct` の既定): ハッシュ 2.51 / 0.57 / 0.84 / 0.56 ns、64×64 の辞書 9.50 / 5.24 / 5.95 / 5.30 ns、8×8 の辞書 5.50 / 2.96 / 3.32 / 2.95 ns
- 当たり 1 回の比較の数(64×64、機械によらない): 1.42 / 1.18 / 1.14 / 1.14。`x ^ y` は 32.5

| 観測 | 書くこと |
| --- | --- |
| 辞書でも `HashCode.Combine` より速い | BIT-06 を足す。TYP-02 に「小さな整数の組なら `record struct` の既定で足りる」 |
| ハッシュだけ速く、辞書では重なる | TYP-02 に ➖ で 1 行 |

- 注意として書く: 外から来る値をキーにする辞書は `HashCode.Combine` のまま(実行ごとに種が変わる)。`x ^ y` は使わない
- 反映先: README BIT-05(L2372〜)の後ろに BIT-06、TYP-02(L1876〜)、results/BIT-06-HashCombine.md

### 🔄Z28 `AsyncLocal` の書き込み(○、F)

- ベンチ: `Lab/AsyncLocalWriteBenchmark.cs`(ほかの `AsyncLocal` が 0 個と 4 個)
- 参考値(値を入れ替える・同じ参照を入れ直す・入れ物の中を書き替える・読む): 0 個で 31.2 ns + 112 B / 1.43 / 1.61 / 1.66 ns、4 個で 56.8 ns + 208 B / 4.38 / 4.17 / 4.44 ns

| 観測 | 書くこと |
| --- | --- |
| 値の入れ替えだけが確保し、入れ物の書き替えが速い | ASY-10 を足す |
| 4 個で、読むのも遅くなる | ASY-10 に「`AsyncLocal` は 1 つにまとめる」 |

- 注意として書く: 入れ物の中の変更は、その入れ物を受け継いだすべての流れから見える
- 反映先: README ASY-09(L3892〜)の後ろに ASY-10、results/ASY-10-AsyncLocalWrite.md

### 🗃️Z29 整数のキーの線形探索(○、F)

- ベンチ: `Lab/IntKeyTableBenchmark.cs`(ばらばらの `int` のキー、16・256・4,096 件)
- 参考値(256 件。`Dictionary`・`FrozenDictionary`・線形探索): 当たり 3.53 / 3.75 / 2.22 ns、外れ 2.54 / 2.87 / 2.51 ns

| 観測 | 書くこと |
| --- | --- |
| 当たりで線形探索が速い | COL-04 に、整数のキーの行。R-22 に「文字列のキーの話」と条件 |
| 件数で順位が変わる | 件数ごとの行にする |
| `FrozenDictionary` が `Dictionary` より遅い | COL-02 の `int` のキーの箇条に件数の行 |

- 反映先: README COL-04(L2913〜)・COL-02(L2852〜)、docs/rejected-patterns R-22(L365〜)、results/LAB-HashTableDesign.md

### 🥞Z30 空の列挙子の共有(○、B・C)

- ベンチ: `Lab/EmptyEnumeratorBenchmark.cs`。`Mixed` は、呼ぶ側に 5 種類の型が来て、半分が空
- 参考値(毎回 `new` → 空なら共有): 空 9.76 ns/32 B → 5.69/0、3 件 5.19/0 → 14.45/32 B、混ざる 29.8/37 B → 24.8/21 B。AOT は 12.9/32 B → 9.75/0、25.5/32 → 26.6/32、32.0/37 → 30.5/21

| 観測 | 書くこと |
| --- | --- |
| 空と `Mixed` で、共有した方の確保が減る | STK-07 に「空なら `[]` の列挙子を返す」 |
| 3 件で、共有した方が遅く確保もある(①) | STK-07 の条件に「来る型が 1 つに決まる呼ぶ側では、毎回 `new` の方が確保が消える」 |
| AOT では 3 件でも重なる | 条件を JIT だけに絞る |

- 反映先: README STK-07(L687〜)、results/STK-07-LazyAllocation.md

---

## ✅完了条件

- [ ] Z1〜Z30 が ✅ か 🚫(⚖️ は答えが来てから)
- [ ] 足した ID は、一覧・節・逆引き・results が、README の ja と en の両方にそろっている
- [ ] README.ja.md と README.md、docs の ja と en の行数と `#` 見出しの行番号が一致
- [ ] 変えたファイルは既存の改行のまま、新しいファイルは CRLF
- [ ] `dotnet build dotnet-performance.slnx -c Release` で警告 0、テストが通る
- [ ] `Verify()` が通る(§🧰準備の 3 つの `--list flat`)
- [ ] カタログに入れた数字は HX 370 の値だけ(B550H の参考値を写していない)
- [ ] `git status` に `.bdn/` と `artifacts/` が出ない
- [ ] この文書を消す

---

## 📎付録: B550H での動作確認

- 群 A〜G のベンチを、全部のパラメーターで短い回数だけ流し、失敗した行はなかった(① は net11。③ は C・D・E)
- B550H は x86-64-v3 までなので、D の v4 だけは起動できず、確かめていない

## 📜記録

| 日付 | 要点 |
| --- | --- |
| 2026-12-22 | B550H で作成 |
