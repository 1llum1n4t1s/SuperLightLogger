# AGENTS.md

SuperLightLogger は log4net / NLog の API を保ったまま内部を `Microsoft.Extensions.Logging` へ差し替える薄いシム (NuGet `SuperLightLogger`, MIT)。方針は軽量・AOT 安全・依存最小。設計の正本は [`DESIGN.md`](DESIGN.md) で、設計上の契約を変える場合は同じ変更内で更新する。

## コマンド

本体は `netstandard2.0;net11.0`、テストは `net11.0` (xunit.v3)。

```bash
dotnet build -c Release
dotnet test tests/SuperLightLogger.Tests
dotnet publish samples/AotSample -c Release   # AOT 発行の確認
dotnet pack src/SuperLightLogger -c Release   # artifacts/ に出力
```

NuGet 公開は main のコミットに付けた軽量タグ `vX.Y.Z` の push で `.github/workflows/publish.yml` が起動する (release ブランチと GitHub Release は使わない)。版は `Directory.Build.props`。やり直しは `gh workflow run publish.yml --ref vX.Y.Z`。アイコン更新時だけ `pwsh -File icon/generate_icon.ps1` を手動実行し生成物を commit する。

## 制約

- AOT / トリミングを壊さない。`net11.0` は `IsAotCompatible` / `IsTrimmable` / `EnableTrimAnalyzer` が有効。リフレクションや動的コード生成は新規導入せず静的に組む。`StackFrame` 等がやむを得ない場合は `[RequiresUnreferencedCode]` を付ける (例: `LogManager.GetCurrentClassLogger`)。
- netstandard2.0 互換を保つ。新しい API は `#if NET5_0_OR_GREATER` 等で分岐する。`init` セッターとファイルスコープ namespace は使わない。
- `FileTargetWriter` / `AsyncFileQueue` の `_disposed` はロック内で判定する。ロック外で見ると `Write` / `Dispose` の TOCTOU が再発する。
- `AddSuperLightFile` は `AddSingleton<ILoggerProvider>(_ => new FileLoggerProvider(options))` の factory delegate で登録する。インスタンス直渡しは DI が `Dispose` せずリークする。
- 新規公開ヘルパ型は `SLLog` プレフィックスを付け、MEL / BCL の型名と衝突しないか確かめる。利用側の `LogLevel` 衝突は文字列 API で回避し、シム用 `LogLevel` enum は作らない。
- 依存は Microsoft 純正 3 パッケージ (`Microsoft.Extensions.Logging`, `.Logging.Abstractions`, `.DependencyInjection.Abstractions`) のみ。追加が必要なら実装前に必要性と影響を報告する。
- コメントと XML doc は日本語で書く。

## 詳細

- File Target (アーカイブ・保持掃除・動的 FileName) を変更する前に [docs/agents/file-target-contracts.md](docs/agents/file-target-contracts.md) を読む。
- テストを追加・変更する前に [docs/agents/test-layout.md](docs/agents/test-layout.md) を読む (`LogManager` 静的状態の Collection 規約を含む)。
