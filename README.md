# Unity MCP Server

Unity Editor上で動作するMCP（Model Context Protocol）サーバーです。
外部アプリケーションからHTTPリクエストを通じてUnity Editorの機能を呼び出すことができます。

## 機能

- MCP 2026-07-28 / 2025-03-26 対応（Streamable HTTP + JSON-RPC 2.0）
- Unity Editor起動時に自動でHTTPサーバーを開始
- メニューからサーバーのリスタートが可能
- テストの実行（EditMode / PlayMode）
- カスタムツールの登録・実行

## 動作環境

- Unity 6000.0 以上（動作確認: 6000.0.85f2 / 6000.6.0f1 / 6000.7.0f1）
- com.unity.nuget.newtonsoft-json 3.2.1 以上
- 任意: com.unity.inputsystem（`simulate_keyboard` / `simulate_mouse`）、com.unity.ugui（`simulate_ui_click` / `simulate_ui_drag` / `simulate_ui_text_input`）

## インストール

### Unity Package Manager（Git URL）

1. Unity Editorで `Window` > `Package Manager` を開く
2. 左上の `+` ボタンをクリック
3. `Add package from git URL...` を選択
4. 以下のURLを入力して `Add` をクリック

```
https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server
```

### manifest.json を直接編集

`Packages/manifest.json` の `dependencies` に以下を追加：

```json
{
  "dependencies": {
    "jp.xeon.unity-mcp-server": "https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server"
  }
}
```

## 使い方

### 基本的な使い方

パッケージをインストールすると、Unity Editor起動時に自動でMCPサーバーが起動します。
デフォルトでは `http://localhost:7000/mcp/` でリクエストを待ち受けます。

### ポート番号の変更

1. Projectウィンドウで右クリック
2. `Create` > `MCPServerSetting` を選択
3. 作成されたアセットでポート番号を設定

#### ポート番号をランダムに変更する

複数のUnityエディタを同時に開いてポートが競合する場合は、メニューの `Tools` > `Randomize MCP Server Port` を実行してください。
使用中のポートを避けて 10000〜49151 からランダムに選択し、設定に保存してサーバーを自動で再起動します。
プロジェクト直下の `.mcp.json` に `unity-mcp` のエントリがある場合はURLも更新されるため、MCPクライアントを再接続してください。

### 認証と自動接続

リクエストには `Authorization: Bearer <token>` が必須です（トークンは `UserSettings/UnityMcpAuthToken`）。
`Origin` ヘッダー付き、または `Host` がループバック以外のリクエストは拒否されます。

Unity起動時に `claude` CLI が PATH にあれば、トークン付きの接続設定を Claude Code の local スコープ
（`~/.claude.json`）へ自動登録します。トークンを git 管理下の `.mcp.json` に書く必要はありません。
登録後は Claude Code で `/mcp` から再接続してください。

複数のクライアント（複数の Claude Code セッションなど）が同時に接続できます。セッションは `initialize` ごとに独立し、最大32件を保持します（超えると最も使われていないものから破棄）。

- `Tools` > `Register MCP Client (Claude Code)`: 手動で再登録
- `Tools` > `Unregister MCP Client (Claude Code)`: 自動登録した設定を手動で解除
- `Tools` > `Copy MCP Client Config`: 他クライアント向けの設定JSON（トークン入り）をコピー。コミットしないこと

Unity Editor を終了すると、自動登録した local スコープの設定は自動で解除されます（次回起動時に再登録）。
手動で同名の設定を入れていた場合は、Unity が登録した記録が無いため解除されません。
強制終了やクラッシュでは解除されず設定が残りますが、ポートとトークンは変わらないためそのまま使えます。

### サーバーのリスタート

ポート番号を変更した場合など、サーバーを再起動したい場合は：

1. メニューから `Tools` > `Restart MCP Server` を選択

### GameObject の指定

シーン上のオブジェクトを指す引数には、階層パス（`Canvas/Panel/Button`）のほかに `#<instanceId>` を指定できます。
`instanceId` は `get_scene_hierarchy` や `create_gameobject` の結果に含まれます。同名のオブジェクトがある場合はIDを使ってください。

