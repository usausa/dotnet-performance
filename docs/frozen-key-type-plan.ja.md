# 🔬FrozenDictionary が速いキーの型の再計測プラン(HX 370)

- 2026-12-03 に B550H(Ryzen 9 5900X / Zen 3、x86-64-v3)で作成。Smart のライブラリの FrozenDictionary を Dictionary に替える案(F4)を測ったところ、カタログの COL-02・R-08 が測っていないキーの型で FrozenDictionary の方が速く、案を取り下げた
- **数字はすべて B550H の参考値。** 基準環境(HX 370 / x86-64-v4)で測り直し、判定表で文言を決めてから反映する
- 🗑️ 済んだらこの文書は消す


## 📊進捗サマリ

- 2026-12-03 時点。次にやること: HX 370 で `git pull` → §🧰準備 → H1 を測る
- ⬜ H1 列挙のキーと小さい値型の組のキーでは FrozenDictionary の方が速いか(COL-02・R-08)
- 👤 利用者: この文書のコミットとプッシュ(HX 370 へ届けるため)。反映後のコミット

---

## 🔖凡例

| 印 | 意味 |
| --- | --- |
| ⬜ | まだ |
| ✅ | 反映した |
| 🚫 | 反映しない(再現しなかった) |
| ○ | 入れる価値(中) |

---

## 🎯対象

| # | 中身 | 今のカタログ | 入れ先 | 価値 |
| --- | --- | --- | --- | --- |
| H1 | 列挙のキー(4・7・32 値)では FrozenDictionary が 3.0〜3.7 倍速く、`(Type, Type?)` のキー(4・16 件)でも当たりで 1.2〜2.8 倍・外れで 1.2 倍速かった | COL-02「引く速さは Dictionary と変わらない(文字列のキー。int のキーは 1.04〜1.12 倍遅い)」。R-08 と SG の表「引く速さの得がない」 | README COL-02・COL-04・不採用の一覧の R-08・SG の表、rejected-patterns R-08、results COL-02 | ○ |

---

## 📏運用ルール

- ベンチを足したら `PerformancePatterns.Benchmarks/Program.cs` に `Verify()` を足す。③を測るなら AotHarness の csproj に `<Compile Include>` を 1 行と、AotHarness の `Program.cs` に `Verify()`
- 結果は `benchmarks/results/COL-02-FrozenCondition.md` に節を足す(英語。環境のヘッダー付きの BDN の表と判定の根拠)
- **README.ja.md と README.md、docs の ja と en は、行数と見出しの行番号をそろえる**
- 改行は既存のまま(CRLF)。`dotnet build dotnet-performance.slnx -c Release` で警告 0。警告の抑止が要るなら先に聞く
- ベンチの実行中は、同じ機械でビルドや重い処理をしない
- 判定表にない結果が出たら止めて聞く。カタログに入れる数字は HX 370 の値だけ
- 行番号は 2026-12-03 時点。前の変更で行が増えていたら見出しで探し直す
- コミットしない(usausa が行う)

---

## 🤖そのまま貼れるプロンプト

```
dotnet-performance リポジトリで、docs/frozen-key-type-plan.ja.md の手順に従って HX 370 側の作業を行なってください。

背景: B550H(Zen 3)で、Smart のライブラリの FrozenDictionary を Dictionary に替える案を測ったところ、列挙のキーと
(Type, Type?) の組のキーでは FrozenDictionary の方が速く、案を取り下げました。カタログの COL-02・R-08 は文字列のキーと
int のキー(16 件以上・飛び飛びの値)しか測っていないので、基準環境で測り直し、Frozen が速くなるキーの型・値の並び・件数の
条件を書きます。数字は B550H の参考値なので、カタログには写しません。

やること:
1. git pull のあと §🧰準備
2. H1 の「足すもの」でベンチを足し、「測り方」で測り、判定表で確定 / 修正 / 反証を決める
3. 確定・修正したものを「反映先」へ書く。反証したら 🚫 にして理由を 1 行
4. 判定表にない結果が出たら止めて聞く
5. §✅完了条件を満たす(最後にこの文書を消す)
6. 完了報告は「確定 / 修正 / 反証」と、H1 の「Smart への影響」の 2 か所をどうするかから書く

ルール: コミットしない(usausa が行う)。AGENTS.md(警告 0、警告の抑止は聞く、改行コードを変えない)。
ベンチの実行中は同じ機械でビルドや他の重い処理をしない。自分で起こしたプロセスは PID で止める。
```

