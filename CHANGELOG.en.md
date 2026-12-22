# Changelog

English | [日本語](CHANGELOG.md)

This is a translation of the [Japanese changelog](CHANGELOG.md), which is the primary version.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [3.2.2] - 2026-12-22

### Fixed
- `simulate_keyboard` could still fail to reach the game after 3.2.1 when Play Mode started with the Editor in the background. `InputDevice.enabled` returns true during Editor updates for devices disabled in the background, so the internal flag is now checked. Devices disabled by the user with `DisableDevice` are left disabled

## [3.2.1] - 2026-12-22

### Fixed
- `simulate_keyboard` input did not reach the game when Play Mode started with the Editor in the background (devices disabled in the background are enabled again)
- Input sent while paused was not processed by `step_frames` and only arrived after resuming (while paused, one frame now runs unpaused and the Editor pauses again)
- The stdio bridge answered `tools/list` during a domain reload with another client's or an older list, so tools added with `load_tools` stayed missing (it now answers with the list it received and sends `notifications/tools/list_changed` after reconnecting)

## [3.2.0] - 2026-12-21

### Added
- `edit_particles`: set up a ParticleSystem by plain names and get an image of it at given times without entering Play Mode
- `build_objects`, `set_component_property`, `set_prefab_component_property` and `set_asset_properties` accept curves (`[{time,value}]`), gradients (`[{time,color}]`), arrays and structs

### Changed
- Reading a curve or gradient returns its keys instead of the type name

## [3.1.0] - 2026-12-21

### Changed
- **Behavior change**: `tools/list` first returns only the 19 most-used tools (tool definitions shrink from about 44,000 to 14,000 characters). `load_tools` loads the rest by group and announces them with `notifications/tools/list_changed`. Clients that do not refresh the list can use `call_tool`. To return every tool as before, turn on **List All Tools** in the settings asset
- `capabilities.tools.listChanged` in the `initialize` response is now `true`
- `read_script` returns a hash of the content (`hash`)

### Added
- `edit_script` (replaces text; by default it compiles first and does not save if there are errors) and `validate_script` (compiles the whole assembly without a domain reload)
- `lookup_api`: returns the types and members that exist in this Editor, with signatures and `[Obsolete]` messages. `docs: true` also fetches the Scripting API page for this version
- `manage_packages`: list, search, add and remove packages
- `get_asset_properties` / `set_asset_properties`: read and write values of any asset and of `ProjectSettings/*.asset`
- `create_animation_clip` / `create_animator_controller`
- `bake_lighting`: bake lightmaps and probes
- `profile_frames`: record Play Mode frames and return frame time, draw calls, GC allocation and the slowest markers
- ParticleSystem, AudioSource, ReflectionProbe and LightProbeGroup as `kind` in `build_objects`
- MCP resources (four, including `unity://project`) and prompts (`fix_compile_errors`, `build_scene`, `playtest`, `profile`)
- A bridge for clients that connect over stdio, built with the .NET runtime bundled with Unity: `Tools/Setup MCP Client/Claude Desktop` and `Tools/Copy MCP Client Config (stdio)`. A client started before the Editor connects automatically once the project is opened

### Fixed
- Right after `Tools/Restart MCP Server`, the configured port could be unavailable and the server started on another port
- The root `LICENSE` now matches the package: MIT OR Apache-2.0

## [3.0.0] - 2026-12-20

### Fixed
- `includeUi` in `take_screenshot` could hide Screen Space - Overlay UI behind nearby 3D objects
- `simulate_keyboard` / `simulate_mouse` sometimes did not reach the game while the Editor was in the background (an Input System setting is changed during Play Mode only and restored on exit)
- `simulate_ui_*` used wrong coordinates on Screen Space - Camera and World Space canvases

### Changed
- Shortened tool and argument descriptions, reducing tool definitions by about 40% (about 52,000 to 32,000 characters)

### Added
- Building scenes and prefabs: `build_objects` (create, change and delete several objects in a scene or prefab asset in one call; supports uGUI, prefab instances and ProBuilder shapes, and changes nothing on failure), `create_sprite` (sprites of simple shapes) and `create_material`
- MCP `instructions` that tell clients to place objects in the Editor instead of writing scripts that build them at runtime
- Object references on components accept hierarchy paths and asset paths
- Automated testing: `get_interactables` (list elements that can be operated), `run_scenario` (run, save and replay steps) and `run_monkey_test` (look for errors with random input and save a scenario that reproduces them)
- Input: `simulate_gamepad`, `simulate_touch` (tap, swipe, pinch) and `simulate_ui_gesture` (hover, double click, wheel)
- `open_scene` also works during Play Mode
- Siblings with the same name can be addressed as `Item[1]`, and objects in other scenes and in DontDestroyOnLoad can be addressed by path
- `wait_for`: wait until an object, a runtime value, UI Toolkit text or a log meets a condition
- `get_runtime_value`: read fields and properties, including private and non-serialized ones
- `set_time_control`: pause Play Mode and change the time scale. `step_frames` still advances frames while paused
- `execute_menu_item`: run an Editor menu item (off by default)
- `simulate_ui_click` returns a `warning` when a real user could not reach the element, for example because it is disabled or covered
- `includeUi` in `take_screenshot` also captures UI Toolkit in Play Mode
- UI Toolkit support: `get_canvas_info` lists the elements of each `UIDocument`, and `simulate_ui_click` / `simulate_ui_drag` / `simulate_ui_text_input` accept `element`
- `Tools/Setup MCP Client` writes config files for Cursor, Codex, Gemini CLI, Antigravity CLI and Devin, and updates them on startup when the port changes
- If the port is in use, the server starts on a free one, so several Editors can run at the same time (the Claude Code registration is updated too)

