# Unity MCP Server

Unity Editor上で動作するMCP（Model Context Protocol）サーバーパッケージです。

## 概要

Unity MCP Serverは、外部アプリケーションからHTTPリクエストを通じてUnity Editorの機能を呼び出すことができるサーバーです。
AI アシスタントやビルドシステムなど、外部ツールとの連携を可能にします。

## インストール

### OpenUPM（おすすめ）

`Edit` > `Project Settings` > `Package Manager` の `Scoped Registries` に、Name `OpenUPM`、URL `https://package.openupm.com`、Scope(s) `jp.xeon` を追加します。その後、`Window` > `Package Manager` > `+` > `Install package by name...` で `jp.xeon.unity-mcp-server` を入力します。

`manifest.json` に直接書く場合は次のとおりです。

```json
{
  "scopedRegistries": [
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["jp.xeon"]
    }
  ],
  "dependencies": {
    "jp.xeon.unity-mcp-server": "3.2.0"
  }
}
```

### Git URL（Package Manager UI）

1. `Window` > `Package Manager` を開く
2. `+` > `Install package from git URL...` を選択
3. 以下のURLを入力：
   ```
   https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server
   ```

### Git URL（manifest.json）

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

7000 番が使用中の場合（別の Editor など）は空いているポートで起動し、番号を Console に出力します。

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

全79ツールです。最初に `tools/list` で返すのは、よく使う19ツールだけです。残りは `load_tools`（分類名かツール名の配列）で読み込むと、そのセッションの一覧に加わり、GET のイベントストリームに `notifications/tools/list_changed` を送ります。一覧を更新しないクライアントは、`call_tool`（`name` と `arguments`）で呼べます。一覧に無いツールも `tools/call` で直接呼べます。設定アセットの **List All Tools** をオンにすると、最初から全ツールを返します。

