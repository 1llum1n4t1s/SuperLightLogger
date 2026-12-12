# SuperLightLogger 設計

## 目的と境界

SuperLightLogger は、log4net / NLog に近い呼出し API を保ちながら、ログ処理を `Microsoft.Extensions.Logging` (MEL) へ橋渡しする薄い互換シムです。内蔵機能はファイル出力に限定し、Console や外部ログ基盤は MEL の既存プロバイダへ委譲します。

対応 TFM は `netstandard2.0`、`net11.0` です。`net11.0` は AOT / trimming 互換をビルド時に検査し、.NET 8〜10 には `netstandard2.0` 資産が選ばれます。依存は Microsoft 純正の3パッケージだけです。

## 主要コンポーネント

シム層 (`ILog` / `Log` / `LogExtensions` / `LogManager`)、文字列ベースの設定・DI 統合 (`SLLog*`)、File Target (`FileLoggerProvider` / `FileLogger` / `LayoutRenderer` / `FileTargetWriter` / `AsyncFileQueue` / `FileTargetStatistics`) に分かれます。各責務と境界は [docs/design/components.md](docs/design/components.md) を参照してください。

## データフロー

```text
ILog 呼出し
  → Log が MEL の ILogger へ変換
  → FileLogger.Log が LogEvent を生成
  → IFileTargetWriter.Write
      ├─ Sync: FileTargetWriter → LayoutRenderer → ファイル／アーカイブ
      └─ Async: AsyncFileQueue → worker → FileTargetWriter → ファイル／アーカイブ
```

`LogManager.Configure(Action<ILoggingBuilder>)` は factory を生成してライブラリ所有とします。DI の `UseSuperLightLogger()` はコンテナ所有の factory を `ownsFactory: false` で接続します。`Shutdown()` が破棄するのはライブラリ所有の factory だけです。

## 不変条件

AOT / trimming 安全性、`netstandard2.0` 互換、ロック内での disposed 判定、Async worker による終了処理の単独所有、ログ障害を伝播させず統計で観測すること、パス展開値の無害化、保持掃除の候補限定を維持します。詳細は [docs/design/invariants.md](docs/design/invariants.md) にあります。

## 設計判断

MEL を配送基盤に再利用し、レイアウトは構築時に静的 delegate 列へ変換し、例外は飲み込んで統計で観測し、レベルは文字列 API で設定し、File Target は追加依存なしで内蔵します。理由とトレードオフは [docs/design/decisions.md](docs/design/decisions.md) を参照してください。

## 検証とリリース

Dependabot PR の AOT サンプル検証と、軽量タグ `v<version>` の push による NuGet Trusted Publishing の流れは [docs/design/release-pipeline.md](docs/design/release-pipeline.md) にまとめています。
