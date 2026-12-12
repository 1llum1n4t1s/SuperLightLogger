# SuperLightLogger

log4net 風の `ILog` API と NLog 風のロガー取得・ファイル設定を、`Microsoft.Extensions.Logging` (MEL) へ橋渡しする軽量シムです。依存は Microsoft 純正 3 パッケージだけで、Native AOT に対応します。

- `Info` / `DebugFormat` / `Error(message, exception)` などの既存呼出しを維持して移行できます。
- 構造化ログ、DI 統合、内蔵 File Target (レイアウト・サイズ／時間アーカイブ・保持数・非同期書込み) を提供します。

完全互換ではありません。XML 設定は読まずコードで構成し、Console などは MEL プロバイダで出力します。NLog の `Logger` 型など未提供の API は書換えが必要です。

## インストール

```bash
dotnet add package SuperLightLogger
```

## 使い方

起動時に1回構成します (Console は `Microsoft.Extensions.Logging.Console` が必要)。

```csharp
using SuperLightLogger;

LogManager.Configure(builder =>
{
    builder.SetMinimumLevel("Debug");           // MEL の LogLevel 型を使わない文字列 API
    builder.AddSuperLightFile("logs/app_${shortdate}.log");
});
```

`using log4net;` を `using SuperLightLogger;` に変えれば、ロガー取得と呼出しはそのまま使えます。

```csharp
private static readonly ILog log = LogManager.GetLogger(typeof(OrderService));
log.Info("開始");
log.DebugFormat("OrderId={0}", orderId);
log.InfoStructured("注文 {OrderId} 完了", orderId);   // 名前付きテンプレート
```

- 単独アプリでは終了時に `LogManager.Shutdown()` を呼び、ファイルと非同期キューを閉じます。
- ASP.NET Core / Generic Host では `app.Services.UseSuperLightLogger();` でコンテナの `ILoggerFactory` を接続します (破棄はホストに任せます)。
- `GetCurrentClassLogger()` は AOT で `IL2026` 警告が出るため、AOT では `GetLogger<T>()` を使います。
- provider なしの `*Format` は log4net と同じ `InvariantCulture` で書式化します。
- 文字列レベルは `Trace`〜`Fatal`・`None` と MEL 名を大小文字を区別せず受け付けます。

## File Target

```csharp
builder.AddSuperLightFile(opt =>
{
    opt.FileName = "logs/MyApp_${date:format=yyyyMMdd}.log";
    opt.Layout = "${longdate} [${level:uppercase=true}] ${logger} - ${message}${onexception:${newline}${exception:format=tostring}}";
    opt.ArchiveAboveSize = 1L * 1024 * 1024;           // または ArchiveEvery
    opt.MaxArchiveFiles = 10;
    opt.ArchiveNumbering = ArchiveNumbering.Sequence;  // Rolling / Date / DateAndSequence
    opt.ArchiveFileName = "logs/archive/app.{#}.log";  // 省略時は FileName から導出
    opt.Async = true;                                  // AsyncDiscardOnFull で満杯時の破棄を選択
    opt.MinLevelName = "Trace";
});
```

- レイアウトは日時・`${level}`・`${logger}`・`${message}`・`${exception}`・`${onexception}`・スレッド／プロセス／マシン情報・`${basedir}` などに対応します。
- `{#}` は連番 (`{0}` 形式は非対応)。`ArchiveEvery` は `Year`〜`Minute` と各曜日。
- 動的 `FileName` では、パス切替で生じた旧ファイルと各ファイルのサイズ／時間アーカイブに `MaxArchiveFiles` を別枠で適用します。`${logger}` などを含む場合は値ごとに保持し、他ロガーのファイルは削除しません。
- 時刻はローカル時刻で、UTC 出力の設定はありません (DST 切替時は時間帯が重複・欠落)。
- `${logger}` をパスに使うとパス区切り・無効文字・`.` / `..`・予約デバイス名は無害化されますが、ユーザー入力をロガー名にしないでください。

## 障害時の挙動

ロガーは例外を伝播させません。書込み・アーカイブ失敗はイベントを破棄し、writer ごとに初回だけ `Console.Error` へ通知します。Async worker の例外は発生ごと、未構成時は初回に通知し、キュー満杯での破棄は通知しません。stderr を収集しない環境では、自分で生成した `FileLoggerProvider` の `GetStatistics()` (`WorkerErrorCount` / `DiscardedLogEventCount` / `QueueDepth`) を監視してください。

## 対応フレームワーク

`netstandard2.0` (.NET Framework 4.6.1+、.NET 8〜10 を含む .NET Core 2.0+、Mono、Unity) と `net11.0` (AOT / トリミング互換の注釈付き)。AOT の例は [`samples/AotSample`](samples/AotSample) を参照してください。

## 関連資料

設計は [DESIGN.md](DESIGN.md)、開発規約は [AGENTS.md](AGENTS.md)、変更履歴は [CHANGELOG.md](https://github.com/1llum1n4t1s/SuperLightLogger/blob/main/CHANGELOG.md) にあります。

## ライセンス

MIT License