| 分類 | ツール名 | 説明 |
|------|---------|------|
| 検証 | `verify_changes` / `get_verification_result` | コンパイル→テスト→Consoleエラー確認をまとめて実行し、判定を返す。`verdict` が `passed` のときだけ成功 |
| ツール | `load_tools` / `call_tool` | 分類かツール名でツールを読み込む。名前を指定して任意のツールを呼ぶ |
| コード | `execute_csharp` | C#コードを実行（既定は無効） |
| コード | `edit_script` / `validate_script` | スクリプトの一部を置き換える（既定では先にコンパイルし、エラーがあれば保存しない。`read_script` の `hash` を `expectedHash` に渡すと、読んだ後の変更を検出）。ドメインリロードなしでアセンブリごとコンパイルする（ソースジェネレーターは実行しない） |
| ドキュメント | `lookup_api` | この Editor に読み込まれている型とメンバーを、シグネチャ・`[Obsolete]` の説明・スクリプトリファレンスの URL 付きで返す。`docs: true` を付けると、Unity の型ならこのバージョンのスクリプトリファレンス（docs.unity.com の Markdown）を取得する。外部への通信はこの場合だけ |
| パッケージ | `manage_packages` | パッケージの一覧・検索・追加（名前、`名前@バージョン`、Git URL、`file:`）・削除 |
| プロファイル | `profile_frames` | Play Mode のフレームを記録し、フレーム時間（平均・p95・最大）、描画数、GC 割り当て、メモリ、自己時間の長い処理を返す |
| 状態 | `check_status` | サーバーの稼働状態とコンパイル状態を確認 |
| テスト | `run_editmode_tests` / `run_playmode_tests` | テストの実行を開始。名前・カテゴリ・アセンブリでの絞り込み、前回失敗分、git差分に関連する分のみの実行が可能 |
| テスト | `get_editmode_test_results` / `get_playmode_test_results` | テスト結果を取得 |
| コンパイル | `compile_and_wait` | コンパイル完了まで待って確定した結果を返す |
| コンパイル | `get_compile_errors` | コンパイルエラー・警告を取得（`state` / `isStale` 付き） |
| Console | `get_console_logs` | ログを取得（`sinceToken` で差分取得。スタックトレースは `includeStackTrace` 指定時のみ） |
| シーン | `open_scene` / `save_scene` / `save_scene_as` | シーンを開く・保存する（ダイアログを出さない） |
| シーン | `get_scene_hierarchy` / `get_component_info` / `get_canvas_info` | 階層・コンポーネント・Canvasの情報を取得。`get_canvas_info` は `UIDocument` の UI Toolkit 要素も一覧 |
| シーン | `create_gameobject` / `delete_gameobject` / `duplicate_gameobject` / `move_gameobject` | GameObjectの作成・削除・複製・移動 |
| シーン | `add_component` / `remove_component` / `set_component_property` / `set_rect_transform` | コンポーネントの追加・削除・値の設定 |
| シーン | `build_objects` | シーンやプレハブの中に、複数のオブジェクトを1回で作成・変更・削除。失敗時は何も変更しない |
| シーン | `raycast` / `bake_navmesh` / `bake_lighting` / `take_screenshot` | レイキャスト・NavMeshやライトのベイク（完了まで待つ）・画面の撮影 |
| Prefab | `create_prefab` / `get_prefab_hierarchy` / `get_prefab_component_info` / `set_prefab_component_property` | Prefabの作成・参照・編集 |
| アセット | `get_asset_list` / `find_missing_references` | アセット一覧の取得・Missing Referenceの検索 |
| アセット | `create_script` / `read_script` | C#スクリプトの作成・読み取り（`create_script` は `overwrite=true` のときだけ上書き） |
| アセット | `create_sprite` / `create_material` | 単純なスプライトの作成（四角形は9スライス）、レンダーパイプラインに合ったマテリアルの作成 |
| アセット | `create_asset` / `move_asset` / `delete_asset` / `import_asset` | アセットの作成・移動・削除・再インポート |
| アセット | `get_asset_properties` / `set_asset_properties` | 任意のアセット（サブアセットは型名で選ぶ、`ProjectSettings/*.asset` も可）のシリアライズされた値の読み書き。1つでも失敗したら何も変えない |
| マテリアル | `get_material_properties` / `set_material_property` | マテリアルの参照・編集 |
| パーティクル | `edit_particles` | ParticleSystem の寿命・放出・バースト・形・大きさや色の変化などを分かりやすい名前で設定し、指定した時刻の見た目を Play Mode に入らずに画像で返す。数値は一定・`[最小,最大]`・カーブ `[{time,value}]`、色は1色・2色・グラデーション `[{time,color}]` で指定できる。画像は Edit Mode のみ |
| アニメーション | `get_animator_parameters` / `get_animation_clips` | Animatorのパラメータ・クリップを取得 |
| アニメーション | `create_animation_clip` / `create_animator_controller` | キーフレームからクリップを作成（値、またはスプライトなど参照の切り替え）。パラメータ・ステート・遷移（`Any` から可）を持つコントローラーを作成。上書きしても GUID は変わらない |
| PlayMode | `enter_play_mode` / `exit_play_mode` / `get_play_mode_state` / `step_frames` | PlayModeの開始・終了・状態取得・コマ送り |
| PlayMode | `set_time_control` | 一時停止と時間の倍率の変更。停止中は `step_frames` で1フレームずつ進められる |
| 実行時 | `get_runtime_value` | 非シリアライズや private を含むフィールド・プロパティの読み取り |
| 実行時 | `wait_for` | オブジェクト・値・UI の文字列・ログが条件を満たすまで待つ。時間切れは `met: false` |
| Editor | `execute_menu_item` | Editor のメニューを実行（既定は無効。`Tools > Allow MCP Menu Execution`） |
| 入力 | `simulate_keyboard` / `simulate_mouse` | キーボード・マウス入力（Input System が必要） |
| 入力 | `simulate_ui_click` / `simulate_ui_drag` / `simulate_ui_text_input` | uGUI（uGUI が必要）と UI Toolkit の操作。UI Toolkit は `element` に要素名か番号のパスを指定 |
| 自動テスト | `get_interactables` | 画面で操作できる要素の一覧（uGUI / UI Toolkit / ワールド上のクリック対象）。押せない要素は理由付き |
| 自動テスト | `run_scenario` | 手順をまとめて実行し、最初の失敗で止めて画面を保存。ファイルに保存して回帰テストにできる |
| 自動テスト | `run_monkey_test` | ランダムに操作して Console のエラーを探し、再現用のシナリオを保存 |
| 入力 | `simulate_gamepad` / `simulate_touch` / `simulate_ui_gesture` | ゲームパッド、タップ・スワイプ・ピンチ、ホバー・ダブルクリック・ホイール |
| 編集 | `undo` / `redo` | 元に戻す・やり直し |
| ビルド | `get_build_settings` / `build_project` | ビルド設定の取得・ビルド |

### resources と prompts

| 種類 | 名前 | 内容 |
|------|------|------|
| resource | `unity://project` | Unity のバージョン、レンダーパイプライン、開いているシーン、直接依存のパッケージ |
| resource | `unity://scene/hierarchy` | 開いているシーンの階層（3階層まで） |
| resource | `unity://console/errors` | 最近のエラーと例外 |
| resource | `unity://compile` | コンパイルのエラーと警告 |
| prompt | `fix_compile_errors` | コンパイルエラーを直し、`verify_changes` が通るまで繰り返す |
| prompt | `build_scene` | 指定した内容を `build_objects` でシーンに組み立てる |
| prompt | `playtest` | モンキーテストで遊び、見つかったエラーを報告する |
| prompt | `profile` | `profile_frames` で重い箇所を探し、改善案を出す |

### stdio で接続するクライアント

