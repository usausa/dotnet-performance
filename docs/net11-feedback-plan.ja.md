# 🔬net11 の適用と外部の資料から出た知見の再計測プラン(HX 370)

- 2026-11-22 に B550H(Ryzen 9 5900X / Zen 3、x86-64-v3)で作成。K1〜K6 は、Smart の各ライブラリへ net11 の実測を当てはめた作業で測った、カタログにまだない知見
- K7〜K17 は、同じ日に外部の資料 2 つ(TheCodeTraveler/AsyncAwaitBestPractices と、組織 ZeroAlloc-Net の約 30 リポジトリ)を確かめて出た候補。カタログの記述の誤りや抜けの疑いと、カタログにない形
- K18・K19 は、2026-11-28 に D:\GitHub のライブラリの非同期の形を数えて足した、runtime-async を使う所・まだ使わない所の調査
- **数字はすべて B550H の参考値か、相手の環境の値。** 相手の数字は環境も BDN の設定も違うので、仮説の出どころとしてだけ書く。基準環境(HX 370 / x86-64-v4)で測り直し、各項目の判定表で文言を決めてから反映する
- 🗑️ 全部済んだらこの文書は消す


## 📊進捗サマリ

- 2026-11-22 時点。次にやること: HX 370 で `git pull` → §🧰準備 → K1 から順に測る
- ⬜ K1 引数なしの生成は実行の構成で順位が入れ替わる(GEN-03・AOT・測り方)
- ⬜ K2 引数なしのメソッドも `MethodInvoker` が速い(GEN-03)
- ⬜ K3 `GetInterfaces()` の負担は型の形で変わる(TYP-08・W-07)
- ⬜ K4 `CopyTo(Array, int)` は `List<T>` の `ICollection.CopyTo` に任せる(COL-06)
- ⬜ K5 書き方の注意 2 つ(TYP-04・MEM-02。計測なし)
- ⬜ K6 型引数で引ける `Nullable.GetUnderlyingType` は net11 でも TYP-04 が速い(TYP-08)
- ⬜ K7 runtime-async はライブラリの `lib/net11.0` で有効にしない(Mono で動かない。ASY-01・ASY-05・D1)
- ⬜ K8 Native AOT の動き 2 つ(AOTP-10 の `RegexOptions.Compiled`・総称の `is T` が返らない)
- ⬜ K9 R-22 の対照に同じハッシュが使われていない
- ⬜ K10 デリゲートがスタックに置かれる条件(DSP-04)
- ⬜ K11 `throw` を含むメソッドのインライン化(JIT-04)
- ⬜ K12 型での振り分け(JIT-03 の参照型の `T`・実行時の `Type` の件数の段)
- ⬜ K13 逃避解析が効く範囲(小さい配列・Tier0・Native AOT)
- ⬜ K14 非同期の書き方 2 つ(SuppressThrowing・try/finally の包みの素通し)
- ⬜ K15 COL-02 の古い文言と、測っていない 2 つの形(int キー・FrozenSet)
- ⬜ K16 測り方の落とし穴 4 つ(methodology)
- ⬜ K17 `Enum.ToString` の割り当て(generated-code-patterns §6)
- ⬜ K18 runtime-async を使う所・まだ使わない所(D:\GitHub のライブラリの非同期の形ごと)
- ⬜ K19 runtime-async の前提と道具(iOS の CoreCLR・ReadyToRun・Native AOT・カバレッジ・動きが同じか)
- 👤 利用者: この文書のコミットとプッシュ(HX 370 へ届けるため)。反映後のコミット

---

## 🔖凡例

| 印 | 意味 |
| --- | --- |
| ⬜ | まだ |
| 🔄 | 進めている |
| ✅ | 反映した |
| 🚫 | 反映しない(再現しなかった) |
| ⚖️ | 利用者が決める |
| ◎ ○ △ | 入れる価値(大・中・小) |

| 構成 | 内容 | 作り方 |
| --- | --- | --- |
| ① | CoreCLR(JIT、動的コードあり) | ふつうの `dotnet run`・BDN の既定のジョブ |
| ② | CoreCLR で動的コードが無効(JIT は動く) | `PublishAot=true` のプロジェクトを `dotnet run`。`IsDynamicCodeSupported`・`IsDynamicCodeCompiled` が false になる |
| ③ | 発行した Native AOT | AotHarness(`--runtimes nativeaot11.0`)か、発行した exe |
| ④ | Mono(Blazor WebAssembly) | net11.0 の Blazor WebAssembly のアプリをブラウザーで動かす(K7 だけ) |

---

## 🎯対象

| # | 中身 | 今のカタログ | 入れ先 | 構成 | 価値 |
| --- | --- | --- | --- | --- | --- |
| K1 | 引数なしの生成は ①②③ で順位が入れ替わる。②と③は `RuntimeFeature` では区別できず、`JitInfo.GetCompiledMethodCount()` で区別できる | ①③だけ。②は「`dotnet run` は JIT のままで、AOT の判定がうそをつく」の 1 文(methodology §🅰️) | README GEN-03・⚠️AOT の表、aot-compatibility AOTS-08・AOTP-03、methodology §🅰️・検証表、results GEN-03 | ①②③ | ◎ |
| K2 | 引数なしのメソッドも `MethodInvoker` が `MethodInfo.Invoke` より速い。逆になるのは getter だけ | 「置き換える価値があるのは setter とコンストラクターだけ」(GEN-03 の注意) | README GEN-03 の注意、methodology 検証表、results GEN-03 | ①③ | ◎ |
| K3 | インターフェースのない型の `GetInterfaces()` は 0 B で速く、型ごとのキャッシュの方が遅い | 「呼び出しごとに配列をコピーする」(TYP-08)、W-07 | README TYP-08、waste-review-checklist W-07、methodology 検証表、results TYP-08 | ① | ○ |
| K4 | 非ジェネリックの `CopyTo(Array, int)` は中の `List<T>` の `ICollection.CopyTo` に任せる(`ToArray()` を挟まない) | なし | README COL-06、results COL-06 | ① | ○ |
| K5 | TYP-04 の初期化子は `typeof(T)` を直に使う。配列の引数は `foreach (ref readonly var x in array.AsSpan())` で回す | なし | README TYP-04・MEM-02 の注意 | InspectCode・逆アセンブル | △ |
| K6 | `Nullable.GetUnderlyingType` は、辞書のキャッシュは net11 で逆効果だが、型引数で引けるなら TYP-04 が net11 でも 5 倍速い | 「net11 ではキャッシュの方が遅い」(TYP-08) | README TYP-08 の注意、methodology 検証表、results TYP-08 | ①(net10・net11) | △ |
| K7 | runtime-async=on で作った `lib/net11.0` は Mono(Blazor WebAssembly)で動かない。効いたかは `MethodImplAttributes.Async` で見る | 「オプトインで確保が消える」だけ(ASY-01・ASY-05・net11 の表の D1) | README ASY-01・ASY-05・net11 の表、methodology D1、results ASY-01 | ①③④ | ◎ |
| K8 | `RegexOptions.Compiled` は AOT で例外にならず、インタープリターに落ちる疑い。総称の `o is T`(`T` = `int?`)が AOT で返らない報告 | AOTP-10「AOT で `PlatformNotSupportedException`」。後者はなし | aot-compatibility AOTP-10 と一覧、AOTP-13 の候補 | ②③ | ◎ |
| K9 | `StringComparer.Ordinal` を渡した Dictionary は非ランダム化のハッシュに替わるので、R-22 の「同じハッシュ」の対照が成り立っていない | R-22「同じハッシュでも 1.48 倍遅い」 | README 不採用の一覧、rejected-patterns R-22、methodology の ➖ の表、results LAB-HashTableDesign | ① | ◎ |
| K10 | ループの前で 1 回作る捕捉ラムダは、デリゲートが消えて表示クラスだけ残る疑い | DSP-04「消えなかった」(ループの中で作る形だけを測った) | README DSP-04、methodology の ➖ の表、results LAB-DelegateEscape | ①(③) | ○ |
| K11 | `? : throw` の小さな getter は、属性なしでもインライン化される疑い | JIT-04「`throw` を含むメソッドはインライン化されない」(記録なし) | README JIT-04、results JIT-04 | ①③ | ○ |
| K12 | 参照型の `T` の `typeof(T)` の分岐は畳まれない疑い。実行時の `Type` の振り分けに件数の段があるか | JIT-03 は `T = int` だけ。§4 は実行時の `Type` に辞書 | README JIT-03、generated-code-patterns §4、results JIT-03・LAB-TypeDispatch | ①③ | ○ |
| K13 | 小さい配列は逃避解析でスタックに置かれるか。「手書き不要」の表と STK-03 の 0 B は Tier0 と AOT でも成り立つか | net10 の表に配列なし。前提(Tier1・PGO)の条件なし | README net10 の表・⚠️AOT の表・STK-03・STK-06 | ①③ | ○ |
| K14 | 取り消した Task を SuppressThrowing で待つ形と、try/finally の包みで同期完了を素通しする形 | なし(ASY-01 は素通しだけ) | README ASY(ASY-08 の候補)・ASY-01、waste-review W-09 | ①③ | ○ |
| K15 | COL-02 の箇条の「2〜4 倍速い・15〜20 倍」が直下の表と合わない。int キーと FrozenSet は測っていない | COL-02 の箇条と表、R-08 | README COL-02・不採用の一覧・SG の表、rejected-patterns R-08 | ① | ○ |
| K16 | 捕捉しないラムダの使い回しで登録数が減る・BDN の終了コード 0・in-process と out-of-process・Server GC | 落とし穴 3 と個別の事例だけ | methodology の §🧰 と落とし穴 | ① | ○ |
| K17 | `Enum.ToString` の割り当ては箱の 24 B だけで、名前は使い回しの疑い | generated-code-patterns §6「`Enum.ToString` は文字列を作る」 | generated-code-patterns §6、README STK-05 | ①③ | △ |
| K18 | D:\GitHub のライブラリの非同期の形ごとに、runtime-async の得と代金(呼ぶ側と呼ばれる側の組み合わせ)を測り、使うべき・まだ使うべきでない・変わらないを決める | D1 の「確保が消える」と「オプトイン」だけ | README ASY(ASY-09 の候補)・ASY-01・ASY-05・net11 の表、methodology D1、完了報告にライブラリごとの推奨 | ①③ | ◎ |
| K19 | 有効にしてよいかの前提: iOS の CoreCLR・ReadyToRun・Native AOT・カバレッジ・`AsyncLocal` と例外の動き・変わらない形 | なし | K18 の節の理由、aot-compatibility | ①③ | ○ |

