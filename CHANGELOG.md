# 変更履歴

Git のバージョン記録・コミット差分と既存の変更履歴をもとに、確認できた版ごとの変更点をまとめています。「Git 記録日」は公開日ではありません。番号の欠番だけから未確認のリリースは補っていません。

## 未リリース

## [1.0.24] — 2026-12-12

- `onexception` の中に日付トークンを入れた動的 FileName（例: `app${onexception:_${shortdate}}.log`）で、保持数（MaxArchiveFiles）による古いファイルの掃除が効かない問題を修正
- Microsoft.Extensions 系を net11.0 向けは 11.0.1、netstandard2.0 向けは 10.0.16 へ更新

## [1.0.23] — 2026-11-18

- 利用者に見える変更はありません。配信の起動を release ブランチの push から、main のコミットに付けた版タグ（v1.0.23）の push へ変更しました（ライブラリの動作に変更なし）。

## [1.0.22] — 2026-11-12

- **対応環境の変更**: net8.0 向けビルドを廃止し、netstandard2.0 / net11.0 の 2 ターゲットに整理（.NET 8〜10 では netstandard2.0 向けビルドが使われ、AOT / トリミング互換の注釈は付きません。AOT 互換の検査が必要な場合は .NET 11 へ移行してください）

## [1.0.21] — 2026-11-12

- **挙動の変更**: provider を渡さない `*Format` を log4net と同じ InvariantCulture で書式化（実行環境のカルチャで小数点などの表記が変わらない。カルチャ依存にしたい場合は provider 版を使用）
- `${logger}` などを含む動的 FileName で、他ロガーの稼働中ファイルを削除することがある問題を修正（保持数はロガー等の値ごとに管理）
- ロガーを交互に書くと `ArchiveEvery` で前日分がアーカイブされない問題、ドットを含む `ArchiveDateFormat` で保持数が効かない問題を修正
- アーカイブ連番が 99999 を超えたときの上書きを防止し、保持掃除の削除失敗をエラー数と初回通知に反映

## [1.0.20] — 2026-11-12

- .NET 11 (net11.0) 向けビルドを追加し、net10.0 向けを置き換え（.NET 10 では net8.0 向けビルドが使われます）
- Microsoft.Extensions 系を net11.0 向けは 11.0.0、net8.0 / netstandard2.0 向けは 10.0.15 へ更新
- スレッドIDの描画と、KeepFileOpen=false のときのファイル書込みで一時的なメモリ確保を削減（公開 API・出力形式は維持）

## [1.0.19] — 2026-10-31

- 例外トークンをファイル名・アーカイブ名に使う場合のパス無害化漏れを修正（ログ本文の出力は維持）
- 固定プロセスID描画の反復変換を削減
- Microsoft.Extensions系を10.0.14へ更新し、テストの完了判定と利用者向け文書を整理

## [1.0.18] — 2026-10-23

- ログのレイアウト解析と日時・ファイル名描画で、一時的なメモリ確保を削減
- 大量のアーカイブを整理する際のファイル列挙と更新日時取得を効率化（公開 API・出力形式・保持条件は維持）

## [1.0.17] — Git 記録日: 2026-09-19

- README の AOT・性能・障害時挙動・監視方法の説明を実装に合わせて整理
- Microsoft.Extensions.* を 10.0.12、開発・テスト依存を最新化（製品コードと公開 API の変更なし）

出典: [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/2f20ba9f74d43714f72980f89b01715358d9173e...release%2F1.0.17)。

## [1.0.16] — Git 記録日: 2026-08-30

- リポジトリ文書を保守する

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/2f20ba9f74d43714f72980f89b01715358d9173e) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/a09e954044cb71198058c5e3fa3d747c13fdb42a...2f20ba9f74d43714f72980f89b01715358d9173e)。

## [1.0.15] — Git 記録日: 2026-08-30

- 動的ファイル名のアーカイブ保持を修正

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/a09e954044cb71198058c5e3fa3d747c13fdb42a) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/1c5e3a8720e2d0bf95239b003e84ff0a90c7c257...a09e954044cb71198058c5e3fa3d747c13fdb42a)。

## [1.0.14] — Git 記録日: 2026-08-29

- File Targetの安全性と監視性を改善
- NuGet公開をTrusted Publishingへ移行

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/1c5e3a8720e2d0bf95239b003e84ff0a90c7c257) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/b293feac373d5ce5d468e041a5866eefb5ef0f12...1c5e3a8720e2d0bf95239b003e84ff0a90c7c257)。

