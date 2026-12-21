# Unity MCP Server

日本語 | [English](README.en.md)

Unity Editor の中で動く [MCP](https://modelcontextprotocol.io/)（Model Context Protocol）サーバーです。AI エージェントがプロジェクトの編集、検証、プレイテストを行えます。Unity パッケージ1つで完結し、Editor 自身が HTTP で MCP を提供するため、別のサーバープロセスを用意する必要はありません。

## 特長

- **追加の導入が不要** — Node.js、Python、専用 CLI は要りません。Unity パッケージだけでサーバーになります
- **検証が1回の呼び出しで済む** — `verify_changes` が更新、コンパイル、テスト、Console エラーの収集をまとめて実行し、判定を返します。成功は `passed` だけです
- **古い結果や見落としを防ぐ** — コンパイル結果には状態が付き、ログはドメインリロードをまたいで残り、打ち切られたテストはエラーとして返します
- **モーダルダイアログを出さない** — 「シーンを保存しますか」が出る操作は、Editor を止めずに理由を返して拒否します
- **Editor 上で組み立てる** — 実行時にオブジェクトを作るスクリプトではなく、`build_objects` でシーンやプレハブを直接組み立てます。単純なスプライト、マテリアル、ProBuilder のモデルも作れます
- **ゲームを操作できる** — PlayMode の開始、コマ送り、クリック、ドラッグ、文字入力、スクリーンショット
- **既定で安全寄り** — Bearer トークン必須、ブラウザと非ループバックからの要求は拒否、`overwrite: true` なしでは既存ファイルを上書きしない、C# とメニューの実行は許可するまで無効
- **文脈を圧迫しない** — 最初に一覧に載せるのはよく使う19ツール（約14,000文字）だけで、残りはエージェントが `load_tools` で分類ごとに読み込みます。ログは差分だけを読め、スタックトレースは指定時のみ返します
- **実在する API に基づく** — `lookup_api` がこの Unity と導入済みパッケージに実在する型とメンバーを `[Obsolete]` の説明付きで返し、`validate_script` が保存前に変更をコンパイルして確かめます
- **拡張できる** — 属性1つで自作ツールを追加できます

## 動作環境

- Unity 6000.0 以上（動作確認: 6000.0.85f2 / 6000.6 / 6000.7）
- `com.unity.nuget.newtonsoft-json` 3.2.1 以上（自動で導入されます）
- 任意: `com.unity.inputsystem`（`simulate_keyboard` / `simulate_mouse`）、`com.unity.ugui`（`simulate_ui_*` と `build_objects` の UI）、`com.unity.probuilder` 5.0 以上（ProBuilder の形状）

## クイックスタート

**1. インストール。** 次のどちらかで導入します。

**OpenUPM から（おすすめ）**: Package Manager で更新を確認できます。

1. `Edit` > `Project Settings` > `Package Manager` の `Scoped Registries` に次を追加して保存します

   | 項目 | 値 |
   |---|---|
   | Name | `OpenUPM` |
   | URL | `https://package.openupm.com` |
   | Scope(s) | `jp.xeon` |

2. `Window` > `Package Manager` > `+` > `Install package by name...` を選び、`jp.xeon.unity-mcp-server` を入力します

[openupm-cli](https://github.com/openupm/openupm-cli) を使う場合は、プロジェクトのフォルダで `openupm add jp.xeon.unity-mcp-server` を実行するだけです。

**Git URL から**: `Window` > `Package Manager` > `+` > `Install package from git URL...` を選び、次を入力します。

```
https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server
```

サーバーは Editor の起動と同時に始まり、`http://localhost:7000/mcp/` で待ち受けます。

**2. 接続。**

- **Claude Code**: `claude` CLI が PATH にあれば、Editor が起動時に local スコープへ自動登録します。Claude Code で `/mcp` から接続してください
- **Cursor、Codex、Gemini CLI、Antigravity CLI、Devin**: `Tools` > `Setup MCP Client` を選ぶと、プロジェクト単位の設定ファイルを作成し、ポートが変われば更新します。トークンを含むため `.git/info/exclude` に追加します（git で追跡中のファイルには書きません）。クライアントは Unity プロジェクトのフォルダで開いてください。Codex は信頼済みのプロジェクトでのみ読み込みます
- **Claude Desktop**: `Tools` > `Setup MCP Client` > `Claude Desktop` を選びます。Claude Desktop はローカルのサーバーを stdio で起動するため、Unity 同梱の .NET で小さな中継プログラムをビルドして使います。追加の導入は不要です。Unity より先に起動しても、プロジェクトを開いた時点でつながります
- **その他のクライアント**: `Tools` > `Copy MCP Client Config`（HTTP）か `Copy MCP Client Config (stdio)` の JSON をクライアントに設定します。HTTP 用はトークンを含むため、コミットしないでください

**3. 使ってみる。** エージェントに *「コンパイルエラーを直して、verify_changes で確認して」* のように依頼します。

## 組み込みツール

全79ツールです。最初に一覧に載るのはよく使うもの（`check_status` `verify_changes` `get_verification_result` `get_compile_errors` `get_console_logs` `get_scene_hierarchy` `get_component_info` `build_objects` `set_component_property` `add_component` `open_scene` `save_scene` `enter_play_mode` `exit_play_mode` `take_screenshot` `lookup_api` `validate_script` `load_tools` `call_tool`）だけです。残りは `load_tools` で分類（`test` `prefab` `input` `automation` など）ごとに読み込むと、クライアントに一覧の変更を通知します。一覧を更新しないクライアントは `call_tool` で呼べます。最初から全部載せるには、設定アセットの **List All Tools** をオンにします。

| 分類 | ツール名 | 説明 |
|------|---------|------|
| 検証 | `verify_changes` / `get_verification_result` | コンパイル→テスト→Consoleエラー確認をまとめて実行。ドメインリロードで応答が切れた場合は `get_verification_result` で結果を読む |
| ツール | `load_tools` / `call_tool` | 分類かツール名でツールを読み込む。名前を指定して任意のツールを呼ぶ |
| コード | `execute_csharp` | Editor で C# を実行（既定は無効） |
| コード | `edit_script` / `validate_script` | スクリプトの一部を置き換える（先にコンパイルし、壊れるなら保存しない）。ドメインリロードなしでアセンブリごとコンパイルして確かめる |
| ドキュメント | `lookup_api` | この Editor に実在する型とメンバー。シグネチャと `[Obsolete]` の説明付き。`docs: true` でこの Unity のバージョンのスクリプトリファレンスも取得 |
| パッケージ | `manage_packages` | パッケージの一覧・検索・追加・削除 |
| プロファイル | `profile_frames` | Play Mode のフレームを記録し、フレーム時間、描画数、GC 割り当て、メモリ、重い処理を返す |
| 状態 | `check_status` | サーバーとコンパイルの状態 |
| テスト | `run_editmode_tests` / `run_playmode_tests` | テストを開始。名前・カテゴリ・アセンブリでの絞り込み、前回失敗分、git 差分に関連する分のみの実行が可能 |
| テスト | `get_editmode_test_results` / `get_playmode_test_results` | テスト結果を取得 |
| コンパイル | `compile_and_wait` | コンパイル完了まで待って確定した結果を返す |
| コンパイル | `get_compile_errors` | エラー・警告を取得（`state` / `isStale` 付き） |
| Console | `get_console_logs` | `sinceToken` 以降のログ。スタックトレースは `includeStackTrace` 指定時のみ |
| シーン | `open_scene` / `save_scene` / `save_scene_as` | ダイアログを出さずに開く・保存する |
| シーン | `get_scene_hierarchy` / `get_component_info` / `get_canvas_info` | 階層・コンポーネント・Canvas の情報 |
| シーン | `create_gameobject` / `delete_gameobject` / `duplicate_gameobject` / `move_gameobject` | GameObject の作成・削除・複製・移動 |
| シーン | `add_component` / `remove_component` / `set_component_property` / `set_rect_transform` | コンポーネントの追加・削除・値の設定 |
| シーン | `build_objects` | シーンやプレハブの中に、複数のオブジェクトを1回で作成・変更（後述） |
| シーン | `raycast` / `bake_navmesh` / `bake_lighting` / `take_screenshot` | レイキャスト、NavMesh やライトのベイク、画面の撮影 |
| Prefab | `create_prefab` / `get_prefab_hierarchy` / `get_prefab_component_info` / `set_prefab_component_property` | Prefab の作成・参照・編集 |
| アセット | `get_asset_list` / `find_missing_references` | アセット一覧、Missing Reference の検索 |
| アセット | `create_script` / `read_script` | C# スクリプトの作成・読み取り |
| アセット | `create_sprite` / `create_material` | 単純なスプライトの作成、レンダーパイプラインに合ったマテリアルの作成 |
| アセット | `create_asset` / `move_asset` / `delete_asset` / `import_asset` | アセットの作成・移動・削除・再インポート |
| アセット | `get_asset_properties` / `set_asset_properties` | ScriptableObject や `ProjectSettings/*.asset` を含む、任意のアセットのシリアライズされた値の読み書き |
| マテリアル | `get_material_properties` / `set_material_property` | マテリアルの参照・編集 |
| パーティクル | `edit_particles` | ParticleSystem の寿命・放出・バースト・形・大きさや色の変化などを分かりやすい名前で設定し、指定した時刻の見た目を Play Mode に入らずに画像で返す |
| アニメーション | `get_animator_parameters` / `get_animation_clips` | Animator のパラメータ・クリップ |
| アニメーション | `create_animation_clip` / `create_animator_controller` | キーフレームからクリップを作成（値の変化、スプライトの切り替え）。パラメータ・ステート・遷移を持つコントローラーを作成 |
| PlayMode | `enter_play_mode` / `exit_play_mode` / `get_play_mode_state` / `step_frames` | PlayMode の操作 |
| PlayMode | `set_time_control` | 一時停止と時間の倍率の変更。停止中は `step_frames` で1フレームずつ進められる |
| 実行時 | `get_runtime_value` | 非シリアライズや private を含むフィールド・プロパティの読み取り |
| 実行時 | `wait_for` | オブジェクト・値・UI の文字列・ログが条件を満たすまで待つ。時間切れは `met: false` |
| Editor | `execute_menu_item` | Editor のメニューを実行（既定は無効。`Tools > Allow MCP Menu Execution`） |
| 入力 | `simulate_keyboard` / `simulate_mouse` | キーボード・マウス入力（Input System）。*Play Mode Input Behavior* の設定によっては Game View のフォーカスが必要 |
| 入力 | `simulate_ui_click` / `simulate_ui_drag` / `simulate_ui_text_input` | uGUI と UI Toolkit の操作。UI Toolkit の要素は `get_canvas_info` で一覧でき、`element` で指定 |
| 自動テスト | `get_interactables` | 画面で操作できる要素の一覧（uGUI / UI Toolkit / ワールド上のクリック対象）。押せない要素は理由付き |
| 自動テスト | `run_scenario` | 手順をまとめて実行し、最初の失敗で止めて画面を保存。ファイルに保存して回帰テストにできる |
| 自動テスト | `run_monkey_test` | ランダムに操作して Console のエラーを探し、再現用のシナリオを保存 |
| 入力 | `simulate_gamepad` / `simulate_touch` / `simulate_ui_gesture` | ゲームパッド、タップ・スワイプ・ピンチ、ホバー・ダブルクリック・ホイール |
| 編集 | `undo` / `redo` | 元に戻す・やり直し |
| ビルド | `get_build_settings` / `build_project` | ビルド設定の取得・ビルド |

シーン上のオブジェクトを指す引数には、階層パス（`Canvas/Panel/Button`）か `#<instanceId>` を指定できます。ID は `get_scene_hierarchy` や `create_gameobject` の結果に含まれます。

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

## 設定

Project ウィンドウで `Create` > `MCPServerSetting` を選び、設定アセットを作成します。

- **ポート**: アセットで指定します。使用中の場合（2つ目の Editor など）は、そのセッションだけ空きポートに切り替え、クライアントの登録も更新します。固定の別ポートにするには `Tools` > `Randomize MCP Server Port` を使います。プロジェクトの `.mcp.json` にある `unity-mcp` の URL も更新されるため、実行後はクライアントを再接続してください
- **List All Tools**: `load_tools` で読み込まず、最初から全ツールを一覧に載せます
- **Disabled Tools**: ツール名か分類名（`verify` `test` `compile` `console` `scene` `prefab` `asset` `material` `animation` `playmode` `runtime` `input` `automation` `edit` `menu` `build` `status` `code` `tools` `package` `profiling` `docs`、自作ツールは `custom`）。指定したツールは一覧から除かれ、呼び出しも拒否されます

サーバーの再起動は `Tools` > `Restart MCP Server` です。

## セキュリティ

- すべての要求に `Authorization: Bearer <token>` が必要です。トークンは git 管理外の `UserSettings/UnityMcpAuthToken` に保存されます
- `Origin` ヘッダー付き（ブラウザ）と、ループバック以外の `Host` の要求は拒否します
- `execute_csharp` は任意のコードを Editor の権限で実行します。`Tools` > `Allow MCP C# Execution` は必要なときだけ有効にしてください

## 接続

- 複数のクライアントが同時に接続できます
- Claude Code への自動登録は Editor の終了時に解除し、次回の起動時に登録し直します。手動で追加した設定は消しません
- 手動で操作する場合は `Tools` > `Register MCP Client (Claude Code)` / `Unregister MCP Client (Claude Code)` を使います
- プロトコルは MCP 2026-07-28 と 2025-03-26（Streamable HTTP）の両方に対応し、要求ごとに判別します。ツールに加え、resources（`unity://project` `unity://scene/hierarchy` `unity://console/errors` `unity://compile`）と prompts（`fix_compile_errors` `build_scene` `playtest` `profile`）も提供します

## カスタムツール

Editor アセンブリで、`IMcpTool` を実装したクラスに `[McpTool]` を付けると、サーバーの起動時に登録されます。

```csharp
using System.Threading.Tasks;
using UnityMcp;

[McpTool]
public class MyCustomTool : IMcpTool
{
    public string Name => "my_custom_tool";

    public string Description => "Say hello from the Unity Editor.";

    public string InputSchema => "{\"type\":\"object\",\"properties\":{},\"required\":[]}";

    public Task<object> Execute(string args)
    {
        return Task.FromResult<object>(new { message = "Hello from Unity!" });
    }
}
```

登録の要件、明示的な登録、プロトコルの例、トラブルシューティングは[パッケージのドキュメント](Packages/jp.xeon.unity-mcp-server/Documentation~/index.md)を参照してください。

## 開発者向け

パッケージの EditMode / PlayMode テストを、複数の Unity バージョンで実行できます（Windows / PowerShell 7）。

```powershell
./tools/Test-UnityVersions.ps1                               # 6000.0 / 6000.6 / 6000.7
./tools/Test-UnityVersions.ps1 -Versions 6000.0, 6000.7.0f1  # 系列またはバージョンを指定
./tools/Test-UnityVersions.ps1 -Clean                        # キャッシュを捨てて実行
```

版ごとに一時プロジェクトを作るため、開発用プロジェクトを開いたままでも実行できます。指定した版がすべて成功した場合のみ終了コード 0 になります。系列を増やすには `tools/unity-test/manifest-<系列>.json` を追加します。

## 対応Unityバージョン

- 動作確認済み最新バージョン: 6000.7.0f1
- 最低対応バージョン: 6000.0.0f1

## お問い合わせ

> [!NOTE]
> Issue や Pull Request への対応は、原則として日本語のみです。英語で送っていただいても構いませんが、対応が遅くなります。

## ライセンス

[MIT OR Apache-2.0](Packages/jp.xeon.unity-mcp-server/LICENSE.md)

## 作者

Xeon ([@AraiYuhki](https://github.com/AraiYuhki))
