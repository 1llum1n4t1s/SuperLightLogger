---
name: run-superlightlogger
description: SuperLightLogger をビルドして動作確認する。起動・実行・ビルド・テスト・スモーク確認・ログ出力とファイル出力の確認を求められたときに使う。
---

log4net / NLog 風 API のロギング .NET ライブラリ。既存の `samples/AotSample` を動かすと、ソースをビルドしてコンソールと File Target の両方へ出力する。コマンドはリポジトリ直下の PowerShell で実行する。

## 前提

.NET SDK 11。

## 実行（エージェント用）

```powershell
$log = "samples/AotSample/bin/Debug/net11.0/logs/AotSample_$(Get-Date -Format yyyy-MM-dd).log"
if (Test-Path $log) { Remove-Item $log }
dotnet run --project samples/AotSample
(Select-String -Path $log -Pattern '\[(TRACE|DEBUG|INFO|WARN|ERROR|FATAL)\]').Count
Get-Content $log -Encoding utf8
```

末尾に `AOT sample completed!` が出て、件数が `9`、ログに6レベル・書式化した値（`値=42, 値=hello`）・例外のスタックがあれば成功。ログは追記されるので、先に当日のファイルを消している。

出力内容を変えて確かめるときは `samples/AotSample/Program.cs` を使わず、呼び出し側のプログラムを別に作る（サンプルは製品側のファイル）。

## テスト

```powershell
dotnet test --project tests/SuperLightLogger.Tests --filter-class "*SLLogLevelsTests"
```

26件成功。