## [1.0.13] — Git 記録日: 2026-08-26

- File Target の終了処理と保持管理を堅牢化
- 依存関係を最新化 (#7)

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/b293feac373d5ce5d468e041a5866eefb5ef0f12) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/0bc35570de2d4386aadff472d25a55a50363df6f...b293feac373d5ce5d468e041a5866eefb5ef0f12)。

## [1.0.12] — Git 記録日: 2026-08-06

- サプライチェーン強化 (actions/setup-dotnet v6.0.0 更新)
- bump actions/setup-dotnet from 4.3.1 to 6.0.0 (#1)

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/0bc35570de2d4386aadff472d25a55a50363df6f) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/00ae83a78d23c763993bb4904ae9da012e1d3f6f...0bc35570de2d4386aadff472d25a55a50363df6f)。

## [1.0.11] — Git 記録日: 2026-08-05

- actions/checkout を v7.0.1 (SHA固定) に更新

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/00ae83a78d23c763993bb4904ae9da012e1d3f6f) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/b12a85a28aa513388b007ac6595fc9a9a91e36fc...00ae83a78d23c763993bb4904ae9da012e1d3f6f)。

## [1.0.10] — Git 記録日: 2026-07-26

- 依存パッケージ更新
- Microsoft.NET.Test.Sdk を 18.8.1 に更新
- Microsoft.Extensions.* を 10.0.10 に更新

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/b12a85a28aa513388b007ac6595fc9a9a91e36fc) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/448ec51d5ac79cb32dbd7c25ff5f85c32c22b551...b12a85a28aa513388b007ac6595fc9a9a91e36fc)。

## [1.0.9] — Git 記録日: 2026-07-01

- Microsoft.NET.Test.Sdk を 18.7.0 に更新

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/448ec51d5ac79cb32dbd7c25ff5f85c32c22b551) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/3b4f69521914401045c21c731f09d7214c5174f8...448ec51d5ac79cb32dbd7c25ff5f85c32c22b551)。

## [1.0.8] — Git 記録日: 2026-06-14

- 依存パッケージ更新と doc コメント整理

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/3b4f69521914401045c21c731f09d7214c5174f8) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/f78fdcd543c5bdd9bc47ffd9ed19535ad59dc027...3b4f69521914401045c21c731f09d7214c5174f8)。

## [1.0.7] — Git 記録日: 2026-05-17

- セキュリティ強化と API 整理 (SLLog* プレフィックス + 所有モデル分離 + パストラバーサル防御 + Day-2 Ops 観測点)
- Directory.Build.props の重複 Version タグを修正し NuGet パッケージが 1.0.6 で生成されるようにする

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/f78fdcd543c5bdd9bc47ffd9ed19535ad59dc027) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/f08606908f4ba28934210c84d3c9b2b3a3c64e10...f78fdcd543c5bdd9bc47ffd9ed19535ad59dc027)。

## [1.0.6] — Git 記録日: 2026-04-16

- ホットパスのパフォーマンス最適化と依存更新

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/f08606908f4ba28934210c84d3c9b2b3a3c64e10) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/35c75247303f3500e9d5fa24df7daf6964ad7e04...f08606908f4ba28934210c84d3c9b2b3a3c64e10)。

## [1.0.4] — Git 記録日: 2026-04-15

- LogLevel 名前衝突フリーの文字列ベース設定 API を追加

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/35c75247303f3500e9d5fa24df7daf6964ad7e04) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/519acac179f516b47ad444eb27c033d6af8bca29...35c75247303f3500e9d5fa24df7daf6964ad7e04)。

## [1.0.2] — Git 記録日: 2026-04-14

- NLog 互換の内蔵 File Target サブシステムを追加
- ネイティブAOT / トリミング対応
- Directory.Build.targets でアイコン自動生成を有効化

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/519acac179f516b47ad444eb27c033d6af8bca29) / [変更差分](https://github.com/1llum1n4t1s/SuperLightLogger/compare/5043889feea32cdd8f3923cca9a8e358b2af9e4e...519acac179f516b47ad444eb27c033d6af8bca29)。

## [1.0.0] — Git 記録日: 2026-04-14

- SuperLightLogger 初版実装

出典: [版の記録](https://github.com/1llum1n4t1s/SuperLightLogger/commit/5043889feea32cdd8f3923cca9a8e358b2af9e4e)。