### ツールの無効化

`MCPServerSetting` の `Disabled Tools` に、ツール名か分類名（`verify` `test` `compile` `console` `scene` `prefab` `asset` `material` `animation` `playmode` `input` `edit` `build` `status` `code`、自作ツールは `custom`）を指定すると、一覧から除かれ、呼び出しも拒否されます。

### C# の実行（既定は無効）

メニューの `Tools` > `Allow MCP C# Execution` を有効にすると、`execute_csharp` が使えるようになります。
任意のコードがEditorの権限で実行されるため、必要なときだけ有効にしてください。設定は git 管理外の `UserSettings` に保存されます。

### 組み込みツール

| 分類 | ツール名 | 説明 |
|------|---------|------|
| 検証 | `verify_changes` / `get_verification_result` | コンパイル→テスト→Consoleエラー確認をまとめて実行し、判定を返す。`verdict` が `passed` のときだけ成功 |
| コード | `execute_csharp` | C#コードを実行（既定は無効） |
| 状態 | `check_status` | サーバーの稼働状態とコンパイル状態を確認 |
| テスト | `run_editmode_tests` / `run_playmode_tests` | テストの実行を開始。名前・カテゴリ・アセンブリでの絞り込み、前回失敗分、git差分に関連する分のみの実行が可能 |
| テスト | `get_editmode_test_results` / `get_playmode_test_results` | テスト結果を取得 |
| コンパイル | `compile_and_wait` | コンパイル完了まで待って確定した結果を返す |
| コンパイル | `get_compile_errors` | コンパイルエラー・警告を取得（`state` / `isStale` 付き） |
| Console | `get_console_logs` | ログを取得（`sinceToken` で差分取得。スタックトレースは `includeStackTrace` 指定時のみ） |
| シーン | `open_scene` / `save_scene` / `save_scene_as` | シーンを開く・保存する（ダイアログを出さない） |
| シーン | `get_scene_hierarchy` / `get_component_info` / `get_canvas_info` | 階層・コンポーネント・Canvasの情報を取得 |
| シーン | `create_gameobject` / `delete_gameobject` / `duplicate_gameobject` / `move_gameobject` | GameObjectの作成・削除・複製・移動 |
| シーン | `add_component` / `remove_component` / `set_component_property` / `set_rect_transform` | コンポーネントの追加・削除・値の設定 |
| シーン | `raycast` / `bake_navmesh` / `take_screenshot` | レイキャスト・NavMeshのベイク・画面の撮影 |
| Prefab | `create_prefab` / `get_prefab_hierarchy` / `get_prefab_component_info` / `set_prefab_component_property` | Prefabの作成・参照・編集 |
| アセット | `get_asset_list` / `find_missing_references` | アセット一覧の取得・Missing Referenceの検索 |
| アセット | `create_script` / `read_script` | C#スクリプトの作成・読み取り（`create_script` は `overwrite=true` のときだけ上書き） |
| アセット | `create_asset` / `move_asset` / `delete_asset` / `import_asset` | アセットの作成・移動・削除・再インポート |
| マテリアル | `get_material_properties` / `set_material_property` | マテリアルの参照・編集 |
| アニメーション | `get_animator_parameters` / `get_animation_clips` | Animatorのパラメータ・クリップを取得 |
| PlayMode | `enter_play_mode` / `exit_play_mode` / `get_play_mode_state` / `step_frames` | PlayModeの開始・終了・状態取得・コマ送り |
| 入力 | `simulate_keyboard` / `simulate_mouse` | キーボード・マウス入力（Input System が必要） |
| 入力 | `simulate_ui_click` / `simulate_ui_drag` / `simulate_ui_text_input` | uGUIの操作（uGUI が必要） |
| 編集 | `undo` / `redo` | 元に戻す・やり直し |
| ビルド | `get_build_settings` / `build_project` | ビルド設定の取得・ビルド |

### プロトコル

