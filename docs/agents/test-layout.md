# テストの構成

`tests/SuperLightLogger.Tests` (net11.0, xunit.v3)。`InternalsVisibleTo` により内部型 (`LogEvent`, `IFileTargetWriter` など) へ `using SuperLightLogger;` だけで触れられる。

| ファイル | 対象 |
|---|---|
| `LogManagerTests.cs` | `LogManager` |
| `LogTests.cs` / `LogExtensionsTests.cs` | `ILog` / `Log`、`*Format` / `*Structured` |
| `SLLogLevelsTests.cs` / `SLLogBuilderExtensionsTests.cs` | 文字列レベルのパースと `SetMinimumLevel(string)` |
| `Helpers/` | `FakeLogger` / `FakeLoggerFactory`、`LogManagerCollection` |
| `Targets/LayoutRendererTests.cs` | `${...}` 描画・padding |
| `Targets/FileLoggerProviderTests.cs` | DI 登録・`MinLevelName`・`AddSuperLightFile(string)` |
| `Targets/AsyncFileQueueTests.cs` | 並行・ドレイン・discard |
| `Targets/FileTargetWriterTests.cs` | アーカイブ全モード・保持数・回帰 |
| `Targets/FileTargetWriterAdversarialTests.cs` | 境界値・並行性・リソース枯渇・状態遷移・型パンチ・環境異常で壊れ方が安全か |

`LogManager` の static 状態 (`_factory`) を触るテストクラスには `[Collection(LogManagerCollection.Name)]` を付ける。xunit.v3 はクラス単位で並列実行するため、付けないと `Configure` / `Shutdown` がレースして偶発的に失敗する (過去に `Shutdown_DisposesFactory` が flaky 化した)。

単一クラスは `--filter "FullyQualifiedName~<クラス名>"` で絞り込める。
