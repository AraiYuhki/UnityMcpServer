# Unity MCP Server

Unity Editor上で動作するMCP（Model Context Protocol）サーバーパッケージです。

## 概要

Unity MCP Serverは、外部アプリケーションからHTTPリクエストを通じてUnity Editorの機能を呼び出すことができるサーバーです。
AI アシスタントやビルドシステムなど、外部ツールとの連携を可能にします。

## インストール

### Package Manager UI

1. `Window` > `Package Manager` を開く
2. `+` > `Add package from git URL...` を選択
3. 以下のURLを入力：
   ```
   https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server
   ```

### manifest.json

```json
{
  "dependencies": {
    "jp.xeon.unity-mcp-server": "https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server"
  }
}
```

## 設定

### ポート番号の変更

デフォルトではポート7000で待ち受けます。変更するには：

1. `Create` > `MCPServerSetting` でアセットを作成
2. インスペクタでポート番号を設定

サーバーは設定アセットを自動検出します。

ポートが他のエディタと競合する場合は、メニューの `Tools` > `Randomize MCP Server Port` で使用中のポートを避けたランダムなポートへ変更し、サーバーを自動で再起動できます。プロジェクト直下の `.mcp.json` に `unity-mcp` のエントリがあれば、URLも更新されます。

## API リファレンス

### 認証と自動接続

リクエストには `Authorization: Bearer <token>` が必須です（トークンは `UserSettings/UnityMcpAuthToken`）。
`Origin` ヘッダー付き、または `Host` がループバック以外のリクエストは拒否されます。

Unity起動時に `claude` CLI が PATH にあれば、トークン付きの接続設定を Claude Code の local スコープへ自動登録し、Editor終了時に解除します。
他のクライアントは `Tools` > `Copy MCP Client Config` の設定JSON（トークン入り）を使ってください。コミットしないこと。
手動操作は `Tools` > `Register MCP Client (Claude Code)` / `Unregister MCP Client (Claude Code)` です。
複数のクライアントが同時に接続できます（セッションは `initialize` ごとに独立）。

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

### Claude Code 以外のクライアント

`Tools` > `Copy MCP Client Config` でコピーできる、トークン入りの設定JSONを使ってください。
トークンを含むため、git管理下のファイルには書かないでください。

## カスタムツールの実装

`IMcpTool` を実装したクラスに `[McpTool]` 属性を付けると、サーバー起動時に自動で登録されます。
このパッケージ外のアセンブリ（自作パッケージやプロジェクト内のEditorアセンブリ）で定義したツールも対象です。

### 基本的な実装

```csharp
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityMcp;

[McpTool]
public class MyTool : IMcpTool
{
    public string Name => "my_tool";

    public string Description => "Do something useful in the Unity Editor.";

    public string InputSchema =>
        "{\"type\":\"object\",\"properties\":{" +
        "\"input\":{\"type\":\"string\",\"description\":\"Text to process\"}" +
        "},\"required\":[\"input\"]}";

    public Task<object> Execute(string args)
    {
        var parsed = JsonConvert.DeserializeObject<MyToolArgs>(args);
        var result = new MyToolResult
        {
            Success = true,
            Message = $"Processed: {parsed.Input}"
        };
        return Task.FromResult<object>(result);
    }
}

public class MyToolArgs
{
    [JsonProperty("input")]
    public string Input { get; set; }
}

public class MyToolResult
{
    [JsonProperty("success")]
    public bool Success { get; set; }

    [JsonProperty("message")]
    public string Message { get; set; }
}
```

### 自動登録の要件

`[McpTool]` を付けた型は、次の条件をすべて満たす必要があります。満たさない場合はConsoleに警告を出してスキップされます。

- `IMcpTool` を実装している
- 抽象クラス・ジェネリック型定義ではない
- 公開のパラメータなしコンストラクタを持つ

また、`Name` が組み込みツールや他のカスタムツールと重複した場合、先に登録されたものが優先され、後続は警告付きでスキップされます。

### 外部アセンブリから利用する場合

対象のasmdefから `jp.xeon.unity-mcp-server` を参照してください（`autoReferenced` が有効なため、asmdefを持たないEditorスクリプトからは参照設定なしで利用できます）。
このパッケージは `includePlatforms: ["Editor"]` のため、カスタムツールもEditor専用アセンブリ（`Editor` フォルダ配下、または `includePlatforms` にEditorのみを指定したasmdef）に置く必要があります。
自動登録はサーバー初期化時に `TypeCache` で走査されるため、`[InitializeOnLoad]` を書く必要はありません。

### 非同期処理

長時間かかる処理は `Execute` を `async` にして実装できます：

```csharp
public async Task<object> Execute(string args)
{
    await Task.Delay(1000);
    return new { completed = true };
}
```

### 明示的に登録する

動的に生成したツールなど、属性で宣言できないものは `McpToolRouter.TryRegisterTool(IMcpTool)` で登録できます。
デリゲートをツール化する `CommonMcpTool` も利用できます。

```csharp
McpToolRouter.TryRegisterTool(new CommonMcpTool(
    "my_dynamic_tool",
    args => Task.FromResult<object>(new { ok = true }),
    "A dynamically registered tool."));
```

ただし `McpToolRouter.Initialize()` は登録済みツールをクリアしてから組み込みツールを登録するため、
サーバー起動やドメインリロードのタイミングによっては登録内容が失われます。
恒久的に有効にしたいツールには `[McpTool]` による自動登録を使用してください。

## アーキテクチャ

```
┌─────────────────┐     HTTP      ┌─────────────────┐
│  External App   │ ───────────►  │   McpServer     │
│  (AI Assistant) │               │  (HttpListener) │
└─────────────────┘               └────────┬────────┘
                                           │
                                           ▼
                                  ┌─────────────────┐
                                  │  McpDispatcher  │
                                  │  (Main Thread)  │
                                  └────────┬────────┘
                                           │
                                           ▼
                                  ┌─────────────────┐
                                  │  McpToolRouter  │
                                  │  (Tool Exec)    │
                                  └─────────────────┘
```

- **McpServer**: HTTPリクエストをバックグラウンドスレッドで待ち受け
- **McpDispatcher**: Unity APIを呼び出すためメインスレッドに処理をキューイング
- **McpToolRouter**: 登録されたツールを検索・実行

## トラブルシューティング

### サーバーが起動しない

- 指定したポートが他のアプリケーションで使用されていないか確認
- Consoleウィンドウでエラーログを確認

### ツールが見つからない

- ツール名のスペルを確認
- カスタムツールが正しく登録されているか確認
- クラスに `[McpTool]` 属性が付与されているか確認

### レスポンスが返ってこない

- Unity Editorがフリーズしていないか確認
- 非同期処理が正しく完了しているか確認