## [2.14.0] - 2026-12-20

### Changed
- **Behavior change**: `get_console_logs` no longer returns stack traces by default. Pass `includeStackTrace: true` when you need them

## [2.13.1] - 2026-12-20

### Fixed
- `get_component_info` / `get_prefab_component_info` returned string values as `Array[n]`
- An interrupted test run stayed "running", so no tests could be run until the Editor was restarted
- A domain reload cleared the recorded console logs, so errors logged before it were missing from results such as `verify_changes`

## [2.13.0] - 2026-12-19

### Added
- `verify_changes` / `get_verification_result`: compile, run tests and check console errors together, and return a verdict
- `execute_csharp`: run C# in the Editor. Available only when allowed with `Tools/Allow MCP C# Execution`
- GameObjects can be addressed as `#<instanceId>`; `get_scene_hierarchy` returns `instanceId`
- Tool annotations (`readOnlyHint` / `destructiveHint`)
- Tools can be disabled by name or group in `MCPServerSetting`
- Support for MCP 2026-07-28 (the earlier 2025-03-26 protocol still works)

### Fixed
- LayerMask values were read as layer numbers instead of masks, giving empty values and console errors
- The version returned by `initialize` was fixed at `1.0.0`
- `set_component_property` / `set_prefab_component_property` set a layer number instead of a bit mask on LayerMask
- Tools that read and write assets accepted paths outside the project through `Assets/../`
- Removed outdated request/response descriptions from the documentation and updated the tool list

### Changed
- Verified on Unity 6000.7.0f1
- Lowered the minimum version from Unity 6000.6 to 6000.0 (verified on 6000.0.85f2)
- Replaced APIs that are deprecated in Unity 6000.7 (`AppDomain.GetAssemblies`, `Assembly.Location`, `Assembly.Load`, `PlayerSettings.GetScriptingBackend(BuildTargetGroup)`)
- **Behavior change**: IDs returned by `create_gameobject` / `duplicate_gameobject` are now strings of the form `#<number>`
- **Behavior change**: LayerMask values are returned as an array of layer names (or `Nothing` / `Everything`)
- **Behavior change**: `create_script` and `create_asset` do not overwrite existing files unless you pass `overwrite: true`

## [2.12.0] - 2026-12-16

### Added
- Authentication: an `Authorization: Bearer` token is required, and requests with an `Origin` header (browsers) or a non-loopback `Host` (DNS rebinding) are rejected
  - The token is stored per project in `UserSettings/UnityMcpAuthToken` (outside git, unchanged across restarts)
- Automatic registration with Claude Code (`claude mcp add --scope local`), repeated on startup when the port or token changes
  - `Tools/Register MCP Client (Claude Code)`: register again manually
  - `Tools/Copy MCP Client Config`: copy a JSON config with the token for other clients
  - `Tools/Unregister MCP Client (Claude Code)`: remove the automatic registration manually
- The automatic registration is removed with `claude mcp remove` when the Editor quits (`EditorApplication.quitting`)
  - Only if a record of the automatic registration exists (an entry with the same name that you added by hand is kept). It waits up to 5 seconds
  - The record is deleted too, so the server is registered again on the next start
  - It is not removed after a forced quit or a crash (the port and token do not change, so the remaining entry still works)
- Several MCP clients can connect at the same time (sessions are managed by ID)
  - Each `initialize` gets its own session, so a `DELETE` or reconnect by one client does not affect the others
  - Sessions survive domain reloads. The limit is 32; beyond it, the least recently used session is dropped

### Changed
- **Breaking change**: clients without the token are rejected with 401. An existing `.mcp.json` without `headers` needs the automatic registration above (the local scope takes precedence) or manual setup
- Registers again automatically after `Randomize MCP Server Port`

## [2.11.0] - 2026-11-29

### Changed
- Verified on Unity 6000.6.11f1

## [2.10.0] - 2026-11-22

### Changed
- Verified on Unity 6000.6.10f1

## [2.9.0] - 2026-11-15

### Changed
- Verified on Unity 6000.6.9f1

## [2.8.0] - 2026-11-14

### Added
- `Tools/Randomize MCP Server Port` menu
  - Picks a random port not used by other processes (such as another Unity Editor), saves it to `McpServerSetting` and restarts the server
  - If `.mcp.json` in the project root has a `unity-mcp` entry, its port is updated too (the client must reconnect)

## [2.7.0] - 2026-11-09

### Changed
- Verified on Unity 6000.6.8f1

## [2.6.0] - 2026-10-25

### Changed
- Verified on Unity 6000.6.7f1

## [2.5.1] - 2026-10-20

### Fixed
- `compileState` stayed `pending` after opening the project or a domain reload even though compilation had finished
  - `OnPostprocessAllAssets` right after a domain reload (`didDomainReload == true`) no longer sets it to pending
  - A pending state left over from before a reload is resolved to completed when it is restored

## [2.5.0] - 2026-10-18

### Changed
- Verified on Unity 6000.6.6f1

## [2.4.0] - 2026-10-12

### Changed
- Verified on Unity 6000.6.5f1

## [2.3.0] - 2026-10-07

### Changed
- Verified on Unity 6000.6.4f1

For 2.2.0 and earlier, see the [package changelog](Packages/jp.xeon.unity-mcp-server/CHANGELOG.md) (Japanese).