---

## 📏運用ルール

- 1 項目ずつ: ベンチを足す → `Verify()` → 測る → 判定表で確定 / 修正 / 反証を決める → 反映 → チェックを付ける
- ベンチを足したら `PerformancePatterns.Benchmarks/Program.cs` に `Verify()` を足す。③を測るものは AotHarness の csproj に `<Compile Include>` を 1 行(`ReflectionInvokeBenchmark.cs` は登録済み)、AotHarness の `Program.cs` に `Verify()` を足す
- 結果は `benchmarks/results/` の既存のファイルに節を足す(英語。環境のヘッダー付きの BDN の表と判定の根拠)。BDN で測れない構成は、節の頭に測り方を書く
- **README.ja.md と README.md、docs の ja と en は、行数と見出しの行番号をそろえる**(今はどれも一致している)
- 改行は既存のまま(CRLF)。`dotnet build dotnet-performance.slnx -c Release` で警告 0。警告の抑止が要るなら先に聞く
- ベンチの実行中は、同じ機械でビルドや重い処理をしない
- 反証した項目は 🚫 にして、この文書に理由を 1 行残す(カタログには書かない)
- 行番号は 2026-11-22 時点。前の項目で README や docs の行が増えたら、見出しで探し直す
- 新しいパターン ID(K8 の AOTP-13・K14 の ASY-08 など)を足す前と、判定表にない結果が出たときは、止めて聞く。ID を足すなら索引・逆引きと ja・en の行をそろえる
- 外部の数字(相手の環境と設定の値)はカタログに写さない。リンクを書くのは、K7・K8 のように事実の根拠になる issue だけ
- コミットしない(usausa が行う)

---

## 🤖そのまま貼れるプロンプト

```
dotnet-performance リポジトリで、docs/net11-feedback-plan.ja.md の手順に従って HX 370 側の作業を行なってください。

背景: B550H(Zen 3)で、カタログに入れる候補が 19 件出ました。
- K1〜K6: Smart の各ライブラリに net11 の実測を当てはめた作業で測った知見(数字は B550H の参考値)
  (K1 引数なしの生成が実行の構成で入れ替わる、K2 引数なしの MethodInvoker、K3 GetInterfaces と型の形、
  K4 ICollection.CopyTo、K5 書き方の注意 2 つ、K6 型引数で引く Nullable.GetUnderlyingType)
- K7〜K17: 外部の資料 2 つ(AsyncAwaitBestPractices・ZeroAlloc-Net)を確かめて出た、カタログの記述の誤りや抜けの疑い
  (K7 runtime-async と Mono、K8 AOT の Regex と総称の is、K9 R-22 の対照、K10 デリゲートの逃避、
  K11 throw のインライン化、K12 型での振り分け、K13 逃避解析の範囲、K14 SuppressThrowing と非同期の包み、
  K15 COL-02 と FrozenSet、K16 測り方の落とし穴、K17 Enum.ToString)
- K18・K19: runtime-async を使う所・まだ使わない所の調査。D:\GitHub のライブラリが使っている非同期の形(K18 の表の S1〜S13)ごとに測り、
  前提(iOS の CoreCLR・ReadyToRun・Native AOT・カバレッジ・動きが同じか)も確かめる
どれも基準環境で測り直し・確かめ直してから反映します。外部の数字はカタログに写しません。

やること:
1. git pull のあと §🧰準備
2. K1 から順に。各項目の「足すもの」でベンチを足し、「測り方」で測り、判定表で確定 / 修正 / 反証を決める
3. 確定・修正したものを「反映先」へ書く。反証したものは 🚫 にして理由を 1 行
4. 新しいパターン ID(ASY-08・AOTP-13 など)を足す前と、判定表にない結果が出たときは、止めて聞く
5. §✅完了条件を満たす
6. 完了報告は項目ごとの「確定 / 修正 / 反証」から書く。K8 の総称の is が net11 でも返らないときは、
   dotnet/runtime に同じ issue があるかを添える(issue は立てない)
7. K18・K19 の結果から、runtime-async を「使うべき・まだ使うべきでない・変わらない」の表を作り、
   完了報告に K18 の表のライブラリごとの推奨を入れる

ルール: コミットしない(usausa が行う)。AGENTS.md(警告 0、警告の抑止は聞く、改行コードを変えない)。
ベンチの実行中は同じ機械でビルドや他の重い処理をしない。自分で起こしたプロセスは PID で止める。
```

---

## 🧰準備

- [ ] `git pull`
- [ ] `dotnet build dotnet-performance.slnx -c Release` で警告 0
- [ ] `C:\Program Files (x86)\Microsoft Visual Studio\Installer` を `$env:PATH` に足す(ないと AOT の行が全部 `NA`)
- [ ] SDK 11.0.100・BenchmarkDotNet 0.16.0-preview.2 のまま測る
- [ ] K7 の④は、NuGet から `Microsoft.NETCore.App.Runtime.Mono.browser-wasm` 11.0.0 を取り、ブラウザー(組み込みのブラウザーなど)で開く

---

## 🔬K1 引数なしの生成は実行の構成で順位が入れ替わる(◎)

**確かめること:** 引数なしの生成の順位が ①②③ で入れ替わるか。②と③を見分ける手段があるか。

**B550H の参考値**(2026-11-21〜22、win-x64・net11。§📎付録の写しで、形ごとの `Func<object>` を 500 万回 × 2〜3 巡。割り当てはどれも 24 B。最後の行の①だけ BDN の InProcess)

| 形 | ① | ② | ③ |
| --- | --- | --- | --- |
| `Activator.CreateInstance(type)` | 7.4〜9.1 ns | 7.4〜18.8 ns | **53〜60 ns** |
| `Activator.CreateInstance<T>()` | 11.6 ns | 11.6〜19.0 ns | **6.1 ns** |
| `ConstructorInvoker.Invoke()` | 9.3〜9.6 ns | **76〜93 ns** | 18.6〜18.9 ns |
| `ci.Invoke(null)` | 10.4〜10.6 ns | **87〜88 ns** | 16.7 ns |
| `ci.Invoke(BindingFlags.DoNotWrapExceptions, null, null, null)` | 10.1〜10.6 ns | **78〜93 ns** | 16.6〜17.3 ns |
| `Activator.CreateInstance(type, Public \| Instance \| DoNotWrapExceptions, null, null, null)` | 81 ns・200 B(同じ測りで `(type)` は 4.8 ns) | 106 ns・200 B | 149 ns・256 B |

- `IsDynamicCodeSupported` / `IsDynamicCodeCompiled` は ① で true / true、②③ で false / false。`JitInfo.GetCompiledMethodCount()` は ② で 2 以上、③ で 0
- フラグ付きの `Activator` は、型の注釈に `PublicConstructors | NonPublicConstructors` を求める(`PublicConstructors` だけの引数で IL2067、型引数で IL2087)
- `DoNotWrapExceptions` を付けること自体の差は、3 構成とも雑音の範囲(① 10.56 vs 10.53・② 87.14 vs 87.09・③ 16.59 vs 16.64 ns)
- 例外の包み: `Activator.CreateInstance(type)`・`Activator.CreateInstance<T>()`・`new T()` は包む。フラグ付きの `Activator`・`ci.Invoke(DoNotWrapExceptions)`・`ConstructorInvoker` は包まない

**足すもの**

- [ ] `Lab/ReflectionInvokeBenchmark.cs` に `ReflectionCreateBenchmark`。基準は `Activator.CreateInstance(type)`、並べるのは上の表の 6 形。型は注釈付きのフィールドに置き、定数の `typeof` を直に渡さない
- [ ] `Verify()`: 6 形とも同じ型を作ること。引数なしのコンストラクターで投げる型で、包む・包まないが上のとおりであること
- [ ] 両方の `Program.cs` に `Verify()`

**測り方**

- ①: `cd benchmarks/PerformancePatterns.Benchmarks` → `dotnet run -c Release -f net11.0 -- --filter "*ReflectionCreateBenchmark*"`
- ③: `cd benchmarks/PerformancePatterns.AotHarness` → `dotnet run -c Release -- --filter "*ReflectionCreateBenchmark*" --runtimes nativeaot11.0 --job medium`
- ②: 先に測り方を決める。どの方法でも `GlobalSetup` で `IsDynamicCodeCompiled == false` と `JitInfo.GetCompiledMethodCount() > 0` を確かめ、外れたら例外で止める
  1. `PublishAot=true` の一時のハーネスを `dotnet run` し、BDN を `InProcessNoEmitToolchain` で動かす(Emit を使う InProcess は②で動かない見込み)
  2. BDN のジョブに MSBuild の引数(`/p:PublishAot=true` など)を渡し、生成されるプロジェクトが②になるかを見る
  3. どちらもだめなら §📎付録の写し