MCP 2026-07-28（`initialize` とセッションを持たない方式）と、2025-03-26 の Streamable HTTP の両方に対応しています。
クライアントがどちらで接続するかはリクエストから自動で判別します。以下は 2025-03-26 方式の説明です。
すべてのリクエストは JSON-RPC 2.0 形式で `POST /mcp/` に送信します。

#### 対応メソッド

| メソッド | 説明 |
|---------|------|
| `initialize` | セッションの初期化（ハンドシェイク） |
| `notifications/initialized` | 初期化完了通知 |
| `ping` | 疎通確認 |
| `tools/list` | 登録済みツール一覧の取得 |
| `tools/call` | ツールの実行 |

#### 接続フロー

```
1. POST initialize        → セッションID取得
2. POST notifications/initialized  → 初期化完了を通知（レスポンスなし）
3. POST tools/call         → ツール実行（以降、Mcp-Session-Id ヘッダー必須）
```

#### リクエスト例（tools/call）

```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "method": "tools/call",
  "params": {
    "name": "run_editmode_tests",
    "arguments": {}
  }
}
```

#### レスポンス例

```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "result": {
    "content": [
      {
        "type": "text",
        "text": "{\"status\":\"started\",\"message\":\"EditMode tests started. Poll the corresponding get_*_test_results tool for the outcome.\"}"
      }
    ],
    "isError": false
  }
}
```

`get_editmode_test_results` / `get_playmode_test_results` を呼ぶと、実行中は
`{"status":"running", ...}`、未実行時は `{"status":"not_started", ...}`、
完了後は `{"status":"completed","summary":"70 passed, 0 failed, 0 skipped (70 total)", ...}`
が返る。

### Claude Code 以外のクライアント

`Tools` > `Copy MCP Client Config` でコピーできる、トークン入りの設定JSONを使ってください。
トークンを含むため、git管理下のファイルには書かないでください。

### カスタムツールの登録

`IMcpTool` を実装したクラスに `[McpTool]` 属性を付けると、サーバー起動時に自動で登録されます。
このパッケージ外のアセンブリで定義したツールも対象です：

```csharp
using UnityMcp;
using System.Threading.Tasks;

[McpTool]
public class MyCustomTool : IMcpTool
{
    public string Name => "my_custom_tool";

    public string Description => "Say hello from the Unity Editor.";

    public string InputSchema => "{\"type\":\"object\",\"properties\":{},\"required\":[]}";

    public Task<object> Execute(string args)
    {
        var result = new { message = "Hello from Unity!" };
        return Task.FromResult<object>(result);
    }
}
```

`[McpTool]` を付けた型は `IMcpTool` を実装し、公開のパラメータなしコンストラクタを持つ必要があります。
名前が既存ツールと重複した場合は警告付きでスキップされます。
動的に生成するツールは `McpToolRouter.TryRegisterTool(IMcpTool)` でも登録できます。詳細は [Documentation~/index.md](Packages/jp.xeon.unity-mcp-server/Documentation~/index.md) を参照してください。

## 開発者向け: 複数バージョンでのテスト

パッケージの EditMode テストを、複数の Unity バージョンでまとめて実行できます（Windows / PowerShell 7）。

```powershell
./tools/Test-UnityVersions.ps1                          # 6000.0 / 6000.6 / 6000.7
./tools/Test-UnityVersions.ps1 -Versions 6000.0, 6000.7.0f1  # 系列またはバージョンを指定
./tools/Test-UnityVersions.ps1 -Clean                   # キャッシュを捨てて実行
```

- 系列ごとに一時フォルダへ専用のプロジェクトを作るため、開発用プロジェクトを Editor で開いたままでも実行できます
- 指定のないときは、各系列でインストール済みの最も新しい Editor を使います
- すべて成功した場合のみ終了コード 0 になります（Editor が無くて実行できなかった系列があれば 1）
- 対象の系列を増やすには `tools/unity-test/manifest-<系列>.json` を追加します

## ライセンス

MIT OR Apache-2.0

## 作者

Xeon ([@AraiYuhki](https://github.com/AraiYuhki))

## 対応Unityバージョン

- 動作確認済み最新バージョン: 6000.7.0f1
- 最低対応バージョン: 6000.0.0f1
