# Changelog

このプロジェクトに対するすべての重要な変更はこのファイルに記録されます。

フォーマットは [Keep a Changelog](https://keepachangelog.com/ja/1.1.0/) に基づいています。

## [Unreleased]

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
