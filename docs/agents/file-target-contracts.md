# File Target の実装契約

`FileTargetWriter` / `LayoutRenderer` を変更するときに維持する契約。いずれも既存アーカイブの上書きや他ファイルの誤削除を防ぐためのもので、`FileTargetWriterTests` と `FileTargetWriterAdversarialTests` が回帰を検出する。

## アーカイブ番号

- `Date` モードでパステンプレートが `{#}` を含む場合は `FindNextSequenceFromTemplate` で次番号を探し、既存アーカイブを上書きしない。
- `FindSequencePlaceholder` は `#` のみ受理する。`{0}` `{00}` は `string.Format` と衝突するので意図的に非対応。
- 日付形式の数値 (例: `20260414`) を巨大な連番と誤認しないよう `MaxReasonableSequence = 99999` を維持する。超える場合は `SkipExistingBeyondThreshold` で実在しない番号まで進める。閾値超えのアーカイブは保持掃除の対象外 (既知の制約)。
- `ArchiveCurrent` / `ResolveArchivePath` / `ResolveRollingArchive` は `in LogEvent` を受け取る。時間境界のアーカイブでは `${logger}` 等の展開値を保つため、元の `ev` から `Timestamp` だけ差し替えた合成 `LogEvent` を渡す。

## 動的 FileName と保持掃除

- `WriteCore` のパス変更時は自然に生じた旧 FileName だけを掃除し、`IsDynamicArchiveCandidate` で同じ具象パスのサイズ／時間アーカイブを除外する。`ArchiveCurrent` 側は現在の具象 basename 由来のアーカイブだけを掃除する (2 つは別の保持枠)。`Rolling` でも旧ファイル掃除を行い、具象パスのアーカイブは自前の連番管理に任せる。
- `TemplateFileNameToGlob` + `IsDynamicFileNameCandidate` で `app_audit.log` のような兄弟ファイルを除外する。
- 複数ロガー (`${shortdate}_${logger}.log` 等) では `BuildFileNamePeriodGlob` が日時トークンだけを `*` にし、日時以外の値が同じ過去期間ファイルに限定する。日時トークンは番兵文字 (`LayoutRenderer.TimeWildcardSentinel`) で描画し (`onexception` 内も同様)、ロガー名由来の `*` / `?` は `?` に落とす。前方一致する別ロガー (`MyApp` と `MyApp.Sub`) を巻き込まないよう、候補は現在の具象名と同じ長さに限る。日時トークンを含まないテンプレートの切替では掃除しない。
- `ArchiveEvery` は `_pathBoundaries` にパスごとの時間境界を保持し、戻ってきたパスでも期間跨ぎを判定する (切替時に footer は書き済みなので再度書かない)。
- `CleanupOldArchives` は削除できない候補を残して残りを続け、最初の例外を返す。呼出し側が `RecordArchiveError` でエラー数加算と初回通知を行う。列挙自体の失敗はその回の掃除を中止する。

## その他

- `KeepFileOpen=false` でパスが変わるときは `ReopenForFooter()` で開き直してから `CloseStream(writeFooter: true)` を呼ぶ。`Dispose` 経路も同じ。
- `BuildExceptionRenderer` の `tostring` は `default` と同じ経路で処理し、重複する switch ラベルを作らない。
