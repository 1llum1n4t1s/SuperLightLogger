# 検証とリリース

通常の検証コマンドと変更時の制約は [`AGENTS.md`](../../AGENTS.md) を正本とします。Dependabot PR の Dependency validation は既存テストに加えて AOT サンプルを `win-x64` で発行・実行し、9種類のログ出力を確認します。main のコミットに付けた軽量タグ `v<version>` の push（release ブランチと GitHub Release は使わない）で GitHub Actions が、先頭でタグであること・厳密な形・軽量タグが実行 commit を指すこと・既定ブランチの祖先であること・`Directory.Build.props` の版との一致を検査し、restore、Release build、test、pack、タグとのバージョン整合確認を行い、NuGet Trusted Publishing で公開します。
