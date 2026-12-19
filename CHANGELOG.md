# Changelog

このプロジェクトに対するすべての重要な変更はこのファイルに記録されます。

フォーマットは [Keep a Changelog](https://keepachangelog.com/ja/1.1.0/) に基づいています。

## [Unreleased]

## [2.14.0] - 2026-12-20

### Changed
- **挙動の変更**: `get_console_logs` は既定でスタックトレースを返さない。必要な場合は `includeStackTrace: true` を指定する

## [2.13.1] - 2026-12-20

### Fixed
- `get_component_info` / `get_prefab_component_info` が文字列の値を `Array[n]` と返していたのを修正
- テスト実行が途中で打ち切られると「実行中」のままになり、Editorを再起動するまでテストを実行できなくなるのを修正
- ドメインリロードでConsoleログの記録が消え、リロード前に出たエラーが `verify_changes` などの結果に現れないのを修正

## [2.13.0] - 2026-12-19

### Added
- `verify_changes` / `get_verification_result`: コンパイル、テスト、Consoleエラーの確認をまとめて実行し、判定を返す
- `execute_csharp`: EditorでC#を実行する。メニュー `Tools/Allow MCP C# Execution` で許可した場合のみ有効
- GameObjectを `#<instanceId>` で指定できるようにした。`get_scene_hierarchy` が `instanceId` を返す
- ツール注釈（`readOnlyHint` / `destructiveHint`）
- `MCPServerSetting` でツール名・分類ごとに無効化できるようにした
- MCP 2026-07-28 に対応（従来の 2025-03-26 方式も引き続き利用可能）

### Fixed
- LayerMask の読み取りがマスクをレイヤー番号として扱い、値が空になりConsoleエラーが出ていたのを修正
- `initialize` で返すバージョンが `1.0.0` 固定だったのを修正
- `set_component_property` / `set_prefab_component_property` が LayerMask にビットマスクではなくレイヤー番号を設定していたのを修正
- アセットを読み書きするツールが `Assets/../` を使ってプロジェクト外のパスを受け付けていたのを修正
- ドキュメントに残っていた旧形式のリクエスト/レスポンス説明を削除し、ツール一覧を更新

### Changed
- Unity 6000.7.0f1 対応を確認
- 対応する最低バージョンを Unity 6000.6 から 6000.0 へ引き下げ（6000.0.85f2 で確認）
- Unity 6000.7 で非推奨警告が出るAPI（`AppDomain.GetAssemblies` / `Assembly.Location` / `Assembly.Load` / `PlayerSettings.GetScriptingBackend(BuildTargetGroup)`）を置き換え
- **挙動の変更**: `create_gameobject` / `duplicate_gameobject` が返すIDを `#<数値>` 形式の文字列に変更
- **挙動の変更**: LayerMask の値を、レイヤー名の配列（または `Nothing` / `Everything`）で返す
- **挙動の変更**: `create_script` と `create_asset` は既存ファイルを上書きしない。上書きするには `overwrite: true` を指定する

## [2.12.0] - 2026-12-16

### Added
- 認証を追加: `Authorization: Bearer` トークン必須、`Origin` ヘッダー付き（ブラウザ）と非ループバックの `Host`（DNS rebinding）を拒否
  - トークンはプロジェクトごとに `UserSettings/UnityMcpAuthToken` へ保存（git管理外・再起動しても不変）
- Claude Code への自動登録（`claude mcp add --scope local`）を追加。ポートまたはトークンが変わると起動時に自動で再登録する
  - `Tools/Register MCP Client (Claude Code)`: 手動で再登録
  - `Tools/Copy MCP Client Config`: 他のクライアント向けの設定JSON（トークン入り）をクリップボードへコピー
  - `Tools/Unregister MCP Client (Claude Code)`: 自動登録した設定を手動で解除
- Unity Editor 終了時（`EditorApplication.quitting`）に、自動登録した設定を `claude mcp remove` で解除する
  - 自動登録した記録がある場合のみ解除する（手動で入れた同名の設定は消さない）。待機は最大5秒
  - 解除時に登録の記録も削除するため、次回起動時に再登録される
  - 強制終了・クラッシュでは解除されない（ポートとトークンは固定のため残った設定もそのまま使える）
- 複数のMCPクライアントの同時接続に対応（セッションをIDごとに管理）
  - `initialize` ごとに独立したセッションを発行。1クライアントの `DELETE` や再接続が他のクライアントを無効にしない
  - セッションはドメインリロードをまたいで復元。上限32件で、超えたら最後に使われてから最も経つものを破棄

### Changed
- **破壊的変更**: トークン無しのクライアントは 401 で拒否される。`.mcp.json` に `headers` が無い既存設定は、上記の自動登録（local スコープが優先）か手動設定が必要
- `Randomize MCP Server Port` 実行後に自動で再登録する

## [2.11.0] - 2026-11-29

### Changed
- Unity 6000.6.11f1 対応を確認

## [2.10.0] - 2026-11-22

### Changed
- Unity 6000.6.10f1 対応を確認

## [2.9.0] - 2026-11-15

### Changed
- Unity 6000.6.9f1 対応を確認

## [2.8.0] - 2026-11-14

### Added
- `Tools/Randomize MCP Server Port` メニューを追加
  - 他のプロセス（別のUnityエディタ等）が使用中のポートを避けてランダムにポートを選択し、
    `McpServerSetting` へ保存してサーバーを自動で再起動する
  - プロジェクト直下の `.mcp.json` に `unity-mcp` のエントリがあれば、URLのポートも自動更新する
    （クライアント側は再接続が必要）


## [2.7.0] - 2026-11-09

### Changed
- Unity 6000.6.8f1 対応を確認

## [2.6.0] - 2026-10-25

### Changed
- Unity 6000.6.7f1 対応を確認

## [2.5.1] - 2026-10-20

### Fixed
- プロジェクト起動・ドメインリロード後、コンパイル完了済みにもかかわらず `compileState` が `pending` のまま残る問題を修正
  - ドメインリロード直後の `OnPostprocessAllAssets`（`didDomainReload == true`）をPending化の対象から除外
  - リロードを跨いで残ったPendingを、リロード後の復元時に完了へ解消


## [2.5.0] - 2026-10-18

### Changed
- Unity 6000.6.6f1 対応を確認

## [2.4.0] - 2026-10-12

### Changed
- Unity 6000.6.5f1 対応を確認

## [2.3.0] - 2026-10-07

### Changed
- Unity 6000.6.4f1 対応を確認
