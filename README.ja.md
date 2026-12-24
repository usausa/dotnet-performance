# dotnet-performance

**日本語** | [English](README.md)

高速・低アロケーションにチューニングされた .NET ライブラリを実装するためのノウハウ集。

この README が主知識(パターンの分類・一覧・各パターンの解説)の単一ソースであり、これ 1 つで実装判断が完結するように構成している。ライブラリ開発時に AI へ本リポジトリを参照させることで、高性能かつ AOT 対応の実装を再現できる状態にすることを目的とする。

## 🧭 本書の読み方

- パターンには一意の ID(例: MEM-01)を付ける。実装例・テスト・ベンチマーク・測定結果はこの ID で対応付ける
- コード例の ✅ は推奨形、❌ は避ける形
- 実測値は環境・ランタイム世代で変動する。採用時は対象環境で再計測する
- AOT 対応マーク: ✅ そのまま動作 / ⚠️ 実装方法により非互換(各パターンの注記参照) / ❌ AOT では動作しない
- 本書の低レベル最適化はリフレクション・動的コード生成に依存しないため、ほぼすべて AOT 対応。AOT 固有の問題と対策は [aot-compatibility.md](docs/aot-compatibility.md) にまとめる

---

## 🗂️ カテゴリ構成

| カテゴリ | 内容 |
|---|---|
| 💾 MEM | メモリアクセス最適化(境界チェック除去・データレイアウト) |
| 🥞 STK | スタック活用・ゼロアロケーション型設計 |
| 🧺 BUF | バッファ管理・プーリング |
| ⚙️ JIT | JIT 最適化支援(インライン化・分岐除去・特殊化) |
| 🚦 DSP | 呼び出し抽象化・ディスパッチ |
| 🏷️ TYP | 型システム活用(型ディスパッチ・比較・内部アクセス) |
| 🔢 BIT | ビット演算・ブランチレス最適化 |
| 🧮 VEC | SIMD・ベクトル化 |
| 📜 SEQ | 逐次読み書き・シーケンス処理 |
| 🗃️ COL | コレクション最適化 |
| 🔤 TXT | 文字列・フォーマット |
| 🔄 ASY | 非同期 |
| 🔒 CON | 並行・同期 |
| 🖥️ SYS | システム・OS 機能 |
| 🗄️ DAT | データアクセス |
| 🏭 GEN | コード生成 |

## 📋 パターン一覧(サマリー)

| ID | パターン | 目的 | AOT | 実装例 |
|---|---|---|:---:|:---:|
| [MEM-01](#-mem-01-skiplocalsinit) | SkipLocalsInit | ローカル変数ゼロ初期化のスキップ | ✅ | [検証済](benchmarks/results/MEM-01-SkipLocalsInit.md) |
| [MEM-02](#-mem-02-struct-要素配列--ref-アクセスデータ指向レイアウト) | struct 要素配列 + ref アクセス | 要素ごとのヒープ確保と間接参照の排除 | ✅ | [実装](src/PerformancePatterns/Typ/TypeMap.cs) |
| [MEM-03](#-mem-03-sliceoffset-length-による明示的スライス) | Slice(offset, length) 明示スライス | 範囲演算子より引き締まったスライスのコード生成 | ✅ | [検証済](benchmarks/results/MEM-03-SliceStyle.md) |
| [MEM-04](#-mem-04-構造体引数の-in--ref-渡し戦略) | 構造体引数の in / ref 渡し | 大きな構造体の値コピー回避 | ✅ | [検証済](benchmarks/results/MEM-04-StructPass.md) |
| [MEM-05](#-mem-05-struct-レイアウトの最適化サイズフィールド順) | struct レイアウトの最適化 | サイズ・フィールド順によるフットプリント削減 | ✅ | [検証済](benchmarks/results/MEM-05-StructLayout.md) |
| [MEM-06](#-mem-06-配列の範囲演算子とスライスの作り分け) | 配列の範囲演算子の作り分け | `array[..n]` の確保を避けるスライス記法の選択 | ✅ | [検証済](benchmarks/results/MEM-06-ArrayRangeCopy.md) |
| [MEM-07](#-mem-07-倍々コピーによる模様の塗り) | 倍々コピーによる模様の塗り | `Span.Fill` がベクトル化しない大きさの型を塗る | ✅ | [検証済](benchmarks/results/MEM-07-PatternFill.md) |
| [STK-01](#-stk-01-ref-structスタック専用型) | ref struct(スタック専用型) | ヒープエスケープの型レベル禁止 | ✅ | [実装](src/PerformancePatterns/Txt/ValueStringBuilder.cs) |
| [STK-02](#-stk-02-spant--readonlyspant-によるゼロコピーアクセス) | Span\<T\> / ReadOnlySpan\<T\> | ゼロコピーの型付きビュー | ✅ | [実装](src/PerformancePatterns/Seq/SpanTokenizer.cs) |
| [STK-03](#-stk-03-struct-iterator-パターン) | struct iterator パターン | foreach の仮想呼び出し・ヒープ確保除去 | ✅ | [実装](src/PerformancePatterns/Seq/BatchExtensions.cs) |
| [STK-04](#-stk-04-static-ローカルメソッドによる-iterator-の最適化) | static ローカルメソッド iterator | 即時バリデーション + クロージャ防止 | ✅ | [検証済](benchmarks/results/STK-04-LocalFunctionClosure.md) |
| [STK-05](#-stk-05-ボックス化回避と頻出値キャッシュ) | ボックス化回避と頻出値キャッシュ | object 境界のアロケーション排除 | ✅ | [検証済](benchmarks/results/STK-05-BoxingCache.md) |
| [STK-06](#-stk-06-定数サイズ-stackalloc) | 定数サイズ stackalloc | localloc 回避とゼロ初期化制御 | ✅ | [検証済](benchmarks/results/STK-06-StackallocSize.md) |
| [STK-07](#-stk-07-遅延アロケーションと共有シングルトン) | 遅延アロケーションと共有シングルトン | 使うまで確保しない・空を共有する | ✅ | [検証済](benchmarks/results/STK-07-LazyAllocation.md) |
| [STK-08](#-stk-08-inlinearray-による構造体内固定長バッファ) | InlineArray | 構造体内固定長バッファ(.NET 8+) | ✅ | [検証済](benchmarks/results/STK-08-InlineArray.md) |
| [STK-09](#-stk-09-params-readonlyspant) | params ReadOnlySpan\<T\> | 可変長引数の配列確保除去(C# 13) | ✅ | [検証済](benchmarks/results/STK-09-ParamsSpan.md) |
| [STK-10](#-stk-10-ref-フィールドカーソルによる構造読み) | ref フィールドカーソル | 幅の違うフィールドの逐次読み出し | ✅ | [検証済](benchmarks/results/STK-10-RefFieldStructRead.md) |
| [STK-11](#-stk-11-using-スコープの戻り値の型) | using スコープの戻り値の型 | `IDisposable` 返しの箱を構造体返しで消す | ✅ | [検証済](benchmarks/results/STK-11-ScopeBoxing.md) |
| [BUF-01](#-buf-01-arraypoolt-によるバッファ再利用) | ArrayPool\<T\> | 使い捨てバッファの GC 圧力削減 | ✅ | [実装](src/PerformancePatterns/Buf/TemporaryBuffer.cs) |
| [BUF-02](#-buf-02-ibufferwritert--getspan--advance-パターン) | IBufferWriter\<T\> + GetSpan / Advance | 出力バッファへの直接書き込み | ✅ | [実装](src/PerformancePatterns/Buf/PooledBufferWriter.cs) |
| [BUF-03](#-buf-03-bufferwriterslimtスタックファースト書き込み) | BufferWriterSlim\<T\> | スタックファーストのバッファ書き込み | ✅ | [実装](src/PerformancePatterns/Buf/BufferWriterSlim.cs) |
| [BUF-04](#-buf-04-memoryownertスコープ付きバッファ所有権) | MemoryOwner\<T\> | プールレンタルへの RAII スコープ付与 | ✅ | [実装](src/PerformancePatterns/Buf/MemoryOwner.cs) |
| [BUF-05](#-buf-05-一時バッファの段階戦略stackalloc--arraypool-統合) | 一時バッファの段階戦略 | stackalloc/プールの閾値切替統合 | ✅ | [実装](src/PerformancePatterns/Buf/TemporaryBuffer.cs) |
| [BUF-06](#-buf-06-gcallocateuninitializedarray-によるゼロ初期化スキップ) | GC.AllocateUninitializedArray | 大配列確保のゼロ初期化スキップ | ✅ | [検証済](benchmarks/results/BUF-06-UninitializedArray.md) |
| [BUF-07](#-buf-07-objectpool-による参照型インスタンスの再利用) | ObjectPool | 参照型インスタンスの再利用 | ✅ | [検証済](benchmarks/results/BUF-07-ObjectPool.md) |
| [BUF-08](#-buf-08-memoryt-の取り扱いspan-解決コストと配列橋渡し) | Memory\<T\> の取り扱い | .Span 解決コストと配列への無コピー橋渡し | ✅ | [検証済](benchmarks/results/BUF-08-MemoryAccess.md) |
| [BUF-09](#-buf-09-世代番号による掃除と二重返却の検査) | 世代番号による掃除と二重返却の検査 | 消す・確かめる処理を整数 1 つの比較にする | ✅ | [検証済](benchmarks/results/BUF-09-Generation.md) |
| [JIT-01](#️-jit-01-aggressiveinlining--aggressiveoptimization) | AggressiveInlining / AggressiveOptimization | インライン展開・最適化の強制 | ✅ | [検証済](benchmarks/results/JIT-01-Inlining.md) |
| [JIT-02](#️-jit-02-iequatablet-制約による分岐除去) | IEquatable\<T\> 制約による分岐除去 | 比較の仮想ディスパッチ除去 | ✅ | [検証済](benchmarks/results/TYP-02-BitwiseComparer.md) |
| [JIT-03](#️-jit-03-typeoft-分岐によるジェネリック特殊化) | typeof(T) 分岐特殊化 | ジェネリック変換の分岐除去 | ✅ | [検証済](benchmarks/results/JIT-03-TypeofBranch.md) |
| [JIT-04](#️-jit-04-コールドパス分離throw-ヘルパー--grow-の-noinlining) | コールドパス分離 | ホットパスのインライン化促進 | ✅ | [実装](src/PerformancePatterns/Buf/BufferWriterSlim.cs) |
| [JIT-05](#️-jit-05-isreferenceorcontainsreferences-による処理スキップ) | IsReferenceOrContainsReferences 分岐 | 参照なし型の後始末スキップ | ✅ | [検証済](benchmarks/results/JIT-05-ReferenceContainsBranch.md) |
| [JIT-06](#️-jit-06-static-abstract-メンバー呼び出しと型引数の実体) | static abstract メンバー呼び出し | 参照型 T の共有コード経路(辞書 + 間接呼び出し)を避ける | ✅ | [検証済](benchmarks/results/JIT-06-StaticAbstractCall.md) |
| [DSP-01](#-dsp-01-sealed-による-devirtualization) | sealed による devirtualization | 仮想呼び出しの直接化 | ✅ | [検証済](benchmarks/results/DSP-01-SealedDevirt.md) |
| [DSP-02](#-dsp-02-呼び出し抽象化の選択指針) | 呼び出し抽象化の選択指針 | delegate/interface/関数ポインタの使い分け | ✅ | [検証済](benchmarks/results/DSP-02-CallAbstraction.md) |
| [DSP-03](#-dsp-03-ハンドラ列の不変配列化マルチキャストデリゲート回避) | ハンドラ列の不変配列化 | マルチキャストデリゲートの劣化回避 | ✅ | [実装](src/PerformancePatterns/Dsp/HandlerList.cs) |
| [DSP-04](#-dsp-04-static-ラムダの徹底tstate-引き回し) | static ラムダの徹底 | キャプチャ禁止を既定にし状態は TState で渡す | ✅ | [検証済](benchmarks/results/DSP-04-StaticLambda.md) |
| [DSP-05](#-dsp-05-デリゲートパイプラインの事前確定) | デリゲート・パイプラインの事前確定 | 実行時の合成・分岐解決を初期化時へ | ✅ | [検証済](benchmarks/results/DSP-05-PipelineCompose.md) |
| [DSP-06](#-dsp-06-インデックス転送パイプラインデリゲートのない連鎖) | インデックス転送パイプライン | インターセプタ連鎖から next デリゲートを排除 | ✅ | [検証済](benchmarks/results/DSP-06-IndexForward.md) |
| [DSP-07](#-dsp-07-型引数で組む処理の連鎖) | 型引数で組む処理の連鎖 | 段の間の呼び出しをインライン化させる | ✅ | [検証済](benchmarks/results/DSP-07-StructChain.md) |
| [TYP-01](#️-typ-01-静的型スロットtypemap--typeslot) | 静的型スロット(TypeMap / TypeSlot) | Type キー辞書の配列アクセス化 | ⚠️ | [実装](src/PerformancePatterns/Typ/TypeMap.cs) |
| [TYP-02](#️-typ-02-bitwisecomparert生バイト比較) | BitwiseComparer\<T\> | unmanaged 値型の生バイト比較 | ✅ | [実装](src/PerformancePatterns/Typ/BitwiseComparer.cs) |
| [TYP-03](#️-typ-03-unsafeaccessor非公開メンバーへの直接アクセス) | UnsafeAccessor | 非公開メンバーへの直接アクセス | ✅ | [検証済](benchmarks/results/TYP-03-UnsafeAccessor.md) |
| [TYP-04](#️-typ-04-ジェネリック-static-クラスによる型別キャッシュ) | ジェネリック static 型別キャッシュ | 型ごとの成果物の辞書レス取得 | ✅ | [実装](src/PerformancePatterns/Typ/TypeSlot.cs) |
| [TYP-05](#️-typ-05-unsafeas-による型チェック省略キャスト) | Unsafe.As キャスト | 型保証済みキャストの高速化 | ✅ | [検証済](benchmarks/results/TYP-05-UnsafeAsCast.md) |
| [TYP-06](#️-typ-06-型別成果物の静的事前組み立て) | 型別成果物の静的事前組み立て | 型ごとの文字列・SQL を初期化時に確定 | ✅ | [検証済](benchmarks/results/TYP-06-StaticArtifact.md) |
| [TYP-07](#️-typ-07-type-キーのハッシュ取得元の選択) | Type キーのハッシュ取得元 | 仮想 GetHashCode より TypeHandle.Value | ⚠️ | [検証済](benchmarks/results/TYP-07-TypeHashSource.md) |
| [TYP-08](#️-typ-08-キャッシュ参照を最初に置く) | キャッシュ参照を最初に置く | ヒット経路のリフレクションとクロージャの排除 | ✅ | [検証済](benchmarks/results/TYP-08-CacheLookupOrder.md) |
| [BIT-01](#-bit-01-ドメイン制約を活かした軽量ハッシュ生成) | ドメイン制約を活かした軽量ハッシュ | 既知キー集合の O(1) ハッシュ | ✅ | [実装](src/PerformancePatterns/Col/SampledNameTable.cs) |
| [BIT-02](#-bit-02-2-の累乗サイズ--マスクによる剰余置換) | 2 の累乗サイズ + マスク | 剰余(除算)のビット AND 化 | ✅ | [検証済](benchmarks/results/BIT-02-PowerOfTwoMask.md) |
| [BIT-03](#-bit-03-bitoperations-によるビット走査計数) | BitOperations | ビット走査・計数のハードウェア命令化 | ✅ | [検証済](benchmarks/results/BIT-03-BitOperations.md) |
| [BIT-04](#-bit-04-xxhash3-による汎用ハッシュ) | XxHash3 | 非暗号ハッシュの高速化 | ✅ | [検証済](benchmarks/results/BIT-04-XxHash3.md) |
| [BIT-05](#-bit-05-可変長キー探索の順序保存ダイジェスト) | 順序保存キーダイジェスト | 二分探索のプローブをキー本体に触れず決着 | ✅ | [検証済](benchmarks/results/BIT-05-OrderedDigestSearch.md) |
| [BIT-06](#-bit-06-小さな整数の組のハッシュ) | 小さな整数の組のハッシュ | `HashCode.Combine` より軽い混ぜ方 | ✅ | [検証済](benchmarks/results/BIT-06-HashCombine.md) |
| [VEC-01](#-vec-01-明示的-simdvectort--vector256) | 明示的 SIMD | Vector\<T\> / Vector256 による一括処理 | ✅ | [検証済](benchmarks/results/VEC-01-VectorSum.md) |
| [VEC-02](#-vec-02-固定幅組み込み関数バイトシャッフル) | 固定幅組み込み関数 | Vector\<T\> で書けないレーン置換 | ✅ | [検証済](benchmarks/results/VEC-02-VectorShuffle.md) |
| [VEC-03](#-vec-03-足し先を分ける合計) | 足し先を分ける合計 | 加算の待ち時間を並べて隠す | ✅ | [検証済](benchmarks/results/VEC-03-SplitSum.md) |
| [SEQ-01](#-seq-01-spantokenizert) | SpanTokenizer\<T\> | 汎用スパン分割(ゼロアロケーション) | ✅ | [実装](src/PerformancePatterns/Seq/SpanTokenizer.cs) |
| [SEQ-02](#-seq-02-stream-構造体-io) | Stream 構造体 I/O | 構造体の直接バイナリ読み書き | ✅ | [検証済](benchmarks/results/SEQ-02-StructStreamIo.md) |
| [SEQ-03](#-seq-03-遅延評価シーケンス処理batch--segment--traverse) | Batch / Segment / Traverse | 低アロケーションのシーケンス処理 | ✅ | [実装](src/PerformancePatterns/Seq/BatchExtensions.cs) |
| [SEQ-04](#-seq-04-リングバッファ--増分デリミタ探索) | リングバッファ + 増分探索 | ストリーミング受信の分割 | ✅ | [検証済](benchmarks/results/SEQ-04-RingSplit.md) |
| [SEQ-05](#-seq-05-長さ未知ストリームの読み出し再確保コピー連鎖の排除) | 長さ未知ストリーム → ReadOnlySequence | 再確保コピー連鎖と LOH 流入の排除 | ✅ | [検証済](benchmarks/results/SEQ-05-StreamSequence.md) |
| [SEQ-06](#-seq-06-stream-派生型で上書きすべきメンバー) | Stream 派生型の上書き範囲 | 既定実装の 1 バイト配列・中継バッファ・スレッドプール往復の排除 | ✅ | [検証済](benchmarks/results/SEQ-06-StreamOverride.md) |
| [SEQ-07](#-seq-07-小さいファイルの読み込み) | 小さいファイルの読み込み | 読み方と確保の選び方 | ✅ | [検証済](benchmarks/results/SEQ-07-SmallFileRead.md) |
| [COL-01](#️-col-01-collectionsmarshal-による内部直接アクセス) | CollectionsMarshal | List/Dictionary 内部への直接アクセス | ✅ | [検証済](benchmarks/results/COL-01-CollectionsMarshal.md) |
| [COL-02](#️-col-02-frozendictionary-の条件付き採用) | FrozenDictionary 条件付き採用 | 不変辞書の検索高速化 | ✅ | [検証済](benchmarks/results/COL-02-FrozenCondition.md) |
| [COL-03](#️-col-03-getalternatelookup-による-span-キー検索) | GetAlternateLookup | Span キーでの辞書検索 | ✅ | [検証済](benchmarks/results/COL-04-SampledNameTable.md) |
| [COL-04](#️-col-04-少数要素ルックアップの戦略選択) | 少数要素ルックアップ戦略 | 規模・形状に応じた実装選択 | ✅ | [実装](src/PerformancePatterns/Col/SampledNameTable.cs) |
| [COL-05](#️-col-05-ienumerable-引数の具象型ディスパッチ) | IEnumerable 具象型ディスパッチ | List/配列入力の Span パス化 | ✅ | [検証済](benchmarks/results/COL-05-EnumerableDispatch.md) |
| [COL-06](#️-col-06-コレクション変換の形状特化) | コレクション変換の形状特化 | 生成先の確保・コピー戦略の最適化 | ✅ | [検証済](benchmarks/results/COL-06-CollectionConvert.md) |
| [COL-07](#️-col-07-getvaluerefornullref-による存在確認つき-ref-取得) | GetValueRefOrNullRef | 存在確認つき更新の探索 1 回化 | ✅ | [検証済](benchmarks/results/COL-07-ValueRefLookup.md) |
| [COL-08](#️-col-08-不在のキャッシュと空結果の共有) | 不在のキャッシュと空結果の共有 | 外れるたびのロック・確保の排除 | ✅ | [検証済](benchmarks/results/COL-08-NegativeCache.md) |
| [COL-09](#️-col-09-上位-n-件は大きさを決めたヒープで) | 上位 N 件は大きさを決めたヒープで | 全体の並べ替えと写しを避ける | ✅ | [検証済](benchmarks/results/COL-09-TopK.md) |
| [COL-10](#️-col-10-時刻印による-lru) | 時刻印による LRU | 当たりのたびの連結リストの付け替えをなくす | ✅ | [検証済](benchmarks/results/COL-10-StampedLru.md) |
| [TXT-01](#-txt-01-ルックアップテーブルによる整形変換) | ルックアップテーブル整形 | 固定書式整形のテーブル化 | ✅ | [実装](src/PerformancePatterns/Txt/Utf8DateTimeFormatter.cs) |
| [TXT-02](#-txt-02-文字列構築の-stackalloc-ファースト化) | 文字列構築の stackalloc ファースト | StringBuilder 代替の低アロケーション構築 | ✅ | [実装](src/PerformancePatterns/Txt/ValueStringBuilder.cs) |
| [TXT-03](#-txt-03-try-パターンによる例外回避) | Try パターン | 例外を制御フローに使わない | ✅ | [検証済](benchmarks/results/TXT-03-TryPattern.md) |
| [TXT-04](#-txt-04-バイト列トークンの直接判定) | バイト列トークン直接判定 | string 化せず u8/uint で判定 | ✅ | [検証済](benchmarks/results/TXT-04-TokenMatch.md) |
| [TXT-05](#-txt-05-utf8trywrite-による-utf-8-直接整形) | Utf8.TryWrite | UTF-8 補間の Span 直接書き込み | ✅ | [検証済](benchmarks/results/TXT-05-Utf8TryWrite.md) |
| [TXT-06](#-txt-06-ascii-特化比較) | ASCII 特化比較 | 大小無視比較(string は string.Equals、byte 列は Ascii) | ✅ | [検証済](benchmarks/results/TXT-06-Ascii.md) |
| [TXT-07](#-txt-07-stringcreate--tryformat--ispanformattable) | string.Create / TryFormat | 文字列生成のゼロアロケーション化 | ✅ | [検証済](benchmarks/results/TXT-07-StringCreate.md) |
| [TXT-08](#-txt-08-searchvaluest) | SearchValues\<T\> | 多数候補探索の SIMD 最適化 | ✅ | [検証済](benchmarks/results/TXT-08-SearchValues.md) |
| [TXT-09](#-txt-09-固定長整形の応用イディオム) | 固定長整形の応用 | TryFormat + Fill・ベクトル化トリム | ✅ | [検証済](benchmarks/results/TXT-09-FixedFieldFormat.md) |
| [TXT-10](#-txt-10-文字列判定の-switch-集約) | 文字列判定の switch 集約 | コンパイラの長さ・文字バケット化 | ✅ | [検証済](benchmarks/results/TXT-10-StringSwitchDispatch.md) |
| [TXT-11](#-txt-11-object--string-変換の型別高速パス) | object → string の型別高速パス | interface 経由変換の devirtualization | ✅ | [検証済](benchmarks/results/TXT-11-ObjectToStringFastPath.md) |
| [TXT-12](#-txt-12-double-の整数値小数-2-桁の先回り整形) | `double` の整数値・小数 2 桁の先回り整形 | 最短表現の計算を整数の整形に替える | ✅ | [検証済](benchmarks/results/TXT-12-DoubleFormatter.md) |
| [TXT-13](#-txt-13-固定桁数の数字列の一括解析) | 固定桁数の数字列の一括解析 | 8 桁を 1 回の読み込みで解く | ✅ | [検証済](benchmarks/results/TXT-13-FixedDigits.md) |
| [ASY-01](#-asy-01-async-ステートマシンの省略) | async ステートマシンの省略 | 単純フォワードの Task 直接返し | ✅ | [検証済](benchmarks/results/ASY-01-AsyncElision.md) |
| [ASY-02](#-asy-02-systemthreadingchannels-による生産者消費者) | System.Threading.Channels | 生産者消費者キュー | ✅ | [検証済](benchmarks/results/ASY-02-Channels.md) |
| [ASY-03](#-asy-03-systemiopipelines) | System.IO.Pipelines | I/O ストリーミングのパイプ化 | ✅ | [検証済](benchmarks/results/ASY-03-Pipelines.md) |
| [ASY-04](#-asy-04-iasyncenumerable-のコスト認知と使い分け) | IAsyncEnumerable の使い分け | await foreach の要素あたりコスト | ✅ | [検証済](benchmarks/results/ASY-04-AsyncEnumerable.md) |
| [ASY-05](#-asy-05-valuetask--ivaluetasksource) | ValueTask / IValueTaskSource | 非同期完了パスのアロケーション削減 | ✅ | [検証済](benchmarks/results/ASY-05-ValueTask.md) |
| [ASY-06](#-asy-06-単一ループ型スケジューラ) | 単一ループ型スケジューラ | タイマー乱立の回避 | ✅ | [検証済](benchmarks/results/ASY-06-SchedulerPrimitive.md) |
| [ASY-07](#-asy-07-ストリーミング-io) | ストリーミング I/O | 全体バッファリングの回避 | ✅ | [検証済](benchmarks/results/ASY-07-StreamBuffering.md) |
| [ASY-08](#-asy-08-取り消しを例外なしで待つ) | 取り消しを例外なしで待つ | SuppressThrowing と IsCanceled | ✅ | [検証済](benchmarks/results/ASY-08-AwaitCanceled.md) |
| [ASY-09](#-asy-09-runtime-async-の使い所) | runtime-async の使い所 | 使う・まだ使わない・変わらない | ✅ | [検証済](benchmarks/results/ASY-09-RuntimeAsyncAdoption.md) |
| [ASY-10](#-asy-10-asynclocal-は入れ物を-1-度だけ入れる) | `AsyncLocal` は入れ物を 1 度だけ入れる | 書き込みのたびの確保をなくす | ✅ | [検証済](benchmarks/results/ASY-10-AsyncLocalWrite.md) |
| [CON-01](#-con-01-interlocked-によるワンショットガード) | Interlocked ワンショットガード | Dispose・初期化のロックレス 1 回実行 | ✅ | [検証済](benchmarks/results/CON-01-DisposeGuard.md) |
| [CON-02](#-con-02-ピン留め資源の参照カウント) | ピン留め資源の参照カウント | 連続実行ごとの retain と決定的解放 | ✅ | [検証済](benchmarks/results/CON-02-RefCount.md) |
| [CON-03](#-con-03-false-sharing-とキャッシュラインパディング) | false sharing パディング | 並行カウンタのキャッシュライン分離 | ✅ | [検証済](benchmarks/results/CON-03-FalseSharing.md) |
| [CON-04](#-con-04-parallel-はまとまりで分ける) | `Parallel` はまとまりで分ける | 要素ごとのデリゲート呼び出しをなくす | ✅ | [検証済](benchmarks/results/CON-04-ParallelChunk.md) |
| [CON-05](#-con-05-受け渡しの前に短く待つ) | 受け渡しの前に短く待つ | カーネルの待機と起床の往復を避ける | ✅ | [検証済](benchmarks/results/CON-05-HandoffSpin.md) |
| [CON-06](#-con-06-読みが多い値のスナップショット) | 読みが多い値のスナップショット | 読む側のロックをなくす | ✅ | [検証済](benchmarks/results/CON-06-SnapshotRead.md) |
| [SYS-01](#️-sys-01-低コストの時刻経過時間取得) | 低コスト時刻取得 | DateTime.UtcNow 回避 | ✅ | [検証済](benchmarks/results/SYS-01-Timestamp.md) |
| [SYS-02](#️-sys-02-聞き手がいないときは測らない) | 聞き手がいないときは測らない | 時刻の取得と記録の呼び出しを省く | ✅ | [検証済](benchmarks/results/SYS-02-MetricsGate.md) |
| [DAT-01](#️-dat-01-db-アクセスの列解決最適化) | DB アクセスの列解決最適化 | 序数キャッシュ・1 パス列解決 | ✅ | [検証済](benchmarks/results/DAT-01-OrdinalResolve.md) |
| [GEN-01](#-gen-01-emit-生成コードの高速化戦略) | Emit 生成コードの高速化戦略 | 生成デリゲートのインライン展開等 | ❌ | [検証済](benchmarks/results/GEN-01-EmitStrategy.md) |
| [GEN-02](#-gen-02-source-generator-生成コードの設計) | Source Generator 生成コードの設計 | 何を生成すれば速いかの指針集 | ✅ | [指針集](docs/generated-code-patterns.md) |
| [GEN-03](#-gen-03-リフレクション呼び出しの引数配列の排除) | リフレクション呼び出しの引数配列の排除 | AOT 経路の `object?[]` を Invoker で消す。引数なしの生成は構成で順位が変わる | ✅ | [検証済](benchmarks/results/GEN-03-ReflectionInvoke.md) |
| [GEN-04](#-gen-04-構造体のビジターに展開させる生成コード) | 構造体のビジターに展開させる生成コード | 生成するのはメンバーの並びだけにする | ✅ | [検証済](benchmarks/results/GEN-04-ShapeVisitor.md) |

## 💾 MEM: メモリアクセス最適化

### 💾 MEM-01: SkipLocalsInit

**目的:** ローカル変数のゼロ初期化(`.locals init`)をスキップする。

**効果:**

- スタックフレーム確保時の `memset` を除去
- `stackalloc` を多用するメソッドで特に有効
- 実測例: 定数 512 バイトの stackalloc を含むメソッドで 6.6ns → 1.6ns(STK-06 の検証で確認)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
[SkipLocalsInit]
[MethodImpl(MethodImplOptions.AggressiveInlining)]
public bool MoveNext()
{
    Span<byte> localBuffer = stackalloc byte[64]; // ゼロ初期化されない
    // ...
}
```

**ユースケース:** `MoveNext()` のような非常に高頻度な呼び出しメソッド。

**実測結果(net10 / x86-64-v4、stackalloc byte[4096] を含むメソッド呼び出し):** ゼロ初期化あり 19.1 ns → `[SkipLocalsInit]` で **1.6 ns(0.09 倍 = 約 11 倍)**、コードサイズも 604 B → 177 B(memset 経路が消える)。コストは stackalloc のサイズに比例する(使用長ではなく確保長)。→ [測定結果](benchmarks/results/MEM-01-SkipLocalsInit.md)

**注意:**

- プロジェクトに `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` が必要(unsafe コードを書かなくても属性の使用に必要)
- 未初期化領域を読まないよう、書き込み前の読み取りがないことを保証する。`Unsafe.SkipInit(out value)` との併用も検討
- **Source Generator が生成コードへ出力する場合は、専用オプション + パッケージ側での `AllowUnsafeBlocks` 設定にする。** 必要な `AllowUnsafeBlocks` は**利用側プロジェクト**の設定なので、無条件に出力すると未設定の利用者が全員 CS0227 でビルドできなくなる。かといって「利用側が設定していたら出す」という自動判定にすると、**利用者が明示的に設定しない限り一生効かない**(実際に、対象リポジトリのテストプロジェクトはどれも設定しておらず一度も発火しなかった)。パッケージが配布する `.props` / `.targets` で**専用オプションを既定 `true` にし、同じ条件で `AllowUnsafeBlocks` も立てる**のが正解:

```xml
<PropertyGroup>
  <MyGenerator_SkipLocalsInit Condition="'$(MyGenerator_SkipLocalsInit)' == ''">true</MyGenerator_SkipLocalsInit>
</PropertyGroup>
<PropertyGroup Condition="'$(MyGenerator_SkipLocalsInit)' == 'true'">
  <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
</PropertyGroup>
<ItemGroup>
  <CompilerVisibleProperty Include="MyGenerator_SkipLocalsInit" />
</ItemGroup>
```

  生成器は `AnalyzerConfigOptions` から `build_property.MyGenerator_SkipLocalsInit` を読むだけでよく、パイプラインは `Compilation` 非依存のまま保てる。**生成器側の既定は `false`(値が取れないとき)にする** — `.props` / `.targets` を取り込んでいないプロジェクトで CS0227 を出さないため。利用者はプロパティ 1 つで opt-out できる
- **生成コードでは「その経路が本当に stackalloc するか」も条件に含める。** 分岐によって作業バッファを持たない経路には付けても意味がない

---

### 💾 MEM-02: struct 要素配列 + ref アクセス(データ指向レイアウト)

**目的:** エントリ列を class の配列ではなく struct の配列で持ち、`ref` で操作することで、要素ごとのヒープ確保とポインタ追跡を同時に排除する。

**効果:**

- 実測例: class 要素の生成+走査 63.6ns / 664B に対し、struct 要素 + プール配列は 9.8ns / 0B(16 要素)。要素数を増やしてもコストがほぼ一定
- 走査そのものは速くならない(確保直後の class 配列とは実測で 3% 以内)。利得は**要素ごとのヒープ確保の排除**と、ヒープが経年しても崩れない連続配置にある

**AOT:** ✅ 問題なし

**実装例:**

```csharp
private Entry[] entries; // Entry は struct

for (var i = 0; i < entries.Length; i++)
{
    ref var entry = ref entries[i];   // コピーせず直接操作
    entry.Value = Compute(entry.Key);
}
```

**ユースケース:** ハッシュ表のエントリ、パーサーのトークン列、カラムメタデータなど、ライブラリ内部のデータ構造全般。

**注意:**

- `ref var` で受けないと構造体コピーが発生して逆効果になりうる
- 配列の引数を回すなら、添字から要素のフィールドを直に読む `for` が最も短い(Tier1 で 29 B。ReSharper の `ForCanBeConvertedToForeach` も出ない)。`foreach (ref readonly var x in array.AsSpan())` は `ParameterTypeCanBeEnumerable` も含めて指摘が出ないが、コードは 58 B に伸びる(`foreach` は 38 B。16 バイトの要素では、どの形も要素をスタックへ写さない)
- class 要素のまま ArrayPool だけ導入しても効果はない(要素個別の確保が残る)。struct 化とセットで初めて効く
- 発展形: ハッシュ表で先頭要素を struct スロットにインライン格納し、溢れのみ別領域(同一配列のストライド先など)に置くフラットレイアウト。ポインタ追跡をさらに削減できるが効果は数 % 規模で、衝突時アクセスで効く

**リポジトリ内実装:** [TypeMap.cs](src/PerformancePatterns/Typ/TypeMap.cs) の `Entry[]`(struct 要素配列 + copy-on-write)

**実測結果(net10 / x86-64-v4、16 バイト要素 × 1024 の走査):** struct + ref アクセス 412.9 ns ≒ struct コピーアクセス 414.7 ns ≒ class 配列 401.6 ns(全て約 3% 以内 — **連続確保直後の class は局所性が崩れておらず、16 バイトのコピーも実質タダ**)。この形の実測に出ない構造的差: 1024 要素で struct は 16 KB 連続、class は約 40 KB のオブジェクト群 + 8 KB の参照配列で、**ヒープが経年するほど class 側の局所性は劣化する** — 採用理由はこの構造面であってマイクロ計測の時間差ではない。→ [測定結果](benchmarks/results/MEM-02-StructArrayRef.md)

---

### 💾 MEM-03: Slice(offset, length) による明示的スライス

**目的:** Span の切り出しに範囲演算子 `span[offset..]` ではなく `span.Slice(offset, length)` を使い、スライス生成のコードを引き締める(**時間差はない** — 判断軸はコードサイズと可読性)。

**効果:**

- **時間差は実測で分解できない**(信頼区間重複)。得られるのは反復あたり 1 命令ぶん引き締まったコード(15 vs 14 命令、103 vs 100 B)であって、速度ではない
- 範囲演算子は「残り全部」の長さ計算と検証が入るのに対し、長さ明示の `Slice` は必要な検証のみになる

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 遅い: 範囲演算子(終端までの長さ計算が入る)
BinaryPrimitives.WriteInt32BigEndian(buffer[(i * 4)..], value);

// 速い: 書き込む長さを明示
BinaryPrimitives.WriteInt32BigEndian(buffer.Slice(i * 4, 4), value);
```

**ユースケース:** シリアライザ・エンコーダのホットループ内のスライス全般。

**実測結果(net10 / x86-64-v4、256 回のスライス + 端点読み):** `Slice(offset, 16)` 106.6 ns vs 範囲演算子 107.0 ns(**信頼区間重複 — 時間差は解像できない**)。生成コードは同一ではなく、範囲演算子側に反復あたり 1 個余分なレジスタ移動が残る(15 vs 14 命令、103 vs 100 B)が、幅の広い OoO コアが吸収する。Slice の方がわずかに引き締まったコードを生成するため、ホットループで選んでも損はない — それ以外は可読性で選ぶ。→ [測定結果](benchmarks/results/MEM-03-SliceStyle.md)

**注意:** 可読性の差はごく小さいため、ホットパスでは `Slice(offset, length)` を既定にしてよい。1 回きりのスライスでは差は誤差レベル。

---

### 💾 MEM-04: 構造体引数の in / ref 渡し戦略

**目的:** 大きな構造体を引数で渡すときの値コピーを避ける。

**効果:**

- 値渡しは構造体サイズぶんのコピーが毎回発生する。レジスタに収まらないサイズ(目安 16 バイト超)で効いてくる
- `in` は読み取り専用の参照渡し。ただし**非 readonly 構造体に `in` を付けると、メンバーアクセスのたびに防御的コピーが発生して逆効果**になる

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 大きな構造体は readonly struct にして in で受ける
public readonly struct RenderContext   // 例: 40 バイト
{
    // ...
}

public void Draw(in RenderContext context) { ... }

// ✅ 変更を返す必要があるなら ref
public void Advance(ref Cursor cursor) => cursor.Position++;

// ❌ 非 readonly 構造体への in(メンバーアクセスごとに防御的コピー)
public void Draw(in MutableContext context) => context.Value.Use();
```

**設計指針:**

- 16 バイト以下の小さな構造体は値渡しのままでよい(参照渡しの間接参照コストの方が上回る)
- `in` を使うなら型を `readonly struct` にする。フィールドを持つ struct には `readonly` メンバー修飾も併用する
- 戻り値側も同様に、大きな構造体を返すなら `ref readonly` / `ref` 返しを検討する

**実測結果(net10 / x86-64-v4、非インライン呼び出し):**

| 構造体サイズ | 値渡し | in 渡し | 比率 |
|---:|---:|---:|---|
| 8 バイト | 1.23 ns | 1.24 ns | 1.01 |
| 16 バイト | 1.48 ns | 1.25 ns | **0.84** |
| 32 バイト | 1.31 ns | 1.24 ns | 0.94 |
| 64 バイト | 3.22 ns | 1.10 ns | **0.34** |
| 128 バイト | 2.49 ns※ | 1.19 ns | **0.48** |
| 256 バイト | 3.79 ns | 1.20 ns | **0.32** |
| in + readonly メンバー | — | 1.19 ns | (基準) |
| in + 非 readonly メンバー | — | 1.85 ns | **1.51(❌ 防御的コピー)** |

※ 128 バイトの値渡しは起動間で二峰性(1.5〜3.5 ns — コピーコストはアラインメント依存)

**`in` はどのサイズでも一定(約 1.2 ns)、値渡しはサイズとともに増え、かつ実行間で揺れる**(64 バイトはある実行で 1.24 ns、別の実行で 3.22 ns)。64 バイト以上では決定的な差(0.32〜0.48 倍 = 2〜3 倍)で、16 バイトでも小さな実差が出る — 予測可能性自体も利得の一部。防御的コピーの罠は不変: 非 readonly メンバーへの `in` 渡しは 1.51 倍遅く、コードサイズも約2倍(112 B → 219 B)。→ [測定結果](benchmarks/results/MEM-04-StructPass.md)

**注意:** 効果はサイズ・呼び出し頻度・JIT のインライン化状況で変わる。インライン化されるとコピー自体が消えることもあるため、適用前後で計測する。

**型引数の構造体を `readonly` フィールドに持たない:** 戦略の構造体(`where TStrategy : struct, IStrategy`)を `readonly` フィールドに置くと、インライン化されない呼び出しのたびに防御的コピーで全体を写す。64 バイトの構造体では、多くの起動で素のフィールドと同じ 1.6〜2.1 ns だが、**5 回に 1 回ほどの起動で約 4.2 ns(2.5 倍)になる**(48 回のうち 10 回。素のフィールドと、`Unsafe.AsRef(in field)` で呼ぶ形は 0 回)。NativeAOT では +0.04〜0.06 ns。16 バイトは、JIT では差が出ず(コードは 87 → 97 B)、NativeAOT で +0.01〜0.02 ns。呼び出しがインライン化されれば重なる(R-10)。状態を持つ構造体を `readonly` フィールドに置くと、呼び出しは写しに対して行われ、状態が進まない。IDE0044 は `readonly` を勧めてくるが、主コンストラクターの引数をそのまま使えば出ない → [測定結果](benchmarks/results/MEM-04-StructPass.md)

---

### 💾 MEM-05: struct レイアウトの最適化(サイズ・フィールド順)

**目的:** 構造体のサイズを意図して選ぶ — 配列走査のフットプリントを削るなら小さく、値渡しのコピーを削るなら最大ベクトル移動幅の倍数に。**この 2 つは逆を向くことがある。** MEM-02(struct 配列 + ref アクセス)と MEM-04(16 バイト超は `in`)の**上流**にある選択肢。

**効果:**

- 同じ 4 フィールドでも宣言順だけで 32 バイトと 24 バイトに分かれる
- **効くのはバイト数そのものではなく、キャッシュ容量の境界を跨ぐかどうか。** 小さい方だけが L2 に収まる条件では散在アクセスで 0.67〜0.71 倍、両方が収まる機(L2 が 2 倍)では 0.99〜1.00 倍で差が消える
- 逐次走査ではどちらの機でも差が出ない(プリフェッチャがフットプリント差を吸収する)
- **サイズを削っても値渡しのコピーは軽くならない。** 24 バイトは最大ベクトル移動幅の倍数ではないためコピーが 4 命令に割れる(32 バイトは 2 命令)。どちらが速いかは µarch で逆転する

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ 長短交互の宣言順。C# の struct はメタデータ上 既定で Sequential なのでパディングが残る(32 バイト)
internal struct Padded
{
    public long Id;      // offset 0
    public int Kind;     // offset 8  (+4 パディング)
    public long Value;   // offset 16
    public int Flags;    // offset 24 (+4 パディング)
}

// ✅ 広い順に自分で並べる(24 バイト)
internal struct Packed
{
    public long Id;      // offset 0
    public long Value;   // offset 8
    public int Kind;     // offset 16
    public int Flags;    // offset 20
}

// ✅ 並べ替えをランタイムに任せる(24 バイト。外部形式と結びつかない内部型に限る)
[StructLayout(LayoutKind.Auto)]
internal struct Auto
{
    public long Id;
    public int Kind;
    public long Value;
    public int Flags;
}
```

**ユースケース:** ハッシュ表のエントリ、パーサーのトークン列、カラムメタデータ、値型コンポーネントの配列 — ライブラリ内部で大量に並べる struct 全般。

**実測結果(net10 / x86-64-v4、16,384 要素 = Padded 512 KB 対 Packed 384 KB):** サイズは `Unsafe.SizeOf` で確定 — **Padded 32 B / Packed 24 B / Auto 24 B**。

| 走査 | Padded(32 B) | Packed(24 B) | Auto(24 B) |
|---|---:|---:|---:|
| 逐次 | 13,185 ns(1.00) | 13,180 ns(1.00) | 13,116 ns(0.995) |
| 散在 | 14,061 ns(1.00) | 13,875 ns(0.99) | 14,031 ns(1.00) |
| **散在・x86-64-v3** | **26,213 ns(1.00)** | **18,516 ns(0.71)** | **17,662 ns(0.67)** |

**両機とも生成コードはバイト単位で同一(逐次 65 B / 散在 93 B)で、違うのは L2 容量。** 512 KB 対 384 KB は x86-64-v3 機の L2(コアあたり 512 KB)をちょうど跨ぎ、x86-64-v4 機の L2(1 MB)には両方収まる — だから前者では決定的に効き、後者では消える(0.99〜1.00 倍、2 回とも信頼区間が重複)。値渡しも逆転し、**この機では 1.292 対 1.535 ns で 32 B 側が速い**(x86-64-v3 では 2.034 対 1.854 ns で 24 B 側)。→ [測定結果](benchmarks/results/MEM-05-StructLayout.md)

**注意:**

- **生成コードは 3 型とも同一**(逐次 65 B / 散在 93 B)。差はコードではなく**データ側**にあるため、「信頼区間が重なり生成コードも一致 → 差なし」という本書の誤差判定規則は**ここには適用されない**。逐次で差が出ないのはプリフェッチの効果であって、レイアウトが無意味という意味ではない
- `LayoutKind.Auto` は**外部形式と結びつく型に使ってはいけない**。バイナリ I/O・相互運用のレイアウトは SEQ-02 のとおり `Sequential` + `Pack` で固定する
- 参照型フィールドを含む struct はランタイムが独自にレイアウトを決めるため、本手法の主対象は unmanaged なフィールド構成

---

### 💾 MEM-06: 配列の範囲演算子とスライスの作り分け

**目的:** `T[]` に対する範囲演算子(`array[..n]`)が**新しい配列を確保する**ことを前提に、スライスが欲しい場所では `AsSpan` / `Slice` を使い、独立したコピーが欲しい場所だけ範囲演算子を使う。

- `span[..n]` は長さを詰めたビューだが、`array[..n]` は `RuntimeHelpers.GetSubArray` を呼び、**要素をコピーした別の配列**を返す(プール由来にはならない)。記法が同じなので取り違えやすい
- 典型的な事故はバッファの伸長で、`buffer[..index].CopyTo(grown)` と書くと書き込み済み領域を 2 回コピーし、捨てる配列を毎回確保する。85 KB を超えると LOH に入り gen2 GC を誘発する
- 置き換えは 1 行で、結果は同じ

```csharp
// ❌ 伸長ごとに非プールの配列を確保し、2 回コピーする
buffer[..index].CopyTo(grown.AsSpan());

// ✅ コピー 1 回、確保なし
buffer.AsSpan(0, index).CopyTo(grown);
```

**実測結果(net11 / x86-64-v4、4 KB の配列から 4 KB ずつ書き進める伸長):** 64 KB まで書くと **2.25 µs・61,536 B → 1.03〜1.12 µs・0 B(0.46〜0.50 倍)**、1 MB まで書くと **74.1 µs・1,045,414 B(1,000 回あたり gen2 GC 176 回)→ 23.0 µs・0 B(gen2 GC 0 回)(0.31 倍)**。4 KB の配列から 1 KB を切り出す単体は **25.6 ns・1,048 B → 0.81 ns・0 B**。範囲演算子側は確保ヘルパーと `Memmove` 2 回、AsSpan 側は `Memmove` 1 回。→ [測定結果](benchmarks/results/MEM-06-ArrayRangeCopy.md)

**注意:**

- 範囲演算子を**確保の手段として意図的に使う**場面(呼び出し側へ寿命の独立したコピーを渡す)は正しい用法。禁止ではなく作り分け
- `AsMemory` / `ArraySegment<T>` へのスライスも確保しない。配列が新しく要るのは `ToArray()` と範囲演算子だけ
- スライス記法そのものの選択(`Slice(offset, length)` 対 `span[offset..]`)は MEM-03 を参照。あちらは Span に閉じた話で、時間差はない

### 💾 MEM-07: 倍々コピーによる模様の塗り

**目的:** `Span<T>.Fill` がベクトル化しない大きさの型(3 バイトの画素、24 バイトの構造体など)で配列を塗るとき、塗った範囲を倍々に写して `Memmove` に任せる。

**効果(実測、net11 / x86-64-v4、`Span.Fill` → 倍々コピー):**

| 要素数 | 3 バイトの型 | 24 バイトの型 |
|---:|---:|---:|
| 16 | 5.25 → 13.0 ns(2.48 倍、遅い) | 4.99 → 13.0 ns(2.61 倍、遅い) |
| 64 | 20.1 → **18.3 ns(0.91)** | 19.4 → 22.6 ns(1.16 倍、遅い) |
| 256 | 78.1 → **25.3 ns(0.32)** | 77.2 → **45.7 ns(0.59)** |
| 4,096 | 1,259 → **84.2 ns(0.07)** | 1,255 → **624 ns(0.50)** |

- `Span.Fill` は 1 要素ずつ書く。倍々コピーは写す回数が要素数の対数で済み、写す量が大きいほど `Memmove` の幅が効く
- 3 バイトの型は 64 要素から、24 バイトの型は 256 要素から速い。**短い範囲は `Span.Fill` のまま**

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 先頭に 1 つ置き、塗った範囲を後ろへ倍々に写す(CopyTo は Memmove でベクトル化される)
public static void Fill<T>(Span<T> target, T value)
{
    if (target.IsEmpty)
    {
        return;
    }

    target[0] = value;
    var filled = 1;
    while (filled < target.Length)
    {
        var length = Math.Min(filled, target.Length - filled);
        target[..length].CopyTo(target[filled..]);
        filled += length;
    }
}
```

**ユースケース:** 画像の 1 色塗り(RGB 24 ビット)、構造体の配列の初期化、表の既定値の書き込み。

**注意:** `Span.Fill` は、参照を含まず大きさが 2 の累乗で `Vector<byte>` 以下の型(`int`・`long`・16 バイトの構造体など)ならベクトル化する。倍々コピーを使うのはそれ以外の大きさだけ。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/PatternFillBenchmark.cs) / [測定結果](benchmarks/results/MEM-07-PatternFill.md)

---

## 🥞 STK: スタック活用・ゼロアロケーション型設計

### 🥞 STK-01: ref struct(スタック専用型)

**目的:** ヒープへのボックス化・エスケープを型システムレベルで禁止する。

**効果:**

- GC 圧力がゼロ(ヒープに積まれない)
- イテレータやリーダーなど一時的な逐次アクセス型に最適
- `foreach` のダックタイピング(`GetEnumerator()`)と組み合わせて配列相当のコストで反復

**AOT:** ✅ 問題なし

**実装例:**

```csharp
public ref struct SpanTokenizer<T> where T : IEquatable<T>
{
    private readonly ReadOnlySpan<T> span;
    // ...
    public readonly SpanTokenizer<T> GetEnumerator() => this;
    public bool MoveNext() { ... }
    public ReadOnlySpan<T> Current { ... }
}
```

**ユースケース:** パーサー、デシリアライザ、テキスト処理のトークン分割。

**リポジトリ内実装(ref struct の実例):** [ValueStringBuilder.cs](src/PerformancePatterns/Txt/ValueStringBuilder.cs) / [BufferWriterSlim.cs](src/PerformancePatterns/Buf/BufferWriterSlim.cs) / [TemporaryBuffer.cs](src/PerformancePatterns/Buf/TemporaryBuffer.cs) / [SpanTokenizer.cs](src/PerformancePatterns/Seq/SpanTokenizer.cs) / [BatchExtensions.cs](src/PerformancePatterns/Seq/BatchExtensions.cs)(SpanBatch の enumerator)

**注意:**

- フィールドとしてクラスに保持できない、`await` / `yield` をまたげない等の制約がある(C# 13 以降は一部緩和)
- C# 13 からは ref struct のインターフェース実装と `allows ref struct` 制約が使用可能
- **`scoped`(C# 11)は、呼び出し側に課される escape 制約を外すための修飾子。** 引数に付けると「この参照はメソッドの外へ逃げない」という契約になる。**生成コードには一切影響しない** — caller / callee とも命令列が完全一致することを確認済みなので、性能理由で付けるものでも避けるものでもない → [測定結果](benchmarks/results/LAB-ScopedRef.md)
- **`[UnscopedRef]`(C# 11)は、struct のメンバーが `ref this.field` を返せるようにする属性。** 付けないと CS8170 でコンパイルできない。ただし**性能パターンではない** — ref 返しアクセサは get/set ペアに対して 1.07 倍・コード 85 → 88 B で、どの軸にも改善がない([R-20](docs/rejected-patterns.md))

---

### 🥞 STK-02: Span\<T\> / ReadOnlySpan\<T\> によるゼロコピーアクセス

**目的:** データのコピーを作らずに元バッファへの型付きビューを提供する。

**効果:**

- `string`, `byte[]`, `Memory<T>`, スタック変数など様々なソースをコピーなしで扱える
- 配列スライスや文字列スライスを O(1) で生成

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 文字列をコピーせずにトークナイズ
foreach (var token in new SpanTokenizer<char>(input.AsSpan(), ','))
{
    ProcessToken(token); // ReadOnlySpan<char> — ゼロアロケーション
}
```

**ユースケース:** CSV/DSV パーサー、プロトコルデシリアライザ、テキスト変換パイプライン。

**設計指針:** ライブラリの公開 API は `string` / `T[]` に加えて `ReadOnlySpan<T>` 受け取りのオーバーロードを提供し、内部処理は Span ベースに統一する。

**リポジトリ内実装:** 本リポジトリの全実装の土台(代表: [SpanTokenizer.cs](src/PerformancePatterns/Seq/SpanTokenizer.cs)(0.30〜0.34 倍)(ゼロコスト抽象) / [SampledNameTable.cs](src/PerformancePatterns/Col/SampledNameTable.cs)(Span キー照合))。個別の実測は各パターンの測定結果を参照

---

### 🥞 STK-03: struct iterator パターン

**目的:** `IEnumerable<T>` の `foreach` ではなく、struct 型のダックタイピングイテレータを使う。

**効果:**

- `IEnumerator<T>` インターフェース経由の仮想呼び出しを除去
- ヒープへのイテレータオブジェクト生成を排除
- `ref struct` と組み合わせるとスタックのみで動作
- 実測例: struct enumerable + struct enumerator(ダックタイピング)は 1.4ns / 0B。enumerable 側を class にすると 2.9ns / 24B、`yield return` 実装は 14.4ns / 56B(約 10 倍)— enumerator だけでなく enumerable 自体の struct 化まで効く

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 呼び出し側(foreach でダックタイピング発動)
foreach (var line in text.SplitLines())
{
    // SplitLinesEnumerator は ref struct かつ GetEnumerator() を持つ
}
```

**ユースケース:** スパン・テキスト処理、ゲームループ内の反復。

**リポジトリ内実装:** [BatchExtensions.cs](src/PerformancePatterns/Seq/BatchExtensions.cs)(SEQ-03 のチャンク分割を struct enumerator で実装した実例) / [テスト](tests/PerformancePatterns.Tests/Seq/BatchTest.cs) / [測定結果](benchmarks/results/SEQ-03-Batch.md)

**net11 での再検証(net11 / net10、x86-64-v4):** 単相の `IEnumerable<int>` フィールドは両世代とも 0 B・配列の 1.05〜1.06 倍、型が交互に入れ替わる形は両世代とも 10.3 倍・36 B で、**net11 でも変わらない**(JIT の PGO があるとき。Native AOT では単相でも 15.3 倍・32 B)。`ReadOnlyCollection<T>` の foreach も net11 で 32 B 残る(R-04)ので、本パターンの適用範囲はそのまま。→ [測定結果](benchmarks/results/LAB-EnumerableEscape.md)

**実測結果(net10 / x86-64-v4、SEQ-03 の測定より):** struct enumerator ベースの foreach は `Enumerable.Chunk`(IEnumerator 経由)に対し 0.63〜0.74 倍・割り当てゼロ・コードサイズ 1/12〜1/16。

**注意:** struct enumerator を `IEnumerable<T>` として公開するとボックス化されて効果が消える。struct を直接返す `GetEnumerator()` を公開し、`IEnumerable<T>` 実装が必要な場合は明示的実装で分離する。

**.NET 10 での前提の変化:** 動的 PGO の条件付きエスケープ解析により、**`IEnumerable<int>` 型のフィールドが常に `int[]` を指している(単相)なら、`foreach` の列挙子はスタック化されて確保が消える** — 234 ns / **0 B**(配列を直接回す 214 ns の 1.09 倍)。つまり「`IEnumerable<T>` の foreach はヒープ確保」という前提は、単相の呼び出し点では成り立たなくなった。

| 形 | 時間 | 確保 | コードサイズ |
|---|---:|---:|---:|
| `int[]` を直接 foreach | 214 ns | 0 B | 32 B |
| `IEnumerable<int>` フィールド(常に `int[]`) | 234 ns | **0 B** | 206 B |
| `IEnumerable<int>` フィールド(`int[]` と `List<int>` が交互) | **1,904 ns** | **36 B** | 657 B |
| struct enumerator(本パターン) | 218 ns | 0 B | 55 B |

ただし**多相になった瞬間に約 9 倍・確保ありへ戻る**。PGO のない Native AOT では単相でも 15.3 倍・32 B になる。STK-03 の価値は「PGO の観測に依存せず、多相でも常に確保ゼロ・直接呼び出しを保証する」点へ移った。自分の型の API 設計としては引き続き struct enumerator を既定にし、**他所の `IEnumerable<T>` を消費する側で列挙子確保を気にする必要は単相なら無くなった**、と読む。→ [測定結果](benchmarks/results/LAB-EnumerableEscape.md)

**要素が struct の列挙子は `Current` を `ref readonly` で返す:** ループ本体が要素をメソッドに渡す形(`Consume(in entry)`、64 バイト要素)では、`Entry Current` は反復ごとに 64 バイトをスタックへコピーしてから渡す(x86-64-v4 では `vmovdqu32 zmm` の 1 対で 121 B、x86-64-v3 では `vmovdqu` ×4 で 124 B)。`ref readonly Entry Current` にすると配列スロットのアドレスをそのまま渡し(`lea rcx,[rsi+rcx+10]`、81 B)、`foreach (ref readonly var e in span)` や `for` + `ref readonly` ローカルと同じ命令列になる。**時間の差はコア依存**: x86-64-v3 では **0.80 倍**(1.27 vs 1.62 ns / 要素)だが、x86-64-v4 では AVX-512 の 1 対のコピーが `Consume` 呼び出しの影に隠れ、値返し 1.21 ns に対して ref 3 形は 1.19〜1.32 ns(同型の命令列が配置で 10% ばらつく幅)に収まり時間差はない。採用理由は時間ではなく「反復ごとのコピーが生成コードから消える」こと。フィールドを 1 つ読むだけの本体では R-04 のとおりどちらもコピーしないので、効くのは「要素を参照で渡す・大きく多フィールド」の場合。呼び出し側は `foreach (ref readonly var x in ...)` と書け、従来の `foreach (var x in ...)` もそのままコンパイルできる(コピーは呼び出し側の選択になる)。→ [LAB-RefEnumerator](benchmarks/results/LAB-RefEnumerator.md)

---

### 🥞 STK-04: static ローカルメソッドによる iterator の最適化

**目的:** `yield return` を含む iterator メソッドで、**引数の即時バリデーション**と**クロージャアロケーションの防止**を同時に達成する。

**効果:**

- 引数チェックが `foreach` 開始前(列挙開始前)に実行される
- `static` 修飾子でコンパイラが外部スコープの変数キャプチャを禁止し、クロージャオブジェクトの不要なアロケーションを防ぐ
- メソッドのシグネチャ(バリデーション層)と実装(イテレーション層)が明確に分離される

**AOT:** ✅ 問題なし(コンパイラ生成のステートマシンは AOT 互換)

**なぜ必要か:** `yield return` を含むメソッドはコンパイラがステートマシンクラスに変換するため、メソッド呼び出し時点では本体が実行されない(遅延実行)。バリデーションを iterator 内に書くと、`foreach` を開始するまで例外が投げられない。

**実装例:**

```csharp
// ❌ 遅延バリデーション: source が null でも foreach するまで気づかない
public static IEnumerable<IReadOnlyList<T>> Batch<T>(this IEnumerable<T> source, int size)
{
    if (source is null) throw new ArgumentNullException(nameof(source)); // ← 実行されない
    foreach (var item in source)
    {
        yield return ...;
    }
}
```

```csharp
// ✅ 即時バリデーション + static ローカルメソッドパターン
public static IEnumerable<IReadOnlyList<T>> Batch<T>(this IEnumerable<T> source, int size)
{
    ArgumentNullException.ThrowIfNull(source);          // ← 呼び出し時点で即時実行
    ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);

    return BatchIterator(source, size);                 // ← iterator を返すだけ

    static IEnumerable<IReadOnlyList<T>> BatchIterator( // ← static: キャプチャ禁止
        IEnumerable<T> source, int size)
    {
        List<T>? bucket = null;
        foreach (var item in source)
        {
            // ...
            yield return bucket;
        }
    }
}
```

**static の効果(コンパイラレベル):**

| | static なし | static あり |
|---|---|---|
| 外部変数のキャプチャ | 可能(意図しないキャプチャのリスク) | コンパイルエラー |
| 生成クラス | クロージャを持つ場合アロケーション発生 | クロージャなし、アロケーション削減 |
| コードの意図 | 不明確 | 「外部状態に依存しない」ことが明示される |

**ユースケース:** `IEnumerable<T>` を返すすべての拡張メソッド、`yield return` を含む LINQ 系メソッド。

**リポジトリ内実装:** [BatchExtensions.cs](src/PerformancePatterns/Seq/BatchExtensions.cs) の `ThrowIfInvalidSize`(static ローカル throw ヘルパー = 即時バリデーション分離の実例)

**実測結果(net10 / x86-64-v4、デリゲート変換して渡す形):** キャプチャするローカル関数 7.00 ns + 88 B/回、static ローカル関数 + state 引数 15.26 ns / **0 B**。割り当て排除の主張は成立するが、**デリゲートとして渡すホットパスなら static ラムダ + TState(DSP-04: 2.96 ns / 0 B)の方が速い**。static ローカル関数の主戦場は直接呼び出し(インライン化される)と iterator/バリデーション分離であり、キャッシュ済みデリゲート用途では DSP-04 の形を使う。→ [測定結果](benchmarks/results/STK-04-LocalFunctionClosure.md)

---

### 🥞 STK-05: ボックス化回避と頻出値キャッシュ

**目的:** object 境界を通る際のボックス化アロケーションを避ける、または固定化する。

**net11 での変化(net11 / net10、x86-64-v4):** 2 種類の暗黙のボックス化を JIT が消すようになった。`Nullable<T>` をインターフェース判定や `(object?)` キャストで箱に入れる形は **5.9 ns・24 B → 0.92 ns・0 B**(箱がメソッドの外へ出ない場合)、ジェネリック文脈(`T : struct, Enum`)の `x.Equals(y)` は **5.42 ns・48 B → 0.80 ns・0 B** で、`EqualityComparer<T>.Default` や `Unsafe.As` による回避策と同じになる。`net10.0` を含む多ターゲットでは回避策が引き続き要る。→ [測定結果](benchmarks/results/NET11-Revalidation.md#b2-nullableboxingbenchmark)

**効果(実測例):**

- ヒープへのボックス化は 1.73ns + 24B。ただしボックスがメソッド内に閉じたまま(エスケープしない)なら、エスケープ解析によりスタック化されほぼゼロ(0.004ns)になる
- 頻出値の事前ボックスキャッシュで実行時アロケーションを排除できる
- enum では非ジェネリック `(T)Enum.Parse(typeof(T), name)` がボックス化で 1.3〜2.1 倍遅く必ずアロケートする — ジェネリック版 `Enum.Parse<T>` / `Enum.TryParse<T>` を使う

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 頻出値(0 / 1 / -1 / true / false 等)の事前ボックス化
private static readonly object BoxedZero = 0;
private static readonly object BoxedOne = 1;

public static object Box(int value) => value switch
{
    0 => BoxedZero,
    1 => BoxedOne,
    _ => value,
};
```

**ユースケース:** object ベースの旧 API(ADO.NET、旧シリアライザ)との境界、ロガーの状態引数。

**注意:** ジェネリック制約(`where T : struct` + インターフェース制約)で呼び出し全体をボックス化なしに設計できるなら、そちらが根本対策(JIT-02 参照)。

**既に存在するボックスを更新する場合(`Unsafe.Unbox<T>`):** 本パターンは「ボックス化させない」ための設計だが、`object` フィールド・`Dictionary<K, object>`・相互運用境界などから**既にボックス化された値が渡ってくる**場合は話が別になる。アンボックス → コピーを更新 → 再ボックスの形は更新のたびに 1 アロケーションを払うため、`Unsafe.Unbox<T>` で箱の中身を直接更新する。

```csharp
// ❌ 更新ごとに新しいボックスが生まれる(256 回の更新で 8,192 B)
var value = (Counter)boxes[i];
value.Count++;
boxes[i] = value;

// ✅ 既存の箱の中身への ref を取る。割り当てゼロ、しかも箱の同一性が保たれる
ref var value = ref Unsafe.Unbox<Counter>(boxes[i]);
value.Count++;
```

**実測結果(net10 / x86-64-v4、256 個の boxed struct の更新):** 再ボックス形 1,024.9 ns / 582 B / **8,192 B 割り当て** に対し、`Unsafe.Unbox` は **171.2 ns(0.17 倍)/ 251 B / 0 B**。時間・コードサイズ・割り当ての 3 軸すべてで改善し、**比率は機械が変わってもほとんど動かない(x86-64-v3 で 0.18 倍)— 消えているのが命令ではなく割り当てだから**。ただし性能より先にエイリアシングを決めること: in-place 更新は箱の同一性を保つため、その箱を持つ他の参照からも変更が見える。→ [測定結果](benchmarks/results/LAB-UnboxInPlace.md)

**`Unsafe.Unbox` の注意:** 型が一致しない場合は `InvalidCastException` になる(`Unsafe.As` と違って型チェックはある)が、boxed でない参照を渡した場合の挙動は未定義。**自分がボックス化したものに限って**使う。

**暗黙ボックス化の主な発生源(レビュー観点):**

- struct の interface 型変数・引数への代入(`IComparer<T> c = myStructComparer`)
- `object` 引数への値型渡し(`string.Format` / `string.Concat` / 旧式ロガー / `ArrayList` 等の非ジェネリック API)
- struct メソッドのデリゲート束縛
- 列挙型・値型の `Enum.Parse`(非ジェネリック版)・`GetHashCode`/`Equals(object)` の既定実装経由の比較
- `Enum.ToString()`(値を箱に入れて 24 B。定義済みの名前は使い回し、[Flags] の組み合わせは文字列も作って 72 B。名前だけなら `Enum.GetName`(定義済みの値のみ)か `Enum.TryFormat` で 0 B)→ [測定結果](benchmarks/results/STK-05-BoxingCache.md)
- `params object[]` への値型展開(C# 13 の `params ReadOnlySpan<T>` で回避可能)

**実測結果(net10 / x86-64-v4、-1/0/1 を object[] へ格納):** 直接ボックス化 3.68 ns + 24 B/回、事前キャッシュ switch は **2.54 ns / 0 B(0.69 倍)** — このコアでは時間・割り当ての両面でキャッシュが勝つ。分岐とヒープ確保のどちらが安いかは CPU 依存(ポインタバンプ確保が switch を上回るコアもある)だが、GC 圧の排除はどの環境でも成立するため、常駐・高頻度パスで採用する。エスケープしないボックスは JIT が既にスタック化するため、対象は「エスケープする既知値」のみ。→ [測定結果](benchmarks/results/STK-05-BoxingCache.md)

---

### 🥞 STK-06: 定数サイズ stackalloc

**目的:** stackalloc をコンパイル時定数サイズで確保し(フレーム内固定領域になる)、必要分をスライスして使う。可変サイズ確保は `localloc` 命令になり高コスト。

**効果(実測、net10 / x86-64-v4):**

| 確保形 | SkipLocalsInit あり | ゼロ初期化あり |
|---|---|---|
| 定数 512(+ スライス) | **0.27 ns** | 1.4 ns |
| 可変サイズ 512 | 1.8 ns(約 6 倍) | **6.1 ns(約 4 倍)** |

- 定数サイズならゼロ初期化コストもサイズ固定で予測可能。可変サイズは localloc 自体のコストに加え、ゼロ初期化も遅い形になる — サブナノ秒に収まるのは定数 + SkipLocalsInit の組だけ
- MEM-01(SkipLocalsInit)の除去効果(1.4 → 0.27ns)も同時に実証

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 定数で確保して必要分をスライス(BUF-05 の閾値イディオムもこの形)
Span<byte> buffer = stackalloc byte[512];
var span = buffer[..size];

// ❌ 可変サイズの stackalloc(localloc 命令化)
Span<byte> buffer = stackalloc byte[size];
```

**ユースケース:** BUF-03 / BUF-05 / TXT-02 の初期バッファ確保すべて。

**注意:** 定数は 256〜512 バイト程度を目安にし、再帰・ループ内での確保は避ける(スタック消費は呼び出しごと)。めったに通らない分岐でだけ使う `stackalloc` は、その分岐ごと別のメソッドに出す(JIT-04、0.25〜0.38 倍)。

**`new byte[N]` で済む場合:** 長さが定数でメソッドの外へ出ない配列は、net10 以降の JIT がスタックに置く(16・64・256 B で 0 B、stackalloc と同じ時間)。ただし**インライン化しない呼び先へ渡すと 40〜280 B 確保**する。Native AOT では、JIT ならインライン化される小さいヘルパーに渡すだけでも確保した。呼び先へ渡すか AOT で出すなら `stackalloc` のまま書く。→ [測定結果](benchmarks/results/NET11-Revalidation.md#smallarrayescapebenchmark)

---

### 🥞 STK-07: 遅延アロケーションと共有シングルトン

**目的:** 「多くの場合は使われない」ものを使われるまで確保せず、「中身のない値」は共有インスタンスを返す。オブジェクト生成の固定コストを、実際に必要になったパスだけに寄せる。

**効果:**

- 失敗時にしか使わないエラーリスト、購読されるまで不要な Disposables、エラーが出るまで不要な検証辞書などの確保が、正常系・大量生成シナリオで完全に消える
- 空配列・既定デリゲート・空 EventArgs 等の共有で、頻繁に通るパスの割り当てを固定化できる

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 失敗が起きるまでリストを作らない
List<Error>? errors = null;
foreach (var item in items)
{
    if (!Validate(item, out var error))
    {
        (errors ??= []).Add(error);
    }
}

// ✅ 空は共有インスタンスを返す(呼び出し側の null チェックも消える)
public IReadOnlyList<Error> Errors => errors ?? (IReadOnlyList<Error>)Array.Empty<Error>();

// ✅ 既定デリゲート・イベント引数の静的共有
private static readonly Func<bool> AlwaysTrue = static () => true;
private static readonly PropertyChangedEventArgs CountChangedEventArgs = new(nameof(Count));
```

**ユースケース:** Result/検証系のエラー収集、ViewModel 付随オブジェクト(Disposables 等)、通知イベント引数(`PropertyChangedEventArgs` はプロパティ名ごとに static キャッシュ)、Null Object(空実装のシングルトン)。

**実測結果(net10 / x86-64-v4):**

- エラーリスト(失敗率 10%): 遅延確保 46.1 ns vs 先行確保 37.3 ns(1.24 倍 — 失敗が実際に起きる混合パスでは null チェック + 初回 Add の分岐が少し効く)で、失敗がある限り両者とも 216 B。**全件成功パスでは遅延側が 0.57 倍かつ割り当て完全ゼロ**(先行確保は常に 216 B)— 勝ちは割り当ての構造であり、効き幅は失敗パスの稀さで決まる
- 空配列: **net10 では `new int[0]` も実測割り当てゼロ**(ランタイムが空配列を共有化)で、`[]` と `new int[0]` は同一の 12 B 共有参照ロードへコンパイルされる — 時間・割り当て・コードのいずれにも差はない。`[]` / `Array.Empty<T>()` を既定にするのはスタイル・可搬性の判断として不変 → [測定結果](benchmarks/results/STK-07-LazyAllocation.md)
- 空の列挙子(net11 / x86-64-v4): 空のときに `GetEnumerator()` が `((IEnumerable<T>)[]).GetEnumerator()` を返すと **4.13 ns・32 B → 2.27 ns・0 B(0.55 倍)**。5 種類の型が半分空で来る呼ぶ側でも 14.13 ns・37 B → 13.15 ns・21 B。**ただし net11 の JIT では、来る型が 1 つに決まる呼ぶ側だと毎回 `new` の方が確保が消える**(3 件で毎回 `new` 2.25 ns・0 B に対し、共有の分岐を持つ方は 6.07 ns・32 B)。net10 はどちらも 0 B、NativeAOT はどちらも 32 B → [測定結果](benchmarks/results/STK-07-LazyAllocation.md)

**注意:** 遅延確保フィールドはスレッド安全性が必要なら lock または CON-01 と組み合わせる(単一スレッド前提の型ならそのままでよい)。

---

### 🥞 STK-08: InlineArray による構造体内固定長バッファ

**目的:** 構造体の中に固定長の要素列を「配列オブジェクトなし」で埋め込む(.NET 8+)。

**効果:**

- 従来 `fixed` バッファ(unsafe 必須・unmanaged 型限定)でしか書けなかった構造体内配列を、安全なコードで参照型を含めて表現できる
- 要素は構造体本体に埋め込まれるため、スタック上のローカルやプールされたエントリの中で完結し、別途のヒープ確保が発生しない
- `MemoryMarshal.CreateSpan` / 添字アクセスで Span として扱える

**AOT:** ✅ 問題なし

**実装例:**

```csharp
[InlineArray(8)]
public struct Slot8<T>
{
    private T element0;   // フィールドは 1 つだけ宣言する
}

// 使用側: 添字・foreach・Span 化が可能
var slots = new Slot8<int>();
slots[0] = 1;
Span<int> span = slots;
```

**ユースケース:** 小さな固定長ワーク領域、ハッシュ表エントリのインライン格納(MEM-02 の発展)、状態機械の履歴バッファ。

**実測結果(net10 / x86-64-v4、int×8 の書き込み+合計):** `new int[8]` 4.81 ns / 56 B に対し、stackalloc 2.87 ns(0.60)、InlineArray 2.92 ns(0.61)— いずれもゼロアロケーションで時間は同等(信頼区間重複)。コードサイズは InlineArray の方がわずかに小さい(112 vs 134 B)。InlineArray の価値は「構造体のフィールドとして持てる」ことにある。→ [測定結果](benchmarks/results/STK-08-InlineArray.md)

**注意:** 要素数はコンパイル時定数。可変長には使えないため、超過時は BUF-05 の段階戦略へ切り替える設計にする。「溢れたらヒープへ移す」小ベクタ形(SmallVec)は容量指定の `List<T>` に負けるため不採用(→ R-23)。

---

### 🥞 STK-09: params ReadOnlySpan\<T\>

**目的:** 可変長引数(`params`)呼び出しのたびに発生する配列確保をなくす(C# 13 / .NET 9)。

**効果:**

- `params T[]` は呼び出しごとにヒープ配列を確保する。`params ReadOnlySpan<T>` はコンパイラがスタック上の一時領域を使うため**アロケーションゼロ**になる
- 呼び出し側のコードは変更不要(既存の `Log("a", "b")` のような呼び出しがそのまま速くなる)
- BCL でも `string.Concat`・`string.Format` 系のオーバーロード追加という形で同じ方針が採られている

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ 呼び出しごとに配列を確保
public static void Trace(params object[] values) { ... }

// ✅ 配列確保なし(C# 13)。値型は STK-05 のボックス化にも注意
public static void Trace(params ReadOnlySpan<string> values)
{
    foreach (var value in values)
    {
        Write(value);
    }
}
```

**ユースケース:** ログ・診断 API、可変長のキー結合、複数値を受けるユーティリティ。

**実測結果(net10 / x86-64-v4、引数 3 個):** `params T[]` 4.46 ns / 48 B → `params ReadOnlySpan<T>` **1.10 ns / 0 B(0.25 倍)**。呼び出し構文はそのままでアロケーションが消える。→ [測定結果](benchmarks/results/STK-09-ParamsSpan.md)

**注意:** ライブラリの公開 API で `params T[]` から置き換える場合、既存の「配列を明示的に渡す呼び出し」との互換のためオーバーロード併設を検討する。

---

### 🥞 STK-10: ref フィールドカーソルによる構造読み

**目的:** 幅の違うフィールドを順に読む逐次パースで、カーソル位置を index ではなく **`ref` そのもの**(C# 11 の ref フィールド)で保持する。

**効果:**

- 呼び出し側に index 演算を直書きする形に対して **0.81 倍**、コードも 163 → **111 B**(x86-64-v3 では同一コードで 0.75 倍 — 広いコアほど比率は縮むが順位は変わらない)
- ref フィールドまで踏み込まなくても、**残りを再スライスする形で 0.86 倍**・128 B に届く

**AOT:** ✅ 問題なし

**適用範囲(R-12 との線引きが本パターンの要点):**

| 形状 | 判定 | 理由 |
|---|:---:|---|
| 全要素走査(同じ型を N 個読む) | ❌ [R-12](docs/rejected-patterns.md) | 索引形は境界チェックがループの外へ出ていて、ref 化は同速(1.00 倍)。カーソルで 1 個ずつ読むと 1.32 倍遅い |
| **フィールド粒度の構造読み**(幅の違うフィールドを順に読む) | ✅ 本パターン | ループが数え上げにならず索引形の利点が働かない |

**実装例:**

```csharp
// レコード形式: [byte tag][ushort length][length バイトのペイロード]
internal ref struct FieldRefReader
{
    private readonly ref byte end;

    private ref byte current;

    public FieldRefReader(ReadOnlySpan<byte> source)
    {
        current = ref MemoryMarshal.GetReference(source);
        end = ref Unsafe.Add(ref current, source.Length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryReadHeader(out byte tag, out int length)
    {
        if (!Unsafe.IsAddressLessThan(ref current, ref end))
        {
            tag = 0;
            length = 0;
            return false;
        }

        tag = current;
        length = Unsafe.ReadUnaligned<ushort>(ref Unsafe.Add(ref current, 1));
        current = ref Unsafe.Add(ref current, 3);
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<byte> ReadPayload(int length)
    {
        var payload = MemoryMarshal.CreateReadOnlySpan(ref current, length);
        current = ref Unsafe.Add(ref current, length);
        return payload;
    }
}
```

**ユースケース:** 独自プロトコルのフレーム解析、可変長レコードのバイナリ読み出し、TLV 形式のデコーダ。

**実測結果(net10 / x86-64-v4、512 レコードの解析):**

| 方式 | 時間 | 比率 | コードサイズ |
|---|---:|---|---:|
| index 演算を呼び出し側に直書き(基準) | 789.4 ns | 1.00 | 163 B |
| span + position のカーソル型 | 776.4 ns | 0.98 | 153 B |
| **残りを再スライスするカーソル型** | **676.2 ns** | **0.86** | **128 B** |
| **ref フィールドカーソル** | **641.6 ns** | **0.81** | **111 B** |

信頼区間非重複(629〜654 vs 786〜793 ns)。**段階として、まず再スライス型に置き換えるだけで 0.86 倍が得られる。** コードサイズは x86-64-v3 とバイト単位で一致し、そちらでは同じ比較が **0.75 倍**だった — これが削っているのはフィールドごとのアドレス計算で、広いコアほどよく隠せるため、**順位は保ったまま比率は新しい機ほど縮む**と見ておく。→ [測定結果](benchmarks/results/STK-10-RefFieldStructRead.md)

**注意:**

- **全要素走査には使わない。** R-12 のとおり索引形に負ける
- ref フィールドは `ref struct` にしか置けず、`await` / `yield` をまたげない
- `Unsafe.ReadUnaligned` はマシンのバイト順で読む。外部形式のエンディアンを固定するなら `BinaryPrimitives` を使う(SEQ-02 と同じ注意)
- 終端判定は `Unsafe.IsAddressLessThan`。終端 ref の計算を誤ると判定が常に真になり、JIT が判定ごと除去して「異常に速い偽の結果」になる。必ず Verify で正しさを固定する(測定手法の落とし穴 3)

---

### 🥞 STK-11: using スコープの戻り値の型

**目的:** `Begin()` / `BeginScope()` 形のヘルパーが返すスコープを、`IDisposable` ではなく**構造体の型そのもの**で返し、`using` で受けたときの箱を消す。

- スコープが `readonly struct` でも、戻り値の型が `IDisposable` なら呼び出しごとに箱(24 B)に入る
- Tier1 のエスケープ解析は、呼び出しが**丸ごとインライン化された同期の `using`** では箱を消す。残るのは、インライン化されないヘルパー経由・`IDisposable` のフィールドに入れる形・**`async` メソッドの状態機械に載る形**
- 委譲を持たせる形(`new DeferScope(EndDefer)`)は箱に加えてデリゲートも確保する。スコープに**対象のインスタンスを持たせる**と委譲が消える
- 公開 API の戻り値を変えるとバイナリ互換が切れる。参照アセンブリを作り直さない利用者は `MissingMethodException` になるため、メジャー更新に合わせる

```csharp
// ❌ 呼び出しごとに箱(async の中とインライン化されない経路では必ず残る)
public static IDisposable Begin(this IBusyState state) => new BusyStateScope(state);

// ✅ 構造体の型で返す。using も IDisposable 変数への代入も通る
public static BusyStateScope Begin(this IBusyState state) => new(state);
```

**実測結果(net11 / x86-64-v4):** インライン化される同期の `using` は、箱あり・構造体とも **0 B・0.80 ns で命令列も一致**する(エスケープ解析が箱を消す)。箱が残る形では、インライン化されないヘルパーが **3.86 ns・24 B → 1.60 ns・0 B(0.42 倍)**、`async` メソッドが **9.62 ns・96 B → 8.09 ns・72 B(0.84 倍。差の 24 B が箱で、72 B は呼び出しごとに作られる `Task<int>`)**、委譲を持つスコープが **3.29 ns・56 B → 0.80 ns・0 B**。→ [測定結果](benchmarks/results/STK-11-ScopeBoxing.md)

**注意:**

- 公開の構造体には CA1815(等値の実装)が出る。等値演算子を足すか、前例に合わせて抑止するかを先に決める
- `default(TScope).Dispose()` が落ちないようにする(`owner?.Release()`)。構造体は既定値を作れるため、箱と違って「存在しないスコープ」を型で防げない
- **構造体のコピーを 2 回 `Dispose` すると 2 回解放される**。入れ子の数を数えるスコープでは、コピーが前の破棄を知れないので状態が壊れる。その場合は参照型のスコープのままにする
- **プールの貸し出しも同じ形で箱が消える。** 借りた物を `using` で返す型をクラスから構造体にすると **6.40 ns・32 B → 2.70 ns・0 B(0.42 倍、NativeAOT 0.57 倍)**。コピーから 2 度返せるので、借りたときの世代番号を持たせて返すときに確かめる(+0.06〜0.23 ns、BUF-09)。**`await` をまたぐと、得はほぼ確保が減るだけになる**(104 B → 72 B。時間は net11 で 0.93〜0.94 倍、net10 で 1.01〜1.03 倍)→ [測定結果](benchmarks/results/BUF-09-Generation.md)

---

## 🧺 BUF: バッファ管理・プーリング

### 🧺 BUF-01: ArrayPool\<T\> によるバッファ再利用

**目的:** 頻繁に使い捨てられるバッファの GC 圧力を削減する。

**効果:**

- 大きな短命配列(例: シリアライズ用バッファ)を LOH に置かずに済む
- `Rent` / `Return` は非常に低コスト(ほぼロックフリー)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
var buffer = ArrayPool<byte>.Shared.Rent(size);
try
{
    // buffer を使った処理
}
finally
{
    ArrayPool<byte>.Shared.Return(buffer);
}
```

**ユースケース:** ネットワーク I/O バッファ、シリアライズ、一時的なデータ変換。

**注意:**

- レンタルされる配列は要求サイズ以上(通常 2 の累乗)。長さに依存する処理は要求サイズ側でスライスする
- 同時に複数の一時領域が要るなら、合計の大きさで 1 回借りて切り分ける(3 回借りるのに対し 0.15 倍。BUF-05)
- 機密データを扱う場合は `Return(buffer, clearArray: true)` でクリアする
- 返却漏れは GC が回収するため致命的ではないが、プール効率が落ちる。スコープ管理は BUF-04 参照

**リポジトリ内実装(ArrayPool を後背に使う型):** [TemporaryBuffer.cs](src/PerformancePatterns/Buf/TemporaryBuffer.cs)(BUF-05) / [MemoryOwner.cs](src/PerformancePatterns/Buf/MemoryOwner.cs)(BUF-04) / [BufferWriterSlim.cs](src/PerformancePatterns/Buf/BufferWriterSlim.cs)(BUF-03) / [PooledBufferWriter.cs](src/PerformancePatterns/Buf/PooledBufferWriter.cs)(BUF-02)

**実測結果:** 素の Rent/Return は 4 KB ライフサイクルで割り当てゼロ(`new byte[]` は 4,120 B)。時間は fill 支配でラッパーとの差は誤差 → [BUF-04-MemoryOwner.md](benchmarks/results/BUF-04-MemoryOwner.md)

---

### 🧺 BUF-02: IBufferWriter\<T\> + GetSpan / Advance パターン

**目的:** 書き込み先を抽象化し、ゼロコピーで出力バッファへ直接書き込む。

**効果:**

- 中間配列不要。`GetSpan` で出力先のスライスを直接受け取り、`Advance` で進める
- `PooledBufferWriter`, `PipeWriter`, `ArrayBufferWriter` など様々なバックエンドで使える

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 型付き値をバッファライターへ直接書き込む
public static void Write<T>(this IBufferWriter<byte> writer, T value)
    where T : unmanaged
{
    var span = writer.GetSpan(Unsafe.SizeOf<T>());
    Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(span), value);
    writer.Advance(Unsafe.SizeOf<T>());
}
```

**ユースケース:** プロトコルエンコーダ、バイナリシリアライザ。

**設計指針:** シリアライザ系ライブラリの出力 API は `byte[]` 返しではなく `IBufferWriter<byte>` 受け取りを基本形にする。

**リポジトリ内実装:** [PooledBufferWriter.cs](src/PerformancePatterns/Buf/PooledBufferWriter.cs)(ArrayPool 後背 + JIT-04 の Grow 分離 + JIT-05 の型別クリア) / [テスト](tests/PerformancePatterns.Tests/Buf/PooledBufferWriterTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Buf/BufferWriterBenchmark.cs) / [測定結果](benchmarks/results/BUF-02-BufferWriter.md)

**実測結果(net10 / x86-64-v4、16B × 64 チャンク書き込み):** `MemoryStream` + ToArray 比で `ArrayBufferWriter` 0.68 倍 / `PooledBufferWriter` **0.57 倍 — 3 方式中最速**で、かつ**アロケーション 2,976B → 32B(ライター本体のみ)**。繰り返し書き込みでの GC 圧力をゼロ化できる。

---

### 🧺 BUF-03: BufferWriterSlim\<T\>(スタックファースト書き込み)

**目的:** スモールペイロードはスタック、大ペイロードはプールから — ゼロアロケーションファースト設計。

**効果:**

- 初期バッファ(stackalloc)が足りる間は完全にアロケーションフリー
- 超過時のみ `ArrayPool` からレンタルし、初期バッファの内容をコピー

**AOT:** ✅ 問題なし

**実装例:**

```csharp
Span<byte> stack = stackalloc byte[256];
var writer = new BufferWriterSlim<byte>(stack);
writer.Write(someHeader);
// 小さいデータなら stack のみで完結
writer.Dispose(); // もしプールが使われていれば返却
```

**ユースケース:** ログメッセージ組み立て、小さなバイナリパケット生成。

**リポジトリ内実装:** [BufferWriterSlim.cs](src/PerformancePatterns/Buf/BufferWriterSlim.cs) / [テスト](tests/PerformancePatterns.Tests/Buf/BufferWriterSlimTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Buf/BufferWriterSlimBenchmark.cs) / [測定結果](benchmarks/results/BUF-03-BufferWriterSlim.md)

**実測結果(net10 / x86-64-v4、16 バイト × N の書き込みライフサイクル):**

| 方式 | 64 B(スタック内) | 4096 B(成長パス) |
|---|---|---|
| `ArrayBufferWriter`(基準) | 25.2 ns / 312 B | 1,427 ns / **8,056 B** |
| PooledBufferWriter(BUF-02) | 24.3 ns / 32 B | 1,328 ns / 32 B |
| **BufferWriterSlim** | **19.0 ns** / **0 B** | **1,283 ns** / **0 B** |

Slim が両軸で勝つ: 64 B で 0.76 倍、成長パスで 0.90 倍(信頼区間非重複)、割り当ては 312 B → 0 / 8,056 B → 0。同期スコープ内なら Slim、`IBufferWriter<T>` として渡す・フィールドに保持するなら BUF-02 を選ぶ。

**注意:** stackalloc サイズは 256〜512 バイト程度を目安とし、再帰・ループ内での確保は避ける(スタックオーバーフロー対策)。

---

### 🧺 BUF-04: MemoryOwner\<T\>(スコープ付きバッファ所有権)

**目的:** `ArrayPool` レンタルに RAII(using)スコープを付与する。

**効果:**

- `Dispose` 漏れを型システムで防げる(`using` 強制可能)
- 要求長と実際のレンタル長(常に 2 の累乗)の差を隠蔽し、正確な `Span` / `Memory` を提供

**AOT:** ✅ 問題なし

**実装例:**

```csharp
using var owner = MemoryOwner<byte>.Allocate(requestedSize);
await socket.ReceiveAsync(owner.Memory, cancel);
ParsePacket(owner.Span);
// } ← Dispose で自動返却
```

**ユースケース:** 非同期 I/O バッファ、ファイル読み込み、プロトコル受信バッファ。

**リポジトリ内実装:** [MemoryOwner.cs](src/PerformancePatterns/Buf/MemoryOwner.cs)(`IMemoryOwner<T>` 準拠、二重 Dispose は CON-01 の Interlocked ガード) / [テスト](tests/PerformancePatterns.Tests/Buf/MemoryOwnerTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Buf/MemoryOwnerBenchmark.cs) / [測定結果](benchmarks/results/BUF-04-MemoryOwner.md)

**実測結果(net10 / x86-64-v4、4 KB の取得→書き込み→集計→解放):** 時間は fill+sum が支配的で 1.63〜1.65 μs に収まり、**MemoryOwner と素の Rent/Return の差は範囲が重なり分解できない(➖誤差 = ラッパーコストは計測分解能以下)**。割り当ては `new byte[]` 4,120 B / 素の ArrayPool 0 B / **MemoryOwner 32 B(所有オブジェクトのみ)** / TemporaryBuffer 0 B。価値は using 強制・正確な長さ・二重 Dispose 安全という設計面にある。同期スコープ内なら BUF-05(TemporaryBuffer)、非同期境界をまたぐなら本型。

**補足:** `IMemoryOwner<T>` インターフェースに準拠させると `MemoryPool<T>` 系 API と相互運用できる。非同期メソッドをまたぐ場合は ref struct にできないため class または struct で実装する。自前のプールの貸し出しを `using` で返すなら、戻り値は構造体にする(0.42 倍・0 B、STK-11)。二重返却は世代番号で防ぐ(BUF-09)。

---

### 🧺 BUF-05: 一時バッファの段階戦略(stackalloc / ArrayPool 統合)

**目的:** 一時バッファの確保を「小さければ stackalloc、大きければ ArrayPool」の閾値切替に統一し、ref struct でスコープ管理する。

**効果:** 大多数の呼び出し(小サイズ)が完全アロケーションフリーになり、大サイズも GC 圧力ゼロになる。BUF-03(書き込み特化)・TXT-02(文字列特化)の汎用形。

**小さい段を `new T[N]` に戻さない:** 長さが定数の小さい配列は JIT がスタックに置くことがある(STK-06)が、`Span` を受ける呼び先がインライン化されなければ確保する(16〜256 B で 40〜280 B)。Native AOT ではインライン化されにくく、小さいヘルパーに渡すだけで確保した。stackalloc の段はそのまま残す。

**AOT:** ✅ 問題なし

**実装例:**

```csharp
public ref struct TemporaryBuffer<T>
{
    private T[]? pooled;

    public TemporaryBuffer(Span<T> initial, int length)
    {
        Span = initial[..length];
    }

    public TemporaryBuffer(int length)
    {
        pooled = ArrayPool<T>.Shared.Rent(length);
        Span = pooled.AsSpan(0, length);
    }

    public Span<T> Span { get; }

    public void Dispose()
    {
        var toReturn = pooled;
        if (toReturn is not null)
        {
            pooled = null;
            ArrayPool<T>.Shared.Return(toReturn);
        }
    }
}

// 呼び出し側: 閾値で stackalloc とプールを切り替え(どちらの経路でも Span は要求長ちょうど)
using var buffer = size <= 512
    ? new TemporaryBuffer<char>(stackalloc char[512], size)
    : new TemporaryBuffer<char>(size);
Process(buffer.Span);
```

**ユースケース:** エンコード変換、P/Invoke 用バッファ、一時ワーク領域全般。

**リポジトリ内実装:** [TemporaryBuffer.cs](src/PerformancePatterns/Buf/TemporaryBuffer.cs) / [テスト](tests/PerformancePatterns.Tests/Buf/TemporaryBufferTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Buf/TemporaryBufferBenchmark.cs) / [測定結果](benchmarks/results/BUF-05-TemporaryBuffer.md)

**実測結果(net10 / x86-64-v4):** 4096 要素では `new T[]` 比 0.09 倍(約 11 倍高速、ゼロ初期化コストの除去)+ 0B。64 要素の stackalloc 経路は `new` より僅かに遅い(2.3ns vs 2.0ns)が 88B → 0B — **小サイズの価値は速度ではなく GC 圧力ゼロ化**にある。`ArrayPool` 直接利用と比べると小サイズで有利(stackalloc 経路がプールアクセスを回避: 2.3 vs 4.2 ns)。

**注意:**

- 変種として `[ThreadStatic]` static バッファの使い回しがある(完全アロケーションゼロ)が、再入・async 境界をまたぐ保持・スレッドごとのメモリ滞留に注意。ThreadStatic フィールドへのアクセス自体にもコストがあるため、使う場合はループ前にローカル変数へ退避する。スレッドごとの 1 枚の領域から切り出し、スコープの終わりに位置を戻す形(`ref struct` のスコープが開始位置を覚える)なら入れ子にもでき、4 KB を 3 つ取るのが `ArrayPool` から 3 回借りる **55.4 ns → 6.13 ns(0.11 倍)**
- プールから借りるなら、**まとめて 1 回借りて切り分ける**。4 KB を 3 つで 55.4 → 8.30 ns(0.15 倍)→ [測定結果](benchmarks/results/BUF-05-TemporaryBuffer.md)
- stackalloc 側の閾値は 256〜512 要素程度を目安にする(BUF-03 と同様)

---

### 🧺 BUF-06: GC.AllocateUninitializedArray によるゼロ初期化スキップ

**目的:** ヒープ配列の確保時ゼロ初期化をスキップする(ヒープ版 SkipLocalsInit)。全域を自分で書き潰すことが確実な一時バッファ向け。

**効果(実測、net10 / x86-64-v4、`new byte[N]` 比):**

| サイズ | 比率 | 判定 |
|---|---|---|
| 256B / 2048B | 0.98 / 0.94 | 小サイズでは省けるゼロ初期化が小さすぎて差が出ない |
| 4096B | 0.60 | 有効 |
| 64KB | **0.18(約 5 倍)** | 最も有効な帯域 |
| 1MB(LOH 級) | 0.98 | 確保ごとの GC コストが支配し差が消える |

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 直後に全域へ書き込むことが確実な受信バッファ等
var buffer = GC.AllocateUninitializedArray<byte>(length);
stream.ReadExactly(buffer);
```

**ユースケース:** 一度きりの大きめバッファ(4KB〜数百 KB)の確保。繰り返し確保する場合は BUF-01(ArrayPool)を優先する。

**注意:**

- 未初期化領域を読まない保証は呼び出し側の責任(読み出し前に必ず全域を書く)
- `GC.AllocateArray(pinned: true)` による POH 確保は通常確保の約 17.5 倍のコスト(実測)。長寿命 I/O バッファの断片化回避専用とし、起動時に一度だけ使う(不採用一覧 R-13 参照)

---

### 🧺 BUF-07: ObjectPool による参照型インスタンスの再利用

**目的:** 構築コストが高い参照型(パーサー状態、ビルダー、コンテキストオブジェクト)を再利用して確保・GC を減らす。

**効果:**

- `ArrayPool`(BUF-01)がバッファ専用なのに対し、任意の参照型インスタンスを対象にできる
- 効くのは「構築コストが実測で有意」かつ「寿命が明確」なものに限られる。単純な小オブジェクトは GC の方が安いことが多い

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// [ThreadStatic] 1 要素プール: 最小構成でスレッド安全(再入時は通常確保にフォールバック)
[ThreadStatic]
private static StringBuilder? cached;

public static StringBuilder Rent()
{
    var builder = cached;
    if (builder is null)
    {
        return new StringBuilder(DefaultCapacity);
    }

    cached = null;   // 取り出し中は null にして再入に備える
    return builder;
}

public static void Return(StringBuilder builder)
{
    // 肥大化したバッファを保持し続けない
    if (builder.Capacity <= MaxRetainedCapacity)
    {
        builder.Clear();
        cached = builder;
    }
}
```

**ユースケース:** ビルダー・コンテキストの使い回し、汎用プール実装を採用する場合の設計指針。

**注意:**

- **返却漏れ・二重返却・返却後使用**は追跡困難なバグになる。`using` スコープで包む(BUF-04 と同じ考え方)。スコープを構造体にするなら、二重返却は世代番号で防ぐ(BUF-09)
- 保持サイズの上限を設けないと、一度肥大化したインスタンスが常駐する
- 参照型を保持するプールは、返却時に内部参照をクリアしないとオブジェクトの寿命が伸びる

**実測結果(net10 / x86-64-v4、StringBuilder でキー文字列組み立て):** 毎回 `new StringBuilder(256)` 19.97 ns + 648 B に対し、`[ThreadStatic]` 1 要素プールは **13.51 ns + 64 B(0.68 倍、割り当ては結果文字列のみ = 0.10 倍)**。→ [測定結果](benchmarks/results/BUF-07-ObjectPool.md)

---

### 🧺 BUF-08: Memory\<T\> の取り扱い(Span 解決コストと配列橋渡し)

**目的:** `Memory<T>` は「`await` をまたげる `Span<T>`」ではない。`.Span` は裏の実体(配列 / `string` / `MemoryManager<T>`)を解決するプロパティ呼び出しであり、ループ内で触ると効いてくる。

**効果:**

- 要素ごとに `.Span` を解決すると、ループ外へ 1 回ホイストした場合の **3.67 倍**
- チャンク単位でも `memory.Slice(...).Span` はホイスト済み `Span` の `Slice` に対して 1.10〜1.13 倍
- `MemoryMarshal.TryGetArray` で「`byte[]` + offset + count しか受け取らない API」への**無コピー橋渡し**(割り当て 4,120 → 0 B)
- `MemoryManager<T>` はアンマネージド領域を `Memory<T>` として公開する唯一の手段

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ ループ内で毎回 .Span を解決する
for (var offset = 0; offset < length; offset += ChunkSize)
{
    Process(memory.Slice(offset, ChunkSize).Span);
}

// ✅ 1 回だけ解決してからスライスする
var span = memory.Span;
for (var offset = 0; offset < length; offset += ChunkSize)
{
    Process(span.Slice(offset, ChunkSize));
}

// ✅ byte[] + offset + count を要求する旧 API へはコピーせず橋渡しする
if (MemoryMarshal.TryGetArray<byte>(memory, out var segment))
{
    legacy.Write(segment.Array!, segment.Offset, segment.Count);
}
else
{
    var buffer = memory.ToArray();   // 配列裏でない場合はコピーが残る
    legacy.Write(buffer, 0, buffer.Length);
}
```

```csharp
// アンマネージド領域を Memory<T> として公開する
internal sealed unsafe class NativeMemoryManager<T> : MemoryManager<T>
    where T : unmanaged
{
    private readonly int length;

    private T* pointer;

    public NativeMemoryManager(int length)
    {
        this.length = length;
        pointer = (T*)NativeMemory.Alloc((nuint)length, (nuint)sizeof(T));
    }

    public override Span<T> GetSpan() => new(pointer, length);

    public override MemoryHandle Pin(int elementIndex = 0) => new(pointer + elementIndex);

    public override void Unpin()
    {
        // アンマネージド領域は動かないので解除するものがない
    }

    protected override void Dispose(bool disposing)
    {
        if (pointer is not null)
        {
            NativeMemory.Free(pointer);
            pointer = null;
        }
    }
}
```

**ユースケース:** 非同期 I/O のバッファ処理、`byte[]` 前提の既存 API との接続、mmap やネイティブ相互運用領域の公開。

**実測結果(net10 / x86-64-v4、4,096 バイト):**

| 方式 | 解決回数 | 時間 | 比率 | コードサイズ | 割り当て |
|---|---:|---:|---|---:|---:|
| `.Span` ホイスト + チャンク Slice(基準) | 1 | 843.5 ns | 1.00 | 248 B | 0 B |
| `memory.Slice(...).Span` をチャンクごと | 256 | 887.1 ns | 1.05 | 268 B | 0 B |
| `.Span` ホイスト + 要素アクセス | 1 | 842.3 ns | 1.00 | 201 B | 0 B |
| **`memory.Span[i]` を要素ごと** | 4,096 | **2,626.7 ns** | **3.11** | 178 B | 0 B |
| MemoryManager 裏・ホイスト | 1 | 802.8 ns | 0.95 | 297 B | 0 B |
| MemoryManager 裏・チャンクごと解決 | 256 | 892.2 ns | 1.06 | **518 B** | 0 B |
| `ToArray()` + 旧 API(基準) | — | 1,095.8 ns | 1.00 | 934 B | **4,120 B** |
| **`TryGetArray` + 旧 API** | — | **922.8 ns** | **0.84** | **414 B** | **0 B** |

**罰則は `.Span` の解決 1 回ごとに乗り、その裏にある仕事量に比例してコアが隠す。** 同じ 4,096 バイトでも、要素ごとに解決すれば 3.11 倍、16 バイトチャンクごとなら 1.05 倍 — `await` を跨ぐ都合で `Memory<T>` を保持せざるを得ないときは、**バイト数ではなく「1 解決が養う仕事量」でチャンクを決める**。**MemoryManager 裏はスループットの罰則ではない**(ホイスト後 0.95 倍、x86-64-v3 でも 0.97 倍)。コストは解決コードの 518 対 297 B に限られ、解決をホイストしない場合にだけ効く。→ [測定結果](benchmarks/results/BUF-08-MemoryAccess.md)

**注意:**

- 同期スコープで完結するなら、そもそも `Span<T>` を受け取る API にする(BUF-05)。`Memory<T>` が必要なのは非同期境界をまたぐときだけ(BUF-04)
- `TryGetArray` は `MemoryManager` 裏・`string` 裏では false を返す。**コピー退避の経路を必ず用意する**
- `MemoryManager<T>` は `IDisposable` を明示実装しているため、`manager.Dispose()` は protected な `Dispose(bool)` に解決されてコンパイルエラーになる。`((IDisposable)manager).Dispose()` と書く
- ネイティブ確保は GC 対象外なので R-13(POH バッファ)の確保コストの議論は当てはまらないが、解放責任は自分で持つことになる

### 🧺 BUF-09: 世代番号による掃除と二重返却の検査

**目的:** 使い回す印の表の「全部消す」と、構造体の貸し出しの「もう返したか」を、整数 1 つ(世代番号)の比較にする。

**効果(実測、net11 / x86-64-v4):**

印の表に 16 か所の印を付けて数える(探索の訪問済み印など):

| 表の大きさ | 全部消す(`Array.Clear`) | 触った所だけ消す | **世代番号** | `HashSet<int>` |
|---:|---:|---:|---:|---:|
| 256 | 8.00 ns | 9.46(1.18 倍) | **6.22(0.78)** | 33.7(4.22 倍) |
| 16,384 | 61.7 | 9.82(0.16) | **5.67(0.09)** | 33.1(0.54) |

貸し出しを `using` で返す(STK-11):

| 形 | net11 | NativeAOT |
|---|---:|---:|
| クラス | 6.40 ns・32 B | 9.26 ns・32 B |
| 素の構造体(コピーから 2 度返せる) | 2.70 ns・0 B | 5.31 ns |
| **世代番号を確かめる構造体** | **2.92 ns・0 B** | **5.54 ns** |
| 同じく `Interlocked.CompareExchange` で | 6.31 ns | 8.92 ns |

- 印の表は大きさによらず世代番号が最も速い。小さい表では触った所だけ消す形が全部消すより遅い
- 世代番号の確認は素の構造体に +0.06〜0.23 ns(JIT で測った 7 回のうち 3 回は信頼区間が重なる)。`Interlocked` にすると +3.4〜3.6 ns になるので、**別のスレッドが返すことがあるときだけ**にする

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 印は「今回の番号と同じか」で見る。消す代わりに番号を進める
if (generation == int.MaxValue)
{
    Array.Clear(marks);
    generation = 0;
}

var current = ++generation;
foreach (var index in touched)
{
    if (marks[index] != current)
    {
        marks[index] = current;
    }
}

// ✅ 貸し出しは借りたときの番号を持ち、返すときに一致したら番号を進めて返す
internal readonly struct Lease(Pool pool, Item item) : IDisposable
{
    private readonly int generation = item.Generation;

    public void Dispose()
    {
        if (item.TryAdvance(generation))
        {
            pool.Return(item);
        }
    }
}
```

**ユースケース:** グラフ探索の訪問済み印、重複除去の作業表、プールの貸し出しの二重返却の防止。

**注意:** 番号が一周したら全部消す(上の `int.MaxValue` の分岐)。印の表を複数のスレッドで共有しない。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/VisitedMarkBenchmark.cs) / [ベンチマーク(貸し出し)](benchmarks/PerformancePatterns.Benchmarks/Lab/PooledLeaseBenchmark.cs) / [測定結果](benchmarks/results/BUF-09-Generation.md)

---

## ⚙️ JIT: JIT 最適化支援

### ⚙️ JIT-01: AggressiveInlining / AggressiveOptimization

**目的:** JIT にメソッドのインライン展開または最適化を強制指示する。

**効果:**

- `AggressiveInlining`: 関数呼び出しコストをゼロにする。ホットパスのラッパー関数に最適
- `AggressiveOptimization`: Tiered Compilation を回避して最初から最適化コンパイルする

**AOT:** ✅ 問題なし。しかも**属性が本当に効くのはこちら。** NativeAOT の実測では既定ポリシーがこのインライン化を拒否し(`DefaultPolicy` と `NoInline` が 1,392 対 1,395 ns で一致)、`AggressiveInlining` は **0.69 倍**の価値を持つ。JIT のインライン化済み既定すら上回る。JIT では付けても無コスト、AOT では決定的。なお `AggressiveOptimization` は別物で、AOT には階層型コンパイルがないため実質無意味(無害)。→ [測定結果](benchmarks/results/JIT-01-Inlining.md)

**実装例:**

```csharp
[MethodImpl(MethodImplOptions.AggressiveInlining)]
public static bool TryGetValue<TKey>(...)
{
    // 呼び出し元に展開されコール命令が消える
}
```

**ユースケース:** `TryGetValue`、`Read`、`Write` などの 1〜数命令のヘルパーメソッド。

**注意:**

- `AggressiveInlining` の付けすぎはコードサイズ肥大により命令キャッシュ効率を悪化させうる。小さなホットメソッドに限定する
- `AggressiveOptimization` は .NET 8+ では Dynamic PGO(実行時プロファイルに基づく最適化)を無効化するため、かえって遅くなるケースがある。必ずベンチマークで確認してから使用する

**`AggressiveOptimization` を外してよいかは対象メソッドの形状で決まる(実運用 6 リポジトリでの適用実測):** カタログの「JIT では原則使わない」は PGO に依存する形での話であり、**一律に外すと劣化する**。既存コードから外した結果は次のように二分された。

| 対象メソッドの形状 | 外した結果 | 例 |
|---|:---:|---|
| ホットパスに**デリゲート / 仮想ディスパッチ**があり PGO が投機的脱仮想化できる | **0.84〜0.96 倍(改善)** | 抽象基底経由の行マッパー、`Func<T, TResult>` アクセサのループ、Span 読み書き |
| **直線コード**(lock + 境界チェック + return 等) | +2.3〜3.3%(劣化) | DI コンテナのスロット取得 |
| **小さなインライン展開されるヘルパー** | +11.4%(劣化) | プール付きリストの `Add` |
| **大きな単発メソッド**(データを一巡する処理) | **+16.5〜30.9%(劣化)** | 帳票の行処理・アドレス解析 |

**外す判断:** ホットパスに投機できるディスパッチがあるかどうかを見る。無ければ `AggressiveOptimization` は tier-0 を飛ばして即座に最適化コードを得る役目を果たしており、外すと昇格までのコストがそのまま出る。大きなメソッドほど代償が大きい(最大 1.31 倍)。

**実測結果(net10 / x86-64-v4、ループ持ちヘルパー × 1024 呼び出し):** NoInlining 1.180 μs に対し既定 0.943 μs / Aggressive 0.959 μs。**インライン化自体の価値は実差**(NoInline は既定と信頼区間非重複で +25%)だが、**既定と Aggressive の呼び出し側コードは 100 B で完全一致** — net10 の既定ポリシー(PGO)はループ持ちヘルパーも既にインライン化しており、**属性はヒューリスティクスが見送る形への保険**と位置づける。→ [測定結果](benchmarks/results/JIT-01-Inlining.md)

---

### ⚙️ JIT-02: IEquatable\<T\> 制約による分岐除去

**目的:** ジェネリック型引数に `IEquatable<T>` 制約を加え、JIT に専用の比較コードを生成させる。

**効果:**

- `EqualityComparer<T>.Default` の仮想ディスパッチが除去される
- プリミティブ型では直接の `==` 命令に展開される
- `IndexOf` 等のスパン検索は型に特化した SIMD 実装が選択される
- struct を制約付きジェネリック(`where TComparer : IComparer<T>` 等)で受けると constrained call になり、ボックス化なしで型別特殊化コードが生成される。interface 型の引数(`IComparer<T> comparer`)で受けると struct 実装は毎回ボックス化される — 「比較子・ストラテジは struct + ジェネリック制約で受ける」が定石

**AOT:** ✅ 問題なし。値型のジェネリックは AOT コンパイル時に型ごとに完全特殊化されるため、JIT と同等の最適化が効く

**実装例:**

```csharp
public ref struct SpanTokenizer<T> where T : IEquatable<T>
{
    public bool MoveNext()
    {
        // T.IndexOf → JIT が型に特化した SIMD 実装を選択
        var index = span[newStart..].IndexOf(separator);
        // ...
    }
}
```

**ユースケース:** コレクション、サーチ、スプリッタなどの汎用アルゴリズム実装。

**net11 での再検証(net11 / net10、x86-64-v4):** sealed なクラスのキーでは、`IEquatable<T>` 制約付きの `x.Equals(y)` と `EqualityComparer<T>.Default.Equals(x, y)` は **net10 の時点で既に同じ**(0.81 vs 0.80 ns、コード 30 vs 28 B)。毎回作るインスタンスは net10 では両方とも 24 B、net11 では両方とも 0 B になる。Native AOT でも同じで(1.81 vs 1.81 ns。毎回作るインスタンスは AOT では両方とも 24 B のまま)、**sealed なクラスのキーでは JIT・AOT とも制約の利点はない**。一方、struct 比較子を渡す `Span.Sort` は net10 では箱とインターフェース呼び出しになっていた(4,014 ns・88 B)のが、net11 で **603 ns・0 B** になり、ジェネリック制約で渡す指針がここで初めて効く(R-06)。→ [測定結果](benchmarks/results/NET11-Revalidation.md#b3-comparerdevirtbenchmark)

**実測結果(TYP-02 の測定より):** 16 バイト構造体キーの辞書ルックアップで、`IEquatable<T>` 実装 struct の既定比較子は **3.7 ns / 割り当てゼロ**(未実装 struct は 15.8 ns + 96 B/回のボックス化 = 4.3 倍)。制約による脱仮想化・ボックス化回避の効果そのもの → [TYP-02-BitwiseComparer.md](benchmarks/results/TYP-02-BitwiseComparer.md)

---

### ⚙️ JIT-03: typeof(T) 分岐によるジェネリック特殊化

**目的:** ジェネリックメソッド内に `if (typeof(T) == typeof(int))` の分岐を書き、JIT の定数畳み込みで型ごとの特殊化コードを生成させる。

**効果:**

- `typeof(T)` 比較は JIT がコンパイル時定数として評価し、成立しない分岐をコードごと削除する。分岐を 10 個並べてもコストはほぼ増えない(`T = int` で 1,024 回 1.22 vs 1.21 μs)。**ただし値型の `T` だけ。** 参照型の `T` は共有コードで動くので `typeof(T)` の比較が実行時に残り、10 本で 1.56 倍になる(JIT-06 と同じ理由)
- `Convert.ChangeType` などのボックス化経由の変換(実測例: 3.39ns + 24B)を完全に回避できる

**AOT:** ✅ 問題なし(値型は AOT でも完全特殊化されるため同様に畳み込まれる。参照型の `T` は AOT でも畳まれず、10 本で 1.96 倍)

**実装例:**

```csharp
public static T Convert<T>(int value)
{
    if (typeof(T) == typeof(int))
    {
        return Unsafe.As<int, T>(ref value);
    }
    if (typeof(T) == typeof(long))
    {
        var l = (long)value;
        return Unsafe.As<long, T>(ref l);
    }
    // ...
    throw new NotSupportedException();
}
```

**ユースケース:** 型変換層、シリアライザ・フォーマッタのプリミティブ特殊化。

**実測結果(net10 / x86-64-v4、int[1024] の合計):** typeof(T) 分岐つきジェネリック 212.4 ns vs 手書き int 版 213.7 ns — **分岐コストはゼロ**(コードサイズ 35 vs 32 B でほぼ同一。JIT がインスタンス化ごとに `typeof(T) == typeof(int)` を定数へ畳み込み、分岐を除去する)。フォールバック経路の正しさは Verify で確認。参照型の `T`(sealed のクラス)をインライン化しないジェネリックメソッドに渡すと、分岐 1 本の 1.29 μs に対し 10 本は 1.90 μs(1,024 回、net10 も同じ)。→ [測定結果](benchmarks/results/JIT-03-TypeofBranch.md)

**関連する知見:** `typeof(X)` を `static readonly Type` フィールドにキャッシュする最適化は無意味(JIT が `typeof` 自体を定数化するため、実測で速度・コードサイズとも完全に同値)。可読性を優先してよい。

**再解釈の書き方:** 上の実装例は `Unsafe.As<int, T>(ref value)` を使っているが、**同サイズの値型どうしなら `Unsafe.BitCast<int, T>(value)` を既定にする。** 生成コードは完全に一致する(ジェネリック形で 21 B、`T = int` では再解釈自体が消える)一方、`BitCast` はサイズ不一致をコンパイル時/実行時に拒否する。`Unsafe.As<TFrom, TTo>` は**サイズが異なる再解釈**(先頭の一部だけを見る、より大きな型として読む)に用途を限定する。→ [測定結果](benchmarks/results/LAB-BitCast.md)

---

### ⚙️ JIT-04: コールドパス分離(Throw ヘルパー / Grow の NoInlining)

**目的:** 例外スロー・バッファ拡張など稀にしか通らないコードを別メソッドへ分離し、ホットパスのコードサイズを小さくしてインライン化を促進する。

**効果:**

- ホットメソッドが小さくなり、JIT のインライン化判断が通りやすくなる
- `throw` を含むメソッドも JIT ではインライン化される(`hasValue ? value : throw new X()` の getter、net10・net11)。ヘルパーに出す得は、**例外の組み立てを呼び出し側へ複製しないこと**(呼び出し側のループが 104 B → 63〜69 B)と、**Native AOT でインライン化されること**(AOT は `throw` を直に書いた getter をインライン化せず、ヘルパーに出した形はインライン化する)。時間は JIT では 3 形とも同じ(229〜231 ns)。AOT では `if (!hasValue) { Throw(); } return value;` が 1.09 倍、`? : Throw()` は分岐の配置で 1.86 倍になったので、ヘルパーは `if` で守る形で呼ぶ
- **ただしこの論拠は `[MethodImpl(AggressiveInlining)]` 付きのメソッドには当たらない。** 強制インラインなのでインライン化の可否は問題にならず、効くのは別の理由 —**例外構築のコードが呼び出し先ごとに複製されなくなる**こと。`[AggressiveInlining]` + 引数検証ラッパーという形でも、分離すれば呼び出し先が **125 B → 81 B(−35%)**、時間も 1.219 → 1.160 ns(0.95 倍、信頼区間非重複)になる。**論拠が当たらないからといって適用対象から外さない**
- BCL の ThrowHelper / `ArgumentNullException.ThrowIfNull` と同じ設計
- **めったに通らない `stackalloc` も対象。** `stackalloc` を含むメソッドは、通らない呼び出しでもスタックの確保と検査の前置きを払う。1 桁なら直接書き、それ以外だけ `stackalloc` する整形で、`stackalloc` 側を別のメソッドに出すと **2.11 ns → 0.52 ns か 0.80 ns(0.25 倍か 0.38 倍。起動ごとにどちらかに決まる)**、コードは 1,691 → 163 B。NativeAOT でも 2.21 → 0.55 ns(0.25 倍)→ [測定結果](benchmarks/results/JIT-04-ColdPathSplit.md)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
public void Append(char c)
{
    if ((uint)length < (uint)buffer.Length)
    {
        buffer[length++] = c;   // ホットパス: 小さく保つ
        return;
    }

    GrowAndAppend(c);           // コールドパス: 分離して非インライン化
}

[MethodImpl(MethodImplOptions.NoInlining)]
private void GrowAndAppend(char c)
{
    Grow();
    Append(c);
}

[DoesNotReturn]
private static void ThrowInvalidState() => throw new InvalidOperationException(...);
```

**ユースケース:** builder/writer の Grow 処理、引数検証、稀なエラーパス全般。

**リポジトリ内実装:** [BufferWriterSlim.cs](src/PerformancePatterns/Buf/BufferWriterSlim.cs) / [ValueStringBuilder.cs](src/PerformancePatterns/Txt/ValueStringBuilder.cs)(いずれも Grow を NoInlining 分離)

**実測結果(net10 / x86-64-v4、単離マイクロ):** 成長処理込みの太い Write(569 B、非インライン)635.1 ns に対し、分離 + AggressiveInlining の Write(ホット側 103 B)は **631.1 ns(0.99 倍)** — 時間は同等でホットメソッドは 5.5 分の 1。Write 1 回あたりの呼び出しコストは小さく、単離計測では分離が時間に出ない。**本パターンの価値は「呼び出し元へのインライン化を可能にし、その先の最適化を解放する」ことにあり、常に速くなる魔法ではない** — 適用は計測とセットで。→ [測定結果](benchmarks/results/JIT-04-ColdPathSplit.md)

---

### ⚙️ JIT-05: IsReferenceOrContainsReferences による処理スキップ

**目的:** 参照を含まない型 `T` に対して、GC 参照解放のための後始末(配列クリア等)を分岐でスキップする。

**効果(実測、net10 / x86-64-v4):**

- `RuntimeHelpers.IsReferenceOrContainsReferences<T>()` は JIT が型ごとに定数畳み込みし、成立しない側の分岐をコードごと削除する
- `int[1024]` のクリア: 無条件 19.0ns → 条件分岐 **0.008ns**(仕事ごと消滅。コードサイズ 510B → 28B)
- 参照型(`string[]`、クリアが必要な側)ではチェックのオーバーヘッドは実測ゼロ(101.5ns vs 102.4ns、コードサイズ同一)

**AOT:** ✅ 問題なし(値型は AOT でも完全特殊化され定数化される)

**実装例:**

```csharp
public void Return(T[] array)
{
    // 参照を含まない型では GC のためのクリアは不要(BCL の ArrayPool/List と同じ判断)
    if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
    {
        Array.Clear(array);
    }

    pool.Push(array);
}
```

**ユースケース:** プール返却時のクリア、コレクションの Clear/Remove、シリアライザのバッファ後始末、コピー/比較方式の型別切替。

**注意:** スキップしてよいのは「GC に参照を解放させる」目的のクリアだけ。機密データ消去などセキュリティ目的のクリアは型にかかわらず必ず実行する。

---

### ⚙️ JIT-06: static abstract メンバー呼び出しと型引数の実体

**目的:** `static abstract` インターフェースメンバーを `T.Method()` で呼ぶとき、コストは「メンバーが static であること」ではなく**型引数 `T` の実体**(値型か参照型か、呼び出し元で型が確定しているか)で決まる。参照型 `T` の呼び出しを共有ジェネリックコードに残さない。

**効果(net10 / x86-64-v4、1 呼び出しあたり):**

| 形 | 時間 | コードサイズ | 中身 |
|---|---:|---:|---|
| 直接呼び出し `OpA.Compute(i)`(基準) | 0.386 ns | 19 B | インライン化 |
| 値型 T(`Saim<AddOp>`、NoInlining 経由) | 1.182 ns(3.07 倍) | 43 B | 専用コード。差は NoInlining の呼び出し分だけ |
| **参照型 T、呼び出し元に展開**(`AggressiveInlining` + 正確な型引数) | **0.385 ns(1.00 倍)** | **19 B** | 基準と同一コード |
| **参照型 T、共有コード(`__Canon`)が実行** | **1.829 ns(4.75 倍)** | 354 B | 辞書スロット読み + `call rax`(間接)。初回のみ `GenericsHelpers.Method` |
| 同上、2 つのインスタンス化を交互 | 2.254 ns(5.85 倍) | 382 B | 間接呼び出し先が交互に変わる分 1.23 倍(x86-64-v3 では差なし) |
| インスタンス interface 呼び出し(単相) | 1.165 ns(3.02 倍) | 90 B | PGO の GDV で devirt + インライン(`cmp [rcx],MT_OpA`) |
| 同(多相 2 種) | 1.726 ns(4.48 倍) | 109 B | ガード 1 本 + 外れた側は interface 呼び出しへフォールバック |

- 値型 `T` と、呼び出し元にインライン展開されて型が確定する参照型 `T` は、直接呼び出しと**同一のコード**になる
- 共有コードに残った参照型 `T` の呼び出しは**辞書経由の間接呼び出し**になり、受け手オブジェクトが存在しないため PGO の GDV でも救えない。.NET 10 では単相の interface 呼び出し(GDV でインライン化される)の 1.6 倍(x86-64-v3 では 3.3 倍)、多相の interface 呼び出しよりも遅い(1.06 倍、信頼区間非重複)。Coanet が .NET 7 で報告した「単相 VSD よりわずかに遅く、多相 VSD より速い」とは順位が入れ替わっている — 動的 PGO の有無による

**AOT:** ✅ NativeAOT でも順位は変わらない(AOT 実行内の直接呼び出し 0.386 ns 比): 共有コードの参照型 T は **5.27 倍(2.04 ns)**、interface 呼び出しは単相 2.67 倍(1.03 ns)・多相 2.89 倍(1.12 ns)。動的 PGO が無くても interface ディスパッチは多相でも単相とほぼ同じ速さで、共有 SAIM は単相の 2.0 倍・多相の 1.8 倍遅い — .NET 7 時代の順位(共有 SAIM ≒ 単相 VSD)へは戻らない。値型 T(1.01 ns)と展開された参照型 T(0.386 ns)は AOT でも直接呼び出しと同じ。

**実装例:**

```csharp
public interface IValueConverter<TDb, TClr>
{
    static abstract TDb ToDb(TClr value);
}

// ✅ 呼び出し元に展開されれば TConverter は確定し、TConverter.ToDb は直接呼び出しになる(Smart.Data.Accessor の形)
[MethodImpl(MethodImplOptions.AggressiveInlining)]
public static object? Convert<TConverter, TDb, TClr>(TClr value)
    where TConverter : IValueConverter<TDb, TClr>
    => TConverter.ToDb(value);

// ❌ 展開されない(本体が大きい / 呼び出し元も参照型 T のジェネリック)と、毎回 辞書スロット読み + 間接呼び出し
```

**ユースケース:** ジェネリック演算(`INumber<T>` 系)は値型 `T` が主で問題にならない。対象は **`T` が class になる SAIM** — プロバイダ型(`IAccessorProvider<T>` の `T.Accessor`)、コンバータ(`TConverter.ToDb`)、ファクトリ(`T.Create()`)。

**注意:**

- `AggressiveInlining` は「展開されれば」の話。ジェネリックメソッドが大きい、呼び出し元がさらにジェネリック(`__Canon` のまま)、Tier-0 で走っている期間、のいずれでも共有経路に落ちる。逆アセンブルに `GenericsHelpers.Method` / `call rax` が残っていないかを `DisassemblyDiagnoser` で確認する
- 共有経路を避けられない設計なら、実装オブジェクトをキャッシュして**インスタンス interface 呼び出し**にする方が .NET 10 の JIT では速い(単相なら GDV が効く)。SAIM を選ぶ理由が「速いから」ではなく「API として自然だから」なら、この表を踏まえて選ぶ

**実測結果(net10 / x86-64-v4):** 上表のとおり。x86-64-v3(B550H)でも順位は同じで、共有コードの差はより大きい(8.44 倍)。→ [測定結果](benchmarks/results/JIT-06-StaticAbstractCall.md)

---

## 🚦 DSP: 呼び出し抽象化・ディスパッチ

### 🚦 DSP-01: sealed による devirtualization

**目的:** 実装クラスを `sealed` にして、JIT が仮想呼び出し・インターフェース呼び出しを直接呼び出し+インライン化へ置き換え(devirtualization)できるようにする。

**効果:**

- sealed 型の変数経由の呼び出しは実行時型が確定するため、JIT が直接呼び出しに落とせる
- 効果はコンテキスト依存(既にインライン化やガード付き devirtualization が効いている場合は差が出ないことも実測されている)が、コストはゼロ

**AOT:** ✅ 問題なし。ただし**「AOT では価値が大きい」という理屈は実測で否定された。** インターフェース型の呼び出し箇所を sealed にする効果はどちらの実行形態でも無価値(JIT 0.99 倍 / AOT 1.00 倍)で、具象型で持つ効果はここでは*縮小*する(0.92 → 0.96 倍)。AOT で大きくなるのはインターフェースディスパッチそのもののコストの方で、[DSP-02](#-dsp-02-呼び出し抽象化の選択指針) では 1.06 → 1.30 倍。したがってホットパスでは単に sealed にするのではなく**具象型**で持つこと。このコストの大きさについて 2 つのベンチマークが食い違う理由は [測定結果](benchmarks/results/DSP-01-SealedDevirt.md) を参照

**実装例:**

```csharp
public sealed class BinaryFormatter : IFormatter { ... }
```

**net11 での変化(net11 / net10、x86-64-v4):** インターフェース上のジェネリック仮想メソッド(`T Echo<T>(T)`)が devirt とインライン化の対象になり、**3.34 ns・コード 272 B → 0.80 ns・4 B**(メソッド内で作ったインスタンスは 24 B → 0 B)と非ジェネリックの呼び出しに並んだ。「ジェネリック仮想メソッドをホットパスで避ける」慣習は net11 の JIT では要らない。また、参照型配列への格納の共変性チェックは、**要素型が sealed の配列とメソッド内で作った配列では両世代とも出ず**、`object[]` と sealed でない要素型の配列では net11 でも残る(ヘルパー自体は 0.72〜0.80 倍に速くなった)。→ [測定結果](benchmarks/results/NET11-Revalidation.md#c1-genericvirtualdevirtbenchmark)

**実測結果(net10 / x86-64-v4、単一実装のインターフェース経由呼び出し × 1024):**

| 保持形 | 時間 | 比率 |
|---|---:|---|
| インターフェース参照(非 sealed 実装) | 220.7 ns | 1.00 |
| インターフェース参照(sealed 実装) | 221.9 ns | 1.01(➖誤差、コードサイズ 84 B で同一) |
| **具象 sealed 型の参照** | 215.2 ns | **0.98**(27 B、直接呼び出し + インライン化) |

**net10 ではインターフェース参照越しの呼び出しは sealed でも速くならなかった**(生成コードサイズ一致)。逆アセンブルで機構が判明: インターフェース経路では **PGO のガード付き脱仮想化が既に本体をインライン化しており**、反復ごとにメソッドテーブル比較(`cmp [rcx], MT`)+ インライン化済み加算を実行する。このガードは完全に分岐予測が当たるため、具象 sealed 型保持で消えるのは**ガードそのもののみ = 約 2%**(フィールド再読込はループ外の null チェック 1 回に置き換わる)。具象型保持の実利は**コードサイズ(27 B vs 84 B、6 命令のタイトループ)とインライン化の余地**。AOT / 動的 PGO なし環境ではガード付き脱仮想化が存在せず、インターフェース経路は反復ごとに本物の仮想スタブ呼び出しを払うため、具象/sealed 保持の価値が大きく増す。sealed 自体はコストゼロなので既定にする方針は不変。→ [測定結果](benchmarks/results/DSP-01-SealedDevirt.md)

**設計指針:** 継承を設計意図として明示的に許すクラス以外、ライブラリの実装クラスはすべて sealed を既定とする(BCL も同方針)。

---

### 🚦 DSP-02: 呼び出し抽象化の選択指針

**目的:** コールバック・ファクトリ・ストラテジの保持形態(デリゲート / インターフェース / 関数ポインタ)を、実測に基づいて選択する。

**知見(実測例):**

- 最近のランタイム(.NET 9/10)では、インターフェース / abstract 経由の呼び出しはデリゲート呼び出しと同等〜高速(100 万回で 197μs vs 227μs)。「デリゲートの方が軽い」という古い常識は成立しない
- static メソッドを直接バインドしたデリゲートは最も遅い形態になりうる(this 引数を詰め替える thunk を経由するため)。デリゲートに乗せるなら、コンパイラがキャッシュするラムダ(`static (x) => Foo(x)` 形式)の方が速いことがある
- メソッド内の小さな処理はラムダではなく static ローカル関数にする(実測例: コードサイズ 185B vs 6B、ローカル関数は完全インライン化されデリゲート生成も呼び出しも消える)
- 関数ポインタ `delegate*<T>` はコードサイズこそ小さいが、**net10 では最も遅い保持形態になりうる**(下記実測)。適用はベンチマーク前提

**実測結果(net10 / x86-64-v4、加算 × 1024):**

| 保持形態 | 時間 | 比率 | コードサイズ |
|---|---:|---|---:|
| **具象 sealed 型で保持** | **215.8 ns** | **1.00** | 27 B |
| abstract 基底経由 | 223.6 ns | 1.04 | 81 B |
| インターフェース経由 | 224.3 ns | 1.04 | 84 B |
| デリゲート(static ラムダ) | 254.6 ns | 1.18 | 85 B |
| **関数ポインタ `delegate*`** | **1,250.7 ns** | **5.80(❌ 最遅)** | 42 B |

**関数ポインタが最遅になる理由:** `calli` は JIT がインライン化できず、Dynamic PGO の投機的最適化(推測付き脱仮想化)も効かない。一方デリゲートの `Invoke` は PGO がターゲットを推測してインライン化できるため、**「生ポインタだから速い」は net10 では成立しない**。関数ポインタの用途は相互運用境界・AOT・投機が効かない多相ターゲットであり、速度目的の一般手段ではない。

分岐予測の効いた単相仮想呼び出しはほぼ無料(約 4%)で、デリゲート ≒ abstract ≒ インターフェース — 「デリゲートはインターフェースより重い」という古い常識は成立しない。→ [測定結果](benchmarks/results/DSP-02-CallAbstraction.md)

**AOT:** ✅ 対応済み。ただし**この表の順位は JIT 限定であり、AOT では反転する。** NativeAOT の実測では、デリゲートが 5.62 倍で崖になり、関数ポインタは 4.82 倍に留まる — デリゲートがガード付き脱仮想化を失って絶対値で 4.7 倍悪化する一方、関数ポインタはほぼ動かない。インターフェース/抽象ディスパッチも概ね倍増する(1.06 → 1.30 倍)。両実行形態で唯一変わらないのは「具象 sealed 型で保持する」行。→ [測定結果](benchmarks/results/DSP-02-CallAbstraction.md)

**ユースケース:** DI コンテナのファクトリ表、シリアライザのフォーマッタ解決、パイプラインのステージ保持。

---

### 🚦 DSP-03: ハンドラ列の不変配列化(マルチキャストデリゲート回避)

**目的:** 購読者が複数になりうるイベント/コールバックを、マルチキャストデリゲート(`+=`)ではなく不変配列 + `Volatile.Read` で保持・実行する。

**効果:**

- マルチキャストデリゲートは購読者数にほぼ比例して劣化する。損益分岐は購読 2 個で、購読 4 個では不変配列の foreach が 2.75 倍高速(下記実測)
- 発火側はロック不要(copy-on-write で購読変更時のみ配列を差し替える)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
private readonly object sync = new();
private Action<T>[] handlers = [];

public void Subscribe(Action<T> handler)
{
    lock (sync)
    {
        var current = handlers;
        var next = new Action<T>[current.Length + 1];
        current.CopyTo(next, 0);
        next[^1] = handler;
        Volatile.Write(ref handlers, next);
    }
}

public void Publish(T value)
{
    foreach (var handler in Volatile.Read(ref handlers))
    {
        handler(value);
    }
}
```

**ユースケース:** メッセージバス、オブザーバ、変更通知など購読者が複数のイベント機構。

**リポジトリ内実装:** [HandlerList.cs](src/PerformancePatterns/Dsp/HandlerList.cs) / [テスト](tests/PerformancePatterns.Tests/Dsp/HandlerListTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Dsp/HandlerListBenchmark.cs) / [測定結果](benchmarks/results/DSP-03-HandlerList.md)

**実測結果(net10 / x86-64-v4、購読者数別):**

| 購読者数 | マルチキャスト | 不変配列 | 比率 |
|---:|---:|---:|---|
| 1 | 0.12 ns | 0.68 ns | 5.72(❌ 配列が遅い) |
| 2 | 3.49 ns | 1.11 ns | **0.32** |
| 4 | 6.05 ns | 1.85 ns | 0.31 |
| 8 | 11.00 ns | 3.47 ns | 0.32 |

マルチキャストは購読者数にほぼ比例して悪化する一方、配列は緩やかに増えるだけ。**損益分岐は購読者 2 個**。

**注意:** 購読 1 個が支配的な用途では単一デリゲートのままが最速(単一デリゲートはループなしの直接 Invoke になる)。購読解除の頻度が高い場合は配列再構築コストも考慮する。

---

### 🚦 DSP-04: static ラムダの徹底(TState 引き回し)

**目的:** **ラムダ・ローカル関数は `static` を既定にする。** `static` 修飾でコンパイラにキャプチャを禁止させ、状態が必要な場合はキャプチャではなく `TState` 引数で明示的に渡す。

**効果:**

- 外部変数をキャプチャするラムダは表示クラス + デリゲートを確保しうる(ループ内・ホットパスでは呼び出しごと)。`static` なら混入がコンパイルエラーで防がれる。捕捉しないラムダのデリゲートはコンパイラがキャッシュして割り当てゼロになる(キャッシュは捕捉しないことによるもので、`static` を付けなくても 0 B。`static` は捕捉を禁じてそれを保証する)
- 「外部状態に依存しない」ことがシグネチャで明示され、レビュー・生成コードの検証も容易になる
- BCL 自体が state 付き API を用意している(`ConcurrentDictionary.GetOrAdd(key, factory, state)`、`string.Create(length, state, action)`、`CancellationToken.Register(callback, state)`、`Task.ContinueWith(action, state)`)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ キャプチャするラムダ: クロージャを確保、意図しない依存も混入しうる
var found = list.Find(x => x.Id == targetId);

// ✅ まず static を付ける。状態が必要なら TState で渡す
var found = list.Find(targetId, static (x, id) => x.Id == id);

// 複数値はタプルを state に載せる
var item = cache.GetOrAdd(key, static (k, s) => s.factory.Create(k, s.options), (factory, options));

// ✅ API 側: コールバックを受ける公開 API には TState オーバーロードを併設する
public T? Find<TState>(TState state, Func<T, TState, bool> predicate) { ... }
```

**ユースケース:** LINQ 風ユーティリティ、コレクション検索、辞書の GetOrAdd、継続・コールバック登録、Result/Option 型の Map/Bind。

**実測結果(net10 / x86-64-v4、反復ごとに変わるローカルを条件に使う検索):** キャプチャするラムダ 7.09 ns + **88 B/回**(クロージャ + デリゲート)に対し、static ラムダ + TState は **2.96 ns / 0 B(0.42 倍)**(コンパイラがデリゲートをキャッシュ)。→ [測定結果](benchmarks/results/DSP-04-StaticLambda.md)

**設計指針:** 手順として「①ラムダにはまず `static` を付ける → ②コンパイルエラーになったらその状態が本当に必要か見直す → ③必要なら `TState` で渡す」を規約化する。STK-04(static ローカルメソッド iterator)と同じ原則の適用範囲拡大であり、コールバックを受ける公開 API 側は TState 版を常に用意して呼び出し側がこの規約を守れるようにする。

**.NET 10 のエスケープ解析で消えるのは、ループの前で作って同じメソッドで呼ぶデリゲートだけ:** ループの中で作るデリゲートと、表示クラスにキャッシュされるデリゲートは消えない(x86-64-v4 / x86-64-v3 の 2 機で確保量が一致)。ループ内変数をキャプチャするラムダは反復ごとに **88 B(表示クラス 24 B + デリゲート 64 B)** をそのまま確保する(64 反復で 5,632 B。生成コードにも反復ごとに `CORINFO_HELP_NEWSFAST` が 2 回残る)。メソッド内変数のキャプチャは Roslyn が表示クラスにデリゲートをキャッシュするため 96 B/呼び出しで頭打ち。ループの前で 1 回作り、同じメソッドの中で呼ぶだけなら**デリゲートは消え、本体がループへインライン化される**(表示クラスの 24 B は残る)。インライン化しない呼び先に渡すと消えない。**状態を渡して 0 B になるのは static + TState だけ**。net11 ではデリゲートが 8 B 小さい(反復ごとに 80 B、頭打ち 88 B)。

| 形 | 確保 / 呼び出し | 備考 |
|---|---:|---|
| ループ内変数をキャプチャ | **5,632 B**(64 反復 × 88 B) | .NET 10 の消去は再現せず(2 機とも) |
| メソッド内変数をキャプチャ | 96 B | Roslyn が表示クラスへデリゲートをキャッシュ |
| ループの前で 1 回作り、同じメソッドで呼ぶ | 24 B | デリゲートは消え、本体がループへインライン化(表示クラスだけ残る) |
| ループの前で作り、インライン化しない呼び先へ渡す | 88 B | 渡すとデリゲートが残る |
| 捕捉しないラムダ(`static` なし) | 0 B | キャッシュは捕捉しないことによる |
| **static ラムダ + TState** | **0 B** | コンパイラがデリゲートを静的にキャッシュ |

JIT の将来の改善を当てにせず、確保ゼロが要る場所は static + TState で書く。→ [測定結果](benchmarks/results/LAB-DelegateEscape.md)

---

### 🚦 DSP-05: デリゲート・パイプラインの事前確定

**目的:** 実行時に毎回行っている「合成・分岐解決・デリゲート生成」を初期化時に 1 回へ寄せる。

**効果:**

- ミドルウェア・フィルタのチェーンを起動時に組み立てておけば、リクエストごとの合成コストとデリゲート確保が消える
- 要素がゼロなら委譲そのものを作らず本体を直接呼ぶ「完全バイパス」ができる
- 毎レンダー・毎呼び出しで新しいラムダを渡す実装は、参照が毎回変わるため下流のキャッシュ・差分検出も無効化する(UI フレームワークで顕著)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
public sealed class Pipeline
{
    private readonly Func<Context, ValueTask>? composed;

    public Pipeline(IReadOnlyList<IFilter> filters, Func<Context, ValueTask> terminal)
    {
        // ✅ 起動時に 1 回だけ合成。空ならデリゲートを作らない
        composed = filters.Count == 0 ? null : Compose(filters, terminal);
        this.terminal = terminal;
    }

    public ValueTask InvokeAsync(Context context)
        => composed is null ? terminal(context) : composed(context);
}

// ✅ コールバック・描画断片はコンストラクタで確定させ、以後は同じ参照を渡す
private readonly Action<int> onChanged;
public Widget() => onChanged = HandleChanged;
```

**ユースケース:** ミドルウェア/フィルタチェーン、UI の描画断片(RenderFragment)、コマンドの CanExecute、条件分岐の初期化時解決。

**関連する小技:** 再購読・再設定が毎回呼ばれる API(`OnParametersSet` 等)では、`ReferenceEquals` で前回対象と比較して**変化がなければ処理ごとスキップ**する。

**実測結果(net10 / x86-64-v4、ミドルウェア 3 段):** 毎回合成 19.7 ns + 264 B(クロージャ 3 個 + デリゲート生成)に対し、**事前合成 1.27 ns / 0 B(0.064 倍 = 約 16 倍)**。素の終端呼び出しはほぼ 0 ns なので、事前合成後のチェーン通過コストは 3 段で約 1.3 ns に収まる。→ [測定結果](benchmarks/results/DSP-05-PipelineCompose.md)

**注意:** 合成の複雑さと呼び出し頻度に効果が比例する。

---

### 🚦 DSP-06: インデックス転送パイプライン(デリゲートのない連鎖)

**目的:** インターセプタ連鎖から `next` デリゲートを完全に取り除く。各段に継続を渡すのではなく、パイプライン自身と自分のインデックスを渡し、段側が前進呼び出しを行う。

**効果:**

- 1 段の通過が「引数 2 つ増えた通常のインターフェース呼び出し」になる。生成・キャプチャ・保持すべきデリゲートが存在しない
- 連鎖上の位置は値渡しの `int` で運ばれるため、パイプライン本体は状態を持たず再入可能。1 インスタンスで並行呼び出しを捌ける
- 既に良解である [DSP-05](#-dsp-05-デリゲートパイプラインの事前確定) の事前合成を net10 ではさらに上回る。事前合成が消すのは**アロケーション**、インデックス転送が消すのは**デリゲートそのもの**。net11 では事前合成が追いつき両者は並ぶ

**AOT:** ✅ 問題なし(DSP-05 よりデリゲートが少ないぶん、むしろ有利)

**実装例:**

```csharp
public sealed class Pipeline
{
    private readonly IInterceptor[] interceptors;
    private readonly Func<int, ValueTask> terminal;

    public ValueTask InvokeAsync(int command) => ProcessNext(command, 0);

    // ✅ 段にはパイプラインと自分のインデックスを渡す。デリゲートはどこにも生成されない
    public ValueTask ProcessNext(int command, int index)
        => index < interceptors.Length
            ? interceptors[index].InvokeAsync(command, this, index)
            : terminal(command);
}

public sealed class LoggingInterceptor : IInterceptor
{
    // ✅ キャプチャした継続を呼ぶのではなく、インデックスを進めて前進する
    public ValueTask InvokeAsync(int command, Pipeline pipeline, int index)
        => pipeline.ProcessNext(command + 1, index + 1);
}
```

**ユースケース:** ミドルウェアスタック、HTTP/RPC クライアントのポリシー連鎖(リトライ・ロギング・認証)、インプロセスメッセージバスの介入処理。連鎖は構築時に固定され、呼び出しはリクエスト/メッセージごとに走る、という形すべて。

**実測結果(net10 / x86-64-v4、素通しインターセプタ 4 段):** 毎 hop クロージャ生成は 32.5 ns / 488 B。コンテキストにキャッシュした継続デリゲートが 13.6 ns(0.42 倍)、DSP-05 の事前合成チェーンが 11.1 ns(0.34 倍)、**インデックス転送が 8.85 ns(0.27 倍)**。素朴案以外の 3 案はいずれも 72 B まで落ちるが、これは呼び出し側自身の `Task` 戻り値であり hop あたりのコストではない(3 案とも hop あたり無アロケーション)。**net11(net11 / net10、x86-64-v4)** では継続キャッシュと事前合成チェーンが 0.84〜0.85 倍に速くなり、インデックス転送は動かない。29.35 ns / 456 B に対して 0.45 倍 / 0.34 倍(9.99 ns)/ 0.33 倍(9.65 ns)で、**インデックス転送と事前合成チェーンが並ぶ**。インデックス転送は 0.3 ns 差で最速のままだが、下記の結合がコストになるなら net11 では事前合成チェーンで足りる。→ [測定結果](benchmarks/results/DSP-06-IndexForward.md)

**注意点:**

- インターセプタのシグネチャが引数 2 つ増え、具体的なパイプライン型を名指しするため、インターセプタ側がパイプラインに結合する。DSP-05 の `Func<T, ValueTask>` は結合しない — ここがトレードオフ
- **インデックスを共有コンテキストのフィールドに持たせないこと。** それが上の「キャッシュした継続」案であり、3 案中もっとも遅いうえ、呼び出しごとのコンテキストオブジェクト(ひいてはプール)を引きずり込む
- 1〜2 段では周囲の処理に埋もれて差が消える。ホットパス上の連鎖のための手法

### 🚦 DSP-07: 型引数で組む処理の連鎖

**目的:** 組み方がコンパイル時に決まる処理の連鎖を、段を型引数に持つ構造体で組み、段の間の呼び出しをインライン化させる。

**効果(実測、net11 / x86-64-v4):**

| 形 | 4 段の連鎖 | 絞り込み・変換・合計(1,024 件) | 同(NativeAOT) |
|---|---:|---:|---:|
| 手書き(ループ) | 0.34 ns | 229 ns | 215 ns |
| デリゲートの連鎖 | 4.73〜5.89(14.1〜17.5) | 435(1.90) | 1,500(6.97) |
| インターフェースの配列 | 4.52(13.4) | — | — |
| LINQ | — | 591・48 B(2.58) | 8,568・88 B(39.8) |
| **構造体の連鎖** | **0.57(1.70)** | **267(1.16)** | **238(1.10)** |

- 構造体の連鎖は 1 つのループに展開され、デリゲートの 0.10〜0.12 倍、インターフェースの配列の 0.13 倍。手書きとの差は、段の設定値を定数でなくフィールドから読む分
- **NativeAOT では PGO がなく、1,024 件の絞り込みの差が広がる**(デリゲートは構造体の 1.6 → 6.3 倍、LINQ は 2.2 → 36 倍)。4 段の連鎖の差は縮む(デリゲート 3.05 ns に対し 0.57 ns で 5.3 倍)。構造体の連鎖は JIT と変わらない
- 16 件でも同じ並び(ループ 4.34 ns・構造体 5.30・デリゲート 7.41・LINQ 15.19)

**AOT:** ✅ 問題なし(絞り込みでは、上のとおり JIT より得が大きい。「AOT では前提が変わる項目」)

**実装例:**

```csharp
internal interface IStage
{
    int Apply(int value);
}

internal readonly struct AddStage(int amount) : IStage
{
    public int Apply(int value) => value + amount;
}

// ✅ 次の段を型引数で持つ。readonly は付けない
internal struct StageChain<TStage, TNext>(TStage stage, TNext next) : IStage
    where TStage : struct, IStage
    where TNext : struct, IStage
{
    public int Apply(int value) => next.Apply(stage.Apply(value));
}

// ❌ 段ごとにデリゲート(またはインターフェースの配列)を呼ぶ
Func<int, int> chain = x => scale(add(x));
```

**ユースケース:** 構築時に決まる変換・検証・フィルタの連鎖、生成コードが組むパイプライン、要素ごとの処理を重ねるループ。

**注意:**

- 型の組み合わせの数だけコードが増える。組み方が実行時に決まるなら DSP-05・DSP-06
- **連鎖の構造体に `readonly` を付けない。** 付けると、段がインライン化されないときに呼ぶたびに写しが入る(MEM-04)

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/StructChainBenchmark.cs) / [測定結果](benchmarks/results/DSP-07-StructChain.md)

---

## 🏷️ TYP: 型システム活用

### 🏷️ TYP-01: 静的型スロット(TypeMap / TypeSlot)

**目的:** `Type` をキーにした辞書を、ハッシュ計算なしの配列インデクスアクセスに置き換える。

**効果:**

- `TypeSlot<T>.Index` は JIT が定数として扱うため、実質的に「配列への直接添字アクセス」になる
- ハッシュ計算・衝突解決・ロックが不要
- 実測例: `Dictionary<Type, T>` ベースのスレッドセーフ実装の約 6 倍高速(シングルスレッド読み取り)

**AOT:** ⚠️ 条件付き

- ジェネリック API(`TryGetValue<T>()`)経由のアクセスは AOT で問題なく動作する(ジェネリック static フィールドは AOT 互換)
- 実行時の `Type` オブジェクトからスロットを確保するために `typeof(TypeSlot<>).MakeGenericType(type)` を使う実装は **IL3050(AOT 非互換)**。実行時 `Type` パスは `Dictionary<Type, int>` フォールバックで実装すること

**実装例:**

```csharp
internal static class TypeSlot
{
    private static int nextIndex = -1;

    public static int Next() => Interlocked.Increment(ref nextIndex);
}

internal static class TypeSlot<T>
{
    // 型ごとに一度だけ採番される。JIT はこれを定数として扱う
    public static readonly int Index = TypeSlot.Next();
}

// 使用側
// JIT 解決パス(型引数が既知の場合)
map.TryGetValue<MyService>(out var svc);

// ランタイム解決パス(型が動的な場合、Dictionary フォールバック)
map.TryGetValue(typeof(MyService), out var svc);
```

**ユースケース:** DI コンテナ、型ベースのハンドラ/ファクトリ登録、コンポーネントキャッシュ。

**リポジトリ内実装:** [TypeMap.cs](src/PerformancePatterns/Typ/TypeMap.cs) / [TypeSlot.cs](src/PerformancePatterns/Typ/TypeSlot.cs) / [テスト](tests/PerformancePatterns.Tests/Typ/TypeMapTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Typ/TypeMapBenchmark.cs) / [測定結果](benchmarks/results/TYP-01-TypeMap.md)

**実測結果(net10 / x86-64-v4、8 型の登録に対する解決):**

| 経路 | 時間 | 比率 | コードサイズ |
|---|---:|---|---:|
| `Dictionary<Type, T>`(基準) | 2.47 ns | 1.00 | 921 B |
| `FrozenDictionary` | 3.07 ns | 1.25(❌ 遅い) | 45 B |
| **TypeMap ジェネリック経路** | **0.23 ns** | **0.09(約 11 倍)** | 34 B |
| TypeMap 実行時 Type 経路 | 10.4 ns | 4.22(❌ 遅い) | 3,486 B |

**価値はジェネリック経路にのみある**(スロット番号が JIT 定数になり、実質「配列への添字アクセス」になる)。実行時 Type 経路は辞書引き + 配列アクセスの二段になるため素の Dictionary より遅く、型が静的に分かる呼び出しを主経路に設計できる場合にのみ採用する。

**注意:** スロット配列の拡張は lock + 配列差し替え(copy-on-write)で行い、読み取りパスをロックフリーに保つ。上記実装は実行時 Type → スロットの対応を `Dictionary<Type, int>` で持つため、`MakeGenericType` を使わず **AOT 安全**。

---

### 🏷️ TYP-02: BitwiseComparer\<T\>(生バイト比較)

**目的:** `unmanaged` 値型の等値・順序比較を生バイト列で行い、`Equals` オーバーライドを無視する。

**効果:**

- カスタム `Equals` を持つ値型を意図通りに辞書/セットのキーにできる
- SIMD 最適化された `SequenceEqual` / `SequenceCompareTo` で高速比較

**AOT:** ✅ 問題なし

**実装例:**

```csharp
var dict = new Dictionary<MyStruct, string>(BitwiseComparer<MyStruct>.Instance);
```

```csharp
public sealed class BitwiseComparer<T> : IEqualityComparer<T>
    where T : unmanaged
{
    public static BitwiseComparer<T> Instance { get; } = new();

    public bool Equals(T x, T y) =>
        MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref x, 1))
            .SequenceEqual(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref y, 1)));

    // GetHashCode はバイト列からのハッシュ計算で実装
}
```

**ユースケース:** ビットパターンで同一性を判定すべきケース(色、フラグ、ベクター等)。

**リポジトリ内実装:** [BitwiseComparer.cs](src/PerformancePatterns/Typ/BitwiseComparer.cs)(`IEqualityComparer<T>` + `IComparer<T>`、ハッシュは `HashCode.AddBytes`) / [テスト](tests/PerformancePatterns.Tests/Typ/BitwiseComparerTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Typ/BitwiseComparerBenchmark.cs) / [測定結果](benchmarks/results/TYP-02-BitwiseComparer.md)

**実測結果(net10 / x86-64-v4、16 バイト構造体キーの辞書ルックアップ 1 回あたり):**

| 比較子 | 時間 | 比率 | 割り当て |
|---|---:|---|---:|
| 既定比較子 + IEquatable なし struct(基準) | 15.8 ns | 1.00 | **96 B(❌ ボックス化)** |
| **BitwiseComparer + 同じ struct** | 8.4 ns | **0.54** | 0 B |
| 既定比較子 + IEquatable 実装 struct | 3.7 ns | 0.23 | 0 B |

**IEquatable を実装していない struct を既定比較子で辞書キーにすると、ルックアップごとにボックス化が発生する**。BitwiseComparer は Equals を書かずにこれを 0.54 倍 + 割り当てゼロへ改善する。ただし手書きの `IEquatable` 実装(0.23)が最速なので、**型を自分で所有しているなら IEquatable を実装するのが第一選択**。本比較子は外部型・カスタム Equals の迂回・比較子を型パラメータで差し替える生成コード向け。

**注意:** パディングを含む構造体は未初期化パディングバイトにより「論理的に等しいのに不一致」となる可能性がある。パディングのないレイアウト(または `Pack = 1`)の型に限定して使用する。小さな整数の組をキーにするだけなら、比較子を足さず `record struct` の既定で足りる(辞書の引きで `HashCode.Combine` の 0.52〜0.55 倍。BIT-06)。

---

### 🏷️ TYP-03: UnsafeAccessor(非公開メンバーへの直接アクセス)

**目的:** private / internal なフィールド・メソッド・コンストラクタへ、リフレクションを使わず直接アクセスする(.NET 8+)。

**効果:**

- コンパイル時にシグネチャが解決され、直接呼び出し・直接フィールドアクセスと同等の速度になる(`MethodInfo.Invoke` 経由と比べ桁違いに高速)
- リフレクション呼び出しに伴うボックス化・引数配列のアロケーションが消える
- BCL 内部の最適化済みメソッド(公開 API では分岐が余分に入るもの等)を直接呼び出す用途にも使える

**AOT:** ✅ 問題なし。コンパイル時バインドのため Native AOT で動作し、トリミングでも参照先メンバーが保持される(private リフレクションの AOT 互換な代替になる)

**実装例:**

```csharp
// BCL 内部の static メソッドを直接呼び出す
// (static メソッドは第 1 引数の型で対象型を指定し、値は null を渡す)
[UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "GetHashCodeOrdinalIgnoreCase")]
private static extern int GetHashCodeOrdinalIgnoreCase(string? self, ReadOnlySpan<char> value);

var hash = GetHashCodeOrdinalIgnoreCase(null, span);
```

```csharp
// 非公開フィールドへの ref アクセス
[UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_message")]
private static extern ref string? GetMessageField(Exception exception);
```

**ユースケース:** BCL・サードパーティ内部 API の高速呼び出し、シリアライザ等での非公開フィールドアクセス、テスト用アクセサ。

**注意:**

- 対象メンバーは名前文字列で指定するため、参照先ライブラリの内部実装変更で実行時エラー(`MissingFieldException` / `MissingMethodException`)になる。内部 API は互換性契約の対象外である前提で、バージョン更新時にテストで検出できる体制を作る
- ジェネリック型・ジェネリックメソッド対応は .NET 9 以降(.NET 8 では非対応)。非公開「型」自体を扱う場合は .NET 10 の `UnsafeAccessorTypeAttribute` を使う
- 自分のコードベース内では通常の internal + `InternalsVisibleTo` を優先し、UnsafeAccessor は「変更できない外部コード」への手段と位置づける

**実測結果(net10 / x86-64-v4、非公開 int フィールドの読み出し):** UnsafeAccessor 0.192 ns = 公開プロパティ 0.192 ns(**コードサイズ 23 B で同一 = 直接フィールドロードへコンパイル**)。`FieldInfo.GetValue` は 4.77 ns + **24 B/回のボックス化**(24.9 倍)。→ [測定結果](benchmarks/results/TYP-03-UnsafeAccessor.md)

---

### 🏷️ TYP-04: ジェネリック static クラスによる型別キャッシュ

**目的:** 型ごとに一度だけ計算した成果物(コンバータ、デリゲート、メタデータ)を `static class Cache<T>` の static フィールドに保持し、辞書検索なしで取得する。

**効果(実測例):** `TypeDescriptor.GetConverter` を毎回呼ぶ実装 36.3ns → static キャッシュ 7.96ns(約 4.6 倍)。TYP-01(TypeSlot)はこのパターンの応用形。

**AOT:** ✅ パターン自体は問題なし(ジェネリック static フィールドは AOT 互換)。ただしキャッシュする内容の生成側がリフレクション由来(`TypeDescriptor` 等)の場合は、その API 自体のトリミング対応が別途必要([aot-compatibility.md](docs/aot-compatibility.md) AOTP-05)

**実装例:**

```csharp
private static class ConverterCache<T>
{
    public static readonly TypeConverter Converter = TypeDescriptor.GetConverter(typeof(T));
}

public static T? Convert<T>(string value)
    => (T?)ConverterCache<T>.Converter.ConvertFromInvariantString(value);
```

**ユースケース:** 型変換層、シリアライザのフォーマッタ解決、型メタデータの保持。

**リポジトリ内実装:** [TypeSlot.cs](src/PerformancePatterns/Typ/TypeSlot.cs)(`TypeSlot<T>.Index` — 本パターンの最小形。TYP-01 の土台)

**実測結果:** 同型の測定(TYP-06)で、ジェネリック static フィールド読みは **〜0 ns / コードサイズ 6 B**(計測分解能以下。`Dictionary<Type, T>` キャッシュは 2.7 ns)→ [TYP-06-StaticArtifact.md](benchmarks/results/TYP-06-StaticArtifact.md)

**注意:** static コンストラクタの初期化は型ごとに初回 1 回のみ。失敗しうる初期化を入れると `TypeInitializationException` が以後もキャッシュされるため、失敗時は「未対応」を表すフォールバック値を入れる設計にする。静的メンバーの初期化子は、ほかの静的メンバーから組まず `typeof(T)` を直に使う(`IsEnum { get; } = Value.IsEnum;` には ReSharper の `StaticMemberInGenericType` が出て、`= (Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T)).IsEnum;` には出ない)。型の初期化子には最初に要るものだけを置き、使うまで要らない表は入れ子の型へ分ける(36 型を登録するだけの起動で 0.47 倍、NativeAOT で 0.40 倍。[生成コードパターン集](docs/generated-code-patterns.md) 第 2 節)。NativeAOT では、発行時に焼き込める表を実行時に初期化する値(`string[]` など)と同じ型に置くと、表を読むたびに初期化の確認が付く(1.04 → 1.23 ns。[AOTS-11](docs/aot-compatibility.md))。

**型引数が使えないときのキー:** 実行時の値しか無い場合は辞書に落ちる。列挙型の値ごとの成果物(説明文など)では、**キーを `(Type, object)` のタプルにせず箱に入れた列挙値そのものにする**(`Enum.Equals` は型も比較するので、異なる列挙型の同じ数値は衝突しない)。参考実測(Zen 3 機)でヒット 1 回が **20.9〜27.5 ns → 14.3〜15.0 ns**、表を持たない場合は **181〜1,104 ns・120〜280 B**。同じ表を利用側のライブラリごとに持たせず、1 つ下の層へ置く(TYP-08 の最後の注意と同じ)。

---

### 🏷️ TYP-05: Unsafe.As による型チェック省略キャスト

**目的:** 型の対応関係をレジストリ設計で構造的に保証できる場合に、通常キャストの実行時型チェックを `Unsafe.As` で省略する。

**効果(実測例):**

- `(Action<object?>)obj` 3.43ns → `Unsafe.As<Action<object?>>(obj)` 1.59ns(約 2 倍)、コードサイズ 498B → 67B
- DI レジストリの型付き解決(`Resolve<T>`)でも約 1.7 倍 + ジェネリックインスタンス化ごとのキャストコード膨張を抑制

**実測結果(net10 / x86-64-v4、型が構造的に保証された object[] 1024 要素):**

| 方式 | 時間 | 比率 | コードサイズ |
|---|---:|---|---:|
| `(string)value`(castclass) | 335.5 ns | 1.00 | 274 B |
| `is string text` パターン | 324.7 ns | 0.97 | 57 B |
| **`Unsafe.As<string>(value)`** | **212.8 ns** | **0.63** | **33 B** |

castclass はキャストヘルパーと例外パスを伴うためコードサイズが 8 倍。**型不変条件をレジストリ設計で保証できる場合に限り** Unsafe.As を使う(誤った型は静かなメモリ破壊になる)。→ [測定結果](benchmarks/results/TYP-05-UnsafeAsCast.md)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
private readonly Dictionary<Type, object> factories = new();

public void Register<T>(Func<T> factory) => factories[typeof(T)] = factory;

public T Resolve<T>()
{
    // Register<T> でしか登録できないため typeof(T) → Func<T> の対応は構造的に保証される
    var factory = factories[typeof(T)];
    return Unsafe.As<Func<T>>(factory)();
}
```

**ユースケース:** 型キーのレジストリ(DI・フォーマッタ表・ハンドラ表)の解決パス。

**注意:**

- 型対応の保証が崩れると `InvalidCastException` にならず黙って壊れる(未定義動作)。登録 API 側で型安全を担保し、`Unsafe.As` は private 境界に閉じ込める
- Debug ビルドでは通常キャスト + `Debug.Assert` で検証し、Release のみ `Unsafe.As` にする構成も有効
- **値型どうしの再解釈には `Unsafe.As<TFrom, TTo>` ではなく `Unsafe.BitCast` を使う。** 本パターン(`Unsafe.As<T>(object)`)は参照型のキャストであって別物だが、`Unsafe.As` という名前で両者を混同しやすい。同サイズ値型のビット再解釈は生成コードが同一のまま安全側に倒せる(JIT-03 / [測定結果](benchmarks/results/LAB-BitCast.md))

---

### 🏷️ TYP-06: 型別成果物の静的事前組み立て

**目的:** 型ごとに決まる文字列・メタデータ(SQL 断片、型名、書式)を、実行時に組み立て直さず**ジェネリック static の初期化で 1 回だけ**確定させる。

**効果:**

- 実行時は静的フィールドの読み出しのみになり、辞書引きも文字列連結も発生しない(TYP-04 の「成果物が文字列・SQL」版)
- 型初期化子は型ごとに一度だけ走るため、初期化コストは償却される
- 連結は 1 回の `String.Concat` に畳める。区切り文字は「常に後置して最後に `Length -= n`」とすると先頭判定の分岐が消える

**AOT:** ✅ 問題なし(ジェネリック static は AOT 互換。文字列の連結は発行時に計算されないので、初回に組み立てられる → [AOTS-11](docs/aot-compatibility.ja.md#aots-11-プロジェクト設定と-ci-検証)。内容の生成にリフレクションを使う場合はその API のトリミング対応が別途必要)

**実装例:**

```csharp
internal static class SqlInsert<T>
{
    // 型初期化子で 1 回だけ組み立て、以後は静的フィールドの読み出しのみ
    public static readonly string Sql = Build();

    private static string Build()
    {
        var builder = new StringBuilder();
        builder.Append("INSERT INTO ").Append(TableName<T>.Value).Append(" (");
        foreach (var column in Columns<T>.All)
        {
            builder.Append(column.Name).Append(", ");   // 常に後置
        }

        builder.Length -= 2;                             // 最後にまとめて削る
        return builder.Append(") VALUES (...)").ToString();
    }
}

// 使用側は辞書引きなしの静的読み出し
var sql = SqlInsert<Order>.Sql;
```

**ユースケース:** O/R マッパーの SQL 生成、型名を含むログ・診断文字列、シリアライザのスキーマ断片。

**実測結果(net10 / x86-64-v4、SQL 断片の取得):**

| 方式 | 時間 | 比率 | 割り当て | コードサイズ |
|---|---:|---|---:|---:|
| 毎回組み立て(基準) | 57.0 ns | 1.00 | 760 B | 5,220 B |
| `Dictionary<Type, string>` キャッシュ | 2.7 ns | 0.048 | 0 B | 936 B |
| **ジェネリック static フィールド** | **〜0 ns** | **0.000** | **0 B** | **6 B** |

静的フィールド読み出しは実質タダ — 計測分解能以下(TYP-01 のジェネリック経路と同じ構図)。型が静的に分からない呼び出しにのみ辞書を使う。→ [測定結果](benchmarks/results/TYP-06-StaticArtifact.md)

**注意:** 型初期化子で例外が起きると `TypeInitializationException` が以後キャッシュされ続ける。失敗しうる生成は「未対応」を表すフォールバック値を入れる設計にする(TYP-04 と同じ注意)。

---

### 🏷️ TYP-07: Type キーのハッシュ取得元の選択

**目的:** 型が実行時にしか分からず `Type` をハッシュせざるを得ない場合に、もっとも安い同一性の取得元を選ぶ。TYP-01 の静的スロットは使えない — これは TYP-01 が「避けろ」と言っている側の経路を、可能な限り安くする話。

**効果(実測、net10 / x86-64-v4、32 エントリのノードマップ、hit 32 件 / miss 8 件):**

| ハッシュ取得元 | hit | miss | コードサイズ |
|---|---|---|---|
| `type.GetHashCode()` | 1.362 ns | 1.251 ns | 403 B |
| `RuntimeHelpers.GetHashCode(type)` | 1.116 ns(0.82 倍) | 1.197 ns(0.96 倍) | 355 B |
| **`type.TypeHandle.Value`** | **0.848 ns(0.62 倍)** | **0.812 ns(0.65 倍)** | **192 B** |

3 経路でバケット配置を意図的に揃え、取得経路だけを変数にしている。仮想呼び出しはディスパッチが残り、`RuntimeHelpers.GetHashCode` はインライン化されてもオブジェクトヘッダ読み出しと「ハッシュ割り当て済みか」の判定が残る。`TypeHandle.Value` は型ハンドルの単純なフィールド読み出しで分岐がなく、コードサイズが半分以下になるのはそのため。

**AOT:** ⚠️ **順位が反転する。** NativeAOT publish で実測したところ、素の仮想 `GetHashCode` が 3 者の中で**最速**になり、他の 2 つはそれより遅い(identity は hit 1.18 倍 / miss 1.23 倍、handle は 1.08 倍 / 1.19 倍)。AOT では型グラフが閉じているため `RuntimeType.GetHashCode` が静的に脱仮想化され、JIT で最下位だった原因のディスパッチが消える。ターゲットで選ぶこと。両方に配布するなら、どちらの実行形態でも最下位にならない仮想呼び出しが安全な既定

**実装例:**

```csharp
// ❌ 探索のたびに仮想ディスパッチ
var index = key.GetHashCode() & mask;

// ⚠️ ましだが、オブジェクトヘッダ読み出しと「ハッシュ割り当て済みか」の判定が残る
var index = RuntimeHelpers.GetHashCode(key) & mask;

// ✅ 単純なフィールド読み出し。ハンドルはポインタ整列で下位 3 ビットが常に 0 なので、
//    シフトで落とさないと 2 のべき乗テーブルの 1/8 のスロットしか使われない
var index = (int)((ulong)key.TypeHandle.Value.ToInt64() >> 3) & mask;
```

**ユースケース:** 実行時の型ディスパッチ表 — シリアライザのフォーマッタ探索、DI の解決キャッシュ、メッセージハンドラのレジストリ。`Type` がジェネリック引数ではなくデータとして流れてくる場面すべて。

**実測結果(net10 / x86-64-v4):** JIT では `TypeHandle.Value` が仮想 `GetHashCode` 比で **hit 0.62 倍 / miss 0.65 倍**、コードサイズは 403 B → 192 B。**NativeAOT では順位が反転**し仮想呼び出しが最速になる(上の AOT 欄を参照)。→ [測定結果](benchmarks/results/TYP-07-TypeHashSource.md)

**注意点:**

- **効果は JIT 限定。** NativeAOT ではこのパターンは悪化要因になる。採用前に実際のターゲットで測ること
- **シフトを忘れないこと。** ハンドルはポインタ整列なので、`>> 3` がないと 64 バケット中 8 個しか使われず、最長チェーンが 8 まで伸びる。しかも正しさでは検出できない — 挿入時と探索時に同じシフトを掛けるため、ルックアップは正しいまま分布だけが潰れる。なお整列そのものは AOT publish でも成立することを確認済み(40/40 が 8 バイト整列)
- ハンドルが安定なのは「その型がロードされている間」。回収可能な `AssemblyLoadContext` ではアンロードされた型のアドレスが再利用されうるため、生きているエントリすべてについて表が `Type` の強参照を保持している場合にのみ安全
- 型が**静的に分かる**なら、この話は一切不要 — [TYP-01](#️-typ-01-静的型スロットtypemap--typeslot) のジェネリックスロット(0.09 倍)を使う

**BCL の `Dictionary` を使い続ける場合 — キーの型を `RuntimeTypeHandle` にする:** 上表は自作表の中の話で、`Dictionary<,>` に留まるライブラリはハッシュ取得元を選べない(選ぶには class の `IEqualityComparer<Type>` を渡すしかなく、インターフェース呼び出しが 1 回戻る)。代わりに**キーの型そのもの**を `Type` から `RuntimeTypeHandle` へ変えると、同じ identity ハッシュのまま `Dictionary` の値型キー高速経路に乗る。

| 経路(32 件 hit / 8 件 miss、1 探索あたり) | hit | miss | コードサイズ |
|---|---:|---:|---:|
| `Dictionary<Type, T>`(基準) | 2.905 ns | 2.292 ns | 1,037 B |
| **`Dictionary<RuntimeTypeHandle, T>`** | **2.101 ns(0.72 倍)** | **1.861 ns(0.81 倍)** | 797 B |
| `Dictionary<Type, T>` + `TypeHandle.Value` の class comparer | 2.098 ns(0.72 倍) | 1.867 ns(0.81 倍) | 593 B |
| `ConcurrentDictionary<Type, T>`(既定比較子) | 2.221 ns(中央値 2.071) | 1.465 ns | 787 B |
| **`ConcurrentDictionary<RuntimeTypeHandle, T>`** | **1.884 ns(上行比 0.85 倍、中央値 1.715)** | 1.569 ns(1.07 倍) | 641 B |
| 自作表 + `TypeHandle.Value`(上表と同じ) | **0.760 ns(0.26 倍)** | **0.679 ns(0.30 倍)** | 195 B |

**なぜ効くか(逆アセンブル):** `Type.GetHashCode()` / `RuntimeHelpers.GetHashCode(type)` / `RuntimeTypeHandle.GetHashCode()` は 3 つとも**同じ identity ハッシュ**を返すので、差はハッシュの質ではなく経路にある。`Dictionary<Type, T>` は 1 探索に **GDV の型チェックを 3 本**(comparer が `ObjectEqualityComparer<Type>` か、`GetHashCode` の受け手が `RuntimeType` か、`Equals` の受け手が `RuntimeType` か)持ち、制約付き `GetHashCode` 呼び出しのために**キーをスタックへ退避**する。`RuntimeTypeHandle` キーは comparer のチェックと退避が消え、エントリ比較は `cmp` 1 命令になる。ただし identity ハッシュの取得(`TryGetHashCode` 呼び出し + ヘッダ読み + 割り当て済み判定)は残るため、それを**フィールド読み 1 回**(`mov rax,[rcx+18]`)で済ませる自作表には 2.8 倍届かない。

**`ConcurrentDictionary` の場合:** 同じキー型変更で **hit 0.85 倍(中央値では 0.83 倍)、miss は 1.07 倍で僅かに遅い**(x86-64-v3: hit 0.80 倍・miss 同等)— 利得はノードごとの `Equals` にあり、miss では走らない。`<Type, T>` は `_comparerIsDefaultForClasses` フラグによりハッシュだけは `key.GetHashCode()` を直接呼ぶ(GDV 1 本)が、`Equals` は comparer 経由で GDV 2 本(comparer 型・ノードキーの `RuntimeType`)が残る。`<RuntimeTypeHandle, T>` は値型キー経路に乗り、ノード比較が `cmp` 1 命令になる(580 B → 434 B)。なお **`ConcurrentDictionary<Type, T>` は `Dictionary<Type, T>` より速い**(hit 2.22 vs 2.91 ns、miss 1.47 vs 2.29 ns)— ハッシュ側にインターフェース呼び出しが無いため。x86-64-v3 でも同じ符号(3.16 vs 4.6〜5.5 ns)で 2 機で確認済み。`ConcurrentDictionary` 系の hit 行は起動間で二峰性(2.03〜2.89 ns)のため中央値も併記した。

**探索の後に結果でディスパッチする形の逆転は Zen 3 固有(`TypeKeyDispatchBenchmark`):** 上の表は探索だけを測っている。実際のレジストリは引いた値(ファクトリのデリゲート)を**呼び出す**。`ConcurrentDictionary<K, Func<object>>` で 5 型を順に引いて呼ぶと、HX 370(Zen 5)では `RuntimeTypeHandle` キーが同一型の繰り返しで 0.82 倍(2.80 vs 3.39 ns)、**5 型ローテーションでも 0.82 倍(4.02 vs 4.89 ns)** と探索単体の利得がそのまま残る(型数 1 / 2 / 3 / 5 のスイープでも 0.77〜0.88 倍で逆転なし)。`IntPtr`(`TypeHandle.Value`)キーは 0.64 倍(3.11 ns、ただし表が `Type` を参照しなくなる)、`Type` キー + `TypeHandle.Value` 比較子は 0.88 倍。ところが B550H(Zen 3)では同じ命令列で `RuntimeTypeHandle` キーだけが **5 型ローテーションで 2.24 倍(15.64 vs 6.98 ns)** に沈み(単一型なら 0.62 倍)、BunnyTail.DependencyInjection の `ServiceRegistry.Activate` 実コードでも再現した(9.79 → 18.39 ns。HX 370 の同じコードでは 6.29 → 5.19 ns の 0.83 倍)。ハッシュ取得単体・探索単体はどの経路も速く、探索部分の生成コードは両機で同じ(Handle 版は `TryGetHashCode` FCall を直接呼ぶ最短の命令列)。B550H で原因を切り分けた(Run 4b): 逆転は**型数 5 のときだけ**起き(型数 1 / 2 / 3 では Handle が 0.67〜0.82 倍)、tc=5 では Handle 版・`IntPtr` 版ともデリゲート先のガードが無いのに `IntPtr` 版は 0.76 倍のまま速い。決め手は **`TryGetHashCode` FCall(native への直接呼び出し)が 5 ターゲットの間接デリゲート呼び出しと同じ反復にあること** — `IntPtr` キーのループに `RuntimeHelpers.GetHashCode(type)` を 1 つ足すだけで 0.57 倍 → 1.52 倍(6.19 → 16.56 ns)に沈み、`Type` キーでも 1.30 倍になる。デリゲートガードの有無は関係なく(プロセスごとに変わり速さと相関しない)、`DOTNET_TieredPGO=0` では逆転が消えるが全変種が約 2 倍遅くなる(探索がインライン化されなくなる)だけで切り分けにはならない。Zen 3 の分岐 / リターン予測がこの組み合わせで外れる(カウンタ未取得)。`Type` キーはハッシュを仮想呼び出し先の `RuntimeType.GetHashCode` 内で取るため FCall がループ本体に直接現れず、影響を受けない。コアを跨いで一般化できない Zen 3 固有の現象と確定。**net11(HX 370)ではディスパッチ形で Handle キーの利得がなくなる:** `Type` キー自体が 0.86 倍に速くなり(5 型ローテーションで 4.77 → 4.09 ns)、Handle キーはその 0.98 倍(単一型 0.93 倍、型数 1 / 2 / 3 / 5 のスイープで 0.93〜0.96 倍)。`IntPtr` キーは 0.76 倍、`Type` キー + `TypeHandle.Value` 比較子は 0.78 倍。裏付けとして、identity ハッシュがマネージド実装で FCall の無い NativeAOT では、実コード `ServiceRegistry.Activate` の Handle キーが Zen 3 でも 0.82 倍(18.64 → 15.22 ns、HX 370 は 0.84 倍)と退行しない。→ [Run 2 / 3b / 4b](benchmarks/results/TYP-07-TypeKey.md)

**使い分け:** `Dictionary` / `ConcurrentDictionary` のまま速くするなら `RuntimeTypeHandle` キー(呼び出し側は `type.TypeHandle` を渡す)か、`Type` キーのまま `TypeHandle.Value` を使う class comparer — JIT / Zen 5 では両者が hit / miss とも同値(0.72 / 0.81 倍。net11 では comparer が同等以上で hit 0.71 倍 / miss 0.67 倍 対 0.73 / 0.75 倍、ディスパッチ形では 0.78 倍 対 0.98 倍)。ただし **NativeAOT では comparer が効かず**(探索 0.94 / 1.03 倍、ディスパッチ形は 1.11 倍で退行 — comparer へのインターフェース呼び出しを AOT は devirt しない)、`RuntimeTypeHandle` キーは逆に利得が広がる(`Dictionary` hit 0.50 倍・miss 0.62 倍、ディスパッチ形 0.79 倍)。一方で引いた値で**多態呼び出しをする**レジストリでは Zen 3 / JIT で `RuntimeTypeHandle` キーだけが沈んだ。JIT・AOT・コア世代のすべてで勝つのは `IntPtr`(`TypeHandle.Value`)キーだけ(0.64〜0.78 倍、ただし ALC の回収がない場合に限る)。それが使えないなら、AOT を出荷するなら `RuntimeTypeHandle` キー、JIT のみでコアを選べないなら comparer、と割り切る。それ以上が要るなら自作表。**2 つの判断は独立している。** → [測定結果](benchmarks/results/TYP-07-TypeKey.md)

---

### 🏷️ TYP-08: キャッシュ参照を最初に置く

**目的:** 型・メンバーごとの成果物をキャッシュするファクトリで、**キャッシュを引く前に走るもの**(キー生成のリフレクション、`GetOrAdd` に渡すラムダのクロージャ)を排除し、ヒット経路をキャッシュ参照だけにする。

- キャッシュがあっても、ヒット時に前段のリフレクションが毎回走る。`Type.GetInterfaces()`(インターフェースを持つ型。ない型は 0 B)/ `Type.GenericTypeArguments` / `GetConstructor(Type[])` はいずれも**呼び出しごとに配列をコピーする**(`Nullable.GetUnderlyingType` も net10 までは同じだが、net11 では確保しなくなり、キャッシュするとかえって遅い)
- `GetOrAdd(key, x => Build(key, state))` のようにローカルを捕捉するラムダは、**メソッドの入口でクロージャが確保される**ため、引いて即 return する経路でも確保が残る。`GetOrAdd(key, static (k, s) => …, state)` の状態渡しにすると消える
- 直す順序は「先に引く → 外れたら作る」。ファクトリのラムダを `static` にするのはその後

```csharp
// ❌ ヒットでもリフレクションとクロージャを払う
var holder = FindHolder(property.PropertyType);
return cache.GetOrAdd(property, _ => Build(property, holder));

// ✅ 先に引き、状態は static ラムダへ渡す
if (cache.TryGetValue(property, out var cached))
{
    return cached;
}

return cache.GetOrAdd(property, static (key, state) => Build(key, FindHolder(state)), property.PropertyType);
```

**実測結果(net11 / x86-64-v4):** ヒット 1 回が **33.4 ns・368 B → 4.15 ns・0 B(0.12 倍)**。引く順だけを直してラムダを捕捉のまま残すと、**ヒットでも 32 B 残る**(5.44 ns。Tier1 でも消えない)。型ごとのキャッシュは `GetInterfaces` が **42.8 ns・120 B → 3.0 ns・0 B**、`GetConstructor` が **36.2 ns・128 B → 3.0 ns・0 B**。署名の配列を使い回すだけでは確保が 32 B 減るだけで時間は変わらない(`GetConstructor` 自体が 96 B 確保する)。`GetInterfaces` から `IEnumerable<T>` を探す負担は型の形で変わり、インターフェースのない型は毎回でも **2.6 ns・0 B** でキャッシュ(3.2 ns)より速い。`record`(1 つ)は 7.5 ns・32 B、`List<int>`・`string` は 43〜45 ns・120〜128 B で、キャッシュはどれも 3.1 ns・0 B(net10 でも同じ)。`Nullable.GetUnderlyingType` は net10 で **29.1 ns・32 B → 3.5 ns・0 B** だが、net11 では毎回呼んでも **2.7 ns・0 B** で、キャッシュ(3.0 ns)の方が遅い。型引数で引けるなら、総称の静的クラス(TYP-04)は net11 でも **0.80 ns** で、`Nullable.GetUnderlyingType(typeof(T))` を毎回呼ぶ形(2.5 ns)より速い(net10 は 28.7 ns・32 B → 0.81 ns)。→ [測定結果](benchmarks/results/TYP-08-CacheLookupOrder.md)

**注意:**

- ヒット経路に残してよい確かめは、引いた成果物の**型が要求と一致するか**の検証だけ(不一致は作成時と同じ例外にする)
- 型ごとの成果物が静的に決まるなら TYP-04(ジェネリック static クラス)で辞書そのものを消せる。本項は実行時 `Type` しか無い経路の話。`Nullable.GetUnderlyingType` も、型引数で引ける所は net11 でも TYP-04 が速い(辞書のキャッシュと違って逆効果にならない)
- インターフェースのない型が主な経路なら、`GetInterfaces` のキャッシュはかえって遅い(辞書を引く分だけ負ける)
- 「使う側ごとに表を持たせる」で回避しない。呼び出し側が各自で覚えると同じ表が増える(DSP-04 の状態渡しと同じ考え方)

---

## 🔢 BIT: ビット演算・ブランチレス最適化

### 🔢 BIT-01: ドメイン制約を活かした軽量ハッシュ生成

**目的:** 汎用ハッシュ(`string.GetHashCode` 等)が持つ「全文字反映・高い分散品質」をドメイン制約に基づいて捨て、O(1) の専用ハッシュに置き換える。

**効果:**

- 文字列長に依存しない定数時間でハッシュ値を生成できる
- 実測例: `string.GetHashCode(ReadOnlySpan<char>)` 比で約 8.5 倍、OrdinalIgnoreCase 版比で約 4 倍
- 大文字小文字を無視する場合も、サンプリングした文字だけ正規化すればよい(全文字の ToUpper 走査が不要)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 長さ + 先頭・中央・末尾の 3 文字だけをシフト/XOR で合成する
[MethodImpl(MethodImplOptions.AggressiveInlining)]
public static int GetHashCode(ReadOnlySpan<char> value)
{
    var length = value.Length;
    if (length is 0)
    {
        return 0;
    }

    ref var head = ref MemoryMarshal.GetReference(value);
    var first = Unsafe.Add(ref head, 0);
    var middle = Unsafe.Add(ref head, length >> 1);
    var last = Unsafe.Add(ref head, length - 1);
    return (length << 16) ^ (first << 8) ^ (middle << 4) ^ last;
}
```

```csharp
// 大文字小文字を無視する場合: サンプリングした 3 文字のみ正規化
return (length << 16)
    ^ (char.ToUpperInvariant(first) << 8)
    ^ (char.ToUpperInvariant(middle) << 4)
    ^ char.ToUpperInvariant(last);
```

**ユースケース:** 列挙型名の逆引き、キーワードテーブル、プロトコルヘッダ名など「短い識別子 × 既知の少数集合」をキーにした検索。

**設計指針:** 汎用実装が保証する品質(全文字反映・分散・衝突耐性)がそのドメインで本当に必要かを問い、不要なら捨てる。「キーは短い・少数・既知」という制約を性能に変換するのがこのパターンの本質。

**注意:**

- 衝突は当然起こりうる(例: `AxxxBxxxC` と `AyyyByyyC` は同値)。ハッシュ一致後の完全一致比較を必ず併用し、実際のキー集合で衝突率を確認する
- **2 の累乗のマスク(BIT-02)と組むと偏る。** 長さは 16、先頭の文字は 8、中央の文字は 4 ビット上にずらしているので、64 個のバケットを選ぶ下の 6 ビットに長さと先頭の文字は届かず、ほぼ末尾の文字だけで決まる。`Column0`〜`Column31` の 32 件は 64 個のうち 10 個しか使わず、当たり 1 回に平均 2.1 回比べる。乗算で混ぜて上のビットを使うと(BIT-02)20 個・1.4 回になる。**`SampledNameTable` の索引はこの掛けてずらす形にした**(当たりは 4 種類の名前の組のどれでもマスク以下、外れは 0.58〜0.96 倍)
- **連番の付いた名前は、当たりは 64 個から、外れは 32 個でも `Dictionary` の方が速い(外れは 32 個で 1.47 倍)。** 3 文字だけでは `Column0`〜`Column63` を分けきれず、掛けてずらしても当たりが `Dictionary` の 1.26 倍(64 個)・1.51 倍(128 個)になる(32 個では 0.72 倍、業務の列名 32 個では 0.62 倍)→ [測定結果](benchmarks/results/COL-04-SampledNameTable.md)
- シード・ランダム化がないため hash flooding(意図的な衝突キーの大量投入)に無防備。外部入力をキーとして受け付ける汎用ハッシュテーブルには使用せず、閉じた既知集合専用とする
- 実装の `CalculateHash` は 3 文字の取得に手動 ref(`GetReference` + `Unsafe.Add`)を使う。**索引形は `value[length >> 1]` の境界チェックを 1 本除去できず**(Tier1 で RNGCHKFAIL 経路が残存、128 B vs 115 B・56 vs 49 命令)、時間差は分解能以下 — R-02 の例外(構成的に範囲保証されたサンプリングアクセス)としてこの形を維持している

**リポジトリ内実装:** [SampledNameTable.cs](src/PerformancePatterns/Col/SampledNameTable.cs) の `CalculateHash`(実測は [COL-04](benchmarks/results/COL-04-SampledNameTable.md))

**適用範囲の実測知見:**

- C# コンパイラの文字列 switch との比較は [TXT-10](#-txt-10-文字列判定の-switch-集約) で再測定した。**コンパイラの戦略は件数ではなく「長さバケットあたりの件数」で決まる** — 128 件で初めて FNV 全文字ハッシュ + ハッシュ値の**二分探索木(191 ノード)**へ切り替わり、ジャンプテーブルにはならない
- 優劣は規模で変わる: **4 件では手書き `Equals` 連鎖と生成コードが完全一致**(60 命令 / 263 B)、**64 件まではコンパイラ生成とサンプリングハッシュ switch がほぼ互角**(64 件で hit 1.10 / miss 1.04)、**64 件超でサンプリングが優位**(128 件でコンパイラ生成が hit 1.38 / miss 3.66 倍に崩れる)。**キー長は判断材料にならない**(58〜62 文字 × 16 件でも逆転しない)
- 実行時テーブル(`SampledNameTable`)は、64 件まではコンパイラ生成の switch に負け(hit が 16 件で 1.83 倍、64 件で 1.22 倍)、128 件では勝つ(0.84 倍)が、サンプリングハッシュ switch にはどの件数でも負ける(hit 1.16〜2.00 倍)。**キー集合がコンパイル時に確定しているなら switch(または生成したサンプリングハッシュ switch)を、実行時にしか分からない場合に実行時テーブルを**使い分ける
- 大文字小文字を無視した enum 名パースでは `Enum.TryParse`(ignoreCase)比で 0.11〜0.24 倍と圧倒的(素の文字列 switch は Ordinal になるため ignoreCase 用途に使えず、このパターンの独壇場)。数件以下なら `Equals(OrdinalIgnoreCase)` の if 連鎖(0.17 倍)で足りる
- 固定の先頭/中央/末尾サンプリングが衝突するキー集合では、コード生成(Source Generator)時に衝突しないサンプリング位置を探索して定数として埋め込む

---

### 🔢 BIT-02: 2 の累乗サイズ + マスクによる剰余置換

**目的:** ハッシュ表などのインデックス計算で `% length` の整数除算を避け、サイズを 2 の累乗に揃えて `& (length - 1)` のマスクに置き換える。

**効果:** 整数除算(数十サイクル)がビット AND(1 サイクル)になる。符号付き `%` は負数対応の補正命令も入るためさらに重い。

**AOT:** ✅ 問題なし

**実装例:**

```csharp
var size = (int)BitOperations.RoundUpToPowerOf2((uint)requested);
var mask = size - 1;
// ...
var index = hash & mask;
```

**ユースケース:** 自前ハッシュ表、リングバッファ、プールのバケット計算。

**リポジトリ内実装:** [SampledNameTable.cs](src/PerformancePatterns/Col/SampledNameTable.cs)(バケット数を 2 の累乗に丸めて `hash & mask` で添字化)

**実測結果(net10 / x86-64-v4、1024 回のバケット添字計算):**

| 方式 | 時間 | 比率 |
|---|---:|---|
| 実行時サイズの `%`(除算命令) | 1,203.5 ns | 1.00 |
| **2 の累乗マスク `&`** | 215.3 ns | **0.18** |
| 定数サイズの `%` | 213.3 ns | 0.18 |

**手動マスク化が必要なのは「サイズが実行時に決まる」場合のみ**。定数の 2 の累乗に対する `%` は JIT が既に AND 形へ落とすため、そのまま書いてよい(マスク版と定数 `%` はコード 51 B・時間とも同一)。→ [測定結果](benchmarks/results/BIT-02-PowerOfTwoMask.md)

**注意:**

- **マスクは下のビットしか使わない。** 下のビットが偏るハッシュ(BIT-01、連番、アドレスなど)は、乗算で混ぜて上のビットを取る: `(uint)hash * 0x9E3779B1u >> (32 - bits)`(バケット数は `1 << bits`)
- 符号付き int の `/ 2` や `% 2` は JIT が単純シフトに落とせない(負数補正が入る)。非負が保証できるなら uint 化または符号なし右シフト `>>>`(C# 11)を使う
- 境界チェック除去目的の無条件な uint キャスト小細工は最近のランタイムでは効果が消えていることが実測されている(範囲チェックの手書き変換も JIT が自動で融合する — R-18)

---

### 🔢 BIT-03: BitOperations によるビット走査・計数

**目的:** ビットマップの走査・ビット数計測を素朴なループからハードウェア命令(`TrailingZeroCount` / `PopCount` / `Log2` 等)へ置き換える。

**net11 での変化(net11 / net10、x86-64-v4):** `LeadingZeroCount` / `PopCount` の結果をそのまま添字にした表引きは、境界チェックが消える(75 → 58 B、0.91 倍)。`Log2` は net10 から既にチェックなし。ビット演算から得た添字のために unsafe へ開く必要はない。→ [測定結果](benchmarks/results/NET11-Revalidation.md#a4-bitderivedindexbenchmark)

**効果(実測、net10 / x86-64-v4、7 ビット立った疎な ulong × 64 個):**

- 立ちビット走査: 全 64 ビットループ 1,056ns → TZCNT 方式 **141ns(0.13、7.5 倍)**
- ビット数計測: 手動ループ 854ns → `PopCount` **12.8ns(0.01、67 倍)**

**AOT:** ✅ 問題なし(対応 CPU ではハードウェア命令、未対応環境はソフトウェアフォールバック)。ただし既定の発行(x86-64-v2)では `LeadingZeroCount` に `lzcnt` を使わず、`IlcInstructionSet` を x86-64-v3 にすると 4,096 個で **1,647 → 826 ns(0.50 倍)**。`PopCount` は v2 でも `popcnt` で差がない → [測定結果](benchmarks/results/VEC-01-VectorSum.md)

**実装例:**

```csharp
// 立っているビットだけを辿る: 最下位の立ちビット位置を取得し、mask &= mask - 1 で消す
while (mask != 0UL)
{
    var bit = BitOperations.TrailingZeroCount(mask);
    ProcessSlot(bit);
    mask &= mask - 1;
}
```

**ユースケース:** ビットマップアロケータ・プールの空きスロット検索、sparse set、フラグ集計、`RoundUpToPowerOf2`(BIT-02)や `Log2` によるサイズ計算。

---

### 🔢 BIT-04: XxHash3 による汎用ハッシュ

**目的:** 非暗号ハッシュ(キャッシュキー、チェックサム、重複検出)を、自前 FNV-1a や `string.GetHashCode` ではなく最適化済み実装に任せる(`System.IO.Hashing`)。

**効果:**

- XxHash3 は長い入力でスループットが高く、`HashToUInt64` / `Hash` の静的 API で使える
- `char` 列は `MemoryMarshal.Cast<char, byte>` で byte として再解釈でき、この変換は**実測でゼロコスト**(`fixed` ポインタと差がない)。ただし `Cast` は**要素サイズが違うと長さが変わり端数を黙って切り捨てる**、かつ**アラインメント検査を行わない**(Arm で `DataMisalignedException` になりうる)ため、byte 列の長さが要素サイズの倍数であることを呼び出し側で保証する
- `string.GetHashCode` はプロセスごとにランダム化されるため、**永続化・プロセス間で安定した値が必要な場合は使えない**。XxHash3 は安定

**AOT:** ✅ 問題なし(NuGet: System.IO.Hashing)

**実装例:**

```csharp
using System.IO.Hashing;

// char 列を byte として再解釈して計算(コピーなし)
var hash = XxHash3.HashToUInt64(MemoryMarshal.AsBytes(value.AsSpan()));
```

**ユースケース:** 分散キャッシュキー、ファイル・バッファのチェックサム、シャーディング。

**使い分け:**

- 少数の既知キー集合 → BIT-01(サンプリングハッシュ)。全文を読まないぶん更に速い
- 短い ASCII トークン判定 → TXT-04(バイト列の直接比較)
- 汎用・長い入力・安定値が必要 → 本パターン

**実測結果(net10 / x86-64-v4、string.GetHashCode 比):**

| 実装 | 8 文字 | 64 文字 | 512 文字 |
|---|---|---|---|
| `string.GetHashCode`(基準) | 1.00 | 1.00 | 1.00 |
| **XxHash3(Cast 経由)** | **0.26** | **0.21** | **0.09** |
| XxHash3(fixed 経由) | 0.25 | 0.21 | 0.07 |
| FNV-1a 手書きループ | 0.45 | **1.05(❌)** | **1.53(❌)** |
| サンプリングハッシュ(BIT-01) | 0.06 | 0.008 | 0.001 |

XxHash3 は 8 文字時点で既に速く、長いほど差が開く。`MemoryMarshal.AsBytes` と `fixed` は同等(pinning が不要なぶん Cast を推奨)— ゼロコスト再解釈の確認としては十分。手書きのハッシュループ(FNV-1a)は 64 文字以降でベクトル化された BCL に負けるため、自作しない。→ [測定結果](benchmarks/results/BIT-04-XxHash3.md)

**注意:** 非暗号ハッシュのため、改ざん検知や署名には使えない。

---

### 🔢 BIT-05: 可変長キー探索の順序保存ダイジェスト

**目的:** ソート済み可変長バイトキーへの二分探索で、大半のプローブをキー本体に触れずに決着させる。各キーの先頭 8 バイトを big-endian で `ulong` に詰めると、バイト辞書順に対してこの詰め方は**順序を保存する**ため、ダイジェストが異なる限り、整数比較の結果がキー比較の結果と一致する。

**効果:**

- 1 プローブが「`ulong` の読み出し + 整数比較 1 回」になる。`SequenceCompareTo` の呼び出しもキー配列への間接参照も発生しない
- ダイジェストが一致したときにだけ、本来のバイト列比較にフォールバックする
- 表が大きいほど効く(探索が深いほど、キー本体に触れないプローブの回数が増える)。とくに miss は探索深度を最後まで歩いてキー本体を一度も必要としないため、もっとも得をする

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ ゼロ埋め + big-endian の詰め方がバイト辞書順を保存する
private static ulong GetDigest(ReadOnlySpan<byte> key)
{
    Span<byte> buffer = stackalloc byte[8];
    buffer.Clear();
    key[..Math.Min(key.Length, 8)].CopyTo(buffer);
    return BinaryPrimitives.ReadUInt64BigEndian(buffer);
}

// ソート済みキー配列と一緒に一度だけ構築しておく
var mid = (lo + hi) >>> 1;
var digest = digests[mid];
int compared;
if (digest != probeDigest)
{
    compared = digest < probeDigest ? 1 : -1;   // キー本体に触れずに決着
}
else
{
    compared = probe.SequenceCompareTo(keys[mid]);   // 同値のときだけフォールバック
}
```

**ユースケース:** ストレージエンジンの索引ブロック — ソート済みの可変長キー列への二分探索で、範囲スキャン・前方一致・後続キー探索も同じ構造を通るため順序を保たざるを得ない場面。

**実測結果(net10 / x86-64-v4、キー 64 / 256 / 1024 件):** 先頭 8 バイトで分かれるキーなら hit **0.74 / 0.68 / 0.65 倍**、miss **0.64 / 0.57 / 0.54 倍**。全キーが 8 バイトの共通接頭辞を持つ場合は符号が反転し、hit **1.31 / 1.27 / 1.30 倍**、miss **1.36 / 1.26 / 1.22 倍**。→ [測定結果](benchmarks/results/BIT-05-OrderedDigestSearch.md)

**注意点:**

- **条件付きであり、最悪ケースは「差がない」ではなく実際の悪化。** キーが 8 バイトの接頭辞を共有すると全ダイジェストが同値になり、結局フォールバックが走るので、ダイジェストは純粋な上乗せコストになって 1.2〜1.4 倍。共通の名前空間接頭辞を持つ識別子的なキーはまさにこれに該当するため、採用前に実際の接頭辞分布を測ること
- 順序が不要ならハッシュ表が二分探索に無条件で勝つので、この手法の出番はない
- キー 1 件あたり `ulong` 1 個のメモリ増、および探索のコードサイズが概ね倍(詰め処理がプローブにインライン展開される)
- 順序保存は **符号なし** big-endian に依存する。little-endian にしたり符号付き比較にすると、静かに壊れる

---

### 🔢 BIT-06: 小さな整数の組のハッシュ

**目的:** 座標や ID の組のように、中で作る小さな整数の組を辞書のキーにするとき、`HashCode.Combine` より軽い混ぜ方を使う。`readonly record struct` の既定の `GetHashCode` でそのまま足りる。

- `HashCode.Combine` は、実行ごとに変わる種と xxHash32 の混ぜ(回転と掛け算)を通る。外から来る値で衝突を狙われる辞書にはこれが要るが、中で作るキーには重い
- `record struct` の既定は、各フィールドの `EqualityComparer<T>.Default.GetHashCode` を掛けて足す形で、辞書で引く時間は手書きの `(x * 397) ^ y` と同じになる(ハッシュだけなら 0.40 ns 対 0.27 ns)
- 辞書の引き全体でも 0.52〜0.55 倍で、ハッシュの計算だけの差より小さいが残る

```csharp
// ❌ 中で作るキーにも、種つきの混ぜを毎回通す
public override int GetHashCode() => HashCode.Combine(x, y);

// ✅ 小さな整数の組なら record struct の既定で足りる
internal readonly record struct GridKey(int X, int Y);

// ✅ 手で書くなら掛けて xor
public override int GetHashCode() => unchecked((x * 397) ^ y);
```

**実測結果(net11 / x86-64-v4):**

| 混ぜ方 | ハッシュだけ | 辞書 8×8 | 辞書 64×64 |
|---|---:|---:|---:|
| `HashCode.Combine`(基準) | 1.21 ns | 3.60 ns | 4.39 ns |
| **掛けて xor `(x * 397) ^ y`** | **0.27 ns(0.22 倍)** | **1.86 ns(0.52 倍)** | **2.43 ns(0.55 倍)** |
| 掛けてずらす(64 ビットに詰めて黄金比を掛ける) | 0.39 ns(0.32 倍) | 2.16 ns(0.60 倍) | 2.66 ns(0.61 倍) |
| **`record struct` の既定** | **0.40 ns(0.33 倍)** | **1.86 ns(0.52 倍)** | **2.42 ns(0.55 倍)** |

→ [測定結果](benchmarks/results/BIT-06-HashCombine.md)

**AOT:** ✅ 問題なし

**注意:**

- **外から来る値をキーにする辞書は `HashCode.Combine` のままにする**(種が実行ごとに変わり、衝突を狙った入力を作れない)
- `x ^ y` は使わない。`x` と `y` が同じ範囲だと値が重なり、64×64 の組からは 64 種類のハッシュしか出ない
- 掛けてずらす形は、辞書では掛けて xor より遅い。2 の累乗の表で上位ビットを索引に使う(BIT-02)ときの形

---

## 🧮 VEC: SIMD・ベクトル化

### 🧮 VEC-01: 明示的 SIMD(Vector\<T\> / Vector256)

**目的:** 集計・変換・検索のデータ並列処理をハードウェア SIMD 命令で一括実行する。

**net11 での変化(net11 / net10、x86-64-v4):** `data = data[16..]` のように Slice で前に進めるチャンクループは、境界チェックと例外ヘルパーが消える(ベクタ版 119 → 98 B)。index 算術の形はむしろ net11 でチェックが 1 本戻る(157 → 170 B、時間は同じ)ので、**Slice 形のままでよい**。また、2 つの `double` を持つドメイン型を `Unsafe.BitCast` で `Vector128<double>` に載せて演算する形は、net10 ではスタックへの退避が入ってフィールドごとの演算の 7.6 倍遅い(4,447 ns)が、net11 では退避が消えて **562 ns(0.96 倍)** になる。**ドメイン型を BitCast で SIMD 演算してよいのは net11 から**。→ [測定結果](benchmarks/results/NET11-Revalidation.md#a3-sliceadvanceloopbenchmark)

**効果(実測、net11 / x86-64-v4(AVX-512)、int[4096] の合計):**

| 実装 | 時間 | 比率 |
|---|---:|---|
| **`Vector<T>`(幅非依存。256 ビット)**(基準) | **165.2 ns** | **1.00** |
| `Vector128` 明示 | 356.2 ns | 2.16 |
| `Vector256` 明示 | 168.1 ns | 1.02 |
| **`Vector512` 明示** | **80.7 ns** | **0.49** |
| `Vector256` で足し先 4 本(VEC-03) | 76.6 ns | 0.46 |
| `Vector256` + 桁あふれの検査 | 265.5 ns | 1.61 |
| `Enumerable.Sum`(BCL、ベクトル化済み。桁あふれを検査する) | 249.2 ns | 1.51 |

明示的 SIMD がスカラーループに大差で勝つこと自体は SIMD 対応 CPU なら共通で、この方針はハードウェアに依存しない(net10 の計測で、スカラーループ 826 ns に対し `Vector<T>` は 0.14 倍)。**`Vector<T>` の既定の幅は 256 ビットまで**で、AVX-512 の CPU でも int 8 レーンのまま(512 ビットは `DOTNET_MaxVectorTBitWidth=512` を設定したときだけ)。上の表の `Vector<T>` と `Vector256` は同じ 8 レーンで、時間も同じ。**AVX-512 の幅を使うには `Vector512` を明示して書く**(`Vector512.IsHardwareAccelerated` で分ける。0.49 倍)。足し先を 4 本に分ける形(VEC-03)なら、256 ビットのままで同じ所まで届く。**既定は幅非依存の `Vector<T>`** とし、幅の決め打ちはアルゴリズムが特定レーン構成を要求する場合と、AVX-512 の機で 512 ビットを使う場合に限る。→ [測定結果](benchmarks/results/VEC-03-SplitSum.md)

**AOT:** ✅ 動く。ただし幅は実行する CPU でなく発行時の `IlcInstructionSet` で決まる。x64 の既定では `Vector<T>` が 128 ビット(int 4 レーン)、`Vector256.IsHardwareAccelerated` と `Avx2.IsSupported` は `false`。AVX2 を前提にできる配布先なら `<IlcInstructionSet>x86-64-v3</IlcInstructionSet>` を指定する(対応しない CPU では起動時に止まる)。4,096 要素で既定(x86-64-v2)に対し、v3 は `Vector<T>` の合計 **0.46 倍**、`IndexOf` **0.47 倍**、`SequenceEqual` **0.48 倍**、UTF-8 の符号化 **0.50 倍**。配布先が AVX-512 に決まっているなら v4 で `IndexOf` **0.36 倍**、UTF-8 **0.48 倍**まで縮む。`IsHardwareAccelerated` ガード + スカラーフォールバックは必ず用意する → [測定結果](benchmarks/results/VEC-01-VectorSum.md)

**実装例:**

```csharp
// 幅非依存: Vector<int>.Count は実行環境で決まる(JIT は AVX2 以上で 8、AOT の既定の発行では 4)
var span = values.AsSpan();
var acc = Vector<int>.Zero;
var i = 0;
for (; i <= span.Length - Vector<int>.Count; i += Vector<int>.Count)
{
    acc += new Vector<int>(span.Slice(i, Vector<int>.Count));
}

var total = Vector.Sum(acc);
for (; i < span.Length; i++)
{
    total += span[i]; // 端数はスカラーで処理
}
```

**設計指針(重要):** まず BCL のベクトル化済み API(`Enumerable.Sum`、`IndexOf`/`SequenceEqual`、`SearchValues`、`Ascii`、`TensorPrimitives`)を探す — スカラー比 4 倍超が書かずに手に入る。自前 SIMD は「BCL に該当 API がない処理」に限定し、**幅非依存の `Vector<T>` で書く**。`Vector128/256` へ落とすのは固定幅シャッフルなど特定レーン構成をアルゴリズムが要求する場合のみ。

**ユースケース:** チェックサム・集計、独自エンコード/デコード、数値変換の一括適用。

**注意:** 端数処理・非対応 CPU フォールバックのテストを必ず用意する(Verify で全経路をスカラー実装と突き合わせる)。**`Enumerable.Sum` は桁あふれで `OverflowException` を投げ、手書きの合計は黙って回り込む**ので、置き換える前に値の範囲を確かめる。**桁あふれの検査が要るなら `Enumerable.Sum` のままにする**(手書きの `Vector256` に検査を足すと 265.5 ns で、`Enumerable.Sum` の 249.2 ns より遅い)。

---

### 🧮 VEC-02: 固定幅組み込み関数(バイトシャッフル)

**目的:** `Vector<T>` では表現できないレーン置換を `Vector128` のシャッフルで行う。VEC-01 が「固定幅へ落とすのはアルゴリズムが特定レーン構成を要求する場合のみ」と書いた、その**落とした先**。

**効果:**

- `uint` のエンディアン反転(純粋なレーン置換)でスカラーループ比 **0.46 倍**
- シャッフルが使えない場合でも `Vector<T>` の算術形(シフトとマスクで置換を組み立てる)は 0.50 倍まで到達する。ただしコードは 1.75 倍(333 vs 190 B)

**AOT:** ✅ 問題なし(`Vector128` は x64 の既定の発行でもハードウェア命令になる。`Vector256` 以上は `IlcInstructionSet` の指定が要る → VEC-01。`IsSupported` / `IsHardwareAccelerated` ガードとスカラーフォールバックを必ず用意する)

**実装例:**

```csharp
// バイト位置の入れ替えは Vector<T> では書けない。定数マスクを与えた Vector128.Shuffle を使う
private static readonly Vector128<byte> ReverseMask = Vector128.Create(
    (byte)3, 2, 1, 0, 7, 6, 5, 4, 11, 10, 9, 8, 15, 14, 13, 12);

public static void ReverseEndianness(ReadOnlySpan<uint> source, Span<uint> destination)
{
    var i = 0;
    if (Vector128.IsHardwareAccelerated)
    {
        ref var srcHead = ref MemoryMarshal.GetReference(source);
        ref var dstHead = ref MemoryMarshal.GetReference(destination);
        var lanes = Vector128<uint>.Count;
        for (; i <= source.Length - lanes; i += lanes)
        {
            var loaded = Vector128.LoadUnsafe(ref srcHead, (nuint)i);
            Vector128.Shuffle(loaded.AsByte(), ReverseMask).AsUInt32().StoreUnsafe(ref dstHead, (nuint)i);
        }
    }

    for (; i < source.Length; i++)   // 端数はスカラーで
    {
        destination[i] = BinaryPrimitives.ReverseEndianness(source[i]);
    }
}
```

**ユースケース:** エンディアン変換、ニブル展開(Hex / Base 系エンコード)、バイト単位のテーブル引き、固定パターンの並べ替え。

**net11 での変化(net11 / x86-64-v4):** 追加された portable なレーン操作 API のうち、`Vector128.ZipLower` / `ZipUpper` は `Sse2.UnpackLow` / `UnpackHigh` と**命令列が完全に一致**し、時間も同じ(21.7 vs 21.9 ns)。インターリーブはプラットフォーム固有 API から portable へ置き換えてよい。`Vector128.Reverse` を 2 回重ねたエンディアン反転は `Shuffle` と別のコード(101 vs 109 B)だが、時間は区別できない(➖誤差)。→ [測定結果](benchmarks/results/NET11-Revalidation.md#e4-vectorlaneapibenchmark)

**実測結果(net10 / x86-64-v4、`uint` × 1,021 のエンディアン反転):**

| 実装 | 時間 | 比率 | コードサイズ |
|---|---:|---|---:|
| スカラー(`BinaryPrimitives`)(基準) | 213.05 ns | 1.00 | 145 B |
| **`Vector128.Shuffle`(移植可能)** | **62.51 ns** | **0.29** | 190 B |
| `Ssse3.Shuffle`(生の ISA 組み込み関数) | 61.06 ns | 0.29 | 190 B |
| `Vector<T>` の算術形(シャッフルなし) | 93.88 ns | 0.44 | 321 B |

→ [測定結果](benchmarks/results/VEC-02-VectorShuffle.md)

**⚠️ 生の ISA 組み込み関数に落とす理由はない — そう見えた x86-64-v3 の数値はコード配置だった:**

両者は**逆アセンブリが完全一致**する(どちらも 59 命令 / 190 B、同じ `vpshufb`)。これは両機で変わらない。x86-64-v3 では 121.53 対 64.35 ns と再現性のある **1.76 倍**が出たが、原因は移植可能形のホットループが 64 バイトの命令フェッチ境界を跨いだこと(`9FBC`〜`9FD8` が `9FC0` を跨ぐ。ISA 形は `9F5C`〜`9F78` で収まる)で、バイト単位で同一の複製メソッドがそれぞれ元と同じアドレス・同じ時間を再現し、宣言順の入れ替えでは配置が動かないことも確認済み。

| | x86-64-v3 | x86-64-v4 run 1 | x86-64-v4 run 2 |
|---|---:|---:|---:|
| `Vector128.Shuffle` | 121.53 ns | 62.51 ns | 64.69 ns |
| `Ssse3.Shuffle` | 64.35 ns | 61.06 ns | 62.21 ns |
| 差 | **1.76 倍・区間非重複** | 1.02 倍・区間非重複 | **1.04 倍・区間重複** |

**この機では移植可能形の配置が良く、差は 1〜4% に収縮する(2 回目は分解すらできない)** — 異常値だったのは 121.53 ns の方であって 64.35 ns ではない。したがって**既定は移植可能な `Vector128.Shuffle`**とし、**バイト単位で同一のコード間に大きな差が出たら、引用する結果ではなく再測定すべき配置の所見として扱う**(落とし穴 10)。

**注意:**

- まず BCL のベクトル化済み API を探す(VEC-01 の設計指針)。本パターンは「BCL に該当がなく、かつ `Vector<T>` でも書けない」場合だけの選択肢
- 端数処理・非対応 CPU フォールバックのテストを必ず用意する。実装例の要素数を**ベクトル幅の倍数にしない**ことで端数経路が常に走るようにする
- `Vector128.Shuffle` はインデックスを正規化する(範囲外は 0)。定数マスクなら JIT が畳むため、この安全性はコストにならない

---

### 🧮 VEC-03: 足し先を分ける合計

**目的:** 合計を 1 つの足し先に積むと、毎回前の加算の結果を待つ。足し先を 4 つに分け、互いに待たない加算を並べて、加算の待ち時間を隠す。

- スカラーでもベクトルでも効く。`double` の合計は、1 本の足し先では加算の待ち時間で頭打ちになる
- `Enumerable.Sum` の `double` はベクトル化しない(スカラー 1 本と同じ時間)。`int` の `Enumerable.Sum` は桁あふれを検査する分だけ遅い(VEC-01)
- AVX-512 の機では、`Vector256` の 4 本が `Vector512` の 1 本と同じ所まで届く(`int` 4,096 要素で 76.6 対 80.7 ns)

```csharp
// ❌ 足し先が 1 つ: 毎回、前の加算の結果を待つ
var sum = Vector256<double>.Zero;
for (; i + width <= length; i += width)
{
    sum += Vector256.LoadUnsafe(ref start, i);
}

// ✅ 足し先を 4 つに分け、互いに待たない加算を並べる
for (; i + (width * 4) <= length; i += width * 4)
{
    sum0 += Vector256.LoadUnsafe(ref start, i);
    sum1 += Vector256.LoadUnsafe(ref start, i + width);
    sum2 += Vector256.LoadUnsafe(ref start, i + (width * 2));
    sum3 += Vector256.LoadUnsafe(ref start, i + (width * 3));
}

var total = Vector256.Sum(sum0 + sum1 + sum2 + sum3);
```

**実測結果(net11 / x86-64-v4):**

| 合計 | 64 要素 | 4,096 要素 |
|---|---:|---:|
| `int`、`Vector256` 1 本(基準) | 1.91 ns | 168.1 ns |
| **`int`、`Vector256` 4 本** | **1.57 ns(0.82 倍)** | **76.6 ns(0.46 倍)** |
| `double`、スカラー 1 本(基準) | 16.7 ns | 2,365 ns |
| `double`、スカラー 4 本 | 7.27 ns(0.44 倍) | 605 ns(0.26 倍) |
| `double`、`Vector256` 1 本 | 3.40 ns(0.20 倍) | 566 ns(0.24 倍) |
| **`double`、`Vector256` 4 本** | **2.50 ns(0.15 倍)** | **154 ns(0.07 倍)** |
| `double`、`Enumerable.Sum` | 17.0 ns(1.02 倍) | 2,365 ns(1.00 倍) |

64 要素でも速い。`double` の `Vector256` は、1 本から 4 本で 0.73 倍(64 要素)・0.27 倍(4,096 要素)。→ [測定結果](benchmarks/results/VEC-03-SplitSum.md)

**AOT:** ✅ 動く。`Vector256` を使う形は、VEC-01 の `IlcInstructionSet` の条件がそのまま付く

**注意:**

- **浮動小数点の合計は、足す順が変わると結果が変わる**(丸めの順が変わる)。前と同じビット列の結果が要るなら使わない。整数は、桁あふれの回り込みも含めて順によらず同じ結果になる
- 4 本分(`Vector256<int>` なら 32 要素)に満たない長さでは、分けたループに入らない。端数のループは 1 本のまま残す

---

## 📜 SEQ: 逐次読み書き・シーケンス処理

### 📜 SEQ-01: SpanTokenizer\<T\>

**目的:** 任意の `IEquatable<T>` 型のスパンを区切り要素で分割する汎用ゼロアロケーショントークナイザ。

**効果:**

- `string.Split` と違い配列を生成しない
- char 以外の型(int, byte など)でも同じコードが使える
- `foreach` のダックタイピングで自然な構文

**AOT:** ✅ 問題なし

**実装例:**

```csharp
foreach (var token in new SpanTokenizer<char>(line.AsSpan(), ','))
{
    // ReadOnlySpan<char> — ゼロアロケーション
}
```

**ユースケース:** CSV 解析、プロトコルヘッダ分割、コマンド引数パース。

**関連 / BCL との位置づけ:** STK-01(ref struct) + STK-03(struct iterator) + JIT-02(IEquatable 制約)の複合適用例。**.NET 9+ の `MemoryExtensions.Split` は機能的に同等のゼロアロケーション分割を提供する — .NET 9+ のみが対象なら BCL API を使えばよい。** 本実装がカタログに残る理由は、.NET 8 以前のターゲット(マルチターゲットのライブラリ)で使えること、および 4〜13% 高速・コードサイズ小(707B vs 910B)という小さいが実在する差。BCL にない機能ではなく、互換性/参考実装のパターンとして扱う。

**リポジトリ内実装:** [SpanTokenizer.cs](src/PerformancePatterns/Seq/SpanTokenizer.cs) / [テスト](tests/PerformancePatterns.Tests/Seq/SpanTokenizerTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Seq/SpanTokenizerBenchmark.cs) / [測定結果](benchmarks/results/SEQ-01-SpanTokenizer.md)

**実測結果(net10 / x86-64-v4):** `string.Split` 比で 4 トークン時 0.47 倍だが、**64 トークン時は 1.15 倍(遅い)** — 長い入力では string.Split のベクトル化走査が勝る。アロケーションは全ケースで 216B〜3,096B → **0B**。.NET 9+ の `MemoryExtensions.Split` と比べると 4〜13% 高速でコードサイズも小さい(707B vs 910B)。採用理由はアロケーション排除と短い入力であり、無条件の速度優位ではない。

**行と桁は誤りのときだけ出す(net11 / x86-64-v4、100 行の字句の切り出し):** 読みながら行と桁を数える形 1,328 ns に対し、位置だけを持つ形は **1,277 ns(0.96〜0.97 倍)**、コードも 254 → 219 B。行と桁は誤りを報告するときに、位置までの `Count('\n')` と `LastIndexOf('\n')` で出せば足りる(末尾の位置で 1 回 26.6 ns)。行頭 8 文字ほどの空白の読み飛ばしに `IndexOfAnyExcept` を使うと **3,120 ns(2.35 倍)** に遅くなるので、短い空白は 1 文字ずつ飛ばす → [測定結果](benchmarks/results/SEQ-01-SpanTokenizer.md)

---

### 📜 SEQ-02: Stream 構造体 I/O

**目的:** unmanaged 構造体を `Stream` と直接読み書きし、中間バッファ・シリアライザを排除する。

**効果:**

- 構造体のメモリレイアウトをそのままバイト列として扱うため変換コストゼロ
- ヘッダ・固定長レコードの読み書きが 1 回の I/O 呼び出しで完結

**AOT:** ✅ 問題なし

**実装例:**

```csharp
public static T Read<T>(this Stream stream) where T : unmanaged
{
    Unsafe.SkipInit(out T value);
    var span = MemoryMarshal.CreateSpan(ref Unsafe.As<T, byte>(ref value), Unsafe.SizeOf<T>());
    stream.ReadExactly(span);
    return value;
}

public static void Write<T>(this Stream stream, in T value) where T : unmanaged
{
    var span = MemoryMarshal.CreateReadOnlySpan(ref Unsafe.As<T, byte>(ref Unsafe.AsRef(in value)), Unsafe.SizeOf<T>());
    stream.Write(span);
}
```

**ユースケース:** バイナリファイルフォーマット、固定長レコード I/O、独自プロトコル。

**net11 での変化(net11 / net10、x86-64-v4):** 長さを確かめた後の `BinaryPrimitives.ReadUInt32LittleEndian(span[^4..])` のような末尾の固定幅読みは、net10 の 68 B・例外ヘルパー 2 本から **23 B・チェックなし**になり、ref で読む形(21 B)と並ぶ。Slice 形のままでよく、index 算術や ref に開く必要はない。→ [測定結果](benchmarks/results/NET11-Revalidation.md#a3-slicetailreadbenchmark)

**実測結果(net10 / x86-64-v4、16 バイト × 1024 レコード):**

| 方式 | 時間 | 比率 |
|---|---:|---|
| 書き込み: `BinaryWriter` フィールド単位 | 10,199 ns | 1.00 |
| **書き込み: `MemoryMarshal.AsBytes` 一括** | **154.0 ns** | **0.015(約 66 倍)** |
| 読み取り: `BinaryReader` フィールド単位 | 4,609 ns | 1.00 |
| **読み取り: `ReadExactly` + 一括再解釈** | **93.8 ns** | **0.020(約 49 倍)** |

**本カタログ中で最大の改善幅**。フィールド単位 I/O は呼び出しごとにバッファ境界チェックと書式処理を通るのに対し、一括再解釈は 1 回の memcpy になる。→ [測定結果](benchmarks/results/SEQ-02-StructStreamIo.md)

**注意:** メモリレイアウトがそのまま外部形式になるため、`[StructLayout(LayoutKind.Sequential, Pack = 1)]` 等でレイアウトを固定し、エンディアン・パディングを設計として明示すること。異環境互換が必要な場合は `BinaryPrimitives` による明示変換を使う。

**補足(`Unsafe.As` と `Unsafe.BitCast` の使い分け):** 上の実装例は `T` を byte 列として見る(サイズの異なる再解釈)ため `Unsafe.As<T, byte>` が正しい。一方、**同サイズの値型どうしを入れ替えるだけなら `Unsafe.BitCast` を既定にする** — 生成コードは同一でありながらサイズ不一致を拒否する。→ [測定結果](benchmarks/results/LAB-BitCast.md)

---

### 📜 SEQ-03: 遅延評価シーケンス処理(Batch / Segment / Traverse)

**目的:** シーケンス全体をマテリアライズせず、チャンク分割・階層走査を遅延評価かつ低アロケーションで行う。

**効果:**

- 入力全体の配列化・リスト化を回避し、ワーキングセットを一定に保つ
- STK-04(static ローカルメソッド iterator)との併用でクロージャアロケーションもゼロ

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 1000 件ずつまとめて処理(全体を List 化しない)
foreach (var chunk in source.Batch(1000))
{
    BulkInsert(chunk);
}

// 木構造の走査(再帰スタック・中間コレクションなし)
foreach (var node in root.TraverseDepthFirst(static x => x.Children))
{
    Visit(node);
}
```

**ユースケース:** バルク処理、ページング、木構造・グラフの走査。

**リポジトリ内実装:** [BatchExtensions.cs](src/PerformancePatterns/Seq/BatchExtensions.cs)(Span 版 = ref struct enumerator でスライスのみ、配列版 = ArraySegment 返し) / [テスト](tests/PerformancePatterns.Tests/Seq/BatchTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Seq/BatchBenchmark.cs) / [測定結果](benchmarks/results/SEQ-03-Batch.md)

**実測結果(net10 / x86-64-v4、1024 要素を 100 件ずつ):**

| 方式 | 時間 | 比率 | 割り当て | コードサイズ |
|---|---:|---|---:|---:|
| `Enumerable.Chunk`(基準) | 359 ns | 1.00 | 4,424 B | 1,769 B |
| **配列 Batch(ArraySegment)** | 266 ns | 0.74 | **0 B** | 141 B |
| **Span Batch(スライス)** | **227 ns** | **0.63** | **0 B** | 108 B |

`Chunk` はチャンクごとに新しい配列を確保してコピーする。Batch はビュー(スライス / ArraySegment)を返すだけなので、割り当てもコピーも発生しない。

**関連:** .NET 9+ の `Enumerable.Chunk` / `Index` 等の標準 API で足りる場合はそちらを優先し、割り当てが問題になる高頻度パスで本実装のようなビュー返しへ切り替える。

---

### 📜 SEQ-04: リングバッファ + 増分デリミタ探索

**目的:** ストリーミング受信(シリアル・ソケット)のレコード分割で、再スキャンとコピーを最小化する。

**効果:**

- 探索開始位置を保持して**前回スキャン済みの領域を再走査しない**(未検出時は `count - delimiter.Length + 1` まで進める)
- 折り返しのないケースでは連続領域をそのままコールバックに渡せる(**完全ゼロコピー**)。折り返し時のみ連結コピーが必要
- リングを 2 つの連続セグメントに分けて `IndexOf`(ベクトル化済み)を効かせ、境界をまたぐ候補位置だけ手動照合する

**AOT:** ✅ 問題なし

**実装例(骨格):**

```csharp
// 受信データを ArrayPool 借用のリングへ蓄積し、行が揃うたびに通知する
private int head;      // 有効データの先頭
private int count;     // 有効データ長
private int search;    // 次に走査を再開する相対位置

private bool TryReadLine(out ReadOnlySpan<byte> line)
{
    var index = IndexOfDelimiter(search);
    if (index < 0)
    {
        // 見つからなかった分は再走査しない
        search = Math.Max(0, count - Delimiter.Length + 1);
        line = default;
        return false;
    }

    line = SliceWithoutCopyIfContiguous(index);
    search = 0;
    return true;
}
```

**ユースケース:** シリアル通信の行分割、TCP のフレーミング、ログテーリング。

**関連:** より高機能な選択肢として ASY-07(System.IO.Pipelines)がある。自前リングは「依存を増やさず・固定サイズで・オーバーフロー時の破棄方針を自分で決めたい」場合に選ぶ。

**実測結果(net10 / x86-64-v4、2 KB 行 × 16 を 256 B チャンクで受信):** 毎回全域再走査 + 行ごと前方詰め 1.70 μs に対し、**増分探索 + 遅延コンパクション 1.13 μs(0.67 倍)**。どちらもゼロアロケーションで、差は「走査済みバイトを再走査しない」「データ移動を行ごとでなく必要時のみにする」ことから生じる(折り返し 2 セグメント処理は未測定、フラットバッファ形での測定)。→ [測定結果](benchmarks/results/SEQ-04-RingSplit.md)

**注意:** バッファ超過時の方針(古いデータを捨てる / 例外 / 拡張)を明示的に決める。

---

### 📜 SEQ-05: 長さ未知ストリームの読み出し(再確保コピー連鎖の排除)

**目的:** 「`MemoryStream` に溜めて `ToArray`」という形をやめる。この形はバッファが倍化するたびに再確保とコピーを払い、最後にもう一度全体をコピーし、85 KB を超えたバッファはすべて LOH に載る。代わりにプールした chunk へ読み込み、`ReadOnlySequence<byte>` として公開する。

**効果:**

- 「元データからのコピー 1 回」だけになる(再確保コピー連鎖と最終 `ToArray` の全コピーが消える)
- 単一バッファが chunk サイズを超えないため、ペイロードサイズによらず LOH を汚さない
- 消費側は `ReadOnlySequence<byte>` を相手にする。近年のパース API(`Utf8JsonReader`、`SequenceReader<T>`)は既にこれを受け取れる

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ 再確保コピー連鎖 + 最後にもう一度全コピー、しかも結果は LOH 上
using var destination = new MemoryStream();
source.CopyTo(destination);
var array = destination.ToArray();

// ✅ PipeReader が自前のプールバッファ上の ReadOnlySequence を渡してくれる
var reader = PipeReader.Create(source, new StreamPipeReaderOptions(bufferSize: 32 * 1024));
while (true)
{
    var result = await reader.ReadAsync().ConfigureAwait(false);
    Process(result.Buffer);
    reader.AdvanceTo(result.Buffer.End);
    if (result.IsCompleted)
    {
        break;
    }
}

await reader.CompleteAsync().ConfigureAwait(false);
```

**ユースケース:** 長さの分からないペイロードをストリームから引き出す場面 — リクエストボディ、BLOB 読み出し、サイズ未知のファイル。

**実測結果(net10 / x86-64-v4、256 KB):** `MemoryStream` 蓄積 + `ToArray` が 167.3 μs / **524,520 B**、Gen0/Gen1/Gen2 がいずれも 166.5 回(大きい配列が Gen2 まで生き残っている)。`PipeReader` は **57.4 μs(0.34 倍)/ 504 B**、自前のプール chunk 版 `ReadOnlySequence` ビルダーは 56.2 μs(0.34 倍)/ 64 B。→ [測定結果](benchmarks/results/SEQ-05-StreamSequence.md)

**注意点:**

- **ここでの答えは `PipeReader` であって自前ビルダーではない。** 自前版は `PipeReader` 比 0.98 倍 — 実差ではあるが 2%、対価は自分で保守することになる約 90 行のセグメントプール。シーケンスを読み取りループより長生きさせたい場合や、入力が `Stream` でない場合にだけ自前を検討する
- どの案も元データからのコピーは 1 回残る。消えるのは**追加のコピー**であって最初の 1 回ではない
- `ReadAsync` のたびに `AdvanceTo` が必要で、その後バッファは無効になる。残したいものは前進前にコピーしておく
- Pipelines の仕組みと 64KB デッドロックの注意点は [ASY-03](#-asy-03-systemiopipelines) を参照

---

### 📜 SEQ-06: Stream 派生型で上書きすべきメンバー

**目的:** `Stream` を継承する型で、既定実装がブロッキングデバイス向けに書かれているメンバーを上書きし、メモリ上のストリームが払う無駄(1 バイトの配列・中継バッファ・スレッドプール往復)を消す。

- `ReadByte` / `WriteByte` の既定実装は**呼び出しごとに 1 要素の配列**を確保して `Read` / `Write` を呼ぶ。`BinaryReader` / `BinaryWriter` の 1 バイト読み書きはこれを通る
- `CopyTo` / `CopyToAsync` の既定実装は `ArrayPool` から中継バッファを借り、**内容を 2 回コピー**して分割して書く
- `ReadAsync` / `WriteAsync` / `FlushAsync` の既定実装は、セマフォを通した上で**同期処理をスレッドプールで動かす**。完了も呼び出し側のスレッドでは起きない
- `MemoryStream` はこの 5 系統すべてを上書きしている。メモリ上のストリームを自作するなら同じ範囲が基準

```csharp
// ✅ 同期で終わる経路は完了済みタスクを返す(MemoryStream と同じ形)
public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
{
    if (cancellationToken.IsCancellationRequested)
    {
        return ValueTask.FromCanceled(cancellationToken);
    }

    Write(buffer.Span);
    return ValueTask.CompletedTask;
}
```

**実測結果(net11 / x86-64-v4、1 回あたり):** `ReadByte` が **3.12 ns・32 B → 0.42 ns・0 B**、`WriteByte` が **1.91 ns・32 B → 0.62 ns・0 B**、64 バイトの `WriteAsync` が **191.8 ns・113 B → 2.7 ns・1 B**、`FlushAsync` が **156.6 ns・65 B → 1.0 ns・0 B**、64 KB の `CopyTo` が **2,221 ns → 1,404 ns(0.63 倍)**(割り当ては写し先の分だけで、どちらも同じ)。→ [測定結果](benchmarks/results/SEQ-06-StreamOverride.md)

**注意:**

- 💥 上書きすると**例外の出方が変わる**。既定実装は破棄後の非同期呼び出しをその場で投げ、上書き版は例外を Task に入れる(`MemoryStream` と同じ)。どちらに揃えるかを決めてから上書きする
- `CopyToAsync` で**内部バッファを書き出し先の `WriteAsync` にそのまま渡すのは危険**。プールへ返した配列を相手が後で読むと、別の借り手のデータを書き出す。同期で書き終える型(`MemoryStream` など)に限って渡す
- 伸長時に借りる大きさは「必要量」と「現在の 2 倍」の大きい方にする。上限の小さい `ArrayPool` を渡されると、上限超過後は書き込みごとに全体をコピーし直す(書いた量の 2 乗に比例する)

### 📜 SEQ-07: 小さいファイルの読み込み

**目的:** 設定・テンプレート・小さなデータファイルを丸ごと読むとき、`File.ReadAllBytesAsync` の配列確保と非同期の往復を避ける。

**効果(実測、net11 / x86-64-v4、一時フォルダーのファイル、開いて全部読んで閉じる 1 回):**

| 大きさ | `ReadAllBytesAsync`(基準) | `ReadAllBytes` | プール + `FileStream` の非同期 | **プール + `RandomAccess.Read`** |
|---:|---:|---:|---:|---:|
| 1 KB | 28.5 µs・1,832 B | 13.8 µs(0.49)・1,128 B | 28.4 µs(0.99)・656 B | **14.1 µs(0.49)・80 B** |
| 16 KB | 30.6 µs・17,193 B | 14.9 µs(0.49)・16,488 B | 29.1 µs(0.95)・656 B | **14.0 µs(0.46)・80 B** |
| 256 KB | 59.8 µs・263,079 B | 83.2 µs(1.39 倍)・262,375 B | 34.6 µs(0.58)・656 B | **19.4 µs(0.32)・80 B** |

- `RandomAccess.Read` は 1 KB から `ReadAllBytes` より速く、256 KB では 0.23〜0.24 倍。16 KB の差は 3〜6%、1 KB の差は 1〜2%(測り直した 2 回。表の回は区間が重なる)。確保はどの大きさでも 80 B だけ
- `ReadAllBytes` は 16 KB までは少し遅いだけだが、256 KB では非同期版より遅い(大きな配列の確保)。**大きさで順位が変わる**
- 小さいファイルの非同期読み込みは、時間の大半が非同期の往復で、プールにしても確保が減るだけ

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 長さを聞いてプールから借り、RandomAccess.Read で位置を指定して読む
using var handle = File.OpenHandle(path);
var length = (int)RandomAccess.GetLength(handle);
var buffer = ArrayPool<byte>.Shared.Rent(length);
try
{
    var total = 0;
    while (total < length)
    {
        var read = RandomAccess.Read(handle, buffer.AsSpan(total, length - total), total);
        if (read == 0)
        {
            break;
        }

        total += read;
    }

    Parse(buffer.AsSpan(0, total));
}
finally
{
    ArrayPool<byte>.Shared.Return(buffer);
}
```

**ユースケース:** 起動時の設定・テンプレートの読み込み、要求ごとに読む小さな静的ファイル、キャッシュの読み戻し。

**注意:** `RandomAccess.Read` と `ReadAllBytes` は読み終わるまでスレッドを止める。手元のディスクのファイルに限り、ネットワーク越しのファイルや遅い装置では非同期のままにする。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/SmallFileReadBenchmark.cs) / [測定結果](benchmarks/results/SEQ-07-SmallFileRead.md)

---

## 🗃️ COL: コレクション最適化

### 🗃️ COL-01: CollectionsMarshal による内部直接アクセス

**目的:** `List<T>` / `Dictionary<TKey, TValue>` の公開 API を迂回し、内部ストレージへの Span / ref を直接取得する。

**効果(実測例):**

- `CollectionsMarshal.AsSpan(list)` で List 反復が約 2 倍(自環境 net10 実測 0.52、for/foreach とも)。`List<T>` の素の foreach / for は同速で最も遅い
- `GetValueRefOrAddDefault` で辞書の read-modify-write(`map[key]++` 相当)が 0.66 倍(自環境 net10。ハッシュ計算・探索が 2 回 → 1 回になる)
- `SetCount`(.NET 8+)+ Span 書き込みによる一括構築は Add ループ比 0.22〜0.26 倍(約 4 倍)。容量指定 Add(0.47〜0.60 倍)よりさらに 2 倍速く、成長再確保の排除でアロケーションも半減

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// List の Span 化反復
foreach (ref var item in CollectionsMarshal.AsSpan(list))
{
    item.Value++;
}

// 辞書のカウントアップ: 探索 1 回で読み書き
ref var count = ref CollectionsMarshal.GetValueRefOrAddDefault(map, key, out _);
count++;

// サイズ既知の一括構築: Add を使わず Count を確定してから Span で書く(.NET 8+)
var list = new List<int>();
CollectionsMarshal.SetCount(list, size);
var span = CollectionsMarshal.AsSpan(list);
for (var i = 0; i < span.Length; i++)
{
    span[i] = Compute(i);
}
```

**ユースケース:** 集計処理、キャッシュのヒットカウント、内部モデルの一括更新。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/CollectionsMarshalBenchmark.cs)([SetCount](benchmarks/PerformancePatterns.Benchmarks/Lab/ListSetCountBenchmark.cs)) / [測定結果](benchmarks/results/COL-01-CollectionsMarshal.md)

**注意:**

- `AsSpan` 保持中に List へ Add しない(内部配列の差し替えで Span が古い配列を指す)
- 旨味は「読み+書きの統合」にある。追加のみなら `TryAdd` と差はなく、`GetValueRefOrNullRef` + `Unsafe.IsNullRef` の存在チェックを挟むと効果が減る
- `SetCount` で拡張された領域は値型ではゼロ初期化が保証されない(旧値が見える)。読み出す前に必ず全域へ書き込む前提で使う

---

### 🗃️ COL-02: FrozenDictionary の条件付き採用

**目的:** 構築後に変化しない辞書を `FrozenDictionary` にして検索を高速化する。

**効果と適用条件(実測例):**

- 検索は**キーが 0 から連続した int か列挙なら Frozen が速い**(4〜256 件で 0.32〜0.36 倍、Native AOT で 0.49〜0.58 倍。件数によらない)。飛び飛びの値の int(16 / 256 / 1024 件で 1.04 / 1.10 / 1.12 倍、8 件で 1.28〜1.32 倍)と string キー(下の表)では速くならない。net11 で測り直した飛び飛びの int は、当たりが 0.92〜0.94 / 0.92〜0.95 / 0.94〜1.03 倍とわずかに速く(1.03 倍の 1 回は信頼区間が重なる)、**外れは 1.01〜1.03 / 1.16〜1.17 / 1.15〜1.40 倍と遅い**(16 / 256 / 4,096 件、COL-04)。組のキーは `(Type, Type?)` なら 4〜64 件で 0.36〜0.90 倍と速く、`(int, int)` は 4 件だけ 0.35〜0.74 倍(16 件以上は 0.89〜1.02 倍)。**構築は 5〜11 倍遅く**(int・列挙・組のキーは 1.9〜7.6 倍)割り当ても大きい — 起動時に一度だけ構築して読み続ける用途限定。`FrozenSet<string>` も当たりの検索は `HashSet<string>` と変わらない(0.94〜1.06 倍)
- キー集合によっては検索も逆転する(実測例: enum 名 64 件で Dictionary より 1.15〜1.31 倍遅い)。採用前に実データで計測する

**net11 での再検証(net11 / net10、x86-64-v4):** 構築は net11 でも安くならない。`Dictionary` に対する構築比は net10 の 9.4 / 7.6 / 5.4 倍に対して net11 は 10.7 / 8.3 / 5.5 倍(16 / 256 / 1024 件)で、確保は同じバイト数。net11 の事前サイズ確保(#128300)が効くのは、件数の分かる `KeyValuePair` の列をセレクタなしで渡す形だけ(4,096 件で 803 → 495 KB、0.88 倍)で、セレクタ付きの形は net10 から既に同じ確保量、件数の分からない列挙には効かない。採用条件は変わらない。→ [測定結果](benchmarks/results/COL-02-FrozenCondition.md)

**実測結果(net10 / x86-64-v4、string キー、非インターンのプローブ):**

| 観点 | 16 件 | 256 件 | 1024 件 |
|---|---|---|---|
| 構築(Frozen / Dictionary) | **10.0 倍**(817 vs 82 ns) | **8.5 倍**(11,091 vs 1,309 ns) | **5.3 倍**(32.5 vs 6.2 μs) |
| 構築の割り当て | 4.25 倍 | 4.25 倍 | 3.95 倍(122 KB) |
| 検索(Frozen / Dictionary) | 1.07 | 0.97(➖誤差) | **1.19(❌ 実差で遅い)** |

**string キーではどのサイズでも検索側に測定可能な利得がなく、1024 件では Frozen の検索が実差で遅い。** 規模を上げてもトレードオフは改善せず、5〜10 倍の構築コストは償却されない。採用は「実データで検索勝ちを実測できた場合」に限る。既知キー集合の名前解決なら COL-04(サンプリングハッシュ表、Dictionary 比 0.60〜0.76 倍)の方が確実。不採用側の一般記録は R-08。→ [測定結果](benchmarks/results/COL-02-FrozenCondition.md)
- `Type` キーの辞書では専用実装(TYP-01 系の型スロット、またはオープンアドレスの型ハッシュマップ)が FrozenDictionary の約 3 倍速い
- Native AOT では、4 件の `(Type, Type?)` のキーで Frozen が遅い(当たり 1.00 倍、外れ 1.71 倍)。16 件以上は AOT でも 0.77〜0.87 倍。AOT では `(Type, Type?)` のキーの `Dictionary` 自体も JIT の約 4 倍遅い(1,024 回で 18〜33 μs と 4.6〜7.4 μs)→ [測定結果](benchmarks/results/COL-02-FrozenCondition.md)
- `ReadOnlyDictionary` ラッパーはラップ分だけ確実に遅くなる(不変性の表明には `FrozenDictionary` か `IReadOnlyDictionary` 公開を使う)

**AOT:** ✅ 問題なし

**ユースケース:** 設定テーブル、キーワード辞書、静的マッピング。

---

### 🗃️ COL-03: GetAlternateLookup による Span キー検索

**目的:** `Dictionary<string, TValue>` を `ReadOnlySpan<char>` のまま検索し、キーの `ToString()` アロケーションを排除する(.NET 9+)。

**効果(実測例):** `span.ToString()` してから引く実装は 2.4〜3.1 倍遅く必ずアロケートする。AlternateLookup は string キー検索とほぼ同速(1.05〜1.21 倍)でアロケーションゼロ。

**AOT:** ✅ 問題なし

**実装例:**

```csharp
private readonly Dictionary<string, int> map = new(StringComparer.Ordinal);
private readonly Dictionary<string, int>.AlternateLookup<ReadOnlySpan<char>> lookup;

public Resolver()
{
    lookup = map.GetAlternateLookup<ReadOnlySpan<char>>();
}

public bool TryResolve(ReadOnlySpan<char> name, out int value)
    => lookup.TryGetValue(name, out value);
```

**ユースケース:** パーサーのキーワード解決、プロトコルヘッダ解決、`ReadOnlySpan<char>` を受けるすべての名前引き API。

**実測結果(net10 / x86-64-v4、COL-04 の測定に含まれる):** Span キーの AlternateLookup は string キー直引きの 1.04〜1.08 倍(4 / 16 / 32 件)。**span しか手元にない場面で `ToString()` の確保(+コピー)なしに引ける**ことが価値であり、既知キー集合ならサンプリングハッシュ表(COL-04)が AlternateLookup の 0.59〜0.71 倍でさらに速い。→ [測定結果](benchmarks/results/COL-04-SampledNameTable.md)

**注意:** comparer が `IAlternateEqualityComparer` を実装している必要がある(既定の string comparer / `StringComparer.Ordinal(IgnoreCase)` は対応済み)。`FrozenDictionary` / `HashSet` にも同 API がある。

---

### 🗃️ COL-04: 少数要素ルックアップの戦略選択

**目的:** 要素数・キーの性質・アクセスパターンに応じて、辞書 / 線形探索 / 分岐チェーン / ハッシュ switch を選び分ける。

**知見(実測例):**

- 〜8 件程度: `string.Equals` の if 連鎖が最速級(enum 名解決で `Enum.TryParse` 比 0.17 倍)。小規模では配列の線形探索も辞書より速い
- 十数件〜: サンプリングハッシュ switch(BIT-01)が安定して速い。ただし `Column0`〜`Column63` のように連番の付いた名前は、当たりは 64 個から、外れは 32 個でも `Dictionary` の方が速い(BIT-01)。Equals 連鎖は「宣言順どおりのアクセス」では速いが、逆順・部分アクセスでは 3〜5 倍劣化する — 平均ではなくアクセス形状への安定性で選ぶ
- FrozenDictionary はこの規模(〜32 件)では最速になりにくい(実測でどのカラム数でも最速にならなかった。文字列のキーの話で、0 から連続した int・列挙のキーなら Frozen が `Dictionary` の 0.32〜0.36 倍 → COL-02)
- ばらばらの値の int のキー: 件数の 2 倍の大きさの表を線形探索で引く自作表(索引は掛けてずらす、BIT-02)は、当たりが `Dictionary` の **0.47〜0.48 / 0.55〜0.57 / 0.49〜0.50 倍**(16 / 256 / 4,096 件)。外れは 16 件で 0.77〜0.78 倍だが、256 件・4,096 件では 1.07〜1.11 倍・1.05〜1.06 倍と遅い。外れの多い使い方なら `Dictionary` のまま → [測定結果](benchmarks/results/LAB-HashTableDesign.md)
- `FrozenSet<string>` の `Contains` は外れが速くなる件数がある(`HashSet<string>` に対し 4 件 0.52 倍・64 件 0.66 倍、16 件 1.06 倍・256 件 1.22 倍)。当たりは 0.94〜1.06 倍で、構築込みでは 16 件以上で 2.9〜7.4 倍遅い。集合がコンパイル時に決まるなら `switch`(4 件なら `||` の列も同じ)が当たりで 0.29〜0.63 倍(外れは 64 件以上で並ぶか遅い)→ [測定結果](benchmarks/results/COL-02-FrozenCondition.md)

**AOT:** ✅ 問題なし

**ユースケース:** Source Generator が生成する名前→インデックス解決(DB カラム、プロパティ名、enum 名)、プロトコルのヘッダディスパッチ。

**設計指針:** 生成コードなら要素数が生成時に分かるため、件数に応じて Equals 連鎖(小)/ ハッシュ switch(中〜)を出し分けるのが理想。サンプリングハッシュの表は、使われるバケットの数と当たり 1 回の比較回数を実際のキーで数えてから使う(BIT-01 の注意)。

**キー集合がコンパイル時に確定しているなら、まず素の `switch` を書く**(64 件までは本表のどの実装より速い)→ [TXT-10](#-txt-10-文字列判定の-switch-集約)。本パターンを使うのは **64 件超 / 集合が実行時にしか確定しない / コードサイズが制約になる**場合。

**リポジトリ内実装:** [SampledNameTable.cs](src/PerformancePatterns/Col/SampledNameTable.cs)(BIT-01 のハッシュ + BIT-02 の掛けてずらす索引 + バケット内 Ordinal 確定) / [テスト](tests/PerformancePatterns.Tests/Col/SampledNameTableTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Col/SampledNameTableBenchmark.cs) / [測定結果](benchmarks/results/COL-04-SampledNameTable.md)

**実測結果(net10 / x86-64-v4、名前解決を要素数別に):**

| 実装 | 4 件 | 16 件 | 32 件 |
|---|---|---|---|
| `Dictionary`(string キー、基準) | 1.00 | 1.00 | 1.00 |
| 線形探索 | 0.63 | 1.69(❌) | 3.10(❌) |
| サンプリングハッシュ表 | **0.65** | **0.63** | **0.76** |
| `Dictionary` AlternateLookup(Span キー基準) | 1.00 | 1.00 | 1.00 |
| `FrozenDictionary` AlternateLookup | 1.09 | 0.86 | 0.87 |
| **サンプリングハッシュ表(Span キー)** | **0.62** | **0.59** | **0.71** |

サンプリングハッシュ表は全サイズで安定して速く、Span キー比較では FrozenDictionary にも勝る。線形探索は 4 件では同等だがそれ以上で急速に劣化する。コードサイズも 773〜796 B と、Dictionary(1.2〜1.5KB)・Frozen(約 2.0KB)より小さい。

---

### 🗃️ COL-05: IEnumerable 引数の具象型ディスパッチ

**目的:** `IEnumerable<T>` を受ける API の内部で実行時型を判定し、`List<T>`(および必要に応じて `T[]`)を Span パスへ逃がす(LINQ 内部の定石)。

**効果(実測、net10 / x86-64-v4、1024 要素の合計)— 適用範囲は狭く、当てはまる場面に限って採用する:**

- **効く場面: `List<T>` 主体の入力(CollectionsMarshal.AsSpan 分岐で 0.83 倍)と AOT ビルド**(動的 PGO がなく、List 分岐も配列分岐もランタイムが肩代わりしてくれない)
- それ以外では効かない: 配列ソースは JIT 下で利得なし(213.8 vs 209.8ns — ガード付き脱仮想化が既に特殊化)、**遅延イテレータソースは使われない型テスト分 1.13 倍を払う**(486.7 vs 552.0ns、信頼区間非重複)
- 目安: 呼び出し元が List を渡すと分かっているホット API、または AOT 対象に適用する。汎用の IEnumerable 引数へ無差別に撒かない
- **`IList<T>` で分岐すると適用範囲が広がる。** `Collection<T>` / `ObservableCollection<T>` / `ImmutableList<T>` は列挙子が箱に入り呼び出しごとに 40〜72 B 確保する(`List<T>` と `T[]` は net10 の JIT が箱を消すので 0 B)。参考実測(Zen 3 機)では 3 要素の `Collection<T>` の検索が **28.1 ns・40 B → 13.5 ns・0 B**、100 要素の `ObservableCollection<T>` が **1,006 → 559 ns**、`ImmutableList<T>` は添字が O(log n) でも **2,165 → 1,128 ns**。`HashSet<T>` は `IList<T>` でないので変わらない
- 💥 添字で回すと、述語の中で元のコレクションを書き替えたときの `InvalidOperationException` が出なくなる(`List<T>.Find` / `Exists` / `TrueForAll` と同じ扱いになる)

**AOT:** ✅ 問題なし。AOT には実行時プロファイル由来の devirtualization がないため、**配列分岐も含めて JIT 環境より価値が高い**

**実装例:**

```csharp
public static int Sum(IEnumerable<int> source)
{
    if (source is int[] array)          // net10 JIT では利得なしだが AOT・保険として害もない
    {
        return SumSpan(array);
    }

    if (source is List<int> list)       // net10 でも約 1.8 倍
    {
        return SumSpan(CollectionsMarshal.AsSpan(list));
    }

    var total = 0;
    foreach (var value in source)       // フォールバック(型チェックのペナルティは実測ゼロ)
    {
        total += value;
    }

    return total;
}
```

**ユースケース:** コレクションユーティリティ、シリアライザ・マッパーの入力受け取り、LINQ 風演算子。

**関連:** 事前容量確保には `TryGetNonEnumeratedCount`(.NET 6+)で同じ分岐思想を適用できる(列挙せずに件数取得 → `new List<T>(count)` / COL-01 SetCount へ接続)。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/EnumerableDispatchBenchmark.cs) / [測定結果](benchmarks/results/COL-05-EnumerableDispatch.md)

---

### 🗃️ COL-06: コレクション変換の形状特化

**目的:** コレクション変換(map / copy)で、変換先の確保とコピーの方式を「入力の形状」と「出力の型」に合わせて最適化する。

**効果:**

- 件数が分かるなら容量を事前確保して成長再確保を消す(`TryGetNonEnumeratedCount` / `ICollection<T>.Count`)
- `ImmutableArray` は件数既知なら `CreateBuilder(count)` + **`MoveToImmutable()` で最終コピーを省ける**(`ToImmutable()` はコピーが入る)
- 既存インスタンスへ詰め直す場合は `EnsureCapacity` + `Clear()` で**確保済み容量を保ったまま再利用**できる(`Clear` は容量を維持するため 2 回目以降は無確保)
- 具象型(`List<T>` / `HashSet<T>`)と分かっているならインターフェース経由にせず具象のまま呼ぶ(脱仮想化・インライン化が効く)
- 非ジェネリックの `ICollection.CopyTo(Array, int)` を実装するなら、中の `List<T>` の `((ICollection)list).CopyTo(array, index)` に任せる(`ToArray()` を挟むと一時配列が残る)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 件数既知 → 容量確保 + SetCount + Span 直書き(COL-01)
var list = new List<TDestination>(count);
CollectionsMarshal.SetCount(list, count);
var destination = CollectionsMarshal.AsSpan(list);
for (var i = 0; i < source.Length; i++)
{
    destination[i] = Convert(source[i]);
}

// ✅ ImmutableArray は件数既知なら MoveToImmutable でコピーを省く
var builder = ImmutableArray.CreateBuilder<T>(count);
// ... 全要素を Add ...
var immutable = builder.MoveToImmutable();

// ✅ 既存コレクションの再利用(容量を保ったまま詰め直す)
existing.Clear();
existing.EnsureCapacity(count);
```

**ユースケース:** オブジェクトマッパー、DTO 変換、生成コードのコレクション変換部。

**関連:** 入力形状の判定は COL-05(具象型ディスパッチ)、要素書き込みは COL-01(SetCount + AsSpan)。

**実測結果(net10 / x86-64-v4):**

ImmutableArray 構築(16 要素):

| 方式 | 時間 | 割り当て |
|---|---:|---:|
| **配列から `ToImmutableArray()`** | **4.0 ns** | 88 B |
| Builder + `ToImmutable()` | 14.3 ns | 176 B |
| Builder + `MoveToImmutable()` | 11.3 ns | 88 B |

**連続領域(配列/Span)が既にあるなら `ToImmutableArray()` の一括コピーが圧勝**(Builder の要素ごと Add がボトルネック)。Builder は「要素が 1 個ずつしか得られない」場合の手段であり、そのときは `MoveToImmutable` で割り当てが半減する(176 B → 88 B)。

List 詰め直し(16 要素 / 256 要素):

| 方式 | 16 要素 | 256 要素 | 割り当て |
|---|---|---|---|
| `new List()`(容量なし、基準) | 1.00 | 1.00 | 216 B / 2,232 B |
| `new List(capacity)` | 0.51 | 0.81 | 約半減 |
| 再利用(Clear + EnsureCapacity) | 0.63 | 0.70 | **0 B** |
| **再利用 + SetCount + Span 直書き(COL-01)** | **0.19** | **0.26** | **0 B** |

非ジェネリックの `CopyTo(Array, int)`(net11、4 / 16 / 256 要素): `ToArray()` を挟む形 5.19 / 6.60 / 35.7 ns・40〜1,048 B → **`ICollection.CopyTo` に任せる形 2.88 / 2.97 / 9.19 ns・0 B(0.56 / 0.45 / 0.26 倍)**

→ [測定結果](benchmarks/results/COL-06-CollectionConvert.md)

**注意:** `MoveToImmutable` は **Count と Capacity が完全一致している必要**がある(不足・超過で例外)。件数が確定しない場合は `ToImmutable()` を使う。非ジェネリックの `CopyTo` を `List<T>` に任せると、多次元の配列は `RankException`、要素の型が合わない配列は `ArrayTypeMismatchException` から、どちらも `ArgumentException` に変わる(BCL のコレクションと同じ)。

---

### 🗃️ COL-07: GetValueRefOrNullRef による存在確認つき ref 取得

**目的:** 「あれば更新、なければ何もしない」という辞書操作を、ハッシュ探索 **1 回**で済ませる。COL-01 の `GetValueRefOrAddDefault`(挿入も行う形)に対する、**挿入しない**版。

**効果:**

- 更新経路が `TryGetValue` + インデクサ書き戻し(探索 2 回)に対して **0.44〜0.59 倍**
- **コードサイズが 8,270 → 1,080 B。** インデクサの setter は挿入経路(`TryInsert` / `Resize` / ハッシュヘルパー)ごと呼び出し側へ展開されるが、ref を返す形はそれを必要としない
- 効いているのは値のコピー削減ではなく**探索の 1 回化**(8 バイト値でも 32 バイト値でも比率が同じ)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ 探索 2 回。しかもインデクサ setter が挿入経路ごとインライン展開される
if (map.TryGetValue(key, out var value))
{
    map[key] = value + 1;
}

// ✅ 探索 1 回。既存スロットへの ref を受けてその場で更新する
ref var slot = ref CollectionsMarshal.GetValueRefOrNullRef(map, key);
if (!Unsafe.IsNullRef(ref slot))
{
    slot++;
}
```

**ユースケース:** ヒットカウント・統計の加算、既存エントリだけを対象にした一括更新、キャッシュのタイムスタンプ更新。

**実測結果(net10 / x86-64-v4、1,024 件の辞書に 256 回プローブ):**

| プローブ | 方式 | 時間 | 2 プローブ形との比 | コードサイズ |
|---|---|---:|---|---:|
| 全ヒット | `TryGetValue` + インデクサ更新 | 3.769 μs | 1.00 | **8,351 B** |
| 全ヒット | **`GetValueRefOrNullRef` 更新** | **1.654 μs** | **0.44** | **1,155 B** |
| 半分ミス | `TryGetValue` + インデクサ更新 | 2.286 μs | 1.00 | 8,124 B |
| 半分ミス | **`GetValueRefOrNullRef` 更新** | **1.347 μs** | **0.59** | 967 B |
| 32 バイト値 | `TryGetValue` + インデクサ更新 | 3.552 μs | 1.00 | 3,364 B |
| 32 バイト値 | **`GetValueRefOrNullRef` 更新** | **1.809 μs** | **0.51** | 1,159 B |

**読み取り経路の利得は「スロットから読むフィールド 1 つにつきメモリオペランド 1 つ分」** — ref 形は `add rsi,[r13]` でスロットを直読みし、`TryGetValue` 形は `mov` + `add` を出す。したがって 1 フィールドの読み出しは両機とも引き分け(0.99〜1.04 倍、信頼区間重複、2 回測定)だが、32 バイト値から 2 フィールド読む形は **x86-64-v4 で 0.93〜0.94 倍**(2 回とも区間非重複)、x86-64-v3 では 1.00 倍だった。**値のサイズではなくフィールド読み出し数で判断する** — 古いコアでの「差なし」は決着ではなく未分解として扱うこと。→ [測定結果](benchmarks/results/COL-07-ValueRefLookup.md)

**注意:**

- **読み取りだけなら `TryGetValue` のままでよい。** 本パターンの利得は read-modify-write の統合にある
- ref を保持している間に辞書を変更しない(内部配列の差し替えで ref が古い領域を指す。COL-01 と同じ制約)
- 挿入も必要なら `GetValueRefOrAddDefault`(COL-01)。「なければ挿入」と「なければ何もしない」で API を使い分ける
- `ContainsKey` + インデクサの形は探索 2 回になるうえ、アナライザ(CA1854)が拒否する。比較対象にすらならない

---

### 🗃️ COL-08: 不在のキャッシュと空結果の共有

**目的:** 問い合わせの**失敗(登録なし・該当なし)もキャッシュする**ことで、外れるたびに走るロック・型メタデータのコピー・空インスタンスの確保を消す。

- ヒットだけをキャッシュする実装は、外れるたびに全コストを払う。`serviceType.GenericTypeArguments[0]` は呼び出しごとに配列をコピーし、`Array.CreateInstance(elementType, 0)` は毎回別の空配列を返す
- 成立条件は、不在が**後から変わらない**こと。登録が作成後に固定される容器では、覚えた空結果は古くならない
- 毎回同じ空インスタンスを返すようになるので、`ReferenceEquals` で区別していた呼び出し側には動きの変化になる(長さ 0 の配列は書き換えられないので実害はない)
- 代償は**キーごとの初回**。スナップショットを差し替える形では、新しいキーごとに辞書をコピーする

```csharp
// ❌ 外れると毎回ロックに入り、空配列を作って捨てる
lock (sync)
{
    return Array.CreateInstance(serviceType.GenericTypeArguments[0], 0);
}

// ✅ 空結果もスロットに載せ、2 回目からロックなしで返す
lock (sync)
{
    // ロックの中で引き直し、同時の初回を 1 つにまとめる
    if (slots.TryGetValue(serviceType, out var raced))
    {
        return raced;
    }

    // …作って slots の写しに載せ、差し替える
}
```

**実測結果(net11 / x86-64-v4):** 未登録の 2 回目以降が **63.1 ns・56 B → 4.4 ns・0 B(0.07 倍)**で、登録済みのヒット(4.5 ns)と同じ経路になる。代償は初回で、20 種を 1 回ずつ引くと **1,477 ns・1,688 B → 2,762 ns・13,168 B(1.87 倍)**。キーごとの初回の上乗せ(約 64 ns)と 2 回目以降の節約(約 59 ns)がほぼ等しく、**同じキーを 2 回引けば元が取れる**。ロック競合は別環境(Zen 3 機・実運用ライブラリ)の値で、4 スレッドで 300 ms 回し続けると **2,477 回 → 1 回**(スループットは 114 万回 → 1 億 2,920 万回)。→ [測定結果](benchmarks/results/COL-08-NegativeCache.md)

**注意:**

- 不在が変わりうる(登録を後から足せる)なら使えない。世代番号やスナップショットの入れ替えで無効化できる形にする
- ロックの中で**もう一度スナップショットを引く**。これを省くと、同時の初回がそれぞれ別の空インスタンスを載せる(8 スレッドの再現で 1,871/2,000 回が 2 つ以上に分かれた)
- 問い合わされるキーの種類が無限に増える入口(外部入力から型名を受けるなど)では、覚える側が漏れになる。キーの集合が閉じていることを確かめる

---

### 🗃️ COL-09: 上位 N 件は大きさを決めたヒープで

**目的:** 多くの要素から上位 N 件だけを取るとき、全体を写して並べ替えず、N 件の最小ヒープに「今の N 位より大きいものだけ」を入れる。

- `OrderByDescending(…).Take(n)` は、要素と鍵の写しを全体の長さで作る(10 万件で 2.0 MB)。写して `Sort` する形は全体を並べるのでさらに遅い
- 標準の `PriorityQueue<TElement, TPriority>(n)` で足りる。満ちたら `TryPeek` で最小と比べ、大きいときだけ `DequeueEnqueue` する
- 手書きの配列ヒープ(`SiftDown` だけ)は確保が `T[n]` 1 つで、`PriorityQueue` に対し、ばらばらの並びで 0.76〜1.07 倍、昇順で 1.05〜1.85 倍

```csharp
// ❌ 全体を写して並べ、先頭だけ使う
var top = items.OrderByDescending(static x => x.Score).Take(n).ToArray();

// ✅ n 件の最小ヒープに、今の n 位より大きいものだけを入れる
var queue = new PriorityQueue<ScoredItem, double>(n);
foreach (var item in items)
{
    if (queue.Count < n)
    {
        queue.Enqueue(item, item.Score);
    }
    else if (queue.TryPeek(out _, out var lowest) && (item.Score > lowest))
    {
        queue.DequeueEnqueue(item, item.Score);
    }
}
```

**実測結果(net11 / x86-64-v4、ばらばらの並び):**

| 件数・取る数 | `OrderBy.Take`(基準) | 写して並べ替え | **`PriorityQueue`** | 手書きのヒープ |
|---|---:|---:|---:|---:|
| 1,000・10 | 3.41 µs・20,392 B | 12.2 µs(3.57 倍) | **0.87 µs(0.26 倍)・336 B** | 0.66 µs(0.19 倍)・104 B |
| 1,000・100 | 5.10 µs・21,112 B | 12.5 µs(2.45 倍) | **3.62 µs(0.71 倍)・2,496 B** | 3.87 µs(0.76 倍)・824 B |
| 10 万・10 | 1,456 µs・2.0 MB | 8,402 µs(5.79 倍) | **89.4 µs(0.06 倍)・336 B** | 86.3 µs(0.06 倍)・104 B |
| 10 万・100 | 1,389 µs・2.0 MB | 8,344 µs(6.01 倍) | **105.6 µs(0.08 倍)・2,496 B** | 96.4 µs(0.07 倍)・824 B |

取る側へ並んだ入力(昇順。来るたびに入れ替わる)では、ほとんどの組で基準より遅い:

| 件数・取る数 | `OrderBy.Take`(基準) | `PriorityQueue` | 手書きのヒープ |
|---|---:|---:|---:|
| 1,000・10 / 100 | 3.42 / 3.80 µs | 1.65 / 2.64 倍 | 1.77 / 2.89 倍 |
| 10 万・10 / 100 | 584 / 588 µs | 0.97 / 2.12 倍 | 1.03 / 3.93 倍 |

→ [測定結果](benchmarks/results/COL-09-TopK.md)

**AOT:** ✅ 問題なし

**注意:**

- **入力が取る側へ並んでいる(昇順の列から大きい方を取る)なら `OrderBy.Take` のまま**。並びが分からない入力では `PriorityQueue` を既定にし、手書きのヒープはその差まで取りたい所だけにする
- `Dequeue` は小さい順に出るので、結果の配列は後ろから埋める
- 同点があるとき、どれを残すかと並び順は、`OrderByDescending` の安定な順と揃わない

### 🗃️ COL-10: 時刻印による LRU

**目的:** 当たりの多いキャッシュの LRU を、要素ごとの時刻印(増え続ける番号)で表し、当たりのたびの連結リストの付け替えをなくす。

**効果(実測、net11 / x86-64-v4、`Dictionary` + `LinkedList` の LRU を基準に):**

| 操作 | 連結リスト | 時刻印、全部見る | 時刻印、8 個だけ見る |
|---|---:|---:|---:|
| 当たり(1,024 件) | 11.77 ns | **2.25 ns(0.19)** | 同じ |
| 満杯での追加(128 件) | 13.65 ns・48 B | 44.05 ns・0 B(3.23 倍) | 50.92 ns・0 B(3.73 倍) |
| 満杯での追加(1,024 件) | 14.44 ns・48 B | 247.4 ns・0 B(17.1 倍) | **47.57 ns・0 B(3.29 倍)** |

- 当たりは 0.19 倍。追加は確保が消えるが、追い出す要素を探すぶん遅い
- **当たりが追加よりずっと多い使い方に限る。** 当たり 1 回で 9.5 ns 得をし、追加 1 回で 33 ns(8 個だけ見る形)損をするので、当たりが追加の 4 倍あれば元が取れる
- 全部見る形は件数に比例して遅くなる。件数が大きいなら 8 個だけ見る

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 当たりは時刻印を書くだけ。連結リストの付け替えをしない
public bool TryGet(int key, out int value)
{
    ref var index = ref CollectionsMarshal.GetValueRefOrNullRef(map, key);
    if (Unsafe.IsNullRef(ref index))
    {
        value = 0;
        return false;
    }

    stamps[index] = ++clock;
    value = values[index];
    return true;
}

// 満杯での追加: 8 か所だけ見て、時刻印の最も古いものを追い出す
var index = random.Next(capacity);
for (var i = 1; i < 8; i++)
{
    var candidate = random.Next(capacity);
    if (stamps[candidate] < stamps[index])
    {
        index = candidate;
    }
}
```

**ユースケース:** 解析結果・変換結果のキャッシュ、接続やハンドルの再利用、読みの多いメタデータのキャッシュ。

**注意:** 8 個だけ見る形は正確な LRU ではない(古い方から 8 番目以内とは限らないものを追い出すことがある)。追い出す順を厳密に守る必要があるなら連結リストのまま。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/LruTouchBenchmark.cs) / [測定結果](benchmarks/results/COL-10-StampedLru.md)

---

## 🔤 TXT: 文字列・フォーマット

### 🔤 TXT-01: ルックアップテーブルによる整形・変換

**目的:** 数値→文字列(10 進 2 桁、Hex 等)の整形を、事前計算テーブルからのコピーに置き換える。

**効果(実測例):** DateTime の固定書式(`yyyyMMddHHmmss`)UTF-8 化で、2 桁テーブル方式は `ToString` + `Encoding.GetBytes` の約 1/3 の時間(0.34 倍)。`Utf8Formatter.TryFormat` よりさらに約 2 倍速い。

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 00〜99 の 2 桁 ASCII を静的テーブル化(byte[100 * 2])
private static readonly byte[] DigitTable = CreateDigitTable();

[MethodImpl(MethodImplOptions.AggressiveInlining)]
private static void Write2(Span<byte> destination, int value)
    => DigitTable.AsSpan(value * 2, 2).CopyTo(destination);

// 変換テーブルは u8 リテラルでアセンブリのデータセクションを直接参照(配列確保なし)
private static ReadOnlySpan<byte> HexTable => "0123456789ABCDEF"u8;
```

**ユースケース:** 日時・数値の固定書式化、Hex/Base 系エンコーダ、プロトコル定数出力。

**補足:** `static ReadOnlySpan<byte>` プロパティ + u8 リテラル(または `new byte[] {...}` 直返し)はコンパイラがデータセクション直参照に変換するため、静的テーブルの定義方法として常にこれを既定とする。

**注意(アクセス幅を変えてはいけない):** 既存テーブルを u8 リテラル化するときは、**読み出し幅が変わらないか**を必ず確認する。`ushort[100]` の 2 桁ペアテーブル(上位=十の位・下位=一の位)を 200 バイトの u8 テーブルに置き換えると、**1 回の 2 バイト読みが 2 回の 1 バイト読み + 添字の 2 倍算**に変わる。実測では短い数値では差が出ないが、桁数が増えると内側ループのコストが効いて **1.11 倍の劣化**になった(`FormatInt32` の `Int32.MaxValue` で 7.751 → 8.636 ns)。

読み出し幅を保ったまま静的配列の `fixed` ピン留めだけを外したい場合は、u8 リテラルではなく **`MemoryMarshal.GetArrayDataReference`** を使う。同じ実測で 4.861 → **4.386 ns(0.90 倍、信頼区間非重複)**。u8 リテラル化が効くのは `FastDateTimeByteHelper` のように**元からバイト単位で読んでいる**テーブルに限る。→ [R-09](docs/rejected-patterns.ja.md)

**リポジトリ内実装:** [Utf8DateTimeFormatter.cs](src/PerformancePatterns/Txt/Utf8DateTimeFormatter.cs) / [テスト](tests/PerformancePatterns.Tests/Txt/Utf8DateTimeFormatterTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Txt/Utf8DateTimeFormatterBenchmark.cs) / [測定結果](benchmarks/results/TXT-01-Utf8DateTimeFormatter.md)

**net11 での変化(net11 / net10、x86-64-v4):** Base64 型の `((a & 0x3) << 4) | (b >> 4)` のようにビット演算で作った添字は、表の長さ(64)未満と証明されて境界チェックが消える(97 → 80 B、0.88 倍)。表引きのために unsafe へ開く必要はない(BIT-03 と同じ)。→ [測定結果](benchmarks/results/NET11-Revalidation.md#a4-bitderivedindexbenchmark)

**実測結果(net10 / x86-64-v4、yyyyMMddHHmmss):** `ToString` + `Encoding.GetBytes` 比で 0.41 倍(約 2.5 倍高速)・56B → 0B、コードサイズ約 10KB → 0.9KB。`DateTime.TryFormat` + エンコードは `ToString` 比 0.90 倍と小幅な改善で、テーブル方式はそのさらに約 2.2 倍速い。

---

### 🔤 TXT-02: 文字列構築の stackalloc ファースト化

**目的:** 短命の文字列組み立てを、stackalloc 初期バッファ + プールフォールバック方式に置き換える。

**効果(実測例):** 32 文字 × 4 連結で、容量指定なし `StringBuilder` 53.4ns に対し、容量指定 19.7ns(2.7 倍)、ValueStringBuilder / pooled builder / stackalloc 付き補間ハンドラ 13.2〜13.7ns(約 4 倍)。

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 補間文字列ハンドラに stackalloc 初期バッファを渡す
var handler = new DefaultInterpolatedStringHandler(0, 0, null, stackalloc char[128]);
handler.AppendLiteral(name);
handler.AppendFormatted(value);
var result = handler.ToStringAndClear();
```

ValueStringBuilder(stackalloc 初期バッファ + ArrayPool 拡張の ref struct)は BCL 内部実装と同型で、BUF-03 / BUF-05 の文字列特化形として自前実装する価値がある。

**リポジトリ内実装:** [ValueStringBuilder.cs](src/PerformancePatterns/Txt/ValueStringBuilder.cs) / [テスト](tests/PerformancePatterns.Tests/Txt/ValueStringBuilderTest.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Txt/ValueStringBuilderBenchmark.cs) / [測定結果](benchmarks/results/TXT-02-ValueStringBuilder.md)

**実測結果(net10 / x86-64-v4、24 文字 × 4 連結):** 容量指定なし `StringBuilder` 比で ValueStringBuilder は 0.30 倍(約 3.4 倍高速)、アロケーションは 760B → 216B(結果文字列のみ)。stackalloc 付き補間ハンドラとほぼ同速で、容量指定 `StringBuilder`(0.45 倍)よりさらに速い。

**ユースケース:** ログメッセージ、キー文字列生成、SQL/パス等の短文組み立て。

**注意:**

- 最低限、`StringBuilder` を使う場合も必ず容量を指定する(それだけで 2.7 倍)
- Grow 処理は JIT-04 に従い NoInlining で分離する

---

### 🔤 TXT-03: Try パターンによる例外回避

**目的:** 失敗が正常系に含まれる処理(パース・変換・検索)を、例外ではなく bool 戻り値で扱う。

**効果(実測例):**

- `int.Parse` + try/catch は成功時ですら `TryParse` の約 2.5 倍遅い。失敗時は約 540 倍(1,222ns vs 2.27ns)+ 464B のアロケーション
- 例外スロー 1 回のコストは数 μs 規模で、周辺の最適化効果を完全に飲み込む(実測例: 変換失敗パスでは 4.6 倍のキャッシュ最適化差が完全に消えた)

**AOT:** ✅ 問題なし

**設計指針:**

- ライブラリの公開 API は `TryXxx(out T result)` を正とし、例外版(`Xxx`)は Try 版のラッパーとして提供する
- 内部実装でも BCL の Try 系 API(`int.TryParse`, `Utf8Parser.TryParse` 等)を使い、try/catch を制御フローにしない
- **Try 版が無い BCL API は自分で事前判定する。** `new DateTimeOffset(DateTime)`(地域の時差を引いた UTC が範囲外)・`new decimal(double)`(NaN・±∞・2^96 以上)は失敗を例外でしか返さないため、try/catch で包むと特定の入力で毎回例外になる。参考実測(Zen 3 機)では、UTC+ の地域での `default(DateTime)` → `DateTimeOffset` が **2,419 ns・336 B → 9.8 ns・0 B**、`NaN` → `decimal` が **1,729 ns・352 B → 5.5 ns・32 B**。どちらも普通の入力の速さは変わらない

**実測結果(net10 / x86-64-v4、不正入力 10% の整数パース):** 例外制御フロー 132.5 ns/回 + 48 B(**例外 1 回 ≒ 1.3 μs**)に対し、TryParse は **2.89 ns / 0 B(0.02 倍 = 約 46 倍)**。コードサイズも 8,348 B vs 1,705 B(EH の足場分)。→ [測定結果](benchmarks/results/TXT-03-TryPattern.md)

---

### 🔤 TXT-04: バイト列トークンの直接判定

**目的:** 受信バイト列中の既知トークン(HTTP メソッド、プロトコルキーワード等)を、string 化せずバイト列のまま判定する。

**効果(実測、net10 / x86-64-v4、4 バイトトークン × 64 判定):**

- string 化 + switch 比で **0.26 倍(3.8 倍高速)+ アロケーション 2,048B → 0B** — 効果の本質は「string 化の回避」
- `SequenceEqual("GET "u8)` 連鎖と uint 定数比較は**同速**(84.1 vs 82.6ns、信頼区間重複)。net10 の SequenceEqual は定数長で十分最適化されており、uint 化の利得はコードサイズ減(226B → 166B)のみ

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// 既定: u8 リテラルの SequenceEqual(可読・安全・十分速い)
if (span.SequenceEqual("GET "u8)) { return HttpMethod.Get; }

// 分岐が多い場合・コードサイズ重視: 整数化して定数比較
// 定数は手書き 16 進でなく u8 リテラルから生成(static readonly は Tier1 で JIT 定数化)
private static readonly uint GetToken = BinaryPrimitives.ReadUInt32LittleEndian("GET "u8);

var value = BinaryPrimitives.ReadUInt32LittleEndian(span);
if (value == GetToken) { return HttpMethod.Get; }
```

**ユースケース:** プロトコルパーサーのメソッド/キーワードディスパッチ、マジックナンバー判定。

**注意:** 4/8 バイト厳密長でないトークン混在時は長さ判定を先に行う。5〜7 バイトは `ulong` 読み + マスクで対応できるが、まず SequenceEqual で書いて計測してから最適化する。

---

### 🔤 TXT-05: Utf8.TryWrite による UTF-8 直接整形

**目的:** UTF-8 出力の組み立てを、string 補間 → エンコードの 2 段ではなく、UTF-8 補間ハンドラ(.NET 8+)で `Span<byte>` へ直接書き込む。

**効果(実測、net10 / x86-64-v4、`id={int}&name={string}&ts={long}` の整形):**

- string 補間 + `Encoding.UTF8.GetBytes` 比で **0.45 倍(2.2 倍高速)+ 104B → 0B**
- char ベースの `MemoryExtensions.TryWrite` + エンコード(0.52 倍)よりも速い(中間 char 表現が不要)

**AOT:** ✅ 問題なし(補間ハンドラはコンパイル時変換)

**実装例:**

```csharp
using System.Text.Unicode;

if (Utf8.TryWrite(destination, $"id={id}&name={name}&ts={timestamp}", out var written))
{
    writer.Advance(written);
}
```

**ユースケース:** HTTP/プロトコルレスポンスの組み立て、UTF-8 ログ出力、BUF-02(IBufferWriter)への直接整形。

**注意:** 固定書式の数値・日時のみなら TXT-01(ルックアップテーブル)がさらに速い。可変フォーマット・混在コンテンツの汎用手段として使い分ける。

---

### 🔤 TXT-06: ASCII 特化比較

**目的:** ASCII 前提が保証できるトークン(HTTP ヘッダ名等)の大文字小文字無視比較で、入力の形(string / byte 列)に合った序数比較 API を選ぶ。

**効果(実測、net11 / net10、x86-64-v4、ヘッダ名 8 ペアの大小無視比較):**

- **net11 で逆転:** `string.Equals(OrdinalIgnoreCase)` が 57.0 → 22.1 ns に高速化し、`Ascii.EqualsIgnoreCase`(byte 列同士)は同比 **2.16 倍**、手書き `| 0x20` 正規化比較も 1.47 倍で、どちらも速くならない。net10 では従来どおり Ascii 0.77 倍・手書き 0.57 倍
- 入力が string なら素の `string.Equals(OrdinalIgnoreCase)` を使う。`Ascii` は入力が既に byte 列(受信した UTF-8 ヘッダ等)で、string 化を省ける場合に使う。手書き `| 0x20` は `@` と `` ` `` など記号ペアを誤同一視する罠がある

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// string 入力: 素の string.Equals(net11 で最速)
if (string.Equals(headerName, "content-type", StringComparison.OrdinalIgnoreCase)) { ... }
// byte 列入力: string 化せず Ascii で比較(.NET 8+。byte/char 混在オーバーロードもある)
if (Ascii.EqualsIgnoreCase(headerBytes, "content-type"u8)) { ... }
```

**ユースケース:** HTTP ヘッダ・プロトコルフィールドの判定、`Ascii.ToLowerInPlace` 等による正規化、`char.IsAsciiDigit` 系での分類。

**注意:** 入力が非 ASCII を含みうる場合は `Ascii.IsValid` で先に判定するか、汎用実装へフォールバックする。`| 0x20` は記号衝突(`@`↔`` ` ``、`[`↔`{` 等)があるため既知集合との比較専用。

---

### 🔤 TXT-07: string.Create / TryFormat / ISpanFormattable

**目的:** 文字列生成を「確保済みバッファへの直接書き込み」にして、中間文字列・中間配列を作らない。

**効果:**

- `string.Create(length, state, action)` は最終的な文字列バッファを直接埋めるため、生成される string は 1 個だけになる(state 渡しで static ラムダにできる → DSP-04)
- `TryFormat` / `ISpanFormattable` は `ToString()` の中間 string を作らずに `Span<char>` / `Span<byte>` へ書ける
- 自作型に `ISpanFormattable` / `IUtf8SpanFormattable` を実装すると、補間ハンドラ(TXT-02)や `Utf8.TryWrite`(TXT-05)から中間表現なしで整形される

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 文字列を 1 回の確保で組み立てる(クロージャなし)
var key = string.Create(prefix.Length + 1 + name.Length, (prefix, name), static (span, state) =>
{
    state.prefix.CopyTo(span);
    span[state.prefix.Length] = ':';
    state.name.CopyTo(span[(state.prefix.Length + 1)..]);
});

// ✅ 自作型は ISpanFormattable を実装して中間 string を作らせない
public readonly struct Measure : ISpanFormattable
{
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        => value.TryFormat(destination, out charsWritten, format, provider);
}
```

**ユースケース:** キー生成、ID 文字列、ログメッセージ、シリアライザの値整形。

**関連:** 固定書式ならテーブル方式(TXT-01)がさらに速い。可変フォーマットは TXT-02 / TXT-05 と組み合わせる。

**実測結果(net10 / x86-64-v4、prefix:name:id の組み立て):**

| 方式 | 時間 | 比率 | 割り当て |
|---|---:|---|---:|
| 文字列補間(基準) | 17.0 ns | 1.00 | 80 B |
| `string.Concat` + `ToString` | 19.6 ns | 1.15 | 176 B |
| `StringBuilder`(容量指定) | 15.6 ns | 0.92 | 280 B |
| ValueStringBuilder(TXT-02) | 12.5 ns | 0.74 | 80 B |
| **`string.Create`** | **9.4 ns** | **0.55** | **80 B** |

80 B は結果文字列そのもの(=これ以上減らせない下限)。`string.Create` は結果 1 個ぶんの確保だけで最速。→ [測定結果](benchmarks/results/TXT-07-StringCreate.md)

**注意:** `string.Create` は**長さを事前に確定できる**ことが前提。確定できない場合は TXT-02(ValueStringBuilder)を使う。長さを知るために一度スタックの領域へ書いてから作る形は、**スタックに収まるときだけ得**(4 件 31.9 ns・440 B → 28.2 ns・112 B の 0.88 倍)で、収まらずに 2 回書くと **343 ns(1.58 倍)** に遅くなる。どちらの長さでも、スタックの領域から始めてプールで伸ばす `DefaultInterpolatedStringHandler` の方が速い(25.9 ns・206 ns)→ [測定結果](benchmarks/results/TXT-07-StringCreate.md)

**補間ハンドラを自作するときの穴の型:** `AppendFormatted<T>` で `T` が `ISpanFormattable` かを**型引数だけで**判定すると、穴の型が `object` / `IFormattable` / `Nullable<>` のとき、中身が `int` や `DateTime` でも `TryFormat` に乗らず文字列を作ってしまう。標準の `DefaultInterpolatedStringHandler` と同じく `value is ISpanFormattable` の実行時判定を 1 か所に置く(値型の穴では JIT が判定と箱を消す)。参考実測(Zen 3 機)で `object` に入れた `int` が **36.5 ns・32 B → 16.7 ns・0 B**、`int?` が **55.1 ns・56 B → 43.3 ns・24 B**。TXT-11 の型別高速パスと同じ考え方。

---

### 🔤 TXT-08: SearchValues\<T\>

**目的:** 「複数候補のいずれか」を探す検索を、候補集合に最適化された実装(SIMD・ビットマップ・ルックアップ)へ委譲する(.NET 8+)。

**効果:**

- 候補数が多いほど有利。`IndexOfAny(char[])` の素朴な実装より大きく速くなる
- `SearchValues.Create` の結果を **static readonly でキャッシュ**するのが前提(呼び出しごとに作ると意味がない)
- .NET 9 では文字列集合の `SearchValues<string>` も利用できる

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 候補集合は static readonly で 1 回だけ構築する
private static readonly SearchValues<char> Delimiters = SearchValues.Create(",;:\t|");

var index = span.IndexOfAny(Delimiters);
```

**ユースケース:** トークナイザの区切り検出、エスケープが必要な文字の検出、検証(許可文字集合の判定)。

**net11 での変化(net11 / x86-64-v4):** 空白の探索は `IndexOfAnyWhiteSpace` / `IndexOfAnyExceptWhiteSpace` などの BCL API で書く。`char.IsWhiteSpace` の全文字から作った自前の `SearchValues` と同じコードになる(19.0 vs 19.0 ns、725 B)ので、自前の集合を持つ理由はない。ただし先頭のトリムのように**最初の 1 文字でほぼ決まる入力**では、`char.IsWhiteSpace` のスカラーループの方が 2.3 倍速い(20.2 vs 46.7 ns)。→ [測定結果](benchmarks/results/NET11-Revalidation.md#e1-whitespacesearchbenchmark)

**実測結果(net10 / x86-64-v4、256 文字走査、`IndexOfAny(char[])` 比):**

| 候補数 | 配列オーバーロード | SearchValues | 比率 |
|---:|---:|---:|---|
| 3 | 5.66 ns | 5.46 ns | 0.96 |
| 8 | 13.9 ns | 4.61 ns | **0.33** |
| 32 | 23.1 ns | 4.54 ns | **0.20** |

SearchValues は**候補数に関係なく約 4.5〜5.5 ns で一定**(配列版は候補数に比例して悪化)。コードサイズも 623 B vs 約 3,960 B と小さい。→ [測定結果](benchmarks/results/TXT-08-SearchValues.md)

**注意:** **候補が 2〜3 個の場合は `IndexOfAny(char, char)` 等の専用オーバーロードの方が速い**(実測済み、不採用一覧 R-07)。上表のとおり配列オーバーロードに対しては候補 3 個でも SearchValues が優位なので、「専用オーバーロードが使える個数なら専用、それ以外は SearchValues」で使い分け、配列オーバーロードは使わない。

**真偽値だけ必要なら `ContainsAny` を使う:** 位置が要らない判定(検証・エスケープ要否の判断など)で `IndexOfAny(values) >= 0` と書かず `ContainsAny(values)` にする。一致したベクタからレーン位置を取り出す処理が不要になる。

| 一致位置(256 文字) | `IndexOfAny(values) >= 0` | `ContainsAny(values)` | 比率 | コードサイズ |
|---|---:|---:|---:|---:|
| 先頭付近(index 4) | 0.741 ns | **0.488 ns** | **0.66** | 560 → **401 B** |
| 末尾付近(index 248) | 3.733 ns | **3.224 ns** | **0.86** | 549 → **384 B** |
| 不一致(全走査) | 3.434 ns | 3.546 ns | 1.03(信頼区間重複) | 553 → **396 B** |

**早期に一致するデータほど有利** — index 4 で 0.66 倍、index 248 でも 0.86 倍(いずれも信頼区間非重複)で、探すものが無い場合は引き分け。**コードサイズは全ケースで約 30% 小さく**、x86-64-v3 機の値とも 6 B 以内で一致するため、この軸はコアに依存しない。x86-64-v3 では後ろ 2 行が誤差に埋もれていた(1.08 倍 / 0.90 倍)が、逆転ではなく分解されただけ。→ [測定結果](benchmarks/results/TXT-08-ContainsAny.md)

---

### 🔤 TXT-09: 固定長整形の応用イディオム

**目的:** 固定長フィールドの整形・トリムを、BCL のベクトル化済み API へ寄せて最小コストにする。

**効果:**

- **数値の左詰めは `TryFormat` + `Fill`**: `TryFormat` は内部で桁数計算と 2 桁テーブル書き込みを最適化済み。書いた残りを `Fill` するだけで左詰め固定長になる
- **トリムのベクトル化**: 固定長フィールドのフィラー除去は手ループでなく `IndexOfAnyExcept` / `LastIndexOfAnyExcept` を使い、切り出しは 1 回の `Slice` にする
- **UTF-16 の無変換コピー**: .NET の内部表現が UTF-16 のため、UTF-16 固定長フィールドは `MemoryMarshal.Cast<byte, char>` で Encoding を通さず memcpy 相当にできる(Cast のゼロコスト性は BIT-04 で実測済み)。パディングも char 単位の `Fill` で一括

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 数値の左詰め固定長: TryFormat + Fill(これが最速)
value.TryFormat(buffer, out var written);
buffer[written..].Fill(Filler);

// ✅ 固定長フィールドのトリム(ベクトル化済み API を使う)
var start = field.IndexOfAnyExcept(Filler);
var end = field.LastIndexOfAnyExcept(Filler);
var trimmed = start < 0 ? [] : field[start..(end + 1)];
```

**実測結果(net10 / x86-64-v4、8 桁数値 → 12 文字フィールド / 32 文字トリム):**

| 方式 | 時間 | 比率 |
|---|---:|---|
| **`TryFormat` + `Fill`** | **3.33 ns** | 1.00 |
| 手書き LSB 書き → Reverse | 10.7 ns | 3.21(❌) |
| 手書き右詰め → 前方シフト | 12.2 ns | 3.67(❌) |
| トリム: 手書きループ | 4.50 ns | 1.00 |
| **トリム: `IndexOfAnyExcept`** | **3.80 ns** | **0.85** |

**手書きの桁順トリック(右詰め→シフト、逆順書き込み)は net10 では逆効果**(R-16 として不採用)。これらは `TryFormat` / `ISpanFormattable` 整備以前の世代の技法で、現在は BCL の桁整形が最適化済みのため上回れない。→ [測定結果](benchmarks/results/TXT-09-FixedFieldFormat.md)

**ユースケース:** 固定長レコード(帳票・EDI・レガシー連携)、プロトコルの固定幅フィールド、ID 整形。

**注意:** UTF-16 の無変換コピーはエンディアンと文字集合の前提を固定できる場合のみ。外部仕様との互換が必要なら明示変換を使う(SEQ-02 と同じ注意)。

---

### 🔤 TXT-10: 文字列判定の switch 集約

**目的:** コンパイル時に確定した文字列集合の判定を `switch` に集約し、長さ・文字のバケット判定を Roslyn に任せる。手書きのディスパッチ最適化を書く前の既定手段にする。

**効果:**

- **適用域は 5〜64 件。** 16 件で `Equals` 連鎖比 **hit 0.57 / miss 0.33**。`Dictionary`(1.50 倍)にも `SampledNameTable`(1.04 倍)にも hit で勝つ
- **64 件では手書きサンプリングハッシュ switch とほぼ互角**(hit 1.10 / miss 1.04、net11 は 1.01 / 0.99)
- **128 件で崩壊**(hit 1.38 / miss **3.66**)。Roslyn が FNV-1a の全文字ハッシュ + 191 ノードの二分探索木へ切り替わるため
- **≤4 件は効果ゼロ** — 生成コードが手書き `Equals` 連鎖と**命令列まで完全一致**(60 命令 / 263 B)。span 入力では net10 まで連鎖が速かった(1.17 倍)が、net11 では span の連鎖と span switch が同じサイズのコード(165 / 157 B)になり差は消えた
- C# 11 以降は `ReadOnlySpan<char>` の文字列定数パターンも同じ最適化を受ける(string switch 比 1.1 倍程度)

**AOT:** ✅ 問題なし(生成されるのは分岐とジャンプテーブルのみで、実行時コード生成もリフレクションも使わない)

**実装例:**

```csharp
// ✅ 5〜64 件: switch を書くだけでよい(コンパイラが長さ → 文字のバケット判定にする)
public static int GetIndex(ReadOnlySpan<char> name) => name switch
{
    "Id" => 0,
    "Name" => 1,
    "CreatedAt" => 2,
    _ => -1,
};

// ❌ 64 件超で素の switch を書くと FNV 全文字走査 + 二分探索になる
//    → サンプリングハッシュ switch(長さ + 3 文字)を生成する(GEN-02 / generated-code-patterns シナリオ 1)
```

**戦略はコンパイラが「長さバケットあたりの件数」で決める**(件数だけでは決まらない):

| キー集合 | 生成される戦略 | 全文字走査 |
|---|---|---|
| 4 | 長さ + 文字比較(手書き連鎖と同一) | なし |
| 16 | 長さ + 文字比較 | なし |
| 64 | 長さジャンプテーブル → バケット内文字ジャンプテーブル | なし |
| 128 | FNV-1a 全文字ループ + ハッシュ二分探索木 191 ノード | **あり** |
| 16 × 58〜62 字 | 長さジャンプテーブル + 先頭文字 + AVX-512 一括比較 | なし |

**実測結果(net10 / x86-64-v4、1 プローブあたり):**

| 方式 | 16 件 hit | 16 件 miss | 64 件 hit | 128 件 hit | 128 件 miss |
|---|---:|---:|---:|---:|---:|
| `Equals` 連鎖(16 件の基準) | 3.090 ns | 5.312 ns | — | — | — |
| **素の switch** | **1.762(0.57)** | **1.750(0.33)** | 2.657(1.10) | 3.839(1.38) | 10.113(**3.66**) |
| サンプリングハッシュ switch(64 / 128 件の基準) | — | — | **2.413(1.00)** | **2.783(1.00)** | **2.766(1.00)** |
| `SampledNameTable`(COL-04) | 3.218(1.04) | 3.050(0.57) | 3.238(1.34) | 3.218(1.16) | 3.316(1.20) |

**コードサイズは件数に比例して膨張する**(16 件 1,171 B → 128 件 11,591 B)。`SampledNameTable` は 792〜823 B で一定のため、AOT サイズや I-cache 圧が効く文脈では速度で 1.2〜2.0 倍負けてもテーブルが正解になりうる。→ [測定結果](benchmarks/results/TXT-10-StringSwitchDispatch.md)

**ユースケース:** Source Generator が出力する名前 → インデックス解決(DB 列名、プロパティ名、JSON キー)、enum の名前解決、プロトコルのヘッダディスパッチ。

**適用できない条件 — 入力の変換が必要な照合:** 上の利得は「**素の** `Equals` 連鎖」に対するもので、プローブをそのまま比較できることが前提。**入力を変換してから照合する形では成立しない。** DB 列名照合(`OrdinalIgnoreCase`)で入力を大文字化してから素の switch に流す形は、**測定した 12 条件すべてで負けた**(変換 3 形 × 列数 2 × 命名規則 2)— net10・net11 とも、8 列で 2.4〜4.0 倍、24 列で 1.9〜2.9 倍。入力がはじめから大文字で `string.ToUpperInvariant()` が写しを作らない場合も、24 列で 1.06〜1.36 倍と負ける。

| 方式(列あたり・PascalCase・net11) | 8 列 | 24 列 |
|---|---:|---:|
| `Equals(OrdinalIgnoreCase)` 連鎖 | **2.40 ns** | — |
| サンプリングハッシュ switch | — | 3.31 ns |
| 素の switch(大小処理なし) | **2.32 ns** | **2.35 ns** |
| `Ascii.ToUpper`(SIMD)+ span switch | 5.66 ns | 6.55 ns |
| `MemoryExtensions.ToUpperInvariant` + span switch | 6.06 ns | 6.70 ns |
| `string.ToUpperInvariant()` + string switch | 8.12 ns | 9.54 ns(+976 B) |

**正規化の増分は 3.7〜4.5 ns/列(`MemoryExtensions.ToUpperInvariant`)で、SIMD 形でもそこから 4〜11% 削れるだけ(3.3〜4.2 ns/列)。** 「全文字を畳んでバッファへ書き、switch 側でもう一度全文字を読む」という構造そのものの代償であり、API の選び方では回避できず、switch のディスパッチ利得を上回る。**変換が要るなら、変換する文字数を最小にする** — 大文字化サンプリング + `OrdinalIgnoreCase` 確定のハッシュ形なら 3 文字だけで済む。

**要点は「`OrdinalIgnoreCase` が高い」ではない** — 8 列の連鎖は大小を区別する素の switch とほぼ同じ速さで、高いのは「それを避けるために入れる変換」である。snake_case でも net10 でも順位は同じ。→ [測定結果](benchmarks/results/LAB-ColumnMatch.md) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/ColumnMatchBenchmark.cs)

**大小区別でよい照合なら、素の switch で足りる。** 等価条件で測ると(全バリアントを同じ列ごとの呼び出し経由に揃えた)、8 列では連鎖と並び、24 列ではサンプリングハッシュ switch に勝つ。

| | 8 列 | 24 列 |
|---|---|---|
| 素の序数 switch vs 生成形 | 0.97〜0.99 倍(並ぶ) | **0.69〜0.71 倍** |

連鎖はプローブを宣言順にリテラルと突き合わせるため、コストが列数とともに増える(8 列で平均 4.5 回、24 列で 12.5 回の比較)一方、switch は平坦(列あたり 2.32 ns と 2.35 ns)。連鎖とサンプリングハッシュ switch を列数で使い分けるのも同じ理由。大小区別が許されるなら 64 件までは序数 switch を出す。24 列ではコードも 3〜4 割小さい(net11 で 2,034 対 3,422 B)。

**注意:** switch は **ordinal(大小区別)**。**キー長は判断材料にならない**(58〜62 文字でも逆転しない)。期待値は **16 件で連鎖比 0.5 倍前後**で、桁が変わる類の改善ではない。

**リポジトリ内実装:** src 実装なし(生成コードの形そのものが対象) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/StringSwitchDispatchBenchmark.cs) / [測定結果](benchmarks/results/TXT-10-StringSwitchDispatch.md)

---

### 🔤 TXT-11: object → string 変換の型別高速パス

**目的:** boxed 値を文字列化する汎用コンバータで、`IFormattable` 経由の interface 呼び出しの前に型別高速パスを置き、具象 `ToString` へ直接到達させる。

**効果:** **単型の呼び出し site でのみ有効。利くかどうかは「高速パスがインライン閾値に収まるか」で決まる。**

| 型別高速パス | 単型入力 | 混在型入力 | Tier1 サイズ | インライン化 |
|---|---:|---:|---:|:---:|
| **狭い(`int` / `string` + フォールバック)** | **0.91〜0.96** | 判定不能 | 216〜315 B | ✅ |
| 広い(対応型を全部並べた 9 アーム) | **1.10〜1.13(遅い)** | 判定不能 | 660〜799 B | ❌ |

- **単型は 3 run とも方向が一致**(狭い版は毎回 信頼区間非重複で改善、広い版は毎回 悪化)。狭い版は呼び出し側へインライン化され、**広い版は out-of-line のまま残って変換 1 回ごとに call を払う。単型では高速パスを置かない方が速い**
- **混在型は差を主張できない。** 同じ狭い版が run 間で 0.91 / 0.97 / 1.05 と符号ごと変わり、基準側も 15.59 → 14.22 ns と 6% 漂う。原因は interface 経路の Tier1 コードが 1,777〜15,792 B と振れること(Dynamic PGO の収束差)。生成コードは別物なので「差なし」ではなく **➖ 誤差**として記録する
- 割り当ては 3 形態とも同一(返す文字列が支配的)

**AOT:** ✅ 問題なし。ただし AOT には実行時プロファイル由来の devirtualization がないため、interface 経路側の強みが消える分、**高速パスの相対価値は JIT 環境より高くなる**見込み(未実測)

**実装例:**

```csharp
// ✅ 呼び出し site を支配する少数の型だけ。小さく保つ
public static string Convert(object value) => value switch
{
    int v => v.ToString(CultureInfo.InvariantCulture),
    string v => v,
    _ => value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : value.ToString()!,
};

// ❌ 対応型を全部並べる(インライン閾値を超えて自滅する)
```

**確認方法:** `DOTNET_JitDisasm=<メソッド名>` + `DOTNET_TC_CallCountingDelayMs=0` で Tier1 の `Total bytes of code` を取り、呼び出し側のサイズと比べてインライン化されたかを見る(DisassemblyDiagnoser は型 switch の本体を出力しないことがある)。

**ユースケース:** ORM のパラメータ変換、ログの値整形、シリアライザの汎用値変換。

**注意:** 利得の出所は**型テストによる devirtualization** であって、**最短オーバーロード選択ではない**(`ToString()` と `ToString(provider)` の差は net10 で再現しないことを別途確認済み)。またここの `switch` は**型パターンの MethodTable 比較**であり、文字列 switch([TXT-10](#-txt-10-文字列判定の-switch-集約))の長さ・文字バケット化とは別物。

**関連:** 同じ型テストの考え方をコレクション引数へ適用したものが [COL-05](#️-col-05-ienumerable-引数の具象型ディスパッチ)(あちらの決め手は入力の型分布)。静的型情報による直接化は [DSP-01](#-dsp-01-sealed-による-devirtualization)。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/ObjectToStringBenchmark.cs) / [測定結果](benchmarks/results/TXT-11-ObjectToStringFastPath.md)

### 🔤 TXT-12: `double` の整数値・小数 2 桁の先回り整形

**目的:** 金額や割合のように整数値か小数 2 桁で終わる `double` を、100 倍した整数の整形で書き、最短表現の計算を省く。

**効果(実測、net11 / x86-64-v4、`TryFormat` で `Span<char>` へ、InvariantCulture):**

| 値 | 既定の書式 | 先回り | `"0.##"` | 先回り |
|---|---:|---:|---:|---:|
| 整数値 | 30.28 ns | **4.86 ns(0.16)** | 58.49 ns | **4.36 ns(0.07)** |
| 小数 2 桁 | 37.52 | **6.07(0.16)** | 58.70 | **5.96(0.10)** |
| 桁がいっぱいの値 | 59.65 | 60.14(1.01) | 55.14 | **5.94(0.11)** |

- NativeAOT は標準の整形が重いぶん差が広がる: 既定の書式で整数値 50.36 → **7.92 ns**、小数 2 桁 61.64 → **7.18 ns(0.12)**、`"0.##"` は 3 種とも **0.09 倍**。net10 も同じ並び(小数 2 桁 39.99 → 6.02 ns)
- **既定の書式で、桁がいっぱいの値は先回りの判定のぶん遅くなる**(net10 61.16 → 62.07 ns、AOT 77.43 → 78.15 ns。net11 は重なる)。それでも整数値か小数 2 桁の値が 4% あれば元が取れる(AOT では 2%)
- 整数値だけの先回り(`(long)value == value` なら `long` で書く)は 2.98 ns でさらに速いが、小数 2 桁には効かない
- 出力は標準の整形と同じ文字列(800 万個の値と 2 つの書式で、net10 と net11 で確認)。`"0.##"` の先回りは丸めの境目に近い値を標準の整形へ回す

**AOT:** ✅ 問題なし(上のとおり差は JIT より大きい)

**実装例:**

```csharp
// ✅ 100 倍して整数に戻る値は、整数の整形に小数点を足して書く
var scaled = value * 100;
if (Math.Abs(scaled) < 1e15)
{
    var integer = (long)Math.Round(scaled);
    if ((integer / 100.0 == value) && ((integer != 0) || !double.IsNegative(value)))
    {
        return TryFormatScaled(integer, destination, out charsWritten);
    }
}

// ❌ 整数値でも小数 2 桁でも、毎回最短表現を計算する
return value.TryFormat(destination, out charsWritten, default, CultureInfo.InvariantCulture);
```

**ユースケース:** 金額・単価・割合を JSON や CSV に書く経路、計測値のログ出力。

**注意:** カルチャを持つ書式(`"N2"`、桁区切り)や指数表記の値には使えない。この形が書くのは InvariantCulture の小数点だけ。

**リポジトリ内実装:** [DoubleFormatter.cs](src/PerformancePatterns/Txt/DoubleFormatter.cs) / [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Txt/DoubleFormatterBenchmark.cs) / [測定結果](benchmarks/results/TXT-12-DoubleFormatter.md)

---

### 🔤 TXT-13: 固定桁数の数字列の一括解析

**目的:** 桁数が決まった UTF-8 の数字列(日付・時刻・伝票番号の 8 桁)を、`int.TryParse` を通さず 1 回の 8 バイト読み込みで検査して整数にする。

**効果(実測、net11 / x86-64-v4、UTF-8 の 8 桁を 1 つ):**

| 形 | 時間 | 比率 |
|---|---:|---:|
| `int.TryParse(span, NumberStyles.None, …)` | 5.98 ns | 1.00 |
| 1 桁ずつ、数字でなければすぐ終える | 2.92 ns | 0.49 |
| 1 桁ずつ、誤りは最後にまとめて判定 | 4.18 ns | 0.70 |
| **8 桁を `ulong` 1 つで** | **1.95 ns** | **0.33** |

- 1 桁ずつのループでも半分になる。8 桁を 1 回の形は、検査(各バイトが `'0'`〜`'9'` か)と変換をそれぞれ定数の足し引きと掛け算 2 回で済ませる

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 8 桁を ulong 1 つで読み、検査と変換を 1 度に行う(リトルエンディアン前提)
var digits = BinaryPrimitives.ReadUInt64LittleEndian(text);
var valid = (((digits + 0x4646464646464646) | (digits - 0x3030303030303030)) & 0x8080808080808080) == 0;
digits -= 0x3030303030303030;
digits = (digits * 10) + (digits >> 8);
value = (int)((((digits & 0x000000FF000000FF) * 0x000F424000000064)
    + (((digits >> 16) & 0x000000FF000000FF) * 0x0000271000000001)) >> 32);
return valid;
```

**ユースケース:** 固定長レコードの日付(`yyyyMMdd`)・時刻・番号の欄、TXT-09 の固定長整形の逆。

**注意:**

- `int.TryParse` は末尾の NUL を許す(`NumberStyles.None` でも `"1234567\0"` が通る)。手書きの形は通さないので、同じ結果にそろえるならそこを決める
- 8 桁を 1 回の形はリトルエンディアンが前提。符号・空白・桁数の違う欄は 1 桁ずつのループにする

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/FixedDigitsBenchmark.cs) / [測定結果](benchmarks/results/TXT-13-FixedDigits.md)

---

## 🔄 ASY: 非同期

### 🔄 ASY-01: async ステートマシンの省略

**目的:** 内側の Task / ValueTask を加工せず返すだけのメソッドでは `async`/`await` を書かず、そのまま返す(async 消去)。

**net11 での変化(net11、runtime-async):** 既定のコンパイル(runtime-async off)では変わらない。`<Features>runtime-async=on</Features>` にすると await ラッパーの確保が消え(**6.77 ns・73 B → 2.49 ns・0 B**)、async 消去の利得は時間だけになる(直接返しとの比は 0.15 倍のまま)。本パターンの確保の根拠は「フラグ off、または net10 向け」に限られる(net10 はこのフラグでビルドできない)。ただし**ライブラリの `lib/net11.0` では有効にしない。** NuGet は同じ `lib/net11.0` を Blazor WebAssembly(Mono)にも渡し、Mono は runtime-async のメソッドを `PlatformNotSupportedException` で断る(11.0.0 で確かめた。コンソールと Native AOT は動く)。有効にしてよいのは CoreCLR か Native AOT で動くアプリと、`net11.0-windows` のような CoreCLR だけの TFM(得と使い分けは [ASY-09](#-asy-09-runtime-async-の使い所))。効いたかは `MethodImplAttributes.Async`(0x2000)の付いたメソッドを数えて確かめる(値の大文字小文字を違えても、`-p:Features` だけを変えた増分ビルドでも、警告なしで 0 のまま)。→ [測定結果](benchmarks/results/ASY-01-AsyncElision.md)

**効果(実測、net10 / x86-64-v4、同期完了パス):**

- Task 直接返し: **0.16 倍(6.4 倍高速)+ 73B → 0B** — async ラッパーはキャッシュ済みの完了 Task ですら毎回新しい Task に再ラップして確保する
- ValueTask でも await ラッパー 4.23ns に対し直接返し 0.83ns(0.13 倍 vs 0.67 倍。アロケーションはどちらも 0)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ 単純フォワードに async/await(ステートマシン + 結果の再ラップ)
public async Task<int> ReadAsync(byte[] buffer) => await inner.ReadAsync(buffer);

// ✅ そのまま返す(async 消去)
public Task<int> ReadAsync(byte[] buffer) => inner.ReadAsync(buffer);
```

**適用条件(重要):** 「await が 1 箇所・その結果を直後に返すだけ・`try`/`using`/`lock` スコープをまたがない」単純フォワードに限定する。スコープをまたぐ場合に省略すると、例外時・解放タイミングの意味論が変わる(await 前に同期例外が呼び出し側へ直接飛ぶ、using が完了前に解放される等)。省略したメソッドは非同期スタックトレースからも消える。

**try/finally をまたぐ包みでも、内側が終わっていれば素通しにできる:** `var task = InnerAsync(); if (task.IsCompletedSuccessfully) { Cleanup(); return task; } return AwaitAndCleanupAsync(task);` の形にすると、同期完了では後片づけの順序を変えずに async を省ける(**12.0〜12.3 ns・73 B → 1.95〜1.96 ns・1 B**、net10・net11。Native AOT も 10.7 → 1.5 ns)。中断する場合は常に async の形と変わらない(1.02〜1.08 倍、AOT 0.94 倍)が、**runtime-async を有効にしたアプリでは中断する場合に 1.76 倍遅くなる**(271 → 476 ns)。同期完了が多く runtime-async を有効にしないライブラリで使う。→ [測定結果](benchmarks/results/ASY-01-AsyncElision.md)

**ユースケース:** デコレータ・ラッパー層のフォワードメソッド、インターフェース実装の委譲、キャッシュヒット時の完了済み Task 返し。

---

### 🔄 ASY-02: System.Threading.Channels による生産者消費者

**目的:** スレッド間のデータ受け渡しを、自前のロック+キュー+シグナルではなく `Channel<T>` で構成する。

**効果(実測、net10 / x86-64-v4、10,000 要素のパンプ):**

- Unbounded チャネルで**要素あたり約 39ns**(書き込み+非同期読み取り+完了通知込み)、アロケーションほぼゼロ
- `SingleReader`/`SingleWriter` オプションは 0.89 倍(信頼区間非重複)— 単一生産者消費者でも小幅ながら実差が出る。トポロジが固定なら宣言する
- Bounded(容量 128)は 1.63 倍 — バックプレッシャ(メモリ上限保証)の対価として妥当か判断する

**AOT:** ✅ 問題なし

**実装例:**

```csharp
var channel = Channel.CreateUnbounded<Work>(new UnboundedChannelOptions
{
    SingleReader = true, // 構成が確定しているなら宣言しておく(害はない)
    SingleWriter = false,
});

// 生産者: await channel.Writer.WriteAsync(work);  完了時 channel.Writer.Complete();
// 消費者: await foreach (var work in channel.Reader.ReadAllAsync()) { ... }
```

**ユースケース:** バックグラウンド処理キュー、ログ・メトリクスの集約、パイプライン化されたステージ間接続。

**注意:** Unbounded は生産過剰時にメモリが際限なく増える。上限保証が必要なら Bounded + `FullMode`(Wait/Drop系)を選び、2 倍のコストを織り込む。

---

### 🔄 ASY-03: System.IO.Pipelines

**目的:** ストリーム I/O の読み書きを `Pipe`(PipeReader/PipeWriter)で接続し、バッファ管理・部分読み・バックプレッシャを基盤に任せる。

**効果(実測、net10 / x86-64-v4、4KB × 16 チャンクの同スレッド転送):**

- `MemoryStream` 往復比で時間は 2.2 倍(同期機構のコスト)だが、**アロケーション 128.2KB → 1.8KB(1/70)** — プール化されたセグメント再利用の効果
- 本領は「ネットワーク/ファイル I/O のストリーミング処理」であり、メモリ内の小データ移送に使うものではない

**AOT:** ✅ 問題なし(NuGet パッケージ System.IO.Pipelines)

**ユースケース:** ソケット受信のフレーミング(長さプレフィックス・行分割)、Kestrel 型のプロトコル処理、大きなストリームの逐次パース(SEQ-01 と接続)。

**注意(実際に踏んだ罠):** 既定 `PauseWriterThreshold` は 64KB で、未消費データがこれに達すると `FlushAsync` が読み手の消費を待って**完了しなくなる**。「書き切ってから読む」逐次構造は 64KB ちょうどでデッドロックする — 書き手と読み手は必ず並行させる(本リポジトリの検証でも初版がこのデッドロックを踏んだ)。

---

### 🔄 ASY-04: IAsyncEnumerable のコスト認知と使い分け

**目的:** `await foreach` の要素あたりオーバーヘッドを把握し、同期で列挙できるデータに async ストリームを使わない。

**効果(実測、net10 / x86-64-v4、同期完了する 1,024 要素の列挙):**

- 同期 `foreach` 0.48ns/要素に対し、`await foreach` は **7.3ns/要素(15.2 倍)** — ステートマシンと `MoveNextAsync` の ValueTask 機構のコスト
- 絶対値は 7ns 程度なので、要素ごとの処理が重い(数百 ns〜)ストリームでは希釈されて問題にならない

**AOT:** ✅ 問題なし

**設計指針:**

- 同期に列挙できるなら `IEnumerable<T>` / Span 系を返す。`IAsyncEnumerable<T>` は「要素の生成自体が非同期」(ページング API、DB カーソル、ソケット)の場合に使う
- キャンセルは `[EnumeratorCancellation]` 付き `CancellationToken` 引数で受け、呼び出し側は `WithCancellation` で渡す
- ライブラリ内部の転送には ASY-02(Channels)の `ReadAllAsync` が同型の消費 API を提供する

---

### 🔄 ASY-05: ValueTask / IValueTaskSource

**目的:** 同期完了することが多い非同期 API で、`Task` オブジェクトの確保をなくす。

**効果:**

- `ValueTask<T>` は同期完了時に**ヒープ確保ゼロ**(結果を構造体に載せて返す)。キャッシュヒット・バッファ充足時に返す API で効く
- 非同期完了が繰り返し発生する高頻度パス(ソケット読み書き等)では `IValueTaskSource` を実装して**待機オブジェクト自体を再利用**できる(BCL の Socket / PipeReader が採用)
- ASY-01(async 消去)と組み合わせると、フォワード層のコストもゼロにできる

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ キャッシュヒット時は同期完了(確保なし)、ミス時のみ非同期
public ValueTask<Entry> GetAsync(string key, CancellationToken cancel)
{
    if (cache.TryGetValue(key, out var entry))
    {
        return new ValueTask<Entry>(entry);
    }

    return LoadAsync(key, cancel);   // async メソッドはこちらだけ
}
```

**ユースケース:** キャッシュ付き取得、バッファ済みストリーム読み取り、条件付き I/O。

**注意(ValueTask の利用規約):**

- **await は 1 回だけ**。複数回 await・`.Result` の複数回参照・並行 await は未定義動作。複数回必要なら `AsTask()` で変換する
- **`AsTask()` は確保に戻る。** 成功して完了済みの `ValueTask<T>` でも `Task.FromResult` で新しい `Task<T>` を作る(int で 72 B。`bool` と -1〜8 の `int` などランタイムがキャッシュを持つ値は 0 B)。`Forget` のような受け取り側では、先に `IsCompletedSuccessfully` を見て結果だけ取り出す(参考実測(Zen 3 機)で **6.6〜16.8 ns・72 B → 0.8〜1.3 ns・0 B**)。`IValueTaskSource` 由来の `ValueTask` は、プールへ返すために結果の取り出しが必要なので省略しない
- 戻り値として使う型であり、フィールドに保持して使い回すものではない
- `IValueTaskSource` の自前実装は状態管理が難しい(`ManualResetValueTaskSourceCore<T>` を土台にする)。**明確なボトルネックが実測されてから**着手する

**net11 での変化(net11、runtime-async):** runtime-async を有効にすると、同期完了経路の `Task` も確保しなくなり(`async` メソッドで 73 B → 0 B)、`Task` と `ValueTask` の確保差は消える(0.815 vs 0.815 ns)。「同期完了時の確保回避」という `ValueTask` を選ぶ動機は、フラグ off の既定と net10 にだけ残る。ライブラリの `lib/net11.0` では当面有効にできない(Mono で動かない。ASY-01)ので、ライブラリでは `ValueTask` の書き方をそのまま残す(ASY-09)。→ [測定結果](benchmarks/results/ASY-05-ValueTask.md)

**実測結果(net10 / x86-64-v4、同期完了 1 回あたり):**

| 方式 | 時間 | 割り当て |
|---|---:|---:|
| `Task.FromResult`(BCL キャッシュ外の値) | 2.87 ns | 72 B |
| **`new ValueTask<int>(value)`** | **0.93 ns** | **0 B** |
| async メソッド(Task 返し、同期完了) | 6.45 ns | 72 B |
| **async メソッド(ValueTask 返し、同期完了)** | **4.23 ns** | **0 B** |

同期完了するたびに Task は 72 B を確保し続けるが、ValueTask はゼロ。async 消去(ASY-01)と併用すればフォワード層のコストも消える。→ [測定結果](benchmarks/results/ASY-05-ValueTask.md)

---

### 🔄 ASY-06: 単一ループ型スケジューラ

**目的:** ジョブごとに `Timer` を作らず、1 本の待機ループで全ジョブの発火を管理する。

**効果:**

- 生きているタイマーが「ジョブ数ぶん」から「1 個」になる(待機ごとに作り、起こされたら外れる)
- 次回発火時刻を計算して 1 回だけ待つため、アイドル時のタイマー割り込みも最小になる
- ジョブ追加・削除は「待機の起こし直し」で表現できる(TaskCompletionSource を差し替えてから旧 TCS を完了させる)

**AOT:** ✅ 問題なし

**実装例(骨格):**

```csharp
private TaskCompletionSource wakeup = new(TaskCreationOptions.RunContinuationsAsynchronously);

private async Task RunLoopAsync(CancellationToken cancel)
{
    while (!cancel.IsCancellationRequested)
    {
        var signal = Volatile.Read(ref wakeup).Task;       // ✅ 次回時刻の計算より先に取る
        var delay = CalculateNextDelay();                  // 0〜上限に収める
        await signal.WaitAsync(delay, cancel).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        FireDueJobs();
    }
}

public void Notify()
{
    // ✅ 新しい TCS に差し替えてから旧 TCS を完了させる(取りこぼし防止)
    var previous = Interlocked.Exchange(ref wakeup, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
    previous.TrySetResult();
}
```

**ユースケース:** ジョブスケジューラ、リトライ管理、TTL 期限切れ処理、バッチのフラッシュ制御。

**設計上の要点:**

- **待つ `Task` は次回時刻の計算より先に取る。** 後に読むと、計算の間の `Notify()` で差し替わった新しい TCS を待つことになり、追加したジョブに待機の上限まで気づかない
- **`Task.WhenAny(…, Task.Delay(…))` でなく `WaitAsync` で待つ。** `WhenAny` の形では、起こされた後も `Task.Delay` のタイマーが期限まで残り、通知の数だけ溜まる。`SuppressThrowing` は時間切れとキャンセルで例外を投げずに次の周へ進める。待つ前に起こした 1 回で、**449.3 ns・896 B → 70.3 ns・264 B(0.16 倍)**
- **起こす回数が多いなら、タイマー 1 個を使い回す `IValueTaskSource<bool>` で待つ。** 待つたびに `Timer.Change` で期限を付け直し、`ManualResetValueTaskSourceCore<bool>` で完了させる形([`WakeSource`](benchmarks/PerformancePatterns.Benchmarks/Lab/SchedulerWaitBenchmark.cs))は **53.7 ns・0 B(0.12 倍)**。待てるのは 1 つのループだけ。前の待ちの時間切れが遅れて届くと次の待ちが早く終わることがあるので、起きるたびに時刻を確かめる
- **時間つきの `SemaphoreSlim.WaitAsync` で待たない。** 469.6 ns・720 B で、`WhenAny` の形と変わらない
- **待機時間には上限を設ける**(例: 1 時間)。長時間待機はシステム時刻変更やドリフトの影響を受けやすい
- 発火判定用の時刻取得は SYS-01(TickCount64 / GetTimestamp)に従い単調クロックを使う
- 発火対象リストは毎周 `Clear()` して使い回す。継続は `ContinueWith(static (t, state) => ..., this, ...)` の static + state 形(DSP-04)にする
- 期日情報がビット集合で表現できるなら BIT-03(TrailingZeroCount)で次候補を O(1) 取得できる(cron 実装の定石)

**実測結果(net10 / x86-64-v4、プリミティブ単位):** ジョブごとの `Timer` 生成 + 破棄 36.0 ns + 120 B(グローバルタイマーキューへの登録を含む)に対し、単一ループ方式の起床通知(TCS 差し替え + `TrySetResult`)は **20.3 ns + 88 B(0.56 倍)**。登録・通知プリミティブの比較であり、負荷時のスケジューラ全体挙動は対象外。→ [測定結果](benchmarks/results/ASY-06-SchedulerPrimitive.md)

**注意:** 生産者消費者としての受け渡しが主目的なら ASY-02(Channels)の方が適する。

---

### 🔄 ASY-07: ストリーミング I/O

**目的:** 送受信データを一度メモリに溜めず、到着・生成したそばから流す。

**効果:**

- レスポンス全体のバッファリングが消え、ピークメモリが「全体サイズ」から「チャンクサイズ」になる
- 大きなペイロードで LOH 確保・GC 圧力を回避できる
- 先頭から処理できるため、体感レイテンシ(最初のバイトまでの時間)も改善する

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ ヘッダ到着時点で復帰し、本文は逐次読む
using var response = await client
    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel)
    .ConfigureAwait(false);

await using var stream = await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false);
await ParseAsync(stream, cancel).ConfigureAwait(false);   // 全体を byte[] 化しない

// ✅ 送信側は HttpContent 内で直接ストリームへ書く(中間 MemoryStream を作らない)
protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    => JsonSerializer.SerializeAsync(stream, value, jsonTypeInfo);
```

**設計上の要点:**

- **長さが事前に分かるなら `TryComputeLength` / `Content-Length` を返す**(受け側がバッファ確保でき、chunked のオーバーヘッドも避けられる)。分からない場合のみ chunked にする
- 圧縮ストリームで包むときは `leaveOpen: true` にして、下位ストリームを閉じずに圧縮側だけ確実に flush する
- 進捗通知が不要なら `Stream.CopyToAsync` に丸投げする(ランタイム最適化済み)。必要なときだけ ArrayPool を借りた手動ループにする

**関連:** より本格的なフレーミングは ASY-03(Pipelines)、自前の固定バッファ運用は SEQ-04(リングバッファ)。

**実測結果(net10 / x86-64-v4、1 MB ペイロードの処理):** 全体を byte[] へバッファしてから処理 395.5 μs + **2,097,484 B(Gen0/1/2 GC 発生 = LOH 圧力)** に対し、ArrayPool の 16 KB チャンク逐次処理は **224.5 μs + 64 B(0.58 倍、GC ゼロ)**。ピークメモリが「ペイロード全体」から「チャンクサイズ」へ落ち、キャッシュ局所性で速度も改善する。→ [測定結果](benchmarks/results/ASY-07-StreamBuffering.md)

**注意:** 逐次処理はエラー時に「途中まで送信済み」の状態が発生しうるため、リトライ設計とセットで考える。

---

### 🔄 ASY-08: 取り消しを例外なしで待つ

**目的:** 取り消されうる `Task` を待つとき、`OperationCanceledException` を try/catch で受けず、`ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing)` で待ってから `task.IsCanceled` を見る。

**効果(実測、HX 370):**

- 取り消し済みの `Task` で **1,107〜1,167 ns・312 B → 6.4〜10.1 ns・0 B**(net10・net11、約 0.01 倍)。例外 1 回の代金(TXT-03)がまるごと消える
- `Task.Delay` を `CancellationTokenSource` で取り消す形(CTS と Delay の作成込み)でも 1,875〜2,934 ns → 334〜499 ns(0.17〜0.22 倍)、856 → 544 B
- runtime-async を有効にしても例外は安くならない(try/catch 1,674 ns、SuppressThrowing 7.2 ns)
- Native AOT では例外が JIT の約半分(547 ns・256 B)だが、それでも SuppressThrowing(10.4 ns)の 53 倍

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌
try
{
    await delay.ConfigureAwait(false);
}
catch (OperationCanceledException)
{
    return;
}

// ✅
await delay.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
if (delay.IsCanceled)
{
    return;
}
```

**適用条件(重要):** 非ジェネリックの `Task` だけ。`Task<TResult>` に `SuppressThrowing` を渡すと `ArgumentOutOfRangeException` になる。失敗(`IsFaulted`)も例外なしで通り抜けるので、取り消し以外を扱うなら `task.Exception` を見る。

**ユースケース:** finally での遅延の後始末、バックグラウンドのループの停止待ち、fire-and-forget の完了待ち、取り消しが通常の終わり方であるループ。→ [測定結果](benchmarks/results/ASY-08-AwaitCanceled.md)

---

### 🔄 ASY-09: runtime-async の使い所

**目的:** .NET 11 の runtime-async(`<Features>runtime-async=on</Features>`)を、得があって動く所でだけ有効にする。

**効果(実測、HX 370、net11。呼ぶ側と呼ばれる側を別のアセンブリにして off / on の 4 通り):**

- 両方 on(アプリもライブラリも有効): 深い鎖・中断・例外で速い。10 段の鎖は同期完了で 0.55 倍(65 → 36 ns、288 → 72 B)、中断で 0.53 倍。5 段を通る取り消しは 0.23〜0.30 倍(D1 の 10 層 0.30 倍の追認)。中断のたびの割り当ては、包んだストリームを 1,000 回読む形で 112 → 56 KB。Native AOT でも得は残り、10 段で 0.23〜0.31 倍
- ライブラリだけ on(アプリは off): 中で深く await する形は速くなる(10 段 0.60 倍、取り消し 0.29〜0.45 倍)が、**素通しの形は境目で遅くなる。** JIT の同期完了で、包んだストリームの素通しの `ReadAsync` が 1.48 倍、1 値ごとの素通しの `WriteAsync` が 1.52 倍。中断すると 1 回あたり 64〜80 B 多く割り当てる
- アプリだけ on(ライブラリは off): 多くは 1.0〜1.2 倍で、中断する形では 1.4 倍遅いものもある。呼ぶ側のループは速くなる(素通しの読みを 1,000 回回す形は 0.65 倍)
- 素通しから async の本体へ進む形(HTTP の呼び出しのモデル)の差は、中断する場合で 1 回 113 ns(0.69 倍)、同期完了で 1 ns

**AOT:** ✅ 問題なし(ライブラリもアプリも runtime-async で動く。exe は 2,014,720 → 2,000,896 B)

**使い分け:**

| 区分 | 対象 | 理由 |
|---|---|---|
| 使うべき(#137356 の修正後) | CoreCLR か Native AOT だけで動くアプリ(サーバー・コンソール・WPF・WinUI)を、自分のライブラリと一緒に有効にする | 両方 on で上の得がある。`AsyncLocal` の流れ、`SynchronizationContext` への戻り、例外とスタックトレースは off と同じだった。ReadyToRun で発行しても起動後に JIT するメソッドは増えない(39 → 28)。カバレッジも runtime-async のメソッドの行を数える。**ただし 11.0.0 には、Tier0 のコードが await をまたぐローカル変数を保存せず、再開後に null を返す未修正の不具合の報告がある**([dotnet/runtime#137356](https://github.com/dotnet/runtime/issues/137356)、12.0.0 の予定)。呼ぶ順番とメモリーの中身しだいで出るのでテストでは見つけにくく、ReadyToRun でも避けられない。確実に避けるには runtime-async を外すか、`DOTNET_TieredCompilation=0` か `DOTNET_TC_QuickJit=0` にする。11.0.0 では本番で有効にしない |
| まだ使うべきでない | `lib/net11.0` を出す汎用のライブラリ、Blazor の部品 | Blazor WebAssembly と Avalonia の Browser の Mono が `PlatformNotSupportedException` で断る(ASY-01)。素通しの多いライブラリは、アプリが off のままだと JIT で 1.5 倍遅い |
| まだ使うべきでない | MAUI の部品 | iOS・Mac Catalyst の CoreCLR(JIT を使えない)で動くかを確かめていない |
| アプリしだい | CoreCLR だけの TFM のライブラリ(`net11.0-windows`、ASP.NET Core の共有フレームワークに依存するもの)、生成器が利用者のアセンブリに出すコード | 動くが、得はアプリも on のときに出る。ライブラリだけ on では素通しの形が遅くなる |
| 変わらない | async void、async iterator | 0x2000 が付かず、従来の変換のまま |

**注意:** `[AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder<>))]` を付けたメソッドと、await の前で stackalloc を使う async メソッドも、11.0.0 では runtime-async になり、動きは off と同じだった(公式の文書の「プールするビルダーは対象外」、仕様の「localloc を禁じる」と違う。ビルダーの属性を無視することは [dotnet/roslyn#84061](https://github.com/dotnet/roslyn/issues/84061) で議論中)。止め方は `Features` から `runtime-async=on` を外すことで、文書の `<UseRuntimeAsync>false</UseRuntimeAsync>` は効かない。IL を書き換える道具は runtime-async の IL に対応した版が要る(例: [open-telemetry/opentelemetry-dotnet-instrumentation#5447](https://github.com/open-telemetry/opentelemetry-dotnet-instrumentation/issues/5447))。→ [測定結果](benchmarks/results/ASY-09-RuntimeAsyncAdoption.md)

### 🔄 ASY-10: `AsyncLocal` は入れ物を 1 度だけ入れる

**目的:** 何度も書き替える `AsyncLocal<T>` の値を、参照型の入れ物に入れて 1 度だけ設定し、書き込みのたびの実行コンテキストの作り直しをなくす。

**効果(実測、net11 / x86-64-v4、1 回の書き込み・読み出し):**

| | ほかの `AsyncLocal` 0 個 | 4 個 |
|---|---:|---:|
| 値を入れ替える(基準) | 12.20 ns・112 B | 20.56 ns・208 B |
| 同じ参照を入れ直す | 1.02 ns・0 B(0.08) | 1.89 ns・0 B(0.09) |
| **入れ物の中を書き替える** | **0.96 ns・0 B(0.08)** | **2.10 ns・0 B(0.10)** |
| 読む | 0.95 ns | 2.00 ns |

- `Value` に違う値を入れると、`ExecutionContext` を写して作り直す。同じ参照なら作り直さない
- **ほかの `AsyncLocal` が増えると読むのも遅くなる**(0.95 → 2.00 ns)。流れごとの値は 1 つの `AsyncLocal` の入れ物にまとめる

**AOT:** ✅ 問題なし

**実装例:**

```csharp
internal sealed class AmbientState
{
    public int Value;
}

private static readonly AsyncLocal<AmbientState?> Current = new();

// ❌ 書くたびに実行コンテキストを作り直す(112 B)
valueLocal.Value = id;

// ✅ 入れ物は流れの最初に 1 度だけ入れ、あとは中を書き替える
Current.Value ??= new AmbientState();
Current.Value.Value = id;
```

**ユースケース:** 要求ごとの相関 ID・トランザクション・ログの文脈を、流れの途中で何度も更新する所。

**注意:** 入れ物の中の変更は、その入れ物を受け継いだすべての流れから見える(`Task.Run` で分かれた子の流れや、`await` の後の続きも同じ入れ物を指す)。子の流れで別の値にしたいなら、その流れで新しい入れ物を入れる。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/AsyncLocalWriteBenchmark.cs) / [測定結果](benchmarks/results/ASY-10-AsyncLocalWrite.md)

---

## 🔒 CON: 並行・同期

### 🔒 CON-01: Interlocked によるワンショットガード

**目的:** 「一度だけ実行する」制御(Dispose の多重呼び出し防止、べき等初期化)を、lock ではなく `Interlocked` の 1 命令で行う。

**効果(実測、net10 / x86-64-v4、破棄済みパスの定常コスト):**

| 方式 | 時間 | コードサイズ | 正確に 1 回の保証 |
|---|---|---|:---:|
| 素の bool | 0.18 ns | 26 B | ❌(単一スレッド前提) |
| lock(System.Threading.Lock) | 8.85 ns | 2,612 B | ✅ |
| **Interlocked.Exchange / CompareExchange** | **3.90 / 3.98 ns** | **33 / 56 B** | ✅ |

スレッド安全な排他同士の比較で、`Interlocked` は **lock 比 2.2〜2.3 倍高速・コードサイズ約 1/50**。

**AOT:** ✅ 問題なし

**実装例:**

```csharp
private int disposed;

public void Dispose()
{
    if (Interlocked.CompareExchange(ref disposed, 1, 0) != 0)
    {
        return;     // 2 回目以降は即帰る
    }

    // 解放処理(1 回だけ実行される)
}

// べき等初期化(結果を待つ必要がない fire-once)
private static int initialized;

public static void EnsureInitialized()
{
    if (Interlocked.Exchange(ref initialized, 1) == 1)
    {
        return;
    }

    // 初期化処理
}
```

**ユースケース:** Dispose ガード、グローバル初期化、フラグの CAS 制御。

**net11 での変化(記事の記述に依拠。x64 では計測できない):** ロック・`Interlocked`・一度きりの初期化で既に保護されているフィールドの `volatile` は冗長で、.NET 11 では BCL 全体から外された(#125274)。x64 では命令に現れないが Arm ではフェンスになるので、`Interlocked` で読み書きするガード用のフィールドに `volatile` を足さない。

**注意:**

- **済んだ後も何度も呼ばれるなら、先に `Volatile.Read` で読んでから `Interlocked` に入る。** `Interlocked` は値が変わらなくてもキャッシュラインを排他で取る。既にその値の変数で、1 スレッドは **3.91 → 0.22 ns(0.06 倍)**、4 スレッドが同じ変数を叩くと **31.0 → 0.47 ns(0.02 倍)**。→ [測定結果](benchmarks/results/CON-01-DisposeGuard.md)
- **スレッド安全が不要な型(単一スレッド前提の ref struct 等)では素の bool が最速(0.40ns)でありそれで十分。** このパターンは「スレッド安全な排他が必要な場合に lock を使わない」ための選択
- `Interlocked` に bool オーバーロードはないため `int`(0/1)で表現する。bool 風に包むなら true を -1(全ビット 1)で持つ AtomicBoolean 形が定石
- `Exchange` 版は「初期化完了を待たずに帰る」ことに注意。完了待ちが必要なら `Lazy<T>` または lock + 二重チェックを使う

---

### 🔒 CON-02: ピン留め資源の参照カウント

**目的:** 共有資源(キャッシュ上のページ、プールしたバッファ)を読み手が必要とする間ピン留めし、最後の利用者が終わった時点で決定的に解放する。ただし読み取り 1 件ごとに interlocked 命令を払わずに。

**効果:**

- **run-length バッチングが大きい方の勝ち筋。** 連続する要素が同じ資源に属するなら、要素ごとではなく連続実行ごとに 1 回 retain する。4 ページにまたがる 128 行なら interlocked が 128 組ではなく 4 組で済む
- **楽観的 retain は小さい方の勝ち筋で、しかも競合時のみ。** CAS リトライループは競り負けるたびに読み直して再試行するが、`Interlocked.Increment` 1 発なら必ず 1 命令で前進する。非競合では両者は同等 — リトライループは実際には一度もリトライしないため
- 死亡の刻印をゼロではなく大きな負のバイアスで行うため、遅れて到着したインクリメントが死んだエントリを蘇生させることがない

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 楽観的: fetch-add 1 回、競合時もリトライストームが起きない
public bool TryRetain()
{
    var result = Interlocked.Increment(ref refCount);
    if (result >= 1)
    {
        return true;
    }

    Interlocked.Decrement(ref refCount);    // 死亡との競り負け
    return false;
}

public void Release()
{
    // 遅延インクリメントがカウントをゼロ超に戻せない大きさのバイアスであること
    if ((Interlocked.Decrement(ref refCount) == 0) &&
        (Interlocked.CompareExchange(ref refCount, int.MinValue / 2, 0) == 0))
    {
        Dispose();
    }
}

// ✅ 行ごとではなく連続実行ごとに retain
Page? last = null;
foreach (var row in rows)
{
    var page = row.Page;
    if (!ReferenceEquals(page, last))
    {
        if (page.TryRetain())
        {
            retained[retainedCount++] = page;
        }

        last = page;
    }
}
```

**ユースケース:** ページ / バッファキャッシュのピン留め — 範囲スキャンが読み取り中のページを退避されないよう固定し、最後の release で GC を待たずに決定的に解放する。

**実測結果(net10 / x86-64-v4):** 4 ページに散った 128 行への run-length バッチングは 1 行あたり 0.483 ns、行ごと retain の 7.68 ns に対して **0.06 倍(約 16 倍)**。プリミティブの入れ替えは **4 スレッド競合下で 0.57 倍**(29.30 → 16.60 ns)、**非競合では 1.00 倍**(7.720 対 7.728 ns、信頼区間が重複)。→ [測定結果](benchmarks/results/CON-02-RefCount.md)

**注意点:**

- **順序が重要 — まずバッチング、次にプリミティブ選択。** バッチングが約 16 倍、プリミティブの入れ替えは 1.75 倍でしかも実際に競合している場合のみ。非競合パスでプリミティブを替えても何も得られない
- 楽観的版の対価はコードサイズ(115 → 120 B)ではなく正しさの検証面。死亡バイアスを誤ると解放済みオブジェクトが蘇生し、バグから遠い場所で壊れる
- バッチングが正しいのは連続実行が本当に連続している場合のみ。グループ化を検証しないと、後続要素がまだ保持している資源を解放してしまう

---

### 🔒 CON-03: false sharing とキャッシュラインパディング

**目的:** ワーカーごとのカウンタが同一キャッシュラインに載ることで発生する、キャッシュ無効化の往復を断つ。

**効果:**

- 隣接スロットへの並行書き込みは、機械により **2 ワーカーで 4.0〜7.4 倍、8 ワーカーで 5.4〜29.7 倍**のコストを払う
- **パディングの有無は無条件、サイズは条件付き。** x86-64-v3 では 64 バイトでは足りず(8 ワーカーで 128 バイト版が 2.86 倍速い)、x86-64-v4 では 64 バイトで十分 — サイズは対象機のプリフェッチ粒度で選び、不明なら 128 バイトを既定にする
- `Interlocked` にしても罰則は消えず、むしろ増幅する

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ ワーカーごとのカウンタが 1〜2 本のキャッシュラインに同居する
private readonly long[] counters = new long[workerCount];

// ✅ 1 スロット = 128 バイト。隣接ラインのプリフェッチまで考慮した幅
[StructLayout(LayoutKind.Explicit, Size = 128)]
internal struct PaddedCounter
{
    [FieldOffset(0)]
    public long Value;
}

private readonly PaddedCounter[] counters = new PaddedCounter[workerCount];

// 配列だけで済ませるなら、ストライドを空けても等価
private readonly long[] strided = new long[workerCount * 16];   // 16 * 8 = 128 バイト間隔
```

**ユースケース:** ワーカーごとの統計カウンタ、シャーディングしたヒット数、リングバッファの head / tail、並列集計の中間バッファ。

**実測結果(net10 / x86-64-v4(Zen 5、12 物理 / 24 論理)、各ワーカー 50,000 回書き込み):**

| ワーカー | 隣接(基準) | **64 バイト** | 128 バイト | 隣接 + Interlocked | 128 バイト + Interlocked |
|---:|---:|---:|---:|---:|---:|
| 2 | 151.12 μs | **33.78 μs(0.22)** | 46.01 μs(0.30) | 891.01 μs(5.90) | 557.32 μs(3.69) |
| 4 | 495.02 μs | **38.43 μs(0.08)** | 104.93 μs(0.21) | 2,413.44 μs(4.88) | 830.15 μs(1.68) |
| 8 | 756.31 μs | 138.88 μs(0.18) | 139.13 μs(0.18) | 4,354.64 μs(5.76) | 1,046.98 μs(1.38) |

**測定したどの機でも本書中最大級の改善幅**(この機で 2 ワーカー 4.0〜4.5 倍、4〜8 ワーカー 5.4〜12.9 倍。x86-64-v3 では 7.4 倍と 29.7 倍)。スレッドスケジューリングのノイズがパディング済み行の比較対象より大きいため、**2 回測定**している。→ [測定結果](benchmarks/results/CON-03-FalseSharing.md)

**注意:**

- **条件付きなのはパディングの有無ではなくサイズ。** どちらの機でも、測定した全構成が隣接スロット比 4〜13 倍。適正サイズが不明でもパディング自体を省いてはいけない
- **サイズはキャッシュラインサイズではなく、対象機のプリフェッチ粒度で決める。** x86-64-v3 では 64 バイトでは足りず、8 ワーカーで 64 バイト版 150.59 μs 対 128 バイト版 52.66 μs(2.86 倍)。**ラインを対で引く**プリフェッチャが隣接 2 ラインを 1 つの競合粒度にしてしまうためで、BCL 自身が 128 バイトで詰めているのもこれが理由。x86-64-v4 ではどのワーカー数でも対効果が出ず、8 ワーカーで 64 と 128 は同値、2 / 4 ワーカーでは 64 バイトが 1.4〜2.7 倍**速い**
- **対象機が不明なら 128 バイトを既定にする。** 2 つの失敗の損が非対称だから: 過剰パディングの損は footprint と低競合時のスループット、不足の損は高競合で false sharing の罰則が丸ごと戻ること
- **実ワーカー数で測る。** 2 サイズは競合が上がるほど収束するので、低ワーカーのベンチは過剰パディングを最も悪く見せ、高ワーカーのベンチは不足を最も悪く見せる
- **`Interlocked` は罰則を隠さない。** 8 ワーカーで隣接 interlocked は隣接 volatile の 5.76 倍、パディング版との比は 4.2 倍。カウンタ配列に `Interlocked` を使う設計では本パターンが**前提条件**になる(単一変数を対象とする CON-01 には影響しない)
- 時間はワーカー数に比例するため、**比率は同一ワーカー数の中でのみ**意味を持つ
- メモリと引き換えである。ワーカー数ぶんの 128 バイトを払う価値があるのは、実際に並行して書かれるカウンタだけ
- キャッシュライン幅はハードウェア依存。本項の実測は Zen 3(64 バイトライン + 隣接ラインプリフェッチ)での値

---

### 🔒 CON-04: `Parallel` はまとまりで分ける

**目的:** `Parallel.For` で配列を処理するとき、要素ごとにデリゲートを呼ばず、コアの数のまとまりに分けて各まとまりを逐次のループ(SIMD 可)で処理する。

**効果(実測、net11 / x86-64-v4、24 論理コア):**

`int` の合計(1 件の仕事がとても軽い):

| 件数 | 逐次(SIMD) | 要素ごと | **まとまり** | PLINQ `Sum` |
|---:|---:|---:|---:|---:|
| 1 万 | 0.46 µs | 27.0 µs(58.6 倍) | 5.0 µs(10.9 倍) | 10.7 µs(23.4 倍) |
| 10 万 | 4.99 µs | 47.1 µs(9.46 倍) | 9.56 µs(1.92 倍) | 32.3 µs(6.47 倍) |
| 100 万 | 50.8 µs | 181 µs(3.57 倍) | **17.8 µs(0.35)** | 174 µs(3.43 倍) |
| 1,000 万 | 587 µs | 1,617 µs(2.76 倍) | **401 µs(0.68)** | 1,547 µs(2.64 倍) |

1 件が 5 ns ほどの計算(`Math.Sin` と `Math.Exp`):

| 件数 | 逐次 | 要素ごと | `Partitioner.Create` | **まとまり** |
|---:|---:|---:|---:|---:|
| 1,000 | 4.52 µs | 20.9 µs(4.63 倍) | 59.0 µs(13.1 倍) | 9.97 µs(2.21 倍) |
| 1 万 | 54.6 µs | 46.7 µs(0.85) | 63.8 µs(1.17 倍) | **22.3 µs(0.41)** |
| 10 万 | 564 µs | 144 µs(0.26) | **97.3 µs(0.17)** | 149 µs(0.26) |

- 軽い合計では、**要素ごとと PLINQ はどの長さでも逐次より遅い**。まとまりで分けると 100 万件から逐次に勝つ(1,000 万件ではメモリの読み出しで頭打ちになり 0.68 倍)
- 1 件の仕事が重いほど要素ごとでも速くなる(計算では 1 万件から)。それでも 1 万件ではまとまりが要素ごとの 0.48 倍。**1 件の仕事が軽いほど、まとまりで分ける**
- 並べて得をするのは、逐次で数十 µs 以上かかる量から。それより短い処理は並べない

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ 要素ごとにデリゲートを呼び、合計を共有する
Parallel.For(0, source.Length, () => 0, (i, _, local) => local + source[i], ...);

// ✅ コアの数に分け、各まとまりはベクトル化した逐次の合計にする
var workers = Environment.ProcessorCount;
var results = new int[workers];
Parallel.For(0, workers, i =>
{
    var start = (int)((long)source.Length * i / workers);
    var end = (int)((long)source.Length * (i + 1) / workers);
    results[i] = Sum(source.AsSpan(start, end - start));
});
return Sum(results);
```

**ユースケース:** 大きな配列の集計・変換、画像や行列の行ごとの処理、要素数の多いバッチの検証。

**注意:** まとまりの数を固定すると、まとまりごとに仕事の重さが違う入力では遅いまとまりに引きずられる。重さがばらつくなら `Partitioner.Create(0, length)` に任せる。重さがそろっていても、10 万件の計算では `Partitioner` の方が速い(97.3 µs 対 149 µs)。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/ParallelSumBenchmark.cs) / [測定結果](benchmarks/results/CON-04-ParallelChunk.md)

---

### 🔒 CON-05: 受け渡しの前に短く待つ

**目的:** 2 つのスレッドが交互に仕事を渡す所で、すぐ来るはずの合図をカーネルの待機で待たず、短く回って待ち、カーネルの待機と起床の往復を避ける。

**効果(実測、net11 / x86-64-v4、2 スレッドの往復 1 回。返事を作る時間ごと):**

| 合図 | 返事 0 µs | 返事 2 µs | 返事 20 µs |
|---|---:|---:|---:|
| `AutoResetEvent` | 6.95〜7.07 µs | 9.61〜10.25 µs | 25.80〜28.39 µs |
| `SemaphoreSlim` | 0.25〜0.27 µs | **2.36〜2.38 µs(0.23〜0.25)** | **20.40〜20.41 µs(0.72〜0.79)** |
| `ManualResetEventSlim`(回らない) | 6.83〜7.55 µs | 11.02〜11.20 µs | 26.20〜28.82 µs |
| `ManualResetEventSlim`(既定) | 0.13〜0.17 µs | **2.29〜2.31 µs(0.22〜0.24)** | 24.96〜25.59 µs(0.90〜0.97) |
| `ManualResetEventSlim`(2,047 回まで回る) | 0.13〜0.21 µs | **2.28〜2.30 µs(0.22〜0.24)** | **20.24〜20.28 µs(0.71〜0.79)** |
| 時間で上限を決めて回る(下の例) | 0.27〜0.31 µs | **2.27〜2.30 µs(0.22〜0.24)** | **20.21〜20.36 µs(0.72〜0.78)** |

- 返事が数 µs で来るなら、回ってから眠る形はどれも `AutoResetEvent` の 0.22〜0.25 倍。**既定は `SemaphoreSlim` か `ManualResetEventSlim`**
- **返事が長いときは、時間で上限を決めて回る。** 返事 20 µs では、`ManualResetEventSlim` の既定は回り終えて眠ってしまい 25.0〜25.6 µs、時間で決める形と長く回る形は 20.2〜20.4 µs
- 表は 2 回の測定の範囲。返事 0 µs の往復は、**2 つのスレッドがどのコアに載ったかで 2.5〜4.4 倍変わる**(既定の `ManualResetEventSlim`: Zen 5 の 1 コアの 2 スレッド 0.13 µs、Zen 5 の 2 コア 0.22 µs、Zen 5c の 2 コア 0.30 µs、Zen 5 と Zen 5c 0.51 µs)。どの載り方でも、回ってから眠る形は `AutoResetEvent` の 0.02〜0.09 倍

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 前の待ちから 50 µs 以内なら、25 µs までは回って待ち、来なければ眠る
public void Wait()
{
    var start = Stopwatch.GetTimestamp();
    if ((start - lastWait) < BurstTicks)
    {
        do
        {
            if (Volatile.Read(ref state) == Signaled)
            {
                break;
            }

            Thread.SpinWait(4);
        }
        while ((Stopwatch.GetTimestamp() - start) < SpinTicks);
    }

    if (Interlocked.CompareExchange(ref state, Parked, Empty) == Empty)
    {
        handle.WaitOne();
    }

    Volatile.Write(ref state, Empty);
    lastWait = Stopwatch.GetTimestamp();
}
```

**ユースケース:** 生産者と消費者が 1 対 1 で往復するパイプライン、要求と応答を別スレッドで受け渡す所、ゲームや音声の処理ループ。

**注意:** 回っている間は 1 コアを使う。コアが足りない環境や、待つ側が多い所では回らない形(`AutoResetEvent` や `SemaphoreSlim.WaitAsync`)にする。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/HandoffSpinBenchmark.cs) / [測定結果](benchmarks/results/CON-05-HandoffSpin.md)

---

### 🔒 CON-06: 読みが多い値のスナップショット

**目的:** 何本ものスレッドが読み、まれに書かれる複数フィールドの値(設定・統計・経路表)を、ロックなしで読めるようにする。

**効果(実測、net11 / x86-64-v4、`long` 4 つの値。読みは Zen 5 の 4 コアに固定した 2 回の測定の範囲):**

| 持ち方 | 読み(1 スレッド) | 読み(4 スレッド) | 書き |
|---|---:|---:|---:|
| `lock` | 8.99〜9.02 ns | 144〜154 ns | 10.40 ns |
| **番号(seqlock)** | **0.83 ns(0.09)** | **0.90〜0.91 ns(0.006)** | 10.98 ns・0 B |
| **差し替え(不変の入れ物)** | **0.71〜0.73 ns(0.08)** | **0.77 ns(0.005)** | 3.80 ns・48 B |

- 4 スレッドで読むと `lock` は 1 スレッドの 16〜17 倍に遅くなるが、番号と差し替えは 1.05〜1.10 倍にとどまる
- **選び方: まれに書くなら差し替え。書くときに確保したくないなら番号**(書きは `lock` と同じ程度)

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ✅ 差し替え: 書くたびに新しい入れ物を作り、参照 1 つを入れ替える
private Snapshot current = new(default);

public StateValue Read() => Volatile.Read(ref current).Value;

public void Write(StateValue value) => Volatile.Write(ref current, new Snapshot(value));

// ✅ 番号: 書く側は奇数にしてから書き、偶数に戻す。読む側は前後で番号が同じときだけ使う
public StateValue Read()
{
    var spinner = default(SpinWait);
    while (true)
    {
        var before = Volatile.Read(ref version);
        if ((before & 1) == 0)
        {
            var copy = value;
            Volatile.ReadBarrier();
            if (version == before)
            {
                return copy;
            }
        }

        spinner.SpinOnce();
    }
}
```

**ユースケース:** 実行中に差し替わる設定、監視用の統計値、読み取り専用の経路表・権限表。

**注意:**

- 番号の形は `Volatile.ReadBarrier`・`Volatile.WriteBarrier`(.NET 10 から)を使う。**番号を確かめるまで、読んだ値を使わない**(書きの途中の値を読むことがある)
- 番号の形で書く側が複数あるなら、書く側どうしは `lock` でそろえる
- 差し替えは、入れ物の中身を後から書き替えない(読む側が古い参照を持ち続けていても壊れないため)

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/SnapshotReadBenchmark.cs) / [測定結果](benchmarks/results/CON-06-SnapshotRead.md)

---
## 🖥️ SYS: システム・OS 機能

### 🖥️ SYS-01: 低コストの時刻・経過時間取得

**目的:** キャッシュ TTL・タイムアウト判定・経過時間測定で、壁時計時刻(`DateTime.UtcNow`)の取得コストを回避する。

**効果(実測、net10 / x86-64-v4):**

| API | 時間 | 比率 | 特性 |
|---|---|---|---|
| `DateTime.UtcNow` / `DateTimeOffset.UtcNow` | 21.5 / 21.7 ns | 1.00 | 壁時計時刻。システム時刻変更の影響を受ける |
| `Stopwatch.GetTimestamp` | 16.0 ns | 0.75 | 高分解能・単調。`Stopwatch.GetElapsedTime` で TimeSpan 化 |
| `Environment.TickCount64` | **1.08 ns** | **0.05(20 倍)** | 単調・ミリ秒単位(分解能 ~10〜16ms) |

**AOT:** ✅ 問題なし

**設計指針:**

- TTL・タイムアウト判定(ms 精度で十分)→ `Environment.TickCount64` の差分比較
- 高精度な経過時間測定 → `Stopwatch.GetTimestamp` + `Stopwatch.GetElapsedTime`
- 実際の日時が必要な場合のみ `DateTime.UtcNow`(判定用途に壁時計を使うとシステム時刻変更で誤動作するため、正しさの面でも単調クロックが優る)
- テスト容易性が必要な箇所は `TimeProvider`(.NET 8+)で抽象化し、ホットパスのみ直接 API を使う

**ユースケース:** キャッシュの有効期限、レートリミッタ、リトライ・タイムアウト管理、簡易メトリクス。

### 🖥️ SYS-02: 聞き手がいないときは測らない

**目的:** `System.Diagnostics.Metrics` の計測を、`Instrument.Enabled` で聞き手がいるときだけ行い、時刻の取得と記録の呼び出しを省く。

**効果(実測、net11 / x86-64-v4、`Histogram<double>` にタグ 1 つで記録):**

| | いつも測る | `Enabled` を見てから測る | 仕事だけ |
|---|---:|---:|---:|
| 聞き手なし | 41.67 ns | **1.69 ns(0.04)** | 1.62 ns |
| 聞き手あり | 41.98 | 42.08(1.00) | 1.64 |

- 聞き手がいないとき、測る費用はほぼ消える(仕事だけとの差 0.07 ns)
- 聞き手がいるときの `Enabled` の確認は測れない大きさ

**AOT:** ✅ 問題なし

**実装例:**

```csharp
// ❌ 聞き手がいなくても時刻を取り、記録を呼ぶ
var start = Stopwatch.GetTimestamp();
var result = Work();
histogram.Record(Stopwatch.GetElapsedTime(start).TotalMilliseconds, tag);

// ✅ Enabled を先に見る
var start = histogram.Enabled ? Stopwatch.GetTimestamp() : 0;
var result = Work();
if (start != 0)
{
    histogram.Record(Stopwatch.GetElapsedTime(start).TotalMilliseconds, tag);
}
```

**ユースケース:** ライブラリの中の所要時間・件数の計測、OpenTelemetry で集めるかどうかが配置先で決まるメトリクス。

**注意:** `Enabled` は聞き手が付いた後に `true` になる。値を取る前に 1 回だけ見て、測り始めと記録で同じ判断を使う(途中で変わっても記録を呼ばないだけで済む)。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/MetricsGateBenchmark.cs) / [測定結果](benchmarks/results/SYS-02-MetricsGate.md)

---

## 🗄️ DAT: データアクセス

### 🗄️ DAT-01: DB アクセスの列解決最適化

**目的:** `DbDataReader` から POCO へのマッピングで、行ごと・列ごとに繰り返される解決コストを読み取り開始前へ寄せる。

**効果:**

- **序数の事前解決**: 列名から序数を引く処理を行ごとに行わず、リーダー 1 本につき 1 回だけ確定する。序数を保持する `readonly struct` を作って `in` で渡せば、行マッピングは構造体フィールドの読み出しになる(MEM-04)
- **1 パス列解決**: `GetOrdinal(name)` を列数ぶん呼ぶ代わりに、`GetName(i)` を昇順に 1 回走査して全序数を確定する。欠落列を -1 のまま扱えるので、部分列 SELECT でも例外にならない(`GetOrdinal` は例外を投げる)
- **型別リーダーメソッド**: `GetValue` + アンボックスではなく `GetInt32` / `GetString` 等を直接呼ぶ。enum は基底型で読んでキャストする
- **結果セット形状のキャッシュ**: 「列名 + 列型」の組み合わせをキーにマッパーをキャッシュする(同じ POCO でも SELECT 列が違えば別マッパー)

**AOT:** ✅ 問題なし(生成コード or 手書きの場合。リフレクション/Emit ベースのマッパーは [aot-compatibility.md](docs/aot-compatibility.md) の AOTP-01/06 を参照)

**実装例:**

```csharp
// ✅ 序数は 1 回だけ解決して readonly struct に畳む
private readonly struct Ordinals(int id, int name, int createdAt)
{
    public readonly int Id = id;
    public readonly int Name = name;
    public readonly int CreatedAt = createdAt;
}

// ✅ GetName の 1 パス走査で全列を解決(欠落は -1 のまま)
static Ordinals ResolveOrdinals(DbDataReader reader)
{
    int id = -1, name = -1, createdAt = -1;
    for (var i = 0; i < reader.FieldCount; i++)
    {
        var column = reader.GetName(i);
        if (String.Equals(column, "Id", StringComparison.OrdinalIgnoreCase)) { id = i; }
        else if (String.Equals(column, "Name", StringComparison.OrdinalIgnoreCase)) { name = i; }
        else if (String.Equals(column, "CreatedAt", StringComparison.OrdinalIgnoreCase)) { createdAt = i; }
    }

    return new Ordinals(id, name, createdAt);
}

// ✅ 初行で序数を確定してからループ本体へ(毎行の「初回か?」判定を消す)
if (reader.Read())
{
    var ordinals = ResolveOrdinals(reader);
    do
    {
        list.Add(Map(reader, in ordinals));
    }
    while (reader.Read());
}
```

**列名照合の戦略選択:** 列数に応じて `String.Equals(OrdinalIgnoreCase)` の連鎖(少数)と サンプリングハッシュ switch(中〜多数)を使い分ける(COL-04 / BIT-01)。生成コードなら列数が生成時に分かるため出し分けられる。大小区別でよい照合なら**素の序数 switch** を出す — 64 件までは最速(TXT-10)で、24 列ではサンプリングハッシュ switch の 0.69〜0.71 倍・コードも 3〜4 割小さい。**その switch を使うためにプローブを正規化してはいけない:** 先に大文字化する形は SIMD でも列あたり 3.3〜4.2 ns を足し、測定した全条件で大小無視形に負ける(8 列で 2.4〜4.0 倍、24 列で 1.9〜2.9 倍)→ [LAB-ColumnMatch](benchmarks/results/LAB-ColumnMatch.md)。

**CommandBehavior の選択:**

| 指定 | 効果 | 注意 |
|---|---|---|
| `SequentialAccess` | 行全体をバッファせず前方のみ読む | **列を序数の昇順で読む必要がある**。プロパティ宣言順に読む実装では使えない |
| `SingleResult` / `SingleRow` | 不要な結果セット・行の準備を省く | 単一行/単一結果と分かっている場合のみ |
| `SchemaOnly` | 行を転送せずスキーマだけ取得 | 列型の事前解決に有効 |
| `CloseConnection` | リーダー破棄時に接続も閉じる | 自分で開いた接続のみ |

**実測結果(net10 / x86-64-v4、3 列 × 1000 行のインメモリリーダー、1 行あたり):**

| 方式 | 時間/行 | 比率 | 割り当て/行 | コードサイズ |
|---|---:|---|---:|---:|
| 毎行 `GetOrdinal` × 3(基準) | 7.45 ns | 1.00 | 0 B | 2,219 B |
| **序数キャッシュ struct + `in` 渡し** | **1.00 ns** | **0.13** | 0 B | 533 B |
| 序数キャッシュ + `GetValue` + キャスト | 4.26 ns | 0.57 | **48 B(❌ ボックス化)** | 1,169 B |

序数解決を行ループの外へ出すだけで約 8 倍。型別メソッド(`GetInt32` 等)を使わず `GetValue` に頼ると、行ごとに値型のボックス(int + bool = 48 B)が積み上がる。プロバイダの仮想ディスパッチと I/O は含まない(解決戦略の差分のみを分離して測定)。→ [測定結果](benchmarks/results/DAT-01-OrdinalResolve.md)

**注意:** 手書きで全部やるより、Source Generator で生成する方が保守しやすい。

---

## 🏭 GEN: コード生成

### 🏭 GEN-01: Emit 生成コードの高速化戦略

**目的:** 実行時 IL 生成(`DynamicMethod` / `TypeBuilder`)を使う場合に、生成される**コードそのもの**を速くする。

**効果:**

- **子ファクトリのインライン展開**: 生成デリゲートが別の生成デリゲートを呼ぶ構造だと呼び出しが連鎖する。子の構築手順を記録しておき、親の IL へ直接展開すると呼び出しが消える(展開量には上限を設ける)
- **定数埋め込み**: 依存が解決時に確定している(シングルトン等)なら、ファクトリ呼び出しではなくホルダーのフィールド読み出しだけを生成する
- **Holder 型のフィールドをデリゲートのターゲットにする**: 必要な個数のフィールドだけを持つ型を生成し `CreateDelegate(type, holder)` で束ねると、IL は `Ldarg_0; Ldfld` の直接フィールドアクセスになる(`object[]` の添字もクロージャ参照も不要)
- ~~具象デリゲート型の Invoke を `Call` で呼ぶ~~: **net10 では効果なしを確認**(生成コードが完全一致 — 下記実測)。ターゲットフィールドの読み出しが null チェックを兼ねるため、JIT が `callvirt` のチェックを消す
- **IL サイズの最小化**: `Ldc_I4_0..8` / `Ldarg_0..3` など短縮オペコードを値域で選ぶ

**AOT:** ❌ **非互換**。Reflection.Emit は Native AOT で `PlatformNotSupportedException`([aot-compatibility.md](docs/aot-compatibility.md) の AOTP-01)

**適用条件:** JIT 環境専用の高速パスとして実装し、AOT では静的フォールバックへ切り替える二重パス構成(AOTS-08)にする。

```csharp
public static Func<T> CreateFactory<T>() where T : new()
{
    // IsDynamicCodeCompiled で判定する(インタープリタ環境では Emit が逆に遅い)
    if (RuntimeFeature.IsDynamicCodeCompiled)
    {
        return EmitFactoryBuilder.Build<T>();
    }

    return static () => new T();
}
```

**設計指針:** **新規開発では Source Generator(AOTS-01)を第一選択**とする。Emit は「既存資産の維持」「利用者のコード生成が不可能な動的シナリオ」に限り、上記のフォールバックとセットで使う。

**実測結果(net10 / x86-64-v4、2 依存のファクトリ呼び出し):**

| ターゲット戦略 | 時間 | 比率 |
|---|---:|---|
| C# クロージャラムダ(参照値) | 3.77 ns | 1.00 |
| **Holder フィールド(`ldfld` 直読み)** | **4.23 ns** | **1.12(ほぼ同等)** |
| closure 配列(`ldelem` + `castclass`) | 4.61 ns | 1.22(❌) |
| 子ファクトリ連鎖(Callvirt) | 6.36 ns | 1.69(❌) |
| 子ファクトリ連鎖(Call) | 6.46 ns | 1.71(❌) |

Holder フィールドターゲットはコンパイル済みクロージャに肉薄する(同じ `ldfld` 形になるため)。closure 配列は 1.2 倍、子デリゲート連鎖は 1.7 倍のペナルティ — **インライン展開と Holder 化が効く**という主張は実測で確認。

一方 `Call` vs `Callvirt` 置換は計測 6.36 vs 6.46 ns で信頼区間が重なったため、判定ポリシーに従い **JitDisasm で生成コードを比較 → 68 命令・229 バイトが完全一致**。デリゲート Invoke ではターゲットフィールドの読み出し(`mov rcx, [delegate+0x08]`)がハードウェア null チェックを兼ねるため、`callvirt` のチェックが JIT で消える。よって**誤差ではなく「差なし」— net10 のデリゲート Invoke に対してこの置換は効果がない**(R-17 として不採用一覧に記録)。→ [測定結果](benchmarks/results/GEN-01-EmitStrategy.md)

**注意:** 生成コードの検証は通常のテストでは漏れやすいため、生成物の等価性テストを必ず用意する。

---

### 🏭 GEN-02: Source Generator 生成コードの設計

**目的:** Source Generator(AOTS-01)で**どのようなコードを生成すればパフォーマンスを実現できるか**を確定させる。ジェネレータの実装方法ではなく、出力すべきコードの形の指針。

**設計の 3 原則:**

1. **実行時解決をビルド時へ移す** — 辞書引き・リフレクション・ハッシュ計算・文字列組み立てを、定数・switch・直書き `new` に焼き込む
2. **件数・形状で出し分ける** — ジェネレータは対象の件数・型を知っている。実行時ライブラリにはできない「N に応じた実装切り替え」を生成時に行う
3. **測定済みパターンで構成する** — 生成コードの中身は本カタログの採用パターンのみ。不採用(R-01〜R-24)を含めない

**AOT:** ✅ 問題なし(AOT 対応の根本手段そのもの)

**シナリオ → 生成すべき形(要約。コード例と根拠は [生成コードパターン集](docs/generated-code-patterns.md)):**

| シナリオ | 生成すべき形 | 根拠実測 |
|---|---|---|
| 名前 → インデックス解決 | ≤4 件は Equals 連鎖 / 5〜64 件は素の switch / 64 件超はサンプリングハッシュ switch(定数焼き込み) | TXT-10 / COL-04 / R-07 |
| 型別成果物(SQL・型名・キー) | const / static readonly / `"..."u8` へ直書き | TYP-06(0.09 ns) |
| DB 行マッパー | 序数 struct + `in` 渡し + 型別 getter(`GetValue` は生成しない) | DAT-01(0.13 倍) |
| ファクトリ / DI | 依存グラフを `new` 直書きへインライン展開(子ファクトリ連鎖を生成しない) | GEN-01(連鎖 2.3 倍) |
| 整形・シリアライズ | `TryFormat` 直呼び + u8 リテラル + `string.Create` + テーブル(TXT-01) | TXT-01 / 05 / 07、R-16 |
| enum 特化 | 名前スイッチの適用 + ToString は switch 定数返し | TXT-10 / COL-04 に帰着 |
| コレクション変換 | 容量確定 + `SetCount` + Span 直書きループ | COL-01 / COL-06 |
| 変更通知・イベント | EventArgs の static readonly 焼き込み + 購読数に応じた形 | DSP-03 / DSP-04 |
| 型ごとのメタデータ表 | 型には `Instance` だけを置き、表は入れ子の型へ(型の初期化子を分ける) | LAB-TypeInitGranularity(起動 0.47 倍、AOT 0.40 倍) |

**❌ 生成してはいけないコード(アンチ生成):** typeof キャッシュ(R-01)、無条件 Frozen 化(R-08)、性能目的 readonly(R-10)、CopyBlock 置換(R-14)、手書き桁詰め(R-16)、Call 置換(R-17)、手動 ref 走査(R-02)、自前ハッシュループ(BIT-04)、実行時 Type キー辞書の主経路化(TYP-01)。一覧と理由は[生成コードパターン集](docs/generated-code-patterns.md)の第 9 節。

**GEN-01 との関係:** 直書き生成コードは Emit の最良形(Holder フィールド 6.55 ns ≒ クロージャ 6.23 ns)と同等の形を AOT 安全に出力できる。Emit 併設(AOTS-08 の二重パス)が要るのは「ビルド時に生成できない動的シナリオ」だけ。

**注意:** 生成コードにも等価性テストと本書の検証プロセス(誤差ポリシー含む)を適用する。

---

### 🏭 GEN-03: リフレクション呼び出しの引数配列の排除

**目的:** Emit(GEN-01)が使えない Native AOT / iOS の経路で、`ConstructorInfo.Invoke` / `PropertyInfo.SetValue` が呼び出しごとに確保する `object?[]` を、`ConstructorInvoker` / `MethodInvoker`(.NET 8+)または `CreateDelegate<T>` で消す。

- `ci.Invoke(new object?[] { … })` は 1 回 **24 + 8n バイト**。`pi.SetValue` は CoreCLR では配列を作らないが、**Native AOT と Mono では内部で 32 バイト**確保する
- `ConstructorInvoker` / `MethodInvoker` は引数 4 個までを直接受け、それ以上は `Span` で受ける。工場を 1 回作るコストは増えるが、数回呼べば元が取れる。消せる引数配列がない引数なしのメソッドでも `MethodInfo.Invoke(target, null)` より速い
- 署名が静的に分かるなら `mi.CreateDelegate<Func<TSource, TDestination>>()` が最速。**`in` 引数は型引数にできない**ので、その場合だけ `MethodInvoker` にする
- 例外の包み方が変わる。`Invoke` は `TargetInvocationException` で包み、Invoker 系は包まない。経路間で揃えるなら、配列を使わない側にも `BindingFlags.DoNotWrapExceptions` を付ける。引数の変換(拡大変換・列挙から基底の整数)は `Invoke` と Invoker 系で同じで、違うのは包みだけ

```csharp
// ❌ 呼び出しごとに object?[] を確保し、例外を TargetInvocationException で包む
var instance = constructor.Invoke([boxedValue]);

// ✅ 1 回作った invoker に引数を直接渡す
private static readonly ConstructorInvoker Invoker = ConstructorInvoker.Create(constructor);
var instance = Invoker.Invoke(boxedValue);
```

**実測結果(net11 / x86-64-v4、JIT と NativeAOT):** 引数 1 個のコンストラクタは JIT で **9.43 ns・56 B → Invoker 5.25 ns・24 B(0.56 倍)→ 型つきデリゲート 3.21 ns・24 B(0.34 倍)**、NativeAOT で **18.0 ns・56 B → 15.4 ns・24 B(0.86 倍)→ 3.58 ns・24 B(0.20 倍)**。setter は JIT の `SetValue` が **6.40 ns・0 B**(CoreCLR は配列を作らない)、NativeAOT が **20.4 ns・32 B → 13.2 ns・0 B(0.65 倍)→ 3.71 ns・0 B(0.18 倍)**。どの形にも残る 24 B は生成したインスタンスそのもの(ベンチは引数を事前に箱へ入れてある)。引数なしのメソッドは JIT で **6.32 → `MethodInvoker` 5.79 ns(0.92 倍)**、NativeAOT で **13.3 → 11.5 ns(0.87 倍)**、void は 4.77 → 3.97 ns(0.83 倍)/ 10.6 → 8.98 ns(0.85 倍)。getter は JIT で `GetValue` **6.59 → `MethodInvoker` 5.71 ns(0.87 倍)**、NativeAOT では 11.7 vs 11.6 ns で同等、型つきデリゲートは 2.08 / 3.57 ns(箱なし)。別環境(Zen 3 機)では、引数 16 個が **225.0 ns・264 B → 145.9 ns・112 B**。→ [測定結果](benchmarks/results/GEN-03-ReflectionInvoke.md)

**実行の構成で順位が入れ替わる(引数なしの生成、net11 / x86-64-v4):** ① JIT、② `PublishAot=true` のプロジェクトを `dotnet run`(JIT は動くが `IsDynamicCodeCompiled` が false)、③ 発行した Native AOT。割り当てはフラグ付きの `Activator` 以外 24 B。

| 形 | ① | ② | ③ |
|---|---:|---:|---:|
| `Activator.CreateInstance(type)` | 3.64 ns | 5.94 ns | **30.6 ns** |
| `Activator.CreateInstance<T>()` | 4.24 ns | 6.11 ns | **4.63 ns** |
| `ConstructorInvoker.Invoke()` | 4.53 ns | **49.8 ns** | 11.7 ns |
| `ci.Invoke(null)` | 5.32 ns | **51.9 ns** | 8.85 ns |
| `ci.Invoke(BindingFlags.DoNotWrapExceptions, null, null, null)` | 5.16 ns | **51.0 ns** | 8.70 ns |
| `Activator.CreateInstance(type, Public \| Instance \| DoNotWrapExceptions, null, null, null)` | 67.7 ns・280 B | 86.5 ns・280 B | 83.8 ns・264 B |

②では Invoker 系と `ci.Invoke` が①の約 10 倍になり、`Activator` の 2 形だけが①に近い。③では `Activator.CreateInstance(Type)` が `ci.Invoke` の 3.5 倍で、型引数で呼べる `Activator.CreateInstance<T>()` が最速。`DoNotWrapExceptions` を付けること自体の差は 3 構成とも誤差の範囲。②の測り方は [benchmark-methodology](docs/benchmark-methodology.md) の NativeAOT の節

**注意:**

- 値型引数の箱は残る。完全に消すには `CreateDelegate<T>` の型つき経路か GEN-02(Source Generator)
- **getter は置き換えても得が小さい。** `MethodInvoker` は JIT で 0.87 倍、NativeAOT では同等(AOT の `GetValue` は `GetMethod.Invoke` より速い経路を持ち、11.7 vs 13.2 ns。JIT では 2 つに差はない)。名前で実行時に引くプロパティは `CreateDelegate<T>` を使えない(プロパティの型がコンパイル時に決まらず、`MakeGenericMethod` は AOT で使えない)。setter は Invoker・getter は素の `GetValue` という反射アクセサーの形でも損はない
- **③では `Activator.CreateInstance(Type)` を避ける。** 型引数で呼べるなら `Activator.CreateInstance<T>()`、呼べないなら `ConstructorInfo.Invoke`(上の表で 30.6 ns に対し 4.63 / 8.85 ns)
- **フラグ付きの `Activator.CreateInstance(Type, BindingFlags, …)` は使わない。** どの構成でも最も遅く 264〜280 B 確保し、型の注釈に `PublicConstructors | NonPublicConstructors` を求める
- ②は `PublishAot=true` のプロジェクトを `dotnet run` したときに出る(発行していないので JIT のまま)。②と③は `RuntimeFeature` では同じ値で、JIT の有無は `JitInfo.GetCompiledMethodCount()`(③だけ 0。ReadyToRun で発行したアプリも 0 にならない)で見分ける
- `Invoker` 系は .NET 8 以降。`net8.0` を含む多ターゲットでは、コレクション式の `Span` 渡しでコンパイラが internal な `InlineArray` 型を生成し、DLL が 3〜4 KB 増える
- 💥 包まなくなると `Type.Missing`・インデクサー・自作 `ConstructorInfo` などで例外の型が変わる。AOT の経路を JIT の経路(Emit 版は包まない)に揃える向きの変更として扱う

### 🏭 GEN-04: 構造体のビジターに展開させる生成コード

**目的:** 型のメンバーを順に処理するコード(チェックサム・書き出し・比較)を、処理ごとに生成せず、**メンバーの並びだけ**を `Accept<TVisitor>(ref TVisitor)` として生成し、処理は構造体のビジターで書く。

**効果(実測、6 メンバーの型 1 つを処理):**

| 形 | net11 / x86-64-v4 | NativeAOT |
|---|---:|---:|
| 手書き | 1.64 ns | 1.86 ns |
| **構造体のビジター** | **1.67 ns(1.02)** | **3.09 ns(1.66)** |
| インターフェースのビジター(1 種類) | 2.70 ns(1.65) | 9.51 ns(5.10) |
| インターフェースのビジター(4 種類が混ざる) | 8.24 ns(5.04) | 12.53 ns(6.72) |
| 取得関数の表(`Func<T, object>[]`) | 17.48 ns・120 B(10.7) | 17.73 ns・120 B(9.51) |

- JIT では構造体のビジターが手書きと重なる(型引数ごとに特殊化され、`Visit` がインライン化される)
- **NativeAOT では手書きの 1.66 倍**になるが、インターフェースのビジターの 0.33 倍
- **値を `object` で受ける表は作らない。** 値型が箱に入り、最も遅い

**AOT:** ✅ 問題なし(上のとおり手書きとの差は JIT より大きい)

**実装例:**

```csharp
public interface IMemberVisitor
{
    void Visit(int value);

    void Visit(string value);
}

// ✅ 生成するのはメンバーの並びだけ。訪れる側は型引数の構造体
internal readonly struct OrderShape(Order order) : IMemberShape
{
    public void Accept<TVisitor>(ref TVisitor visitor)
        where TVisitor : struct, IMemberVisitor
    {
        visitor.Visit(order.Id);
        visitor.Visit(order.Name);
    }
}

// ❌ 取得関数の表(値が object で返り、値型は箱に入る)
static readonly Func<Order, object>[] Getters = [static x => x.Id, static x => x.Name];
```

**ユースケース:** Source Generator が作るチェックサム・等値比較・シリアライズ・差分検出。処理の種類が増えても生成するコードは 1 つで済む。

**注意:** 訪れる側を参照型やインターフェースの変数で渡すと特殊化されず、インターフェースのビジターの数字になる。`ref` で構造体のまま渡す。

**リポジトリ内実装:** [ベンチマーク](benchmarks/PerformancePatterns.Benchmarks/Lab/ShapeVisitorBenchmark.cs) / [測定結果](benchmarks/results/GEN-04-ShapeVisitor.md)

---

## 🤖 net10 では手書き不要になった最適化(ランタイム自動化の記録)

かつて有効だった(または有効とされてきた)手書き最適化のうち、**現行ランタイム(.NET 10)が自動で行うため書く必要がなくなったもの**の一覧。生成コード・AI によるコード生成では、これらを「速くするため」に出力しないこと(可読な素直な形で書けば同じコードになる)。

| 手書きしていた形 | ランタイムが自動でやること | 確認方法 | 記録 |
|---|---|---|---|
| `(uint)(v - min) <= max - min` の範囲チェック変換 | JIT が 2 比較形を符号なし 1 比較へ自動融合 | Tier1 生成コード一致 | [R-18](benchmarks/results/LAB-RangeCheck.md) |
| 定数 2 の累乗サイズの `%` を `&` マスクへ書き換え | JIT が定数剰余を AND 形へ畳み込み | 実測でマスクと同水準 | [BIT-02](benchmarks/results/BIT-02-PowerOfTwoMask.md) |
| 小さなヘルパーへの `AggressiveInlining` 付与 | 既定ポリシー(PGO)がループ持ちでもインライン化 | 呼び出し側 Tier1 コード一致(94 B) | [JIT-01](benchmarks/results/JIT-01-Inlining.md) |
| `new T[0]` を `Array.Empty<T>()` へ置換 | 空配列を共有化し割り当てゼロに(コードサイズは `[]` が小) | BDN 割り当てゼロ実測 | [STK-07](benchmarks/results/STK-07-LazyAllocation.md) |
| 単一 Span ループの `GetReference` + `Unsafe.Add` 化 | 標準 for で境界チェックを完全除去 | 手動化は 1.07〜1.13 倍遅 | [R-02](docs/rejected-patterns.md) |
| **複数 Span** の単純ループの手動 ref 走査 | 索引形の境界チェックをループの外へ出し、添字をバイト位置の加算に畳む(0.23 ns/要素) | 手動化は `int` の添字の符号拡張が毎回残り 1.21 倍遅 | [R-02](benchmarks/results/LAB-DualSpanWalk.md) |
| 配列走査の `GetArrayDataReference` + `Unsafe.Add` 化 | 索引形の境界チェックを除去 | 逐次で 1.05 倍遅、ランダムでも差なし | [R-02](benchmarks/results/LAB-ArrayDataReference.md) |
| 速度目的の関数ポインタ `delegate*` 化 | デリゲートは PGO が推測脱仮想化 + インライン化 | 関数ポインタは calli で投機不可、6.04 倍遅 | [DSP-02](benchmarks/results/DSP-02-CallAbstraction.md) |
| `typeof(X)` の static readonly キャッシュ | Tier1 で凍結 RuntimeType ポインタの即値へ定数化 | 生成コード完全一致(11 B) | [R-01](docs/rejected-patterns.md) |
| ループ構文の書き分け(for / while) | 同一の命令列へ正規化 | 生成コード一致(28 B) | [R-04](docs/rejected-patterns.md) |
| デリゲート Invoke の `call` 置換(null チェック回避) | ターゲットフィールド読みが null チェックを兼務 | 生成コード完全一致(229 B) | [R-17](docs/rejected-patterns.md) |
| 手書きの桁整形ループ(右詰めシフト・逆順書き) | `TryFormat` 内部が桁数計算・2 桁テーブル・アンロール済み | TryFormat の 2.5〜4.8 倍遅 | [R-16](docs/rejected-patterns.md) |
| 自前ハッシュループ(FNV-1a 等) | `string.GetHashCode` / XxHash3 がベクトル化済み | 64 文字以降で自前が逆転負け | [BIT-04](benchmarks/results/BIT-04-XxHash3.md) |
| エスケープしないボックスの回避 | エスケープ解析がスタック化(0.004 ns) | STK-05 実測例 | [STK-05](#-stk-05-ボックス化回避と頻出値キャッシュ) |
| メソッドの外へ出ない小さい配列(長さが定数)を `stackalloc` へ書き換え | エスケープ解析がスタックに置く(16・64・256 B、stackalloc と同じ時間) | BDN 割り当てゼロ実測(net10・net11)。インライン化しない呼び先へ渡すと 40〜280 B | [STK-06](benchmarks/results/NET11-Revalidation.md#smallarrayescapebenchmark) |
| 末尾要素の事前タッチによる境界チェック誘導 | ヒントなしで同一(全バリアント差なし) | net10 / net8 実測(当時) | [R-15](docs/rejected-patterns.md) |

**読み方:** ここに載っている形は「書いても壊れない」が、**書く理由がもうない**。手書きが依然必要な境界(複合条件の範囲チェック、実行時サイズのマスク、複数 Span の同時走査、エスケープするボックス等)は各パターン本文・不採用記録の「代わりにやること」を参照。エスケープ解析によるスタック化は定常(Tier1)の話で、起動直後は Tier1 に上がるまで割り当てる(続けて 10 万回呼んでもまだ上がらないことがある。`DOTNET_TieredCompilation=0` なら 1 回目から 0 B)。単相の列挙子は PGO に頼るので、PGO のない Native AOT と `TieredCompilation=0` では確保する。逃げないボックスと小さい配列は Native AOT でも消えるが、配列をヘルパーに渡す形はインライン化されないと確保する(「⚠️ AOT では前提が変わる項目」)。

---

## 🤖 net11 で手書き不要になった最適化(ランタイム自動化の記録)

上の net10 の表と同じ基準で、**.NET 11 の JIT・BCL が自動で行うようになったもの**の一覧(2026-11 の再検証、HX 370)。`net10.0` を含む多ターゲットでは、net10 側に回避策が引き続き要る。

| 手書きしていた形 | net11 が自動でやること | 確認方法 | 記録 |
|---|---|---|---|
| ジェネリック文脈(`T : Enum`)の `Equals` を `EqualityComparer<T>.Default` / `Unsafe.As` で回避 | 基底整数の直接比較へ畳む | 5.42 ns・48 B → 0.80 ns・0 B | [F2](benchmarks/results/NET11-Revalidation.md#f2-genericenumequalsbenchmark) |
| `Nullable<T>` を箱に入れないための書き換え | 箱を展開してエスケープ解析でスタック化 | 24 → 0 B | [B2](benchmarks/results/NET11-Revalidation.md#b2-nullableboxingbenchmark) |
| ホットパスのジェネリック仮想メソッドを非ジェネリックへ書き換え | devirt + インライン化 | 3.34 → 0.80 ns、コード 272 → 4 B | [C1](benchmarks/results/NET11-Revalidation.md#c1-genericvirtualdevirtbenchmark) |
| ドメイン型の SIMD 演算をフィールドごとに書く | `Unsafe.BitCast` した struct をベクタ表現のまま保持 | 退避が消え 4,447 → 562 ns | [E5](benchmarks/results/NET11-Revalidation.md#e5-bitcaststructvectorbenchmark) |
| `!=` 終端の for を `<` へ書き換え | `!=` 終端でも境界チェックを除去 | チェックあり 63 B → なし 33 B | [R-04](benchmarks/results/R-04-LoopForm.md) |
| Slice の末尾読み・Slice で前進するループを index 算術 / ref に開く | Slice 後の固定幅読みと前進を追跡 | 68 → 23 B、130 → 85 B、チェックなし | [A3](benchmarks/results/NET11-Revalidation.md#a3-slicetailreadbenchmark) |
| `LeadingZeroCount` / `PopCount` / ビット OR 由来の添字を unsafe で引く | 結果の値域を認識してチェックを除去 | 75 → 58 B、97 → 80 B | [A4](benchmarks/results/NET11-Revalidation.md#a4-bitderivedindexbenchmark) |
| 範囲ガードの後で `checked` を外す | ガードからオーバーフローしないことを証明 | 分岐が消え、narrowing は命令列一致 | [A6](benchmarks/results/NET11-Revalidation.md#a6-checkedafterguardbenchmark) |
| uint ガードの後の `span[i - 1]` を ref で読む | ガードが `i >= 0` も記録 | 104 → 85 B、チェックなし | [A5](benchmarks/results/NET11-Revalidation.md#a5-unsignedguardoffsetbenchmark) |
| 空白探索用の自前 `SearchValues` | `IndexOfAnyWhiteSpace` 系 API が同じ探索器を使う | 19.0 vs 19.0 ns、同サイズのコード | [E1](benchmarks/results/NET11-Revalidation.md#e1-whitespacesearchbenchmark) |
| `Sse2.UnpackLow` / `UnpackHigh` によるインターリーブ | portable な `Vector128.ZipLower` / `ZipUpper` | 命令列一致 | [E4](benchmarks/results/NET11-Revalidation.md#e4-vectorlaneapibenchmark) |
| `Span.Sort` に struct 比較子を渡すのを避ける | struct 比較子を箱に入れず特殊化 | 4,014 ns・88 B → 603 ns・0 B | [E2](benchmarks/results/NET11-Revalidation.md#e2-spansortcomparerbenchmark) |
| 確保を避けるための async 消去 / `ValueTask`(runtime-async を有効にしたアプリ。ライブラリの `lib/net11.0` は除く) | JIT が async を下位変換し、途中の Task を作らない | 73 → 0 B | [D1](benchmarks/results/ASY-01-AsyncElision.md) |

**読み方:** net10 の表と同じく「書いても壊れない」が、net11 では書く理由がない。回避策を外せるのはターゲットから `net10.0` が外れた時点。runtime-async はオプトインで、既定のコンパイルでは ASY-01 / ASY-05 の根拠はそのまま残る。**ライブラリの `lib/net11.0` では有効にできない**(Blazor WebAssembly の Mono が `PlatformNotSupportedException` で断る)ので、ライブラリの素通しと `ValueTask` の書き方は残す。使う所・まだ使わない所は [ASY-09](#-asy-09-runtime-async-の使い所)。

**net11 で遅くなったもの(2 プロセスで再現、判定は不変):** `ArrayPool<byte>.Shared` の Rent/Return 1.26〜1.31 倍([BUF-05](#-buf-05-一時バッファの段階戦略stackalloc--arraypool-統合))、`Environment.TickCount64` 1.39〜1.41 倍([SYS-01](#️-sys-01-低コストの時刻経過時間取得))、容量制限ありのチャネル 1.24〜1.27 倍([ASY-02](#-asy-02-systemthreadingchannels-による生産者消費者))、`await foreach` 1.17〜1.18 倍([ASY-04](#-asy-04-iasyncenumerable-のコスト認知と使い分け))、PipeReader 1.06 倍([SEQ-05](#-seq-05-長さ未知ストリームの読み出し再確保コピー連鎖の排除))。単一プロセスで見えたそれ以外の net11 の遅れは、別プロセスでの再測定と逆アセンブリ比較で残らなかった(コード配置・Dynamic PGO・遠い呼び出し形。[docs/benchmark-methodology.md](docs/benchmark-methodology.md) の落とし穴 11、不採用手法 R-24)。

---

## ⚠️ AOT では前提が変わる項目

本書の実測は、断りのないかぎり **JIT(net10 か net11、Dynamic PGO 有効)** で取得している。Native AOT には JIT も PGO も存在しないため、**「PGO の投機的最適化に依存して速かった形」は AOT で優位性を失う**。AOT を主戦場にする場合は以下を再評価する。

| 項目 | JIT(PGO あり)での実測 | AOT で起きること | AOT 向けの指針 |
|---|---|---|---|
| デリゲート vs 関数ポインタ(DSP-02) | デリゲート 1.21 倍 < 関数ポインタ 5.00 倍 | **実測: 差は縮むのではなく反転する。** デリゲート 5.62 倍に対し関数ポインタ 4.82 倍。デリゲートが推測付き脱仮想化を失って絶対値で 4.7 倍悪化(269 → 1,271 ns)する一方、関数ポインタはほぼ動かない(1,111 → 1,090 ns)。インターフェース/抽象ディスパッチも概ね倍増し 1.06 → 1.30 倍 | 具象 sealed 型で保持する(両実行形態とも不変)。AOT では関数ポインタが崖ではなくなり、デリゲートが崖になる |
| インターフェース経由の呼び出し(DSP-01) | sealed の有無で差なし(PGO が単相を推測) | **実測: インターフェース型の呼び出し箇所を sealed にしても依然として無価値**(JIT 0.99 倍 / AOT 1.00 倍)。具象型で持つ価値はインターフェース次第で、DSP-01 では 0.92 → 0.96 倍(実装がバイト一致で ILC に重複排除される)だが、実装が実際に異なる DSP-02 では 1.06 → 1.30 倍 | ホットパスでは**具象型**で持つ。`sealed` 単独は依然として無価値。インターフェースディスパッチのコストは DSP-02 の数値を信頼する |
| 小さなヘルパーのインライン化(JIT-01) | 既定ポリシーが自動でインライン化(属性は差なし) | **実測: 予測どおりで、今回の AOT 再測定で最大の振れ幅。** 既定ポリシーがインライン化を拒否し(`DefaultPolicy` 1,392 ns と `NoInline` 1,395 ns が一致)、`AggressiveInlining` が **0.69 倍**の価値を持つ。JIT のインライン化済み既定すら上回る | ヒューリスティクスが断りうる小さなホットヘルパー(ループを含むものは筆頭)には **`AggressiveInlining` を明示する**。JIT では無コスト、AOT では決定的 |
| `AggressiveOptimization` | Dynamic PGO を無効化するため**かえって遅くなりうる** | **実測: 予測どおりで、JIT 側の代償は深刻。** PGO に依存する形(ループ内のインターフェースディスパッチ)では JIT で **5.79 倍**、依存しない直線的な算術でも 1.26 倍。AOT では 0.95 / 1.02 倍で完全に不活性 | **新規コードには付けない**が、既存コードから外すかは形状で判断する(JIT-01 の適用実測表を参照)— ホットパスに投機できるディスパッチが無い場合、外すと tier-0 昇格のコストが露出して最大 1.31 倍悪化する。AOT では本当に何も起きない。→ [測定結果](benchmarks/results/LAB-AotAssumptions.md) |
| 実行時コード生成(GEN-01) | Emit の最良形はコンパイル済みと同等 | `PlatformNotSupportedException`(AOTP-01) | Source Generator(GEN-02)へ置換する |
| 引数なしの生成(GEN-03) | `Activator.CreateInstance(Type)` が最速(3.64 ns)、`ci.Invoke` 5.32 ns | **順位が反転する。** `Activator.CreateInstance(Type)` は 30.6 ns で `ci.Invoke`(8.85 ns)の 3.5 倍、`Activator.CreateInstance<T>()` は 4.63 ns。`PublishAot` のプロジェクトを `dotnet run` した段階では、逆に Invoker 系が約 10 倍になる | 型引数で呼べるなら `CreateInstance<T>()`、呼べないなら `ConstructorInfo.Invoke` |
| Type キーのハッシュ取得元(TYP-07) | `TypeHandle.Value` が仮想 `GetHashCode` 比 hit 0.62 倍 | **順位が反転する。** 仮想呼び出しが 3 者中最速になる(型グラフが閉じているため静的に脱仮想化される)。それに対し handle は hit 1.08 倍 / miss 1.19 倍、identity は 1.18 倍 / 1.23 倍 | **素の `type.GetHashCode()` を使う。** ハンドル手法はここでは悪化要因。なお 8 バイト整列は AOT でも成立するので `>> 3` 自体は正しいまま、割に合わなくなるだけ |
| Type キー辞書のキー型(TYP-07 補遺) | `RuntimeTypeHandle` キーが hit 0.72 倍、`TypeHandle.Value` の class comparer も同値 | **前提は変わらず差が広がる。** `Dictionary<Type>` は comparer へのインターフェース呼び出しが devirt されず JIT の 2 倍遅くなり、`RuntimeTypeHandle` キーは値型キー経路のまま hit 0.50 倍・miss 0.62 倍。class comparer は 0.94 / 1.03 倍(ディスパッチ形 1.11 倍)で無効 | **AOT を出荷するなら `RuntimeTypeHandle` キー(ALC の回収がなければ `IntPtr` キー)。** comparer 方式は選ばない |
| エスケープ解析と PGO に頼る 0 B(STK-03・STK-06・net10 の表) | 単相の `IEnumerable<int>` は配列の 1.06 倍・0 B、メソッドの外へ出ない `new byte[16〜256]` は 0 B | **実測: インライン化と PGO の差で確保する。** 単相の `IEnumerable<int>` は 15.3 倍・32 B。`new byte[N]` は同じメソッドの中だけで使えば 0 B だが、属性のない小さいヘルパー(`Span` を受けて埋めて足す)に渡すと 40〜280 B(JIT はそのヘルパーをインライン化して 0 B)。逃げないボックスは 0 B | AOT で出すなら struct 列挙子(STK-03、AOT でも 0.99 倍・0 B)と `stackalloc`(STK-06、0 B)を手で書く。→ [測定結果](benchmarks/results/NET11-Revalidation.md#smallarrayescapebenchmark) |
| 型引数で組む連鎖(DSP-07) | 1,024 件で構造体 1.16 倍、デリゲート 1.90 倍、LINQ 2.58 倍(手書き比) | **実測: デリゲートと LINQ だけが重くなる。** デリゲート 6.97 倍、LINQ 39.8 倍に対し、構造体は 1.10 倍のまま | 組み方がコンパイル時に決まる連鎖は構造体で組む |

**逆に AOT で有利になる項目(実測):** TYP-04 / TYP-06 のような型初期化子ベースのキャッシュや静的テーブルは、確かに初回から最適化済みで動く。cold-start プローブでは AOT が**バッチ 1 の時点で定常値 1.20 ns** に到達しその後まったく動かないのに対し、JIT は到達までに約 1 万回の呼び出しを要し、途中で **1 呼び出しあたり 3,418 ns の Tier1 再コンパイルのスパイク**を通過する。AOT の定常値自体も **2.9 倍高速**(1.20 対 3.45 ns)。ただし AOT で型別成果物を事前計算すべき理由としてより強いのは代替手段の方で、呼び出し箇所でリフレクションによって再計算すると **AOT では約 125 ns/回、JIT では約 4.85 ns/回** — 約 26 倍悪く、しかも改善しない。→ [測定結果](benchmarks/results/LAB-AotAssumptions.md)。値が実行ファイルに焼き込まれるのは**発行時に計算できる初期化子だけ**で、計算できないものが 1 つでもある型は実行時の初期化になり、静的な読み出しのたびに初期化済みの確認が入る([AOTS-11](docs/aot-compatibility.ja.md#aots-11-プロジェクト設定と-ci-検証))。なお R-01(`typeof` 演算子自体のキャッシュ)の部分は AOT で**未検証**。

詳細な非互換パターンと対策は [aot-compatibility.md](docs/aot-compatibility.md) を参照。

---

## ❌ 採用しない手法(不採用一覧)

実測で効果なし・逆効果と判定した手法。**コード生成・レビューでこれらを「最適化」として適用しないこと。** 各手法の狙い・実測・代替の詳細は [docs/rejected-patterns.md](docs/rejected-patterns.md) を参照。

| ID | 手法 | 不採用の理由(一言) |
|---|---|---|
| R-01 | `typeof(X)` の static readonly キャッシュ | JIT が typeof を定数化するため完全に同速 |
| R-02 | 手動 ref 走査(GetReference / GetArrayDataReference) | どの形状でも速くならない(複数 Span 1.21 倍・配列 1.05 倍遅い) |
| R-03 | `CollectionsMarshal.AsSpan` 後の手動 ref ウォーク | 差なし、コードサイズ増のみ |
| R-04 | ループ構文の選択(for / while / do-while / foreach / 昇降順) | 差なし(例外: 配列をフィールド経由で回す for は 1.13 倍、`List<T>` の添字 for は 1.29 倍) |
| R-05 | class 要素配列への ArrayPool 適用 | 要素個別の確保が残り効果なし〜逆効果 |
| R-06 | 自前ソート実装 | BCL の `Span.Sort` が約 9 倍速い |
| R-07 | 候補 2〜3 文字での `SearchValues` | `IndexOfAny(char, char)` 専用オーバーロードが速い |
| R-08 | `FrozenDictionary` の無条件採用 | 構築 5〜11 倍、検索が速いのは 0 から連続した int・列挙・`(Type, Type?)` のキーだけ |
| R-09 | Span で書ける処理の `fixed` ポインタ化 | 同速か遅い(固定コストが載る) |
| R-10 | readonly フィールド化による JIT 最適化の期待 | インライン化される限り差は測定不能(型引数の大きな構造体をインライン化されずに呼ぶと、起動によって遅くなる → MEM-04) |
| R-11 | static メソッド直バインドデリゲートの保持 | thunk 経由で最も遅い呼び出し形態になりうる |
| R-12 | 反復目的の ref フィールドカーソル(C# 11) | Span + for と同速(1.00 倍)で、カーソルで 1 個ずつ読むと 1.32 倍遅い |
| R-13 | 性能目的の pinned(POH)バッファ化 | fixed は実測無料、POH 確保は 17.5 倍 + Gen2 |
| R-14 | `Span.CopyTo` の `Unsafe.CopyBlockUnaligned` 置換 | 可変長で同速、定数長も微差のみ |
| R-15 | 末尾要素の事前タッチによる境界チェック誘導 | net10 / net8(当時)とも全バリアント差なし |
| R-16 | 手書きの桁順整形トリック(右詰め→シフト・逆順書き込み) | TryFormat + Fill の 2.5〜4.8 倍遅い |
| R-17 | デリゲート Invoke の Call 置換(Callvirt 回避) | 生成コード完全一致を JIT 確認(net10) |
| R-18 | 符号なしオーバーフローによる範囲チェックの手書き | JIT が 2 比較を自動融合、生成コード実質同一 |
| R-19 | パターンとしての「P/Invoke 高速化」(LibraryImport / SuppressGCTransition) | LibraryImport は標準の宣言方法、SuppressGCTransition は利得なし |
| R-20 | `[UnscopedRef]` による ref 返しアクセサ(性能目的) | get/set ペア比 1.02〜1.07 倍・両機とも信頼区間重複で改善なし(コードサイズ差はアラインメント nop) |
| R-21 | `Unsafe.ByteOffset` による ref からの index 復元 | index を持ち回る形の 1.45〜1.52 倍・コードも大きい(R-02 と同じ結論) |
| R-22 | 汎用キーの自作ハッシュ表(ankerl::unordered_dense 方式) | 出典の 3.8 倍高速と逆に、`Dictionary` より 1.48 倍遅い(x86-64-v3 でも遅い)。差の大半は `Dictionary` が string に使う非ランダム化のハッシュで、自作表は公開 API でそれを呼べない(文字列のキーの話。ばらばらの int のキーは COL-04) |
| R-23 | InlineArray + ヒープスピルの小容量リスト(SmallVec) | 溢れると容量指定 `List<T>` に 1.76 倍負け・確保も多い。上限既知なら STK-08 で足りる |
| R-24 | 単一プロセスで見えた net11 の遅れに合わせたコードの組み替え | net11 の遅れ 10 件中 5 件が別プロセスで消えた。原因は配置・PGO のブロック配置・遠い呼び出し形で、生成コードの退行ではない |

---

## 🚫 Source Generator で生成すべきでない実装

生成コード(および AI によるコード生成)が「速くなりそう」という理由で出力しがちだが、**実測・生成コード確認により効果なし〜逆効果と確定済み**の形。GEN-02 の設計原則 3「測定済みパターンのみで構成する」の具体的な禁止リスト。

| 生成してはいけない形 | 理由(実測) | 代わりに生成する形 | 記録 |
|---|---|---|---|
| `typeof(X)` の static readonly キャッシュ | Tier1 で生成コード完全一致。昇格前はキャッシュ側が不利 | `typeof(X)` を直書き | R-01 |
| 単一 Span ループの `GetReference` + `Unsafe.Add` 化 | 標準 for で境界チェック除去済み。1.07〜1.13 倍遅 | 索引形の `for` | R-02 |
| 手動 ref 走査(単一 / 複数 Span・配列) | 索引形は境界チェックがループの外へ出ている。手動化は複数 Span で 1.21 倍遅 | 索引形の `for` | [R-02](docs/rejected-patterns.md) |
| 配列走査の `GetArrayDataReference` 化 | 逐次で 1.05 倍遅、ランダムでも差なし | 索引形の `for` | [MEM-02](#-mem-02-struct-要素配列--ref-アクセスデータ指向レイアウト) |
| 読み取り専用辞書の無条件 `FrozenDictionary` 化 | 構築 5〜11 倍、検索利得なし(string キー・飛び飛びの int キー。0 から連続した int・列挙・`(Type, Type?)` のキーは Frozen が速い) | `Dictionary` か名前スイッチ(COL-04) | R-08 |
| インスタンスフィールドへの性能目的 `readonly` | 生成コード同一(オフセット以外) | 設計意図としてのみ付与 | R-10 |
| `Span.CopyTo` の `Unsafe.CopyBlockUnaligned` 置換 | 可変長は同じ Memmove へ到達(誤差) | `CopyTo` | R-14 |
| 手書きの桁詰め整形ループ(右詰めシフト・逆順書き) | `TryFormat` + `Fill` の 2.5〜4.8 倍遅 | `TryFormat` + `Fill` | R-16 |
| デリゲート Invoke の `call` 置換(`callvirt` 回避) | 生成コード 68 命令・229 B 完全一致 | `callvirt` のまま | R-17 |
| 速度目的の関数ポインタ `delegate*` 化 | calli は PGO 投機不可・インライン不可で 6.04 倍遅 | 具象 sealed 型 or デリゲート | [DSP-02](#-dsp-02-呼び出し抽象化の選択指針) |
| 自前ハッシュループ(FNV-1a 等) | 64 文字以降 `string.GetHashCode` より遅い | XxHash3(BIT-04)かサンプリング(BIT-01) | [BIT-04](#-bit-04-xxhash3-による汎用ハッシュ) |
| 実行時 `Type` キー辞書を主経路にする生成 | 実行時 Type 経路は素の Dictionary より 1.93 倍遅 | ジェネリック API で受けて静的解決(TYP-01) | [TYP-01](#️-typ-01-静的型スロットtypemap--typeslot) |
| `(T)Enum.Parse(typeof(T), name)` 形 | 非ジェネリック版はボックス化 + 常に確保 | `Enum.TryParse<T>` か名前スイッチ | [STK-05](#-stk-05-ボックス化回避と頻出値キャッシュ) |

シナリオ別の「生成すべきコード形」と根拠は [生成コードパターン集](docs/generated-code-patterns.md)、不採用の詳細は [rejected-patterns.md](docs/rejected-patterns.md) を参照。

---

## 🔍 逆引き:目的別の選択指針

| 目的 | 推奨パターン |
|---|---|
| ループ内の境界チェック除去 | 索引形で書く(手動 ref 走査は R-02 で不採用) |
| スタックフレーム初期化コスト削減 | MEM-01 |
| 関数呼び出しコスト削減 | JIT-01 |
| 比較・検索の仮想呼び出し除去 | JIT-02 |
| 範囲チェックの分岐削減 | 手書き不要 — JIT が自動融合(R-18) |
| 既知キー集合(列挙型名等)の高速ハッシュ | BIT-01 |
| 一時オブジェクトのヒープ確保禁止 | STK-01 |
| コピーなしのデータ参照 | STK-02 |
| foreach のアロケーション除去 | STK-03 / STK-04 |
| 小さなバッファのアロケーション排除 | BUF-03(stackalloc) |
| 中〜大バッファの GC 回避 | BUF-01 / BUF-04 |
| 出力バッファへの直接書き込み | BUF-02 |
| バイナリ・テキストの逐次読み書き | SEQ-01 |
| テキスト/バイナリ分割 | SEQ-01 |
| Stream との構造体 I/O | SEQ-02 |
| Stream を自作するときの上書き範囲 | SEQ-06 |
| 小さいファイルを丸ごと読む | SEQ-07 |
| 全体をマテリアライズしないシーケンス処理 | SEQ-03 |
| 型ベースマップの高速読み取り | TYP-01 |
| 値型の辞書キー比較 | TYP-02 |
| 非公開メンバーへのリフレクションなしアクセス | TYP-03 |
| 内部データ構造のアロケーション排除 | MEM-02 |
| ホットループ内のスライス | MEM-03 |
| 配列のスライスで確保を避ける | MEM-06 |
| 3 バイト・24 バイトなどの型の配列を 1 つの値で塗る | MEM-07 |
| ジェネリック変換の型別特殊化 | JIT-03 / TYP-04 |
| キャッシュのヒット経路の確保排除 | TYP-08 |
| ホットパスのインライン化促進 | JIT-04 |
| static abstract メンバー呼び出しのコスト(参照型 T) | JIT-06 |
| net11 で遅く測れたときの対応 | まず別プロセスで再測定し、正規化した逆アセンブリを比較する。単一プロセスの差に合わせてコードを組み替えない(R-24) |
| ハッシュ表のインデックス計算 | BIT-02 |
| コールバック・ファクトリの保持形態選択 | DSP-01 / DSP-02 |
| 複数購読イベントの高速発火 | DSP-03 |
| object 境界のボックス化回避 | STK-05 |
| using スコープの箱の排除 | STK-11 |
| 一時バッファの確保戦略 | BUF-05 |
| List/Dictionary の内部直接アクセス | COL-01 |
| 不変辞書の検索高速化 | COL-02 |
| Span キーでの辞書検索 | COL-03 |
| 名前→値解決の実装選択 | COL-04 / BIT-01 |
| 固定書式の整形・進数変換 | TXT-01 |
| 短命文字列の組み立て | TXT-02 |
| パース・変換の失敗ハンドリング | TXT-03 |
| 型保証済みキャストの高速化 | TYP-05 |
| ビットマップ走査・ビット計数 | BIT-03 |
| 単純フォワードの async 排除 | ASY-01 |
| TTL・タイムアウト用の時刻取得 | SYS-01 |
| メトリクスの所要時間の計測 | SYS-02 |
| ラムダのキャプチャ排除 | DSP-04 |
| 使用時まで確保しない設計 | STK-07 |
| Dispose・初期化の多重実行防止 | CON-01 |
| 大きな構造体の引数渡し | MEM-04 |
| 構造体内に固定長領域を持つ | STK-08 |
| 可変長引数の配列確保除去 | STK-09 |
| 参照型インスタンスの再利用 | BUF-07 |
| ストリーミング受信のレコード分割 | SEQ-04 / ASY-03 |
| コレクション変換の確保・コピー最適化 | COL-06 |
| 文字列生成のゼロアロケーション化 | TXT-07 |
| 多数候補の文字検索 | TXT-08(候補 2〜3 個は専用オーバーロード) |
| 並行カウンタのキャッシュライン分離 | CON-03 |
| 大きな配列を並べて処理する | CON-04 |
| 2 つのスレッドで仕事を交互に渡す | CON-05 |
| 多くのスレッドが読み、まれに書く値 | CON-06 |
| struct のサイズ・フィールド順の最適化 | MEM-05 |
| Memory\<T\> をループで扱う | BUF-08 |
| 使い回す印の表を毎回消す・貸し出しの二重返却を防ぐ | BUF-09 |
| 辞書エントリの存在確認つき更新 | COL-07 |
| 見つからない問い合わせの繰り返し | COL-08 |
| 多くの要素から上位 N 件を取る | COL-09 |
| 当たりの多い LRU キャッシュ | COL-10 |
| Vector\<T\> で書けないレーン置換 | VEC-02 |
| 大きな配列の合計・内積 | VEC-03 / VEC-01 |
| 可変長レコードのフィールド粒度読み | STK-10 |
| 固定長フィールドの整形・トリム | TXT-09 |
| コンパイル時確定の文字列集合の判定 | TXT-10(64 件超・実行時確定は COL-04 / BIT-01) |
| boxed 値の文字列化 | TXT-11(高速パスは少数の型に絞る) |
| 金額・割合の `double` の文字列化 | TXT-12 |
| 固定長の数字の欄を整数にする | TXT-13 |
| 汎用ハッシュ(長い入力・安定値) | BIT-04 |
| 長さ未知ストリームを余計なコピーなしで読む | SEQ-05 / ASY-03 |
| 読み取り中の共有ページ・バッファのピン留め | CON-02 |
| ソート済み可変長キーの探索 | BIT-05 |
| 整数の組を辞書のキーにする | BIT-06(外から来る値は `HashCode.Combine` のまま) |
| 実行時にしか分からない Type のハッシュ | TYP-07 |
| インターセプタ連鎖をリクエストごとに実行 | DSP-06 / DSP-05 |
| コンパイル時に決まる処理の連鎖 | DSP-07 |
| 型ごとの文字列・SQL の事前確定 | TYP-06 |
| パイプライン・コールバックの合成コスト削減 | DSP-05 |
| 同期完了が多い非同期 API | ASY-05 |
| 多数ジョブの時刻管理 | ASY-06 |
| 大きなペイロードの送受信 | ASY-07 |
| 取り消されうる Task の待ち | ASY-08 |
| runtime-async を有効にするか | ASY-09 |
| 流れごとの値を何度も書き替える | ASY-10 |
| DB リーダーの列解決 | DAT-01 |
| Emit 生成コード自体の高速化 | GEN-01(AOT 非互換) |
| AOT でのリフレクション呼び出し | GEN-03 |
| 型のメンバーを順に処理する生成コード | GEN-04 |
| Source Generator に何を生成させるか | GEN-02([生成コードパターン集](docs/generated-code-patterns.md)) |

---

## 🛠️ Unsafe / MemoryMarshal API 早見表

低レベル API は複数パターンに分散しているため、用途からの横断参照用にまとめる。

| API | 用途 | 関連パターン |
|---|---|---|
| `Unsafe.Add(ref r, i)` | ref からのオフセットアクセス(境界チェックなし) | STK-10(構造読み)/ R-02(全要素走査は不採用) |
| `Unsafe.As<T>(object)` | 型チェック省略キャスト(参照型) | TYP-05 |
| `Unsafe.As<TFrom, TTo>(ref v)` | ref の再解釈(ジェネリック特殊化・ビット再解釈) | JIT-03 / SEQ-02 |
| `Unsafe.ReadUnaligned / WriteUnaligned` | アラインメント非保証位置の unmanaged 読み書き | SEQ-01 / SEQ-02 / BUF-02 |
| `Unsafe.SkipInit(out v)` | out 変数の初期化スキップ | MEM-01 / SEQ-02 |
| `Unsafe.SizeOf<T>()` | unmanaged 型のサイズ(JIT 定数) | SEQ-01 / SEQ-02 |
| `Unsafe.IsAddressLessThan` | ref 同士の位置比較(終端判定) | STK-10(構造読み)/ R-02(全要素走査は不採用) |
| `Unsafe.AreSame(ref a, ref b)` | 2 つの ref が同一位置かの判定(別名検査) | 早見表のみ([測定結果](benchmarks/results/LAB-RefIdentity.md)) |
| `Unsafe.ByteOffset(ref a, ref b)` | ref 間のバイト距離。index の復元は**割に合わない**([R-21](docs/rejected-patterns.md)) | R-21(不採用) |
| `MemoryExtensions.Overlaps(span, other)` | 2 つの Span が範囲として重なるかの判定 | 早見表のみ(`AreSame` より 1.40 倍重い) |
| `Unsafe.BitCast<TFrom, TTo>`(.NET 8+) | 同サイズ値型のビット再解釈(**サイズ不一致を拒否する `As` の安全版。生成コードは同一**) | TYP-05 / JIT-03 / SEQ-02 / TYP-02 |
| `Unsafe.Unbox<T>(object)` | 既存ボックスの中身への ref 取得(再ボックスなしの更新) | STK-05 |
| `MemoryMarshal.GetReference(span)` | Span 先頭への ref 取得 | STK-10 / VEC-02(SIMD ロード)/ R-02(手動走査は不採用) |
| `MemoryMarshal.GetArrayDataReference(array)` | 配列先頭への ref 取得 | TXT-01(静的な表を `fixed` なしで読む)/ R-02(手動走査は不採用) |
| `MemoryMarshal.Cast<TFrom, TTo>(span)` | Span の要素型再解釈(ゼロコスト。**要素サイズが違うと長さが変わり端数は切り捨て。アラインメント検査なし**) | TYP-02 / BIT-04 / [罠](benchmarks/results/LAB-SpanReinterpret.md) |
| `MemoryMarshal.AsBytes(span)` | Span の byte ビュー化 | TYP-02 |
| `MemoryMarshal.TryGetArray(memory)` | Memory から配列セグメントを無コピーで取り出す | BUF-08 |
| `MemoryManager<T>` | アンマネージド領域の Memory 化 | BUF-08 |
| `MemoryMarshal.CreateSpan(ref r, len)` | ref からの Span 構築 | SEQ-02 / STK-10 |
| `CollectionsMarshal.AsSpan(list)` | List 内部配列の Span 化 | COL-01 |
| `CollectionsMarshal.GetValueRefOrAddDefault` | 辞書エントリへの ref 取得 | COL-01 |
| `CollectionsMarshal.GetValueRefOrNullRef` | 既存エントリのみへの ref 取得(`Unsafe.IsNullRef` と対) | COL-07 |
| `Unsafe.IsNullRef(ref r)` | ref が null かの判定(optional ref の受け取り) | COL-07 |
| `RuntimeHelpers.IsReferenceOrContainsReferences<T>()` | 参照有無の型別分岐(JIT 定数) | JIT-05 |

**共通の注意:** これらは境界チェック・型安全性を自分で保証する API 群。公開 API の入力検証を通過した後の内部実装に閉じて使い、Debug ビルドでの `Debug.Assert` 併用を推奨する。

---

## 📖 ドキュメント構成

| ドキュメント | 内容 |
|---|---|
| README.md(本書) | パフォーマンス実装パターンの分類・一覧・解説(主知識) |
| [docs/rejected-patterns.md](docs/rejected-patterns.md) | 採用しない手法の詳細(なぜ効果がない・逆効果か) |
| [docs/aot-compatibility.md](docs/aot-compatibility.md) | AOT / トリミング対応パターン一覧(非互換パターンと対策) |
| [docs/benchmark-methodology.md](docs/benchmark-methodology.md) | ベンチマーク実施ガイドライン(BenchmarkDotNet 構成と測定の落とし穴) |
| [docs/generated-code-patterns.md](docs/generated-code-patterns.md) | Source Generator 生成コードパターン集(何を生成すれば速いか・アンチ生成リスト) |
| [docs/waste-review-checklist.md](docs/waste-review-checklist.md) | 稼働中のライブラリから無駄を見つける観点(見直しの入口と、パターン ID への対応) |

## 🏗️ リポジトリ構成

```
dotnet-performance/
├── README.md                          パターンカタログ(本書)
├── docs/                              補助ドキュメント(AOT / 不採用手法 / 測定手法 / 無駄の見直し)
├── src/PerformancePatterns/           パターン実装(カテゴリ別フォルダ、パターン ID を XML ドキュメントに記載)
├── tests/PerformancePatterns.Tests/   実装の正しさの検証(xunit)
└── benchmarks/
    ├── PerformancePatterns.Benchmarks/  BenchmarkDotNet による効果実証(Lab/ は検証用)
    ├── PerformancePatterns.AotHarness/  JIT vs NativeAOT 比較ハーネス(Lab のクラスをリンク、診断器なし)
    └── results/                         測定結果の記録(パターン ID 対応、英語)
```

- 実装・テスト・ベンチマークはパターン ID(例: SEQ-01)で本書と対応付ける
- ベンチマークは [docs/benchmark-methodology.md](docs/benchmark-methodology.md) の規約(実行前 Verify・インターン回避・既定 net11 単独)に従う
- AOT 対応の詳細 ID(AOTP-xx / AOTS-xx)は [docs/aot-compatibility.md](docs/aot-compatibility.md) を参照

## 🌱 拡充候補パターン(今後追加予定)

現時点の候補はすべて本文へ収録済み。新しい候補は以下の観点で追加し、実装例・ベンチマークによる検証を経て「実装例」欄を埋めていく。

- 新しいランタイム / 言語機能(.NET・C# のリリースごと)
- 実運用ライブラリのコードから抽出した実装イディオム
- 検証キューで「条件付き」と判定され、条件の切り分けが未完了のもの

**未計測パターンの扱い:** 本文中に「本リポジトリ未計測」と明記したパターンは、実装例フェーズで測定してから実測値を追記する。数値の裏付けがない主張はカタログとして弱いため、採用判断の前に必ず計測する。
