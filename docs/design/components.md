# 主要コンポーネント

| コンポーネント | 責務と境界 |
|---|---|
| `ILog` / `Log` / `LogExtensions` | log4net 互換の6レベル API、書式付きログ、MEL の名前付きテンプレートへ移行する構造化ログ API を提供する。実際の配送先は `ILogger` に委譲する。 |
| `LogManager` | `ILoggerFactory` の設定・所有権・ロガー生成を管理する。未設定時は `NullLoggerFactory` へフォールバックする。 |
| `SLLogServiceCollectionExtensions` / `SLLogBuilderExtensions` / `SLLogLevels` | DI 統合と、MEL の `LogLevel` 型を利用側へ露出させない文字列ベース設定を提供する。 |
| `SLLogFileTargetExtensions` / `FileLoggerProvider` / `FileLogger` | File Target を MEL の `ILoggerProvider` として登録し、カテゴリ別ロガーから共通 writer へ `LogEvent` を配送する。 |
| `LayoutRenderer` / `LogEvent` | レイアウトを構築時に一度だけ解析し、イベントを文字列へ描画する。スレッド情報は呼出元で捕捉する。パス用トークンはファイル名として無害化する。 |
| `FileTargetWriter` | 同期書込み、ストリーム管理、サイズ・時間境界のアーカイブ、連番解決、保持数管理を1インスタンス1ロックで直列化する。 |
| `AsyncFileQueue` | `BlockingCollection<LogEvent>` と専用スレッドで writer を非同期化する。キュー満杯時の待機／破棄と終了時のドレインを担当する。 |
| `FileTargetStatistics` | discard 件数、キュー深さ、内部書込み・アーカイブエラー数をベストエフォートのスナップショットとして公開する。 |