- 見分け方(一時のコンソール。コミットしない): `IsDynamicCodeSupported`・`IsDynamicCodeCompiled`・`JitInfo.GetCompiledMethodCount()` を、`Main` の先頭と静的なクラスの初期化の中で出す。構成は ①・②・③ と、**① を `PublishReadyToRun=true` で発行した exe**(R2R のアプリで 0 にならないか)

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| ②で `ci.Invoke`・`ConstructorInvoker` が①の 5 倍以上遅く、`Activator.CreateInstance(type)` だけ①並み | B550H と同じ → 確定 | 表と注意をそのまま書く |
| ②の遅れが 2 倍未満 | B550H の写しの作りものか、機械の差 | ②は「遅くなる」程度に弱め、数字は HX 370 の値だけ |
| ③で `Activator.CreateInstance(type)` が `ci.Invoke` と同じか速い | ③の逆転がない | ③の逆転は書かない |
| フラグ付きの `Activator` が、どれかの構成で速い側に入る | 「使わない」は言い過ぎ | 注釈の要求だけを書く |
| R2R の exe で `GetCompiledMethodCount()` が 0 になる場面がある | 判別が R2R で外れる | 判別に条件を付けるか、勧めない。Smart.Resolver の `ReflectionFactoryBuilder`(静的初期化で 1 回だけ読む)は R2R のアプリで③の経路に入るので、利用者に知らせる |

**反映先**

- [ ] README GEN-03(ja / en L4199〜): 「実行の構成で順位が入れ替わる」の段落と ①②③ の表。注意に「③では `Activator.CreateInstance(Type)` を避ける」「フラグ付きの `Activator` は使わない」「②は `PublishAot` のプロジェクトの `dotnet run` で出る」。⚖️ 範囲が広がりすぎるなら新しい ID に分ける(分けるなら先に聞く)。一覧の要約(L135)も合わせる
- [ ] README「⚠️ AOT では前提が変わる項目」の表(L4280〜)に 1 行
- [ ] docs/aot-compatibility AOTS-08(L301〜): 「②と③は `RuntimeFeature` では同じ値。JIT の有無は `JitInfo.GetCompiledMethodCount()`」(R2R の結果で条件を付ける)。AOTP-03(L66〜)に速さの 1 行
- [ ] docs/benchmark-methodology §🅰️(L66 の段落): ②の数字は①とも③とも違う。BDN の InProcess は起動したプロセスの構成でしか測れない。②の測り方(決めた方法)
- [ ] docs/benchmark-methodology の検証表の GEN-03 の行(L395)
- [ ] results/GEN-03-ReflectionInvoke.md に `ReflectionCreateBenchmark` の節(①③の BDN の表、②の値と測り方、見分け方の表)

---

## 🔬K2 引数なしのメソッドも MethodInvoker が速い(◎)

**確かめること:** 消せる引数配列がないメソッドでも、`MethodInvoker` が `MethodInfo.Invoke(target, null)` より速いか。getter だけ逆になるのは、`PropertyInfo.GetValue` に専用の速い経路があるからか。

**B550H の参考値**(2026-11-22、別のセッション。JIT は BDN の InProcess、AOT は発行した exe の Stopwatch)

| 形 | JIT net11 | JIT net10 | AOT 11 | AOT 10 |
| --- | --- | --- | --- | --- |
| 戻り値あり `mi.Invoke(target, null)` → `MethodInvoker` | 8.8 → 7.1 ns | 10.3 → 7.3 ns | 22.9 → 17.0 ns | 22.6 → 17.0 ns |
| void | 同じ向き | 同じ向き | 同じ向き | 同じ向き |
| 引数 1 本 | `[arg]` の 32 B が消える | | 43 → 29 ns | |
| setter `SetValue` → `MethodInvoker` | | | 40 ns・32 B → 25 ns・0 B | |

- getter は逆(カタログに反映済み。表は Zen 3 機の値): `GetValue` → `MethodInvoker` で JIT 10.97 → 12.78 ns、NativeAOT 21.0 → 25.4 ns。`GetValue` に `DoNotWrapExceptions` を付けても AOT で同じ(22.3 ns)
- Stopwatch の写しでは JIT の void の `MethodInvoker` が 1.5 ns 遅く出たが、BDN では差がなかった
- 引数の変換(拡大変換・列挙と基底の整数など)は、`MethodInfo.Invoke` と `MethodInvoker.Invoke` で 12 通りとも同じだった(net11 のコンソール)。違うのは例外の包みだけ

**足すもの**

- [ ] `AccessorTarget` に引数なしのメソッドを 2 つ(`int` を返すもの・void)
- [ ] `ReflectionMethodBenchmark`(戻り値あり)と `ReflectionVoidMethodBenchmark`(void)。どちらも基準は `mi.Invoke(target, null)`、並べるのは `MethodInvoker` と型付きのデリゲート
- [ ] `ReflectionGetterBenchmark` に `Property.GetMethod!.Invoke(target, null)` の形
- [ ] `Verify()`: `int` の引数を `long` の仮引数へ・列挙の値を基底の整数の仮引数へ渡したとき、両方が同じ結果か同じ例外になること
- [ ] 両方の `Program.cs` に `Verify()`

**測り方**

- ① net11(余裕があれば net10): `dotnet run -c Release -f net11.0 -- --filter "*ReflectionMethodBenchmark*" "*ReflectionVoidMethodBenchmark*" "*ReflectionGetterBenchmark*"`
- ③: AotHarness で同じフィルターに `--runtimes nativeaot11.0 --job medium`
- ②: K1 で測り方が決まったら(任意)
- `ReflectionGetterBenchmark` の表は今は Zen 3 機の値なので、HX 370 の値に差し替える

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 引数なしでも JIT・AOT とも `MethodInvoker` が速い(区間が重ならない) | 確定 | GEN-03 の注意の「置き換える価値があるのは setter とコンストラクターだけ」を「置き換えて得がないのは getter(`PropertyInfo.GetValue`)だけ」にする |
| AOT だけ速い | 一部確定 | 「引数なしのメソッドは AOT でだけ得」 |
| どちらも差がない | 反証 | 今の注意のまま |
| `GetValue` が `GetMethod.Invoke` より速い | getter だけ逆になる理由 | 「`GetValue` には `MethodInfo.Invoke` にない速い経路がある」を注意に足す |
| `Verify()` の変換が両方で同じ | 動きは包みだけが違う | GEN-03 の「例外の包み方が変わる」の箇条に「引数の変換は同じ」を添える |

**反映先**

- [ ] README GEN-03 の実測結果(L4217)・効果の箇条(L4206)・注意(L4222)
- [ ] docs/benchmark-methodology の検証表の GEN-03 の行(L395。K1 と一緒に)
- [ ] results/GEN-03-ReflectionInvoke.md に 2 つの節。getter の節を HX 370 の表に差し替え

---

## 🔬K3 GetInterfaces() の負担は型の形で変わる(○)

**確かめること:** インターフェースのない型で `GetInterfaces()` が確保しないか。型ごとのキャッシュより速いか。net10 でも同じか。

**B550H の参考値**(2026-11-22、BDN の InProcess・net11。毎回 `GetInterfaces()` を走査して `IEnumerable<T>` を探す形と、`ConcurrentDictionary` の型ごとのキャッシュ。配列は先に `GetElementType()` で抜ける)

| 型 | 毎回 | キャッシュ |
| --- | --- | --- |
| インターフェースのない sealed クラス | **6.5 ns・0 B** | 10.0 ns・0 B(1.54 倍 遅い) |
| `record`(`IEquatable<T>` が 1 つ) | 18.4 ns・32 B | 11.1 ns・0 B |
| `List<T>` | 127.8 ns・120 B | 12.1 ns・0 B |
| `string` | 94.2 ns・128 B | 9.2 ns・0 B |
| `IEnumerable<T>` そのもの(`GetGenericArguments()` の写し) | 88.6 ns・32 B | 13.7 ns・0 B |

**足すもの**

- [ ] `Lab/CacheLookupOrderBenchmark.cs` に `InterfaceProbeBenchmark`。`[ParamsSource]` で型を 4 つ(`AccessorTarget`(インターフェースなし)・`record`・`List<int>`・`string`)。メソッドは `GetInterfaces()` だけ(長さを返す)・毎回探す(基準)・型ごとのキャッシュ
- [ ] `Program.cs` に `Verify()`

**測り方**

- ① net11 と net10: `dotnet run -c Release -f net11.0 -- --filter "*InterfaceProbeBenchmark*"`(`-f net10.0` も)

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| インターフェースのない型は 0 B で、キャッシュより速い | 確定 | TYP-08 の 1 つ目の箇条を「インターフェースを持つ型では写す(ない型は 0 B)」にする。注意に「インターフェースのない型が主な経路なら、キャッシュはかえって遅い」。W-07 にも「インターフェースを持つ型」と添える |
| net10 では確保する | 版の差 | 版を添える |
| ない型でも確保する | 反証 | 今の文言のまま |

**反映先**

- [ ] README TYP-08(L2153 の箇条・L2171 の実測結果・L2173〜 の注意)
- [ ] docs/waste-review-checklist W-07(L19)
- [ ] docs/benchmark-methodology の検証表の TYP-08 の行(L393)
- [ ] results/TYP-08-CacheLookupOrder.md に節

---

## 🔬K4 CopyTo(Array, int) は ICollection.CopyTo に任せる(○)