---

## 🧰準備

- [ ] `git pull`
- [ ] `dotnet build dotnet-performance.slnx -c Release` で警告 0
- [ ] SDK 11.0.100・BenchmarkDotNet 0.16.0-preview.2 のまま測る
- [ ] 測る前に、1 コア以上を使っているプロセスがないことを `Get-Counter '\Process(*)\% Processor Time'` で確かめる

---

## 🔬H1 列挙のキーと小さい値型の組のキー(○)

**確かめること:** FrozenDictionary の引く速さは、キーの型・値の並び・件数でどう変わるか。カタログの int のキー(16・256・1024 件、`(i * 7919) + 13` の飛び飛びの値)では Frozen が 1.04〜1.12 倍遅かったのに、B550H の列挙のキー(0 から並ぶ 4・7・32 値)では 3 倍前後速かった。違いが「列挙か int か」「連続か飛び飛びか」「件数(FrozenDictionary は 10 件以下で小さい集合の実装を選ぶ)」のどれから来るのかを分ける。

**B550H の参考値**(2026-12-02、net11、MediumRun、out-of-process。1 回の操作で 1,024 回引く。引く順はシード 42 の乱数)

| キー | FrozenDictionary | Dictionary |
| --- | ---: | ---: |
| 列挙 4 値 | 535.9 ns | 1,733.3 ns(3.24 倍) |
| 列挙 7 値(`DayOfWeek`) | 529.6 ns | 1,949.1 ns(3.68 倍) |
| 列挙 32 値 | 633.2 ns | 1,880.1 ns(3.01 倍) |
| `(Type, Type?)` 4 件・当たり / 外れ | 4.22 / 5.08 µs | 11.29 / 6.08 µs |
| `(Type, Type?)` 16 件・当たり / 外れ | 8.62 / 7.44 µs | 10.18 / 9.09 µs |

- `(Type, Type?)` の行は StdDev が 10〜20 % と揺れが大きい
- 列挙の 3 つの表は、BDN の出力に型引数の名前が出ず、並びから当てた(3 つとも 3 倍前後なので結論は変わらない)
- 割り当てはどの形も 0 B

**Smart への影響:** Smart.AspNetCore の `EnumDisplayCache<T>`(列挙のキー)と ByteMapper.AspNetCore の `ByteMapperRegistry`(`(Type, Type?)` のキー)は、この結果で FrozenDictionary のままにした。HX 370 で Dictionary の方が速いと出たら、完了報告で利用者に知らせる。

**足すもの**

- [ ] `Lab/FrozenConditionBenchmark.cs` に `FrozenKeyTypeBenchmark`
  - キー: `int`(0 から連続)・`int`(既存の `FrozenIntKeyBenchmark` と同じ `(i * 7919) + 13`)・列挙(0 から連続、基底は `int`)
  - 件数: 4・8・32・256(列挙は件数ぶんの値を持つ型を 4 つ定義する)
  - 引く順: 1,024 回をシード 42 の乱数で選ぶ。既存の `FrozenIntKeyBenchmark` は入れた順に 1 回ずつ引くので、順の違いも結果に書く
  - 形: `Dictionary` と `FrozenDictionary` の `TryGetValue` を、具体的な型のまま呼ぶ(`IReadOnlyDictionary` 越しにすると、インターフェースの呼び出しまで測る)
