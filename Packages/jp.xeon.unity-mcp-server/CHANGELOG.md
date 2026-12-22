# Changelog

日本語 | [English](https://github.com/AraiYuhki/UnityMcpServer/blob/master/CHANGELOG.en.md)

このプロジェクトに対するすべての重要な変更はこのファイルに記録されます。

フォーマットは [Keep a Changelog](https://keepachangelog.com/ja/1.1.0/) に基づいています。

## [Unreleased]

## [3.2.2] - 2026-12-22

### Fixed
- 3.2.1 の修正後も、Editor が背面のまま Play Mode に入ると `simulate_keyboard` が届かないことがあったのを修正。`InputDevice.enabled` は Editor の更新中、背面で無効にされたデバイスにも true を返すため、内部のフラグで判定する。利用者が `DisableDevice` で止めたデバイスは有効に戻さない

## [3.2.1] - 2026-12-22

### Fixed
- Editor が背面のまま Play Mode に入ると、`simulate_keyboard` の入力がゲームに届かなかったのを修正（背面で無効にされたデバイスを有効に戻す）
- 一時停止中に送った入力が、`step_frames` で進めても処理されず、再開するまで届かなかったのを修正（一時停止中は1フレームだけ再開して止め直す）
- stdio の中継で、Editor のリロード中に返すツール一覧に、ほかのクライアントの一覧や読み込み前の一覧が使われ、`load_tools` で追加したツールが消えたままになるのを修正（自分が受け取った一覧を返し、つなぎ直したら `notifications/tools/list_changed` を送る）

## [3.2.0] - 2026-12-21

### Added
- `edit_particles`: ParticleSystem を分かりやすい名前で設定し、指定した時刻の見た目を Play Mode に入らずに画像で返す
- `build_objects` / `set_component_property` / `set_prefab_component_property` / `set_asset_properties` が、カーブ（`[{time,value}]`）・グラデーション（`[{time,color}]`）・配列・構造体の値に対応

### Changed
- 値の読み取りで、カーブとグラデーションを型名ではなくキーの一覧で返す

## [3.1.0] - 2026-12-21

### Changed
- **挙動の変更**: `tools/list` は最初によく使う19ツールだけを返す（ツール定義が約44,000→約14,000文字）。残りは `load_tools` で分類ごとに読み込み、`notifications/tools/list_changed` で通知する。一覧を更新しないクライアントは `call_tool` で呼べる。従来どおり全部を返すには設定アセットの **List All Tools** をオンにする
- `initialize` の `capabilities.tools.listChanged` を `true` にした
- `read_script` が内容のハッシュ（`hash`）を返す

### Added
- `edit_script`（文字列の置き換え。既定では先にコンパイルし、エラーがあれば保存しない）と `validate_script`（ドメインリロードなしでアセンブリごとコンパイル）
- `lookup_api`: この Editor に実在する型とメンバーを、シグネチャと `[Obsolete]` の説明付きで返す。`docs: true` でこのバージョンのスクリプトリファレンスも取得する
- `manage_packages`: パッケージの一覧・検索・追加・削除
- `get_asset_properties` / `set_asset_properties`: 任意のアセットと `ProjectSettings/*.asset` の値の読み書き
- `create_animation_clip` / `create_animator_controller`
- `bake_lighting`: ライトマップ・プローブのベイク
- `profile_frames`: Play Mode のフレームを記録して、フレーム時間・描画数・GC 割り当て・重い処理を返す
- `build_objects` の `kind` に ParticleSystem、AudioSource、ReflectionProbe、LightProbeGroup を追加
- MCP の resources（`unity://project` など4つ）と prompts（`fix_compile_errors` `build_scene` `playtest` `profile`）
- stdio で接続するクライアント用の中継プログラム（Unity 同梱の .NET でビルド）。`Tools/Setup MCP Client/Claude Desktop` と `Tools/Copy MCP Client Config (stdio)`。Editor を開く前にクライアントを起動しても、開いた時点で自動でつながる

### Fixed
- `Tools/Restart MCP Server` の直後に設定のポートを使えず、別のポートで起動することがあった

## [3.0.0] - 2026-12-20

### Fixed
- `take_screenshot` の `includeUi` で、Screen Space - Overlay の UI が手前の3Dオブジェクトに隠れることがあるのを修正
- Editor が背面にあると `simulate_keyboard` / `simulate_mouse` がゲームに届かないことがあるのを修正（Play Mode の間だけ Input System の設定を変更し、抜けるときに戻す）
- `simulate_ui_*` が、Screen Space - Camera と World Space の Canvas で誤った座標を使っていたのを修正

### Changed
- ツールと引数の説明文を短くし、ツール定義を約4割削減（約52,000→32,000文字）

### Added
- シーンとプレハブの組み立て: `build_objects`（シーンやプレハブアセットの中に複数のオブジェクトを1回で作成・変更・削除。uGUI、プレハブのインスタンス、ProBuilder の形状に対応し、失敗時は何も変更しない）、`create_sprite`（単純な図形のスプライト）、`create_material`
- MCP の `instructions` で、実行時に組み立てるスクリプトではなく Editor 上で配置するようクライアントに伝える
- コンポーネントのオブジェクト参照に、階層パスとアセットのパスを指定できる
- 自動テスト: `get_interactables`（操作できる要素の一覧）、`run_scenario`（手順の実行・保存・再実行）、`run_monkey_test`（ランダム操作でエラーを探し、再現シナリオを保存）
- 入力: `simulate_gamepad`、`simulate_touch`（タップ・スワイプ・ピンチ）、`simulate_ui_gesture`（ホバー・ダブルクリック・ホイール）
- `open_scene` が Play Mode 中にも使える
- 同名の兄弟オブジェクトを `Item[1]` の形で指定でき、別のシーンと DontDestroyOnLoad のオブジェクトもパスで指定できる
- `wait_for`: オブジェクト・実行時の値・UI Toolkit の文字列・ログが条件を満たすまで待つ
- `get_runtime_value`: private や非シリアライズを含むフィールド・プロパティを読む
- `set_time_control`: Play Mode の一時停止と時間の倍率の変更。一時停止中も `step_frames` でコマ送りできる
- `execute_menu_item`: Editor のメニューを実行（既定は無効）
- `simulate_ui_click` は、無効化・遮蔽などで実際のユーザー操作が届かない場合に `warning` を返す
- `take_screenshot` の `includeUi` が、Play Mode では UI Toolkit も写す
- UI Toolkit の操作に対応。`get_canvas_info` が `UIDocument` の要素一覧を返し、`simulate_ui_click` / `simulate_ui_drag` / `simulate_ui_text_input` は `element` で要素を指定できる
- `Tools/Setup MCP Client` から Cursor、Codex、Gemini CLI、Antigravity CLI、Devin の設定ファイルを作成できるようにした。ポートが変われば起動時に更新する
- ポートが使用中の場合は空いているポートに切り替えて起動し、複数の Editor を同時に使えるようにした（Claude Code の登録も自動で更新）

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

## [2.2.0] - 2026-09-30

### Added

- `create_prefab` に `connect`（既定false）を追加
  - `true` を指定すると、Project ウィンドウへのドラッグ&ドロップと同じ挙動になる
    （`PrefabUtility.SaveAsPrefabAssetAndConnect`）。シーン側のGameObjectが新規Prefabへ
    接続済みのインスタンス（青リンク）になり、シーンを変更済みとしてマークする
  - 既定値は従来どおり `PrefabUtility.SaveAsPrefabAsset`（非接続のコピーを保存するだけ、
    シーン側は変更しない）のまま

## [2.1.1] - 2026-09-30

### Fixed

- v2.1.0で追加した `SimulateUiTextInput.cs` に `.meta` が同梱されておらず、
  gitパッケージとして解決した利用側プロジェクトでコンパイルエラー
  （`McpToolRouter.cs` から `SimulateUiTextInput` 型が見つからない）になっていたのを修正

## [2.1.0] - 2026-09-30

### Added

- `simulate_ui_text_input` ツールを追加
  - uGUIの `InputField` / `TMP_InputField`（TextMeshPro導入時、リフレクション経由）へ
    テキストを直接設定する。`text` プロパティを書き換えて `onValueChanged` を発火させ、
    `submit: true` で `onEndEdit`/`onSubmit` も呼べる
  - `simulate_keyboard` は Input System の低レベルAPI経由のため、エディタウィンドウが
    OSフォーカスを持たない自動化環境（本サーバーの典型的な利用形態）ではプレイヤーループが
    進まずキー入力が反映されないことがある（`docs/MCP_INPUT_EMULATION_REPORT.md` 参照）。
    このツールはウィンドウフォーカスやInput Systemのルーティングに依存せず、
    日本語などIME入力が必要な文字列でも確実に入力欄へ反映できる

## [2.0.0] - 2026-09-23

### Changed

- **破壊的変更**: 対応Unityバージョンを 6000.6 以上に引き上げ（6000.0〜6000.5 はサポート対象外）
  - `com.unity.2d.animation` 16.0.0 など、manifest.json 内の2D系パッケージ群が Unity 6000.6 を要求するため
  - 動作確認済みバージョン: 6000.6.0f1
- `TakeScreenshot` 内の `FindObjectsByType<Canvas>(FindObjectsSortMode.None)`（Unity 6000.6 で非推奨）を `FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)` に変更

## [1.7.0] - 2026-08-21

### Added

- `run_editmode_tests` / `run_playmode_tests` にテストの絞り込みオプションを追加
  - `testNames` / `groupNames`（正規表現） / `categoryNames` / `assemblyNames` で対象を明示指定できる
  - `onlyFailures: true` で、そのテストモードの直近の完了実行で失敗・スキップされたテストのみ再実行できる
    - `TestResultSummary` に `skippedTests`（スキップされたテストの完全修飾名一覧）を追加し、再実行対象の特定に使用
  - `changedFilesOnly: true`（+ 任意の `gitRef`、既定 `HEAD`）で、git差分のある `.cs` ファイルが属するアセンブリと、
    それに依存するアセンブリ（テストアセンブリ等）のみを実行できる
    - asmdefの参照（名前参照・GUID参照の両方）を解決して依存グラフを構築する `GitChangedAssemblyResolver` を追加
  - 絞り込み条件に該当するテストが無い場合はフルスイートへフォールバックせず、
    `status: "not_started"` とその理由を返す

## [1.6.0] - 2026-08-08

### Added

- `[McpTool]` 属性によるカスタムツールの自動登録に対応
  - `TypeCache` でプロジェクト全体を走査するため、パッケージ外のアセンブリで定義したツールも登録される
  - `[InitializeOnLoad]` での手動登録が `McpToolRouter.Initialize()` のクリア処理と競合し、
    ドメインリロードのタイミングによってツールが失われる問題を回避できる
  - 要件を満たさない型・名前が重複した型は警告を出してスキップする

### Fixed

- README / `Documentation~/index.md` / `ImplementationGuid.md` のカスタムツール登録サンプルが、
  存在しない `TryRegisterTool(string, Func<string, Task<object>>)` を使用していたのを修正

## [1.5.0] - 2026-08-08

### Added

- `compile_and_wait` ツールを追加
  - `AssetDatabase.Refresh()` 後、コンパイル完了まで待機して**確定した**エラー・警告のみを返す
  - `import_asset` + `get_compile_errors` の「コンパイル前の前回結果を緑と誤認する」問題を根絶する
  - タイムアウト（既定120秒）付き。ドメインリロードで応答が失われた場合も冪等に再送できる
- `save_scene` / `save_scene_as` ツールを追加
  - `EditorSceneManager.SaveScene` / `SaveOpenScenes` による明示保存。プロンプトを伴うAPIは使わない
- `step_frames` ツールを追加
  - `EditorApplication.QueuePlayerLoopUpdate()` を駆動し、エディタ非フォーカスでもフレームを確実に進める
  - スクリーンショットや状態観測の直前に呼ぶことで静止画問題を回避できる
- `simulate_ui_drag` ツールを追加（press → move → release のドラッグを1呼び出しで再現）
- `simulate_ui_click` に `action`（click / hold / press / release）と `holdMs` を追加
- `simulate_keyboard` に `hold` アクションと `durationMs` を追加（押しっぱなし入力）
- `get_console_logs` に `sinceToken` / `onlyErrors` / `onlyExceptions` を追加し、
  戻り値に `nextToken` / `truncated` を追加（前回以降の新規エラーだけを取得できる）

### Changed

- 動作確認済みのUnityバージョンを 6000.5.5f1 に更新（対応バージョンは引き続き 6000.0 以上）
- `get_compile_errors` の戻り値に `state`（idle/pending/compiling/completed）、`isStale`、
  `finishedAt`、`durationMs`、`compilationFailed` を追加
  - `CompilationCache` に状態機械を実装し、状態と結果を `SessionState` へ退避してドメインリロードを跨いで保持する
  - スクリプト・asmdefの変更を `AssetPostprocessor` で検知して `pending` へ落とす
- `enter_play_mode` / `open_scene` / `run_editmode_tests` / `run_playmode_tests` に
  未保存シーンのガードを追加（`autoSave` / `discard` で挙動を選択、既定は拒否）
  - モーダルダイアログでエディタが応答不能になる事象を防ぐ
- `run_editmode_tests` / `run_playmode_tests` / `enter_play_mode` にコンパイルゲートを追加
  - コンパイルが未確定またはエラー保持中なら実行を拒否する（`force` で回避可能）
- `enter_play_mode` / `exit_play_mode` / `open_scene` / `compile_and_wait` / `step_frames` の戻り値に
  新規コンソールエラーの要約 `newConsoleErrors` を同梱（`failOnNewError` で失敗扱いにもできる）
- `check_status` が readiness を返すよう変更
  （`isReady` / `isCompiling` / `isUpdating` / `compileState` / `isPlaying` / `busyReason`）
- ビジー時・セッション不正時・メソッド不許可時のHTTP応答を必ず JSON-RPC エラーとして返すよう変更
  - すべての経路で `Content-Type: application/json` を設定し、`Unexpected content type: null` を防ぐ
  - コンパイル中・ドメインリロード中は `-32001 server busy`（再送可能）を返す
  - ドメインリロードで打ち切られる実行待ち・実行中のリクエストにもビジーエラーを返し、無応答をなくす
    （応答権を `TryRemove` で排他的に取得し、二重応答を防ぐ）

## [1.4.0] - 2026-07-09

### Added

- `take_screenshot` に `includeUi` オプションを追加
  - `view: "game"` と併用すると、Screen Space - Overlay の Canvas UIを一時的に `Screen Space - Camera` モードへ
    切り替えてカメラで一緒にレンダリングし、撮影後は元のレンダーモード・カメラ・planeDistanceに復元する
  - 従来の `camera.Render()` だけではScreen Space - Overlayで描画されるUIが映らなかった問題に対応
  - Edit Mode / Play Mode どちらでも利用可能

## [1.3.0] - 2026-07-03

### Fixed

- `simulate_keyboard` / `simulate_mouse` の入力がPlayMode中のゲームに反映されない問題を修正
  - `QueueState` 内で手動 `InputSystem.Update()` を呼んでいたため、エディタ用の入力ステートバッファに
    消費されプレイモード側に届いていなかった。`EditorApplication.QueuePlayerLoopUpdate()` に変更
  - `tap` / `click` を press → 1フレーム待機（タイムアウト付き）→ release の2段階に変更し、
    `IsPressed` ポーリングでも押下を検出できるようにした
  - `editorInputBehaviorInPlayMode` が既定値（ゲームビュー非フォーカス時に入力が届かない設定）の
    ままなら結果メッセージに警告を追加
- `run_editmode_tests` / `run_playmode_tests` が完了を返せず5分でタイムアウトする問題を修正
  - `new TestRunnerApi()` を `ScriptableObject.CreateInstance<TestRunnerApi>()` に修正
  - PlayModeテストのドメインリロードで完了通知が失われる問題を解消するため、非同期開始+ポーリング方式に変更。
    `[InitializeOnLoad]` でコールバックをドメインリロード後も再登録し、結果は `SessionState` 経由で保存する

### Added

- `get_editmode_test_results` / `get_playmode_test_results` ツールを追加
  （`run_editmode_tests` / `run_playmode_tests` が開始した実行の進行状況・結果をポーリングする）

### Changed

- `run_editmode_tests` / `run_playmode_tests` は結果を待たず、開始したことのみを即時返すようになった
  （破壊的変更。結果は上記の新ツールでポーリングする）

## [1.2.1] - 2026-07-02

### Fixed

- `SimulateUiClick` のコンパイルエラーを修正（`Scene` 型が `UnityEditor.SceneManagement.Scene` と曖昧になる問題を `UnityEngine.SceneManagement.Scene` に明示して解消）

## [1.2.0] - 2026-07-01

### Added

- PlayMode 中にゲーム/UI へ入力を注入する MCP ツールを追加
  - `simulate_keyboard`: Input System の低レベル API でキー入力を注入（InputAction 向け）
  - `simulate_mouse`: 座標移動・ボタン・スクロールを注入
  - `simulate_ui_click`: uGUI の ExecuteEvents で UI 要素を直接クリック
  - Input System / uGUI が未導入のプロジェクトでも壊れないよう、asmdef の versionDefines（MCP_INPUT_SYSTEM / MCP_UGUI）で条件コンパイル

## [1.1.1] - 2026-06-28

### Fixed

- Unity 6 の AssetImportWorker でも `[InitializeOnLoad]` が実行されポート競合が起きる問題を修正（`McpServer`・`McpDispatcher`・`CompilationCache`・`ConsoleLogCache` に `Application.isBatchMode` チェックを追加）
- サーバー停止後に `McpDispatcher` のキューにアクションが残留する問題を修正（`StopListener` 呼び出し時にキューをクリア）
- `RunTests` 実行中にドメインリロードが発生した場合、`async void WaitTimeout` が 5 分間孤立する問題を修正（`Task.WhenAny` に変更し、テスト完了時に即座に停止するよう改善）
- `RunTests` 実行中のドメインリロードで `completionSource` がキャンセルされなかった問題を修正（`AssemblyReloadEvents.beforeAssemblyReload` でキャンセルを登録）
- PlayMode テスト実行中に Play Mode 移行のドメインリロードでテストがキャンセルされる回帰を修正
- SSE GET 接続保持中に `StopListener` が同時に実行されると `WaitWhileListening` で `NullReferenceException` が発生しうる競合を修正

## [1.0.0] - 2026-02-04

### Added

- MCPサーバー機能（HTTPリクエストの待ち受け）
- `check_status` ツール（サーバー稼働確認）
- `run_editmode_tests` ツール（EditModeテスト実行）
- `run_playmode_tests` ツール（PlayModeテスト実行）
- カスタムツール登録機能（`McpToolRouter.TryRegisterTool`）
- ポート番号設定機能（`McpServerSetting`）