**確かめること:** 非ジェネリックの `CopyTo(Array, int)` を、中の `List<T>` の `ICollection.CopyTo` に任せると、一時配列が消えて速くなるか。異常系の例外がどう変わるか。

**B550H の参考値**(2026-11-22、BDN の InProcess・net11。`Array.Copy(list.ToArray(), 0, array, index, list.Count)` → `((ICollection)list).CopyTo(array, index)`)

| 要素数 | 前 | 後 |
| --- | --- | --- |
| 4 | 17.1 ns・56 B | 11.4 ns・0 B |
| 16 | 21.7 ns・152 B | 12.2 ns・0 B |

- 多次元の配列・要素の型が合わない配列では、`ICollection.CopyTo` は `ArgumentException` を投げる(BCL のコレクションと同じ)

**足すもの**

- [ ] `Lab/CollectionConvertBenchmark.cs` に `NonGenericCopyToBenchmark`。`[Params(4, 16, 256)]`、基準は `ToArray()` を挟む形、並べるのは `ICollection.CopyTo`
- [ ] `Verify()`: 中身が同じこと。多次元の配列・型の合わない配列での例外の型を前後で確かめる
- [ ] `Program.cs` に `Verify()`

**測り方**

- ① net11(余裕があれば net10): `dotnet run -c Release -f net11.0 -- --filter "*NonGenericCopyToBenchmark*"`

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 一時配列が消え、時間も短い | 確定 | COL-06 の効果に 1 行と実測、注意に例外の型 |
| 時間は同じで、確保だけ消える | 一部確定 | 確保の話として 1 行 |
| 差がない | 反証 | 書かない |

**反映先**

- [ ] README COL-06(L2980〜)の効果・実測結果・注意
- [ ] results/COL-06-CollectionConvert.md に節

---

## 🔬K5 書き方の注意 2 つ(△)

**確かめること:** ReSharper の指摘の出方(機械によらないので、どの機械で確かめてもよい)。

1. TYP-04 の静的メンバーの初期化子: ほかの静的メンバーから組む形(`IsEnum { get; } = Value.IsEnum;`)は `StaticMemberInGenericType` が出て、`typeof(T)` を直に使う形(`= (Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T)).IsEnum;`)は出ない
2. 配列の引数を `foreach (ref readonly var x in array.AsSpan())` で回すと、`for` の `ForCanBeConvertedToForeach` と引数の `ParameterTypeCanBeEnumerable` が抑止なしで両方消え、構造体の要素も写さない

**足すもの(一時。コミットしない)**

- [ ] 2 つの形を書いた一時のファイルで `jb inspectcode` を流し、指摘の有無を見る
- [ ] 2 は MEM-02 の `StructArrayRefBenchmark` の逆アセンブルで、`for`・`foreach`・`foreach (ref readonly … AsSpan())` の命令列が同じかを見る(残すなら変種を 1 つ足す)

**判定表**

| 観測 | 解釈 | 文言 |
| --- | --- | --- |
| 指摘が書いたとおりに出る・消える | 確定 | TYP-04 と MEM-02 の注意に 1 行ずつ |
| 出方が違う | 修正 | 出たとおりに書くか、入れない |

**反映先**

- [ ] README TYP-04 の注意(L1981)
- [ ] README MEM-02(L190〜)の注意

---

## 🔬K6 型引数で引ける Nullable.GetUnderlyingType(△)

**確かめること:** `Nullable.GetUnderlyingType` の辞書のキャッシュは net11 で逆効果(TYP-08 の実測)だが、型引数で引ける所の総称の静的クラス(TYP-04)は net11 でも速いか。

**B550H の参考値**(2026-11-22、BDN の InProcess。`Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T)` と `IsEnum` を毎回 → 総称の静的クラスのプロパティ)

| T | net10 | net11 |
| --- | --- | --- |
| `int` | 3.3 → 1.8 ns | 3.9 → 1.6 ns |
| `int?` | 106.1 ns・32 B → 1.8 ns・0 B | 7.4 → 1.4 ns |
| `Nullable<列挙>` | 107.6 ns・32 B → 1.8 ns・0 B | 8.2 → 1.3 ns |

**足すもの**

- [ ] `TypeMetadataLookupBenchmark` に総称の静的クラスの形(`Nullable.GetUnderlyingType(typeof(T))` を静的プロパティに持つ)

**測り方**

- ① net10 と net11: `dotnet run -c Release -f net11.0 -- --filter "*TypeMetadataLookupBenchmark*"`(`-f net10.0` も)

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| net11 でも総称の静的クラスが毎回より速い | 確定 | TYP-08 の注意「型ごとの成果物が静的に決まるなら TYP-04…」に「`Nullable.GetUnderlyingType` も、型引数で引ける所は net11 でも TYP-04 が速い(辞書のキャッシュと違って逆効果にならない)」 |
| 差がない | 反証 | 書かない |

**反映先**

- [ ] README TYP-08 の実測結果(L2171)と注意(L2176)
- [ ] docs/benchmark-methodology の検証表の TYP-08 の行(L393。K3 と一緒に)
- [ ] results/TYP-08-CacheLookupOrder.md(K3 と同じ節でもよい)

---

## 🔬K7 runtime-async はライブラリの lib/net11.0 で有効にしない(◎)

**確かめること:** `<Features>runtime-async=on</Features>` で作ったライブラリの `lib/net11.0` は、④で動かないか。①③では動くか。フラグが効いたかを `MethodImplAttributes.Async`(0x2000)で確かめられるか。どれも機械によらない。

**わかっていること**(2026-11-22、B550H で調べた)