- [ ] 同じファイルに `FrozenCompositeKeyBenchmark`: `(Type, Type?)`(BCL の型 20 個から)と `(int, int)`、件数 4・16・64、当たりと外れ
- [ ] 両方に、作る時間(`ToFrozenDictionary` と `new Dictionary`)の行も 1 つずつ
- [ ] `Verify()`(両方の表が同じ値を返し、外れは見つからない)と `Program.cs`

**測り方**

- ① net11 と net10: `dotnet run -c Release -f net11.0 -- --filter "*FrozenKeyTypeBenchmark*" "*FrozenCompositeKeyBenchmark*"`(`-f net10.0` も)
- ③(任意): AotHarness で同じフィルターに `--runtimes nativeaot11.0 --job medium`

**判定表**

| 観測(HX 370) | 解釈 | 文言 |
| --- | --- | --- |
| 列挙でも連続の int でも Frozen が速く、飛び飛びの int では速くない | 値の並びで実装が変わる | COL-02 の箇条に「0 から連続した int・列挙のキーでは Frozen が速い(件数ごとの倍率)。飛び飛びの値の int と文字列のキーでは得がない」 |
| 列挙だけ速く、int ではどちらの並びでも差がない | Dictionary の列挙のキーが遅い | COL-02 に「列挙のキーでは Frozen が速い」と、Dictionary の列挙のキーと int のキーの差 |
| 10 件以下でだけ速い | 小さい集合の実装の効果 | COL-02・COL-04 に「値型のキーで 10 件以下なら Frozen」 |
| `(Type, Type?)`・`(int, int)` の組のキーで Frozen が速い | 組のキーでも速い | COL-02 に組のキーの行 |
| どれも差がない | B550H だけの結果 | 書かない(🚫)。Smart の 2 か所の扱いを完了報告に書く |

**反映先**

- [ ] README COL-02 の効果の箇条(L2856〜2857)と、表の後ろの箇条(L2869〜2871)
- [ ] README COL-04(L2910〜)の小さい集合の選び方(10 件以下で速いと出たとき)
- [ ] README 不採用の一覧の R-08 の行(L4417)と、SG の表の Frozen の行(L4447)の「引く速さの得がない」に、キーの型の条件を添える
- [ ] docs/rejected-patterns R-08(L167〜176)
- [ ] results/COL-02-FrozenCondition.md に節

---

## ✅完了条件

- [ ] H1 が ✅ か 🚫
- [ ] README.ja.md と README.md、docs の ja と en の行数と `#` 見出しの行番号が一致
- [ ] 変えたファイルは CRLF のまま
- [ ] `dotnet build dotnet-performance.slnx -c Release` で警告 0
- [ ] `Program.cs` の `Verify()` が通る(`dotnet run -c Release -f net11.0 -- --list flat`)
- [ ] カタログに入れた数字は HX 370 の値だけ(B550H の参考値を写していない)
- [ ] この文書を消す

---

## 📎付録: B550H の写しの作り

scratchpad の一時のプロジェクト(net11.0;net10.0、BenchmarkDotNet 0.16.0-preview.2、`[MediumRunJob]`・`[MemoryDiagnoser]`)。列挙は `Small4`(4 値)・`DayOfWeek`・`Large32`(32 値)を `[GenericTypeArguments]` で並べ、値ごとに `value + "Text"` の文字列を入れた。`(Type, Type?)` は `int` から `StringComparer` までの BCL の型 20 個のうち先頭 N 個を `(type, null)` で登録し、外れは残りの型で引いた。どちらも 1 回の操作で 1,024 回引き、引く順はシード 42 の乱数。Dictionary は `new Dictionary<…>(元の表)`、Frozen は `ToFrozenDictionary()` で作った。

---

## 📜記録

| 日付 | 要点 |
| --- | --- |
| 2026-12-03 | B550H で作成(Smart の F4 の測定から) |
