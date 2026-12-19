# Unity MCP Server

[English](README.md) | 日本語

Unity Editor の中で動く [MCP](https://modelcontextprotocol.io/)（Model Context Protocol）サーバーです。AI エージェントがプロジェクトの編集、検証、プレイテストを行えます。Unity パッケージ1つで完結し、Editor 自身が HTTP で MCP を提供するため、別のサーバープロセスを用意する必要はありません。

## 特長

- **追加の導入が不要** — Node.js、Python、専用 CLI は要りません。Unity パッケージだけでサーバーになります
- **検証が1回の呼び出しで済む** — `verify_changes` が更新、コンパイル、テスト、Console エラーの収集をまとめて実行し、判定を返します。成功は `passed` だけです
- **古い結果や見落としを防ぐ** — コンパイル結果には状態が付き、ログはドメインリロードをまたいで残り、打ち切られたテストはエラーとして返します
- **モーダルダイアログを出さない** — 「シーンを保存しますか」が出る操作は、Editor を止めずに理由を返して拒否します
- **ゲームを操作できる** — PlayMode の開始、コマ送り、クリック、ドラッグ、文字入力、スクリーンショット
- **既定で安全寄り** — Bearer トークン必須、ブラウザと非ループバックからの要求は拒否、`overwrite: true` なしでは既存ファイルを上書きしない、C# 実行は許可するまで無効
- **応答が短い** — `sinceToken` でログの差分だけを読め、スタックトレースは指定時のみ返します
- **拡張できる** — 属性1つで自作ツールを追加できます

## 動作環境

- Unity 6000.0 以上（動作確認: 6000.0.85f2 / 6000.6 / 6000.7）
- `com.unity.nuget.newtonsoft-json` 3.2.1 以上（自動で導入されます）
- 任意: `com.unity.inputsystem`（`simulate_keyboard` / `simulate_mouse`）、`com.unity.ugui`（`simulate_ui_*`）

## クイックスタート

**1. インストール。** Unity で `Window` > `Package Manager` > `+` > `Add package from git URL...` を選び、次を入力します。

```
https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server
```

サーバーは Editor の起動と同時に始まり、`http://localhost:7000/mcp/` で待ち受けます。

**2. 接続。**

- **Claude Code**: `claude` CLI が PATH にあれば、Editor が起動時に local スコープへ自動登録します。Claude Code で `/mcp` から接続してください
- **その他のクライアント**: `Tools` > `Copy MCP Client Config` の JSON をクライアントに設定します。トークンを含むため、コミットしないでください

**3. 使ってみる。** エージェントに *「コンパイルエラーを直して、verify_changes で確認して」* のように依頼します。

## 組み込みツール

全57ツールです。

| 分類 | ツール名 | 説明 |
|------|---------|------|
| 検証 | `verify_changes` / `get_verification_result` | コンパイル→テスト→Consoleエラー確認をまとめて実行。ドメインリロードで応答が切れた場合は `get_verification_result` で結果を読む |
| コード | `execute_csharp` | Editor で C# を実行（既定は無効） |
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
| シーン | `raycast` / `bake_navmesh` / `take_screenshot` | レイキャスト、NavMesh のベイク、画面の撮影 |
| Prefab | `create_prefab` / `get_prefab_hierarchy` / `get_prefab_component_info` / `set_prefab_component_property` | Prefab の作成・参照・編集 |
| アセット | `get_asset_list` / `find_missing_references` | アセット一覧、Missing Reference の検索 |
| アセット | `create_script` / `read_script` | C# スクリプトの作成・読み取り |
| アセット | `create_asset` / `move_asset` / `delete_asset` / `import_asset` | アセットの作成・移動・削除・再インポート |
| マテリアル | `get_material_properties` / `set_material_property` | マテリアルの参照・編集 |
| アニメーション | `get_animator_parameters` / `get_animation_clips` | Animator のパラメータ・クリップ |
| PlayMode | `enter_play_mode` / `exit_play_mode` / `get_play_mode_state` / `step_frames` | PlayMode の操作 |
| 入力 | `simulate_keyboard` / `simulate_mouse` | キーボード・マウス入力（Input System）。*Play Mode Input Behavior* の設定によっては Game View のフォーカスが必要 |
| 入力 | `simulate_ui_click` / `simulate_ui_drag` / `simulate_ui_text_input` | uGUI の操作 |
| 編集 | `undo` / `redo` | 元に戻す・やり直し |
| ビルド | `get_build_settings` / `build_project` | ビルド設定の取得・ビルド |

シーン上のオブジェクトを指す引数には、階層パス（`Canvas/Panel/Button`）か `#<instanceId>` を指定できます。ID は `get_scene_hierarchy` や `create_gameobject` の結果に含まれます。

## 設定

Project ウィンドウで `Create` > `MCPServerSetting` を選び、設定アセットを作成します。

- **ポート**: アセットで指定します。複数の Editor で競合する場合は `Tools` > `Randomize MCP Server Port` を使います。プロジェクトの `.mcp.json` にある `unity-mcp` の URL も更新されるため、実行後はクライアントを再接続してください
- **Disabled Tools**: ツール名か分類名（`verify` `test` `compile` `console` `scene` `prefab` `asset` `material` `animation` `playmode` `input` `edit` `build` `status` `code`、自作ツールは `custom`）。指定したツールは一覧から除かれ、呼び出しも拒否されます

サーバーの再起動は `Tools` > `Restart MCP Server` です。

## セキュリティ

- すべての要求に `Authorization: Bearer <token>` が必要です。トークンは git 管理外の `UserSettings/UnityMcpAuthToken` に保存されます
- `Origin` ヘッダー付き（ブラウザ）と、ループバック以外の `Host` の要求は拒否します
- `execute_csharp` は任意のコードを Editor の権限で実行します。`Tools` > `Allow MCP C# Execution` は必要なときだけ有効にしてください

## 接続

- 複数のクライアントが同時に接続できます
- Claude Code への自動登録は Editor の終了時に解除し、次回の起動時に登録し直します。手動で追加した設定は消しません
- 手動で操作する場合は `Tools` > `Register MCP Client (Claude Code)` / `Unregister MCP Client (Claude Code)` を使います
- プロトコルは MCP 2026-07-28 と 2025-03-26（Streamable HTTP）の両方に対応し、要求ごとに判別します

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

パッケージの EditMode テストを、複数の Unity バージョンで実行できます（Windows / PowerShell 7）。

```powershell
./tools/Test-UnityVersions.ps1                               # 6000.0 / 6000.6 / 6000.7
./tools/Test-UnityVersions.ps1 -Versions 6000.0, 6000.7.0f1  # 系列またはバージョンを指定
./tools/Test-UnityVersions.ps1 -Clean                        # キャッシュを捨てて実行
```

版ごとに一時プロジェクトを作るため、開発用プロジェクトを開いたままでも実行できます。指定した版がすべて成功した場合のみ終了コード 0 になります。系列を増やすには `tools/unity-test/manifest-<系列>.json` を追加します。

## 対応Unityバージョン

- 動作確認済み最新バージョン: 6000.7.0f1
- 最低対応バージョン: 6000.0.0f1

## ライセンス

[MIT OR Apache-2.0](Packages/jp.xeon.unity-mcp-server/LICENSE.md)

## 作者

Xeon ([@AraiYuhki](https://github.com/AraiYuhki))