Claude Desktop など、ローカルのサーバーを stdio でしか起動できないクライアント向けに、中継プログラムを用意しています。`Tools > Setup MCP Client > Claude Desktop` か `Tools > Copy MCP Client Config (stdio)` を選ぶと、Unity 同梱の .NET で `Library/UnityMcp/StdioBridge/` にビルドし、その起動コマンドを設定します。Windows の Claude Desktop では、`%LOCALAPPDATA%\Claude-Data\claude_*\` があればそこに、無ければ以前の Microsoft Store 版の場所（`%LOCALAPPDATA%\Packages\Claude_*\LocalCache\Roaming\Claude\`）か `%APPDATA%\Claude\` に書き込みます。中継プログラムは要求のたびに `Library/UnityMcp/endpoint.txt`（ポート）と `UserSettings/UnityMcpAuthToken` を読むため、設定にトークンは含まれません。Editor を再起動した後は自動で初期化し直します。クライアントを Editor より先に起動しても構いません。プロジェクトを開いていない間は前回のツール一覧を返し、ツールの呼び出しには「プロジェクトを開いてください」と返します。開くと自動でつながり、`notifications/tools/list_changed` を送ります。

### Claude Code 以外のクライアント

`Tools` > `Copy MCP Client Config` でコピーできる、トークン入りの設定JSONを使ってください。
トークンを含むため、git管理下のファイルには書かないでください。

Cursor / Codex / Gemini CLI / Antigravity CLI / Devin は、`Tools > Setup MCP Client` から設定ファイルを書き込めます。以後はサーバー起動のたびにポートとトークンが追従します。トークンを含むため、Git に追跡されているファイルには書き込まず、`.git/info/exclude` に追加します。

## シーンとプレハブの組み立て

AI エージェントは、オブジェクトを実行時に作るスクリプトを書きがちです。このサーバーは Editor で配置するようクライアントに伝え（MCP の `instructions`）、そのためのツールを用意しています。

- `build_objects` は、開いているシーンやプレハブアセットの中に、複数のオブジェクトを1回で作成・変更・削除します。子の入れ子、プリミティブ、ライト、カメラ、スプライト、uGUI（TextMeshPro のリソースがあれば TextMeshPro）、プレハブのインスタンス、ProBuilder の形状と、コンポーネントとその値を指定できます。参照は階層パスかアセットのパスで指定でき、同じ呼び出しで作るオブジェクトも指定できます。途中で失敗した場合は何も変更しません
- `create_sprite` は単純なスプライト（角丸の四角形、楕円、多角形、星。グラデーションと枠線付き）を作ります。四角形には UI 用の9スライスの境界を設定します
- `create_material` は、使っているレンダーパイプラインの Lit シェーダーでマテリアルを作ります

```json
{
  "target": "Assets/Prefabs/Enemy.prefab",
  "objects": [
    { "name": "Enemy", "kind": "Capsule", "material": "Assets/Materials/Enemy.mat",
      "components": [{ "type": "Rigidbody", "properties": { "mass": 2 } }],
      "children": [{ "name": "Horn", "kind": "ProBuilder", "shape": { "type": "Cone", "radius": 0.2, "height": 0.5 }, "position": { "y": 1.1 } }] }
  ]
}
```

既存のプレハブを変更するときは同じ `target` を渡し、`path` で対象を指定します（ルートは `""`）。シーンでは `"save": true` で保存まで行います。ProBuilder の形状は Cube、Prism、Stair、CurvedStair、Cylinder、Cone、Pipe、Plane、Door、Arch、Sphere、Torus、Polygon（`{x, z}` の点で描いた床の形を `height` だけ押し出す）です。

## 自動テスト（シナリオ・モンキー）

どちらも Play Mode に入ってから使います。

1. `get_interactables` で、今の画面で操作できる要素を確認する
2. `run_scenario` に手順を渡す。確認は `wait_for` の手順で書き、`savePath` で保存する

```json
{
  "savePath": "McpScenarios/start.json",
  "scene": "Assets/Scenes/Title.unity",
  "steps": [
    { "tool": "simulate_ui_click", "args": { "gameObjectPath": "Canvas/Start" } },
    { "tool": "wait_for", "args": { "gameObjectPath": "Canvas/Menu" } }
  ]
}
```

保存したシナリオは `run_scenario` の `path` にファイルかフォルダを渡すと再実行できます。

`run_monkey_test` はエラーを見つけると、それまでの操作を `McpScenarios/monkey/` に保存します。そのまま `run_scenario` で再現を試せます。ゲームが乱数や実時間に依存する場合は、同じ結果にならないことがあります。

- 既定では、名前に quit / exit / logout / delete / purchase / buy を含む要素は押しません（`exclude` で変更）。課金や通信を行う画面では、対象を `include` で絞ってください
- UI Toolkit の独自要素にコールバックを登録しただけのものは、一覧に含まれません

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