- AsyncAwaitBestPractices 11.0.0 は、`Directory.Build.targets` で runtime-async を `net11.0-windows` だけで on にしている。出荷する DLL に 0x2000 のメソッドがないことを `Tests_RuntimeAsync_ShippedAssemblies.cs` で確かめている。理由は「NuGet は同じ `lib/net11.0` を Blazor WebAssembly にも渡し、Mono は runtime-async のメソッドを動かせない」
- 同じリポジトリの `sample/Services/RuntimeAsyncStatus.cs` によると、フラグは黙って失敗する。大文字小文字を違えた値は警告なしで通り、コマンドラインの `-p:Features` だけを変えた増分ビルドは古いコードのまま
- [dotnet/runtime#137984](https://github.com/dotnet/runtime/issues/137984)(11.0.0 のマイルストーン)、[dotnet/runtime#138002](https://github.com/dotnet/runtime/pull/138002)(release/11.0 宛て。Mono が読み込みの時点で断る。2026-11-22 時点で未マージ)、[loresoft/Blazilla#239](https://github.com/loresoft/Blazilla/issues/239)(Blazor WebAssembly で `InvalidProgramException`)
- 11.0.0 の共有フレームワークにある 0x2000 のメソッド(PEReader で数えた): CoreLib 107(Stream・File・StreamReader・StreamWriter・BufferedStream・`SemaphoreSlim.WaitUntilCountOrTimeoutAsync` など)、System.Net.Http 119、System.Net.Sockets 8、Kestrel.Core 83。Channels・Linq.AsyncEnumerable・System.Text.Json・System.IO.Pipelines(NuGet の 11.0.0)は 0。10.0.15 の CoreLib は 10

**足すもの(一時。コミットしない)**

- [ ] runtime-async=on のクラスライブラリ(`async Task<int>` のメソッドを 1 つ)と、それを呼ぶアプリを 3 つ: コンソール(①)・`PublishAot=true` のコンソール(③)・Blazor WebAssembly(④)
- [ ] DLL の 0x2000 のメソッドを PEReader で数える PowerShell

**測り方**

- ①③: 呼んで値が返るか
- ④: アプリを起こしてブラウザーで開き、ブラウザーのコンソールに `InvalidProgramException` か読み込みの拒否が出るか
- 0x2000 の数: on・off・大文字小文字を違えた値・コマンドラインの `-p:Features` だけを変えた増分ビルド
- ASY-01・ASY-05 の D1 の渡し方(環境変数 `Features=runtime-async=on` を BDN の子のビルドへ)で、子の DLL に 0x2000 が付くか(`--keepFiles`)

**判定表**

| 観測 | 解釈 | 文言 |
| --- | --- | --- |
| ④で例外か拒否、①③は動く | 確定 | ASY-01・ASY-05 の「net11 での変化」と net11 の表の D1 の行・読み方に「ライブラリの `lib/net11.0` では有効にしない(Mono = Blazor WebAssembly で動かない)。有効にするのは CoreCLR で動くアプリと、`net11.0-windows` のような CoreCLR だけの TFM」「効いたかは `MethodImplAttributes.Async`(0x2000)で見る」 |
| ③でも動かない | Native AOT も対象外 | ③も書く |
| ④も動く | Mono が対応した | 版の条件を書く |
| ④を用意できない | 確かめられない | issue を根拠に書き、G1 の前例と同じく「測っていない」と添える |
| 違えた値・増分ビルドで 0 のまま | 黙って失敗する | methodology の D1 の行に確かめ方を 1 文 |

**反映先**

- [ ] README ASY-01(L3593)・ASY-05(L3721)の「net11 での変化」
- [ ] README net11 の表の D1 の行(L4272)と読み方(L4274)
- [ ] docs/benchmark-methodology の D1 の行(L344)
- [ ] results/ASY-01-AsyncElision.md の測り方(L11〜14)

---

## 🔬K8 Native AOT の動き 2 つ(◎)

**確かめること:**

1. AOTP-10(L139)の「`RegexOptions.Compiled` は AOT で `PlatformNotSupportedException`」は正しいか。runtime の release/11.0 の `Regex.cs`(L165〜174)は、`RuntimeFeature.IsDynamicCodeCompiled` が false なら Compiled を見ずにインタープリターの工場を作る。例外にならず、遅いまま気づかない形ではないか
2. 総称のメソッドの中の `o is T` は、`T` が `Nullable<U>` のとき Native AOT で返らないか。[ZeroAlloc-Net/ZeroAlloc.Cache#182](https://github.com/ZeroAlloc-Net/ZeroAlloc.Cache/issues/182) が SDK 10.0.401・ILCompiler 10.0.12(win-x64・linux-x64)で報告している。JIT では返る。相手は回避して閉じ、dotnet/runtime の issue は見つからなかったと書いている

**足すもの(一時。コミットしない)**

- [ ] `PublishAot=true`・`RuntimeIdentifier=win-x64` のコンソールに 2 つの確かめ
  - 1: `new Regex("a+b", RegexOptions.Compiled).IsMatch("aaab")` が例外なしで true を返すか。`RegexOptions.None` と `[GeneratedRegex]` を並べ、Stopwatch で時間を比べる(Compiled が None と同じ速さならインタープリター)
  - 2: issue の最小の再現(総称のメソッドで `if (o is T t)` を書き、`int?` を型引数に呼ぶ)。`int` を型引数にした呼び出しと、総称でない `o is int?` も並べる

**測り方**

- ③: net10(ILCompiler 10.0 の最新)と net11 で発行して動かす。2 は返らないことがあるので、`Start-Process -PassThru` で起こし、30 秒で終わらなければその PID を止める
- ②: 同じ csproj を `dotnet run`(1 の Compiled が None と同じ速さになるか)

**判定表**

| 観測 | 解釈 | 文言 |
| --- | --- | --- |
| 1 が例外なしで動き、Compiled と None が同じ速さ | AOTP-10 の記述が誤り | 問題を「AOT と②では Compiled を黙って無視し、インタープリターで動く(例外は出ない)」に。一覧の症状(L39)を「遅くなる(例外は出ない)」に |
| 1 が例外 | 記述どおり | 確かめた版を添える |
| 2 が net11 でも返らない | 直っていない AOT の不具合 | AOTP-13 の候補(回避: `object` で受けてから具象の型で `is`)。dotnet/runtime の issue を探し、結果を報告に書く(issue を立てるかは利用者が決める) |
| 2 が net10 でだけ返らない | 版の差 | AOTP-13 の候補に「net11 で直った」と版の条件 |
| 2 がどちらも返る | 再現しない | 書かない |

**反映先**

- [ ] docs/aot-compatibility AOTP-10(L137〜152)と一覧の行(L39)
- [ ] (2 が返らないとき)docs/aot-compatibility に AOTP-13(AOTP-12 の節の後ろと、一覧の L41 の後ろ)

---

## 🔬K9 R-22 の対照に同じハッシュが使われていない(◎)

**確かめること:** `Lab/HashTableDesignBenchmark.cs` の `DictionaryOrdinal*` は、コメント(L75〜77)では「Dictionary にもランダム化したハッシュを使わせ、残る差を表の作りだけにする」行。しかし .NET 5 以降の `Dictionary<string, TValue>` は、渡された `StringComparer.Ordinal`(L44)を非ランダム化の比較子に替える。ランダム化のハッシュを呼ぶ比較子で測り直すと、R-22 の「同じハッシュでも 1.48 倍遅い」は残るか。

**わかっていること:** 今の結果でも `DictionaryHit` と `DictionaryOrdinalHit` はほぼ同じ(3.93 / 3.92 µs)で、どちらも非ランダム化のハッシュなら説明がつく。ZeroAlloc-Net の確認で指摘を受け、コードで確かめた

**足すもの**

- [ ] ランダム化のハッシュを呼ぶ自前の比較子(`sealed`。`Equals` は `string.Equals(x, y)`、`GetHashCode` は `obj.GetHashCode()`)。`dictionaryOrdinal` をこれで作り、行の名前とコメントを合わせる
- [ ] `Verify()`(3 つの表が同じ値を返す)と `Program.cs`

**測り方**

- ① net11(net10 も): `dotnet run -c Release -f net11.0 -- --filter "*HashTableDesignBenchmark*"`

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| ランダム化した Dictionary にも Ankerl が負ける(区間が重ならない) | 結論は同じ | R-22 の「同じハッシュでも」の比を新しい値に |
| ランダム化した Dictionary と並ぶか、Ankerl が勝つ | 1.48 倍の大半はハッシュの差 | R-22 の理由を「Dictionary は string に非ランダム化のハッシュを使い、自前の表はそれを呼べない。表の作りの差は小さい」に。不採用は変えない |

**反映先**

- [ ] README 不採用の一覧の R-22 の行(L4327)
- [ ] docs/rejected-patterns R-22(L365〜386)
- [ ] docs/benchmark-methodology の ➖ の表の R-22 の行(L246)
- [ ] results/LAB-HashTableDesign.md に節(x86-64-v3 の 1.40 倍も同じ対照だったと 1 行)

---

## 🔬K10 デリゲートがスタックに置かれる条件(○)

**確かめること:** DSP-04 の「1 つのメソッドの中で作って呼ぶ形でも、デリゲートはスタックに置かれなかった」(L1699)は、`DelegateEscapeBenchmark` の 4 形がどれもループの中でデリゲートを作る形での結果。ZeroAlloc.Specification の `SpecVsFuncBenchmark.FuncComposed`(net10・BDN 0.15.8)は、ループの前で 1 回作る捕捉ラムダで 1 回 32 B(表示クラスだけ)と報告していて、64 B のデリゲートがない。どの条件で消えるか。

**足すもの**

- [ ] `Lab/DelegateEscapeBenchmark.cs` に 4 形: ループの前で 1 回作り、ループで呼ぶ(Specification の形)・ループなしで 1 回作って 1 回呼ぶ・ループの前で作り、インライン化しない呼び先に渡す・捕捉しないが `static` を付けないラムダ
- [ ] `Verify()`(足した形が既存の形と同じ合計を返す)と `Program.cs`

**測り方**

- ① net10・net11: `dotnet run -c Release -f net11.0 -- --filter "*DelegateEscapeBenchmark*"`(`-f net10.0` も)。割り当てと、逆アセンブルの `CORINFO_HELP_NEWSFAST` の数
- ③(任意): §📎付録と同じ写しで割り当てだけ

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| ループの前で作る形が表示クラスの分だけ | ループの外ならデリゲートは消える | L1699 の段落と表を「ループの中で作るデリゲートと、表示クラスにキャッシュされるデリゲートは消えない。ループの前で作り、同じメソッドの中で呼ぶだけなら消える(表示クラスは残る)」に。「0 B は static + TState だけ」は変わらない |
| 消えない | 再現しない | 「ループの外で作っても消えなかった」を 1 文 |
| 呼び先に渡す形も消える | 逃避の判定が広い | 出たとおりに書く |
| `static` のない捕捉しないラムダも 0 B | キャッシュは捕捉しないことによる | L1671 の「`static` を付けるとデリゲートがキャッシュされる」を、`static` は捕捉を禁じるだけと読めるように直す |

**反映先**

- [ ] README DSP-04(L1671、L1699〜1707)
- [ ] docs/benchmark-methodology の ➖ の表の DSP-04 の行(L243)
- [ ] results/LAB-DelegateEscape.md に節

---

## 🔬K11 throw を含むメソッドのインライン化(○)

**確かめること:** JIT-04 の「`throw` を含むメソッドはインライン化されない」(L1421)には、測った記録がない(results/JIT-04-ColdPathSplit.md は Grow の分離だけ)。`hasValue ? value : throw new X()` の小さな getter は、属性なしでインライン化されるか。

**わかっていること:** ZeroAlloc.Results は getter に `? : throw` を直に書き(`Result2.cs:36`・`Maybe.cs:27`)、値の読み出しを「BDN の分解能以下」と報告している(`docs/performance.md:96`)。インライン化を示唆するが、逆アセンブルでの確かめはない

**足すもの**

- [ ] `Lab/ThrowInliningBenchmark.cs`: getter を 3 つ(`? : throw new InvalidOperationException()`・`? : ThrowNoValue()`(`NoInlining` のヘルパー)・`if (!hasValue) { ThrowNoValue(); }` のあと `return value;`)。呼び出し側はループで足す
- [ ] `Verify()`(3 つとも同じ値、値がないときは同じ例外の型)と両方の `Program.cs`。AotHarness に `<Compile Include>`

**測り方**

- ① net10・net11: DisassemblyDiagnoser で、呼び出し側に getter の `call` が残るかとコードサイズ
- ③: AotHarness で時間(インライン化されていれば 3 つが同じ時間)

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 属性なしでインライン化される | L1421 は誤り | 「`throw` を含むメソッドもインライン化される。ヘルパーに出す得は、例外の組み立てを呼び出し側へ複製しないこと(コードサイズ)と、インライン化の予算」に直し、L1422 の段落とつなぐ |
| インライン化されない | 記述どおり | 実測を添える |
| JIT と AOT で違う | 構成の差 | 両方を書く |

**反映先**

- [ ] README JIT-04 の効果の箇条(L1421・L1422)
- [ ] results/JIT-04-ColdPathSplit.md に節

---

## 🔬K12 型での振り分け(○)

**確かめること:**

1. JIT-03 の「`typeof(T)` の分岐は 10 本並べてもただ」(L1380)と AOT の行(L1383)は、`T = int` だけで測った。参照型の `T` は共有コード(JIT-06 と同じ)で、`typeof(T)` の比較が畳まれないのではないか。ZeroAlloc.Serialisation(`DispatcherEmitter.cs:38`)・Flux(`DispatcherEmitter.cs:91-93`)の生成器は、class の DTO やアクションにも `typeof(T) == typeof(X)` + `Unsafe.As` の列を出している
2. 実行時の `Type` で振り分けるとき、`==` の列・型パターンの `switch`・`Dictionary<RuntimeTypeHandle, int>` + `switch` は何件で入れ替わるか。generated-code-patterns §4(L183)は、実行時の `Type` の入口に `Dictionary<Type, Func<object>>` を出すとしている。ZeroAlloc.Inject(`ZeroAllocInjectGenerator.cs` L1881〜1955)・EventSourcing(`AggregateDispatchGenerator.cs` L135〜141)は型の列を出している。record は既定で sealed でないので、外れるたびに型の検査の helper を呼ぶはず

**足すもの**

- [ ] `Lab/TypeofBranchBenchmark.cs` に、`T` を sealed のクラスにした 1 本と 10 本の分岐(ジェネリックのまま呼ぶ)
- [ ] `Lab/TypeDispatchBenchmark.cs`(新規): N = 4・16・64、当たりは先頭・末尾と外れ。形は `if (type == typeof(Ti))` の列・`obj switch { Ti x => … }`(sealed と非 sealed)・`Dictionary<RuntimeTypeHandle, int>` + `switch`
- [ ] `Verify()`(どの形も同じ番号を返す)と両方の `Program.cs`。AotHarness に `<Compile Include>` を 2 行

**測り方**

- ① net11(net10 も): `--filter "*TypeofBranchBenchmark*" "*TypeDispatchBenchmark*"`
- ③: AotHarness で同じフィルター

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 参照型の `T` で、分岐の本数に応じて遅くなる | 共有コードでは畳まれない | JIT-03 の効果と AOT の行に「値型の `T` だけ。参照型の `T` は実行時の比較が残る(JIT-06 と同じ理由)」 |
| 参照型の `T` でもただ | 畳まれる | 「参照型の `T` でも」と添える |
| 小さい N では `==` の列が辞書より速く、ある N で入れ替わる | 件数の段がある | §4 の注意に件数の段(§1 の文字列と同じ書き方) |
| 非 sealed の型パターンだけ外れで遅い | 型の検査の helper | §4 に「型パターンで振り分ける型は sealed に」 |

**反映先**

- [ ] README JIT-03(L1380・L1383・L1406)
- [ ] docs/generated-code-patterns §4 の注意(L183)
- [ ] results/JIT-03-TypeofBranch.md に節、results/LAB-TypeDispatch.md(新規)

---

## 🔬K13 逃避解析が効く範囲(○)

**確かめること:**

1. メソッドの外へ出ない小さい配列(`new byte[16]` など)は、JIT がスタックに置くか。どの大きさまでか。インライン化しない呼び先に渡すと消えなくなるか。ZeroAlloc.Analyzers の ZA0301 は 256 B 以下の byte・char の配列を stackalloc にと勧め、ZeroAlloc.TestHelpers の文書は `_ = new byte[16]` が 0 B になりうるとしている
2. net10 の表の「逃げない箱は消える」(L4247)と STK-03 の「単相の `IEnumerable<int>` は 0 B」(L505)は、Tier1 と PGO の上での話。Tier0(起動直後の数十回)と③ではどうか。ZeroAlloc.Mediator の issue #328 は、段階の JIT で 24 B、`DOTNET_TieredCompilation=0` で 0 B と報告している

**足すもの**

- [ ] `Lab/EscapeGenerationBenchmark.cs`(AotHarness に登録済み)に小さい配列のクラス: 16・64・256 B の `new byte[N]` を Span として使うだけ・インライン化しない呼び先に渡す・stackalloc
- [ ] `Lab/EnumerableEscapeBenchmark.cs` と `Lab/BoxingCacheBenchmark.cs`(STK-05 の逃げない箱)を AotHarness でも動かす(`<Compile Include>`。`Verify()` がなければ足す)
- [ ] Tier0 の写し(一時。コミットしない): 1 回目からの 1 回ごとの割り当て(`GC.GetAllocatedBytesForCurrentThread()`)を、既定・`DOTNET_TieredCompilation=0`・③で並べる

**測り方**

- ① net10・net11、③

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 渡さない小さい配列が 0 B、渡すと割り当て | 条件付きで手書き不要 | net10 の表に 1 行(条件: 長さが定数・メソッドの外へ出ない)。STK-06・BUF-05 に「インライン化しない呼び先へ渡すなら stackalloc のまま」 |
| 割り当てる | 手書きのまま | 書かない |
| ③で単相の `IEnumerable` か逃げない箱が割り当てる | PGO の前提 | 「⚠️ AOT では前提が変わる項目」に 1 行。STK-03 の L505 に「JIT の PGO があるとき」 |
| Tier0 で割り当てる | 段階の前提 | 表の読み方(L4250)に「定常(Tier1)の話。起動直後の数十回は割り当てる」 |

**反映先**

- [ ] README net10 の表(L4232〜4248)と読み方(L4250)
- [ ] README「⚠️ AOT では前提が変わる項目」(L4284〜4292)
- [ ] README STK-03(L505・L514)・STK-06(L648〜)
- [ ] results/LAB-EnumerableEscape.md と、EscapeGeneration の結果を書いているファイルに節

---

## 🔬K14 非同期の書き方 2 つ(○)

**確かめること:**

1. 取り消された・失敗した `Task` を待つとき、`await t.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing)` のあとで `t.IsCanceled` を見る形は、try/catch(`OperationCanceledException`)よりどれだけ速いか(TXT-03 では例外 1 回 ≒ 1.3 µs)。`Task<TResult>` に渡すと `ArgumentOutOfRangeException` になるか
2. try/finally のある非同期の包みで、内側の `Task` が終わっていれば(`IsCompletedSuccessfully`)後片づけをその場で済ませてそのまま返し、終わっていなければ async の本体へ進む形は、常に async の形より軽いか。ASY-01 の適用範囲(L3612)は「try/using/lock をまたがない素通しだけ」

**わかっていること:** 1 は AsyncAwaitBestPractices の `SafeFireAndForget(this Task, ConfigureAwaitOptions, …)` と、sample の `NewsPage_GoodAsyncAwaitPractices.cs`(finally で、取り消された遅延を SuppressThrowing で待つ)。2 は ZeroAlloc.Saga の `Forward`・Resilience の `ResilienceWriter.cs` が使っている。どちらも測った数字はない

**足すもの**

- [ ] `Lab/AwaitCanceledBenchmark.cs`: 取り消し済みの `Task`(`Task.FromCanceled`)と、待っている間に取り消す `Task`(`Task.Delay(Timeout.Infinite, token)` のあとで `Cancel`)。形は try/catch と SuppressThrowing
- [ ] `Lab/AsyncWrapperBenchmark.cs`: 内側が同期完了と非同期完了。形は常に async と、素通し + async の本体
- [ ] `Verify()`(取り消しの検出が同じ、後片づけが 1 回だけ、`Task<int>` に SuppressThrowing で例外)と両方の `Program.cs`。AotHarness に `<Compile Include>`

**測り方**

- ① net10・net11。runtime-async の off と on(ASY-01 の D1 と同じ渡し方)
- ③

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 1 で SuppressThrowing が桁で速い | 確定 | ASY-08 の候補(取り消しを例外なしで待つ)。W-09 に「取り消した Task の待ち」を添える |
| runtime-async on で例外が安くなり、差が縮む | 条件付き | off と on を両方書く |
| 2 で素通しが同期完了で 0 B・速い | 確定 | ASY-01 の適用範囲に「try/finally があっても、終わっていれば素通し、残りだけ async」の形と実測 |
| 差がない | 反証 | 書かない |

**反映先**

- [ ] README ASY(ASY-08 を足すなら ASY-07 の後ろ・索引の L127 の後ろ・逆引き)と ASY-01 の適用範囲(L3612)
- [ ] docs/waste-review-checklist W-09(L21)
- [ ] results に ASY-08 の新しいファイル、results/ASY-01-AsyncElision.md に節

---

## 🔬K15 COL-02 の古い文言と、測っていない 2 つの形(○)

**確かめること:**

1. COL-02 の箇条(L2844)の「引くのは 2〜4 倍速い(1024 件)・構築は 15〜20 倍遅い」は、直下の表(文字列キーで、引く 1.07 / 0.97 / 1.19、構築 10.0 / 8.5 / 5.3 倍)とも、net11 の再検証(構築 10.7 / 8.3 / 5.5 倍)とも合わない。キーの型が違う古い数字か。int キーなら Frozen が速いのか
2. `FrozenSet<string>` は測っていない(R-08 は辞書だけ)。ZeroAlloc.Analyzers は、変えない `HashSet` を Frozen に(ZA0102)、同じ変数への `==` が 4 つ以上の `||` を SearchValues か FrozenSet に(ZA0104)勧める。TXT-10 では 5〜64 件の `switch` が 0.51 倍

**足すもの**

- [ ] `Lab/FrozenConditionBenchmark.cs` に int キー(16・256・1024)
- [ ] `Lab/StringSetBenchmark.cs`(新規): 4・16・64・256 件、当たりと外れ、構築込みの行も。形は `HashSet<string>(StringComparer.Ordinal)`・`FrozenSet<string>`・`switch`・`||` の列(4 件のときだけ)
- [ ] `Verify()` と `Program.cs`

**測り方**

- ① net11(net10 も)

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| int キーで Frozen が 2〜4 倍速い | 箇条はキーの型の違い | 箇条に「int キー」と書き、文字列キーの表と分ける |
| int キーでも速くない | 箇条が古い | 箇条を表に合わせる。不採用の一覧の R-08 の「15〜20 倍」と SG の表の「7.4〜10.2 倍」もそろえる |
| FrozenSet が HashSet より速くない | R-08 は集合にも当てはまる | R-08 と COL-02 に「FrozenSet も同じ」 |
| FrozenSet が速い件数がある | 条件付き | COL-04 に 1 行 |

**反映先**

- [ ] README COL-02(L2844)・不採用の一覧の R-08(L4313)・SG の表の Frozen の行(L4343)
- [ ] docs/rejected-patterns R-08(L167〜176)
- [ ] results/COL-02-FrozenCondition.md に節

---

## 🔬K16 測り方の落とし穴 4 つ(○)

**確かめること:** 外部のベンチで見つかった測り方の誤りのうち、カタログの測り方にもないもの。1・2 は計測なしで書ける。3・4 は小さな確かめ(任意)。

1. 捕捉しないラムダはループの中でも同じインスタンスになるので、参照の同じものを捨てる登録の API に 10 回登録しても 1 件になる。ZeroAlloc.AsyncEvents と Notify の比較のベンチは、相手の「n ハンドラー」の表が実は 1 ハンドラーの値だった
2. BDN は失敗しても終了コード 0 で終わる。カタログには個別の事例(methodology の L39・L394)があるだけ
3. 同じ比較が out-of-process で 0.18 倍、in-process で 0.39 倍になった報告(ZeroAlloc.Validation のベンチの README)。カタログの数字は out-of-process(`BenchmarkConfig` にツールチェーンの指定なし)で、このプランの B550H の参考値の一部は InProcess
4. Server GC のとき MemoryDiagnoser の割り当てがずれる報告(Gen0 があるのに 0 B、48 B の形が 530 B。ZeroAlloc.Results・Mapping の `ServerGC=true`・BDN 0.15.8)

**足すもの**

- [ ] 3: 比と割り当てが分かっている既存のベンチを 1 つ、既定と `--inProcess` で
- [ ] 4: 同じベンチに `ServerGC=true` のジョブ

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 3 で比が変わる | 構成の差 | 落とし穴に「比は out-of-process で取る」 |
| 4 で割り当てがずれる | BDN の誤り | 落とし穴に「Server GC のジョブで割り当てを読まない」 |
| 3・4 でずれない | 再現しない | 書かない |

**反映先**

- [ ] docs/benchmark-methodology の落とし穴 3(L83〜)に 1(「登録した件数も `Verify()` で確かめる」)
- [ ] docs/benchmark-methodology の §🧰(L8〜31)に 2(「走らせたら `--list flat` の一覧と結果のファイルを突き合わせる」)
- [ ] (ずれたとき)docs/benchmark-methodology の落とし穴(L68〜145)に 3・4

---

## 🔬K17 Enum.ToString の割り当て(△)

**確かめること:** generated-code-patterns §6(L239)の「`Enum.ToString` は文字列を作る」は、定義済みの値でも新しい文字列か、箱の 24 B だけか。ZeroAlloc.Analyzers のテスト(`AdopterReportedBoxingTests.cs`)では `"abc" + AttributeTargets.Class` が 64 B、`"abc" + 123` が 40 B で、差の 24 B は箱 1 つ分(名前は使い回し)。

**足すもの**

- [ ] `Lab/EnumToStringBenchmark.cs`: 定義済みの値・未定義の値・[Flags] の組み合わせ。形は `e.ToString()`・`Enum.GetName(e)`・`Enum.TryFormat(e, span, out _)`・生成した形の `switch`
- [ ] `Verify()` と `Program.cs`

**測り方**

- ① net10・net11、③(任意)

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 定義済みの値は箱の 24 B だけ | 名前は使い回し | L239 の括弧を「`Enum.ToString` は値を箱に入れる(定義済みの名前は使い回し。未定義と [Flags] の組み合わせは文字列も作る)」に。STK-05 の暗黙ボックス化の一覧に 1 行 |
| 文字列も作る | 記述どおり | 実測を添える |

**反映先**

- [ ] docs/generated-code-patterns §6(L239)
- [ ] README STK-05 の「暗黙ボックス化の主な発生源」(L636〜)
- [ ] results(新規か、STK-05 の結果に節)

---

## 🔬K18 runtime-async を使う所・まだ使わない所(◎)

**確かめること:** D:\GitHub のライブラリが使っている非同期の形ごとに、runtime-async を有効にした得と代金を測る。K7・K19 の前提(誰の `lib/net11.0` がどの実行時で動くか、道具が対応しているか)と合わせて、「使うべき」「まだ使うべきでない」「使っても変わらない」の表を作る。

**わかっていること**(2026-11-28、B550H で調べた)

- [What's new in .NET 11 runtime](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-11/runtime): `<Features>runtime-async=on</Features>` で有効になり、`EnablePreviewFeatures` は要らない。BCL は runtime-async で作られている。Native AOT と ReadyToRun に対応。Task を返す同期のメソッド(素通し)にも JIT が runtime-async 版を作る。`Task.FromResult` などは JIT が畳む。プールするビルダーのメソッドは対象から外れる
- 仕様([runtime-async.md](https://github.com/dotnet/runtime/blob/release/11.0/docs/design/specs/runtime-async.md)): runtime-async になるのは Task・Task\<T\>・ValueTask・ValueTask\<T\> を返すメソッドだけ。async void・async iterator・独自の Task 型は従来の変換のまま。runtime-async のメソッドでは `localloc`(stackalloc)を禁じている(当面の制限)
- [ASP.NET Core 11 のリリースノート](https://learn.microsoft.com/aspnet/core/release-notes/aspnetcore-11): 共有フレームワークだけの DLL を runtime-async で作り、NuGet でも出す DLL は WebAssembly の利用者を壊すので外した。例外のスタック・`ExecutionContext` と `AsyncLocal` の流れ・.NET 10 からの後退があれば報告を、とある。この機械の 11.0.0 でも、NuGet でも出す Channels・System.Text.Json・Pipelines は 0x2000 が 0(K7)
- SDK 11.0.100 の targets と props に `UseRuntimeAsync`・`runtime-async` の記述はない(既定は off)
- 実行時: Blazor WebAssembly と Avalonia の Browser は Mono。MAUI は、.NET 11 の iOS・Mac Catalyst の SDK(27.2)で `UseMonoRuntime` の既定が false、Android も既定は CoreCLR。ただし iOS の CoreCLR は JIT を使えない
- 未解決の issue: Multicore JIT([dotnet/runtime#115097](https://github.com/dotnet/runtime/issues/115097))。Mono が読み込みの時点で断る修正(#138002)は 2026-11-28 時点で未マージ

**D:\GitHub のライブラリの非同期の形**(2026-11-28 に数えた。本体だけで、テスト・Example・ベンチ・`_` と `__` で始まるフォルダー・実験の Work-Net と Work0 は除く。生成器が文字列で出すコードは入らない。35 リポジトリに Task・ValueTask を返す async のメソッドがある)

| # | 形 | 主なライブラリ | 利用者の実行時 |
| --- | --- | --- | --- |
| S1 | Stream と `IAsyncDisposable` の上書きで、中のストリームへ渡す(`ReadAsync`・`WriteAsync`・`FlushAsync`・`DisposeAsync`) | Smart.Core、Smart.AspNetCore、ByteMapper | 汎用 |
| S2 | Result の非同期の合成(`async ValueTask<Result<T>>` の `MapAsync`・`BindAsync`・`MatchAsync` をつなぐ) | Smart.Results | 汎用 |
| S3 | 後片づけのある包み(`await using` と try/finally で接続とトランザクションを閉じる。`await using` は Smart.Data だけで 72) | Smart.Data、SqliteConfiguration、Data.Mapper、DataBridge | 汎用 |
| S4 | ADO.NET の上書きで計測してから中へ渡す(`override async Task<int> ExecuteNonQueryAsync` など。`AsyncLocal` で計測の文脈を運ぶ) | MiniDataProfiler | 汎用 |
| S5 | 1 値ごとの書き込みの素通し(`Task WriteAsync(value)` の 54 の多重定義から Npgsql へ。行 × 列の回数だけ呼ぶ) | NpgsqlBulkHelper | 汎用 |
| S6 | HTTP の呼び出し(`ValueTask<IRestResponse<T>>` の素通しから async の本体へ。`ConfigureAwait(false)`) | Rester | 汎用(WebAssembly でも使う) |
| S7 | UI の遷移と演出(`EffectAsync`・`EnterAsync`・`LeaveAsync`。`ConfigureAwait(true)` が 45、フレームを待つ) | Smart.Navigation | 本体は汎用、プロバイダーは Windows・WinUI・Avalonia |
| S8 | バックグラウンドのループ(`ValueTask ExecuteAsync`・`TaskCompletionSource`・`WhenAll`) | JobScheduler、MicroHost、ReactiveHub | 汎用 |
| S9 | ASP.NET Core の入出力(InputFormatter・OutputFormatter・ミドルウェア) | ByteMapper.AspNetCore、Smart.AspNetCore | サーバー(CoreCLR・Native AOT) |
| S10 | Blazor の部品(ライフサイクルと JS の呼び出しの `ValueTask`) | Mussel の 4 つ、Components-Blazor | WebAssembly(Mono)とサーバー |
| S11 | 利用者の入力を `TaskCompletionSource` で待つダイアログ | Components-Maui | MAUI |
| S12 | 変わらない形: async void(UI のコマンドとビヘイビアで 11)・async iterator(7) | Smart.Maui・Windows・Avalonia・WinUI、Smart.Data ほか | — |
| S13 | 生成器が出す非同期のコード(利用者のアセンブリに入るので、決めるのはアプリ) | Data.Accessor、Lambda と Functions の拡張 | アプリしだい |

**仮の分類**(測る前。測った結果と K19 で直す)

- まだ使うべきでない: `lib/net11.0` を出す汎用のライブラリ(S1〜S8 の大半。WebAssembly・Avalonia の Browser・Mono に切り替えた MAUI が使える)、Blazor の部品(S10)、MAUI の部品(S11。iOS の CoreCLR で動くと確かめるまで)、Avalonia のプロバイダー
- 使える候補: 共有フレームワークの ASP.NET Core に依存するもの(S9)、Azure Functions の拡張、`net11.0-windows` の TFM(Smart.Windows・Smart.WinUI・Navigation の Windows と WinUI のプロバイダー。ただし非同期のメソッドは少ない)
- アプリが決める: S13 と、CoreCLR・Native AOT だけで動くアプリ(サーバー・コンソール・WPF・WinUI)
- 変わらない: S12

**足すもの**

- [ ] 呼ぶ側と呼ばれる側を別のアセンブリにして、4 つの組み合わせ(従来 → 従来・従来 → runtime-async・runtime-async → 従来・runtime-async → runtime-async)を 1 つのプロセスで測れる足場。同じソースを、runtime-async を off と on に固定した 2 つのプロジェクトで作る(名前空間は定数で分ける)。作り方を決めたら methodology の D1 の行に書く
- [ ] 形のモデル。どれも同期完了と、末端に `Task.Yield` を 1 つ挟んで中断させる版の 2 つ
  - S1: 包んだストリームの `ReadAsync` を 1,000 回(素通しと `await` の 2 形)
  - S2: `MapAsync`・`BindAsync` を 5 段つなぐ
  - S3: `await using` と try/finally の包み(K14 の素通しの形も並べる)
  - S4: 計測して中へ渡す `ExecuteNonQueryAsync` の上書き(`AsyncLocal` を読む版も)
  - S5: 素通しの `WriteAsync(value)` を 10,000 回 `await`
  - S6: 素通し → async の本体(`ConfigureAwait(false)`)→ 中の ValueTask
  - 鎖の深さ: 1・5・10 段(D1 の 2 段より深く)
  - 例外: 5 段を通る `OperationCanceledException`
- [ ] `Verify()`(どの組み合わせも同じ値・同じ例外)と両方の `Program.cs`。③は AotHarness から 2 つのプロジェクトを参照

**測り方**

- ① net11: 既定のままと、環境変数 `Features=runtime-async=on` の 2 回(D1 と同じ。BDN の子のビルドも runtime-async になる)。足場の 2 つのプロジェクトは csproj で off と on を固定する
- ③: AotHarness で同じフィルター
- 時間と割り当て。中断する版は 1 回あたりの割り当て(続きのオブジェクト)を見る。runtime-async の行ではコードサイズが取れない(D1 の注意)

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 同期完了で、全部 runtime-async が速く割り当ても少なく、従来 → runtime-async(ライブラリだけ有効)も遅くならない | ライブラリだけ有効にしても損はない | 「使える候補」の TFM では有効にしてよい |
| 従来 → runtime-async が従来 → 従来より遅いか、割り当てが増える | 境目に代金がある | 「アプリが従来のままなら、ライブラリだけ有効にしても得がない」と代金 |
| 中断する版で runtime-async の割り当てが少ない | 中断の多い深い鎖で得が大きい | 深い鎖・中断の多い形を「得が大きい形」に |
| S6 のように差が見えない | 外の I/O が支配する形 | 「使う意味が薄い」 |
| ③で得が消えるか損をする | AOT では得がない | AOT の欄に書く |
| 例外の伝播が速い | D1 の 10 層 0.30 倍の追認 | 例外の多い流れを「得が大きい形」に |

**反映先**

- [ ] README ASY に「runtime-async を使う所・まだ使わない所」(新しい ID の候補 ASY-09。足す前に聞く)。表は「使うべき・まだ使うべきでない・変わらない」とその理由(実行時・道具・測った得)
- [ ] README ASY-01・ASY-05 の「net11 での変化」と net11 の表の読み方(L4274)から、その節へつなぐ。「ライブラリは当面 `lib/net11.0` で有効にできないので、素通しと ValueTask の書き方は残す」(K7 と一緒に)
- [ ] docs/benchmark-methodology の D1 の行(L344)に足場の作り方
- [ ] results に新しいファイル(例: ASY-09-RuntimeAsyncAdoption.md)
- [ ] 完了報告に、上の表のライブラリごとの推奨(使う・まだ使わない・アプリが決める・変わらない)

---

## 🔬K19 runtime-async の前提と道具(○)

**確かめること:** K18 の「使える候補」で有効にしてよいかを決める前提。どれも機械によらない。

1. iOS・Mac Catalyst の CoreCLR(.NET 11 の既定)で runtime-async のメソッドが動くか。JIT を使えないので、事前コンパイルとインタープリターが runtime-async を扱えるか
2. ReadyToRun: `PublishReadyToRun=true` で発行したアプリで、runtime-async のメソッドが前もって作られるか(起動直後の `JitInfo.GetCompiledMethodCount()` を off と on で比べる)
3. Native AOT: runtime-async のライブラリを使うアプリが動くか(K7 の③と同じ足場)と、exe の大きさ(off・on)
4. カバレッジ: Smart の各リポジトリの `CodeCoverage.runsettings`(Microsoft.Testing.Extensions.CodeCoverage、cobertura)で、runtime-async のメソッドの行が数えられるか
5. 動きが off と on で同じか: `AsyncLocal` の値の流れ(呼び先で書いた値が呼び元に戻らない、await をまたいで残る。MiniDataProfiler の `OpenTelemetryListener` の形)、`SynchronizationContext` への戻り(既定と `ConfigureAwait(true)` で戻り、`false` で戻らない)、例外(同期で投げても Task に入る、`ex.StackTrace` が同じ)
6. 変わらない形: async void・async iterator・`PoolingAsyncValueTaskMethodBuilder` のメソッドに 0x2000 が付かないこと。stackalloc を使う async のメソッドが、従来の形で作られるかエラーになるか
7. 公式の文書の止め方 `<UseRuntimeAsync>false</UseRuntimeAsync>` が SDK 11.0.100 で効くか(SDK の targets には記述がない)

**足すもの(一時。コミットしない)**

- [ ] K7 の一時のライブラリとアプリに、5・6・7 の確かめ(off と on の結果を並べて出す)
- [ ] 2: K1 の見分け方と同じコンソールを `PublishReadyToRun=true` で発行
- [ ] 4: 一時のテストのプロジェクトで、runtime-async のライブラリのカバレッジを取る

**判定表**

| 観測 | 解釈 | 文言 |
| --- | --- | --- |
| 1 を確かめられない(Mac がない) | 分からない | MAUI の部品は「まだ使うべきでない」のまま(理由: iOS の CoreCLR を確かめていない) |
| 2 で on の方が起動時の JIT が多い | R2R で前もって作られない | 「ReadyToRun で発行するアプリは起動を測ってから」 |
| 3 で動かない | AOT は対象外 | K7 と一緒に書く |
| 4 で行が数えられない | 道具が追いついていない | 「カバレッジを取るテストの対象では有効にしない」 |
| 5 が off と on で同じ | 動きは同じ | 「同じだった」と 1 文 |
| 5 が違う | 動きが変わる | 「まだ使うべきでない」に違いを書き、dotnet/runtime と aspnetcore の issue を探して報告に書く |
| 6 で 0x2000 が付かない | 変わらない形 | 「async void・iterator・プールするビルダーは有効にしても変わらない」 |
| 7 が効かない | 止め方は `Features` を外すだけ | 文書の止め方を書かない |

**反映先**

- [ ] K18 の節の「まだ使うべきでない」「変わらない」の理由
- [ ] docs/aot-compatibility(3 で動かないとき)

---

## ✅完了条件

- [ ] K1〜K19 が ✅ か 🚫
- [ ] README.ja.md と README.md、docs の ja と en の行数と `#` 見出しの行番号が一致
- [ ] 変えたファイルは CRLF のまま
- [ ] `dotnet build dotnet-performance.slnx -c Release` で警告 0
- [ ] 両方の `Program.cs` の `Verify()` が通る(`dotnet run -c Release -f net11.0 -- --list flat`)
- [ ] カタログに入れた数字は HX 370 の値だけ(B550H の参考値を写していない)
- [ ] この文書を消す

---

## 📎付録: B550H の①②③の写し

`PublishAot=true`・`RuntimeIdentifier=win-x64`・`InvariantGlobalization=true` のコンソール。形ごとに `Func<object>` を作り、50 万回温めてから 500 万回を 2〜3 巡測り、`GC.GetAllocatedBytesForCurrentThread()` で割り当てを出した。`dotnet run -c Release` が②、`-p:PublishAot=false` を足すと①、`dotnet publish -c Release` の exe が③。Native AOT で動いているかは、`coreclr.dll` が読み込まれているかで見た。

---

## 📜記録

| 日付 | 要点 |
| --- | --- |
| 2026-11-22 | B550H で作成(Smart の net11 の適用の作業の文書は同じ日に削除) |
| 2026-11-22 | K7〜K17 を足した(AsyncAwaitBestPractices・ZeroAlloc-Net の確認。見送った候補は記憶 dotnet-performance-feedback-plan に) |
| 2026-11-28 | K18・K19 を足した(D:\GitHub のライブラリの非同期の形を数えた) |
