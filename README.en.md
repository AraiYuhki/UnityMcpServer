# Unity MCP Server

English | [日本語](README.md)

An [MCP](https://modelcontextprotocol.io/) server that runs inside the Unity Editor, so that AI agents can edit, verify and play-test your project. It is a single Unity package: the Editor itself serves MCP over HTTP, with no separate server process to install.

## Highlights

- **Nothing else to install** — no Node.js, Python or extra CLI; the Unity package is the whole server
- **One-call verification** — `verify_changes` refreshes, compiles, runs tests and collects new console errors, then returns one verdict. Only `passed` means success
- **No stale or silent results** — compile results carry their state, logs survive domain reloads, and aborted test runs are reported as errors
- **No modal dialogs** — tools that would trigger a "save scene?" prompt refuse with an explanation instead of blocking the Editor
- **Builds content in the Editor** — scenes and prefabs are assembled directly with `build_objects`, with simple sprites, materials and ProBuilder models, instead of scripts that create objects at runtime
- **Drives the game** — enter Play Mode, step frames, click, drag, type and take screenshots
- **Guarded by default** — Bearer token required, browser and non-loopback requests rejected, existing files not overwritten without `overwrite: true`, C# and menu execution off until you allow them
- **Small context** — only 19 common tools are listed at first (about 14,000 characters); the agent loads the rest by group with `load_tools`. Logs are read incrementally and stack traces only on request
- **Grounded in your Editor** — `lookup_api` shows the types and members that exist in this Unity version and your packages, with `[Obsolete]` messages, and `validate_script` compiles a change before it is saved
- **Extensible** — add your own tools with one attribute

## Requirements

- Unity 6000.0 or later (tested on 6000.0.85f2, 6000.6 and 6000.7)
- `com.unity.nuget.newtonsoft-json` 3.2.1 or later (installed automatically)
- Optional: `com.unity.inputsystem` for `simulate_keyboard` / `simulate_mouse`, `com.unity.ugui` for the `simulate_ui_*` tools and UI in `build_objects`, `com.unity.probuilder` 5.0 or later for ProBuilder shapes

## Quick start

**1. Install.** Use either of the following.

**From OpenUPM (recommended)**: the Package Manager shows you when an update is available.

1. In `Edit` > `Project Settings` > `Package Manager`, add this under `Scoped Registries` and save

   | Field | Value |
   |---|---|
   | Name | `OpenUPM` |
   | URL | `https://package.openupm.com` |
   | Scope(s) | `jp.xeon` |

2. Open `Window` > `Package Manager` > `+` > `Install package by name...` and enter `jp.xeon.unity-mcp-server`

With [openupm-cli](https://github.com/openupm/openupm-cli), just run `openupm add jp.xeon.unity-mcp-server` in the project folder.

**From a git URL**: open `Window` > `Package Manager` > `+` > `Install package from git URL...` and enter:

```
https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server
```

The server starts with the Editor and listens on `http://localhost:7000/mcp/`.

**2. Connect.**

- **Claude Code**: if the `claude` CLI is on your PATH, the Editor registers itself (local scope) on startup. Run `/mcp` in Claude Code to connect
- **Cursor, Codex, Gemini CLI, Antigravity CLI, Devin**: choose `Tools` > `Setup MCP Client`. It writes the project-level config file and keeps it up to date when the port changes. The file contains the token, so it is added to `.git/info/exclude` (a tracked file is left untouched). Open the client in the Unity project folder; Codex reads it only for trusted projects
- **Claude Desktop**: choose `Tools` > `Setup MCP Client` > `Claude Desktop`. Claude Desktop starts local servers over stdio, so a small bridge is built with the .NET runtime bundled with Unity; nothing else is installed. You can start Claude Desktop before Unity; it connects when you open the project
- **Other clients**: choose `Tools` > `Copy MCP Client Config` (HTTP) or `Copy MCP Client Config (stdio)` and paste the JSON into your client. The HTTP config contains the token, so do not commit it

**3. Try it.** Ask your agent something like *"Fix the compile errors and verify with verify_changes."*

## Tools

79 built-in tools. At first only the common ones are listed: `check_status`, `verify_changes`, `get_verification_result`, `get_compile_errors`, `get_console_logs`, `get_scene_hierarchy`, `get_component_info`, `build_objects`, `set_component_property`, `add_component`, `open_scene`, `save_scene`, `enter_play_mode`, `exit_play_mode`, `take_screenshot`, `lookup_api`, `validate_script`, `load_tools` and `call_tool`. `load_tools` adds the others by group (for example `test`, `prefab`, `input`, `automation`) and tells the client the list changed; clients that do not refresh can call them with `call_tool`. To list everything from the start, turn on **List All Tools** in the settings asset.

| Category | Tools | Description |
|----------|-------|-------------|
| Verify | `verify_changes` / `get_verification_result` | Compile, test and check console errors in one go. If a domain reload drops the response, read the result with `get_verification_result` |
| Tools | `load_tools` / `call_tool` | Load more tools by group or name; call any tool by name |
| Code | `execute_csharp` | Run C# in the Editor (off by default) |
| Code | `edit_script` / `validate_script` | Replace exact text in a script (compiled first, not saved if it breaks); compile a script with its assembly without a domain reload |
| Docs | `lookup_api` | Types and members that exist in this Editor, with signatures and `[Obsolete]` messages. `docs: true` also fetches the Scripting API page for this Unity version |
| Package | `manage_packages` | List, search, add and remove packages |
| Profiling | `profile_frames` | Record Play Mode frames: frame time, draw calls, GC allocation, memory and the slowest markers |
| Status | `check_status` | Server and compilation state |
| Test | `run_editmode_tests` / `run_playmode_tests` | Start tests; filter by name, category or assembly, rerun failures, or run only what your git changes affect |
| Test | `get_editmode_test_results` / `get_playmode_test_results` | Read test results |
| Compile | `compile_and_wait` | Wait for compilation and return the settled result |
| Compile | `get_compile_errors` | Errors and warnings with `state` / `isStale` |
| Console | `get_console_logs` | Logs since `sinceToken`; `includeStackTrace` for stack traces |
| Scene | `open_scene` / `save_scene` / `save_scene_as` | Open and save without dialogs |
| Scene | `get_scene_hierarchy` / `get_component_info` / `get_canvas_info` | Inspect hierarchy, components and canvases |
| Scene | `create_gameobject` / `delete_gameobject` / `duplicate_gameobject` / `move_gameobject` | Manage GameObjects |
| Scene | `build_objects` | Build or change many objects in the scene or inside a prefab in one call (see below) |
| Scene | `add_component` / `remove_component` / `set_component_property` / `set_rect_transform` | Manage components and values |
| Scene | `raycast` / `bake_navmesh` / `bake_lighting` / `take_screenshot` | Raycast, bake NavMesh or lighting, capture the view |
| Prefab | `create_prefab` / `get_prefab_hierarchy` / `get_prefab_component_info` / `set_prefab_component_property` | Create, inspect and edit prefabs |
| Asset | `get_asset_list` / `find_missing_references` | List assets, find missing references |
| Asset | `create_script` / `read_script` | Write and read C# scripts |
| Asset | `create_sprite` / `create_material` | Draw simple sprites; create materials for the current render pipeline |
| Asset | `create_asset` / `move_asset` / `delete_asset` / `import_asset` | Manage assets |
| Asset | `get_asset_properties` / `set_asset_properties` | Read and write the serialized values of any asset, including ScriptableObjects and `ProjectSettings/*.asset` |
| Material | `get_material_properties` / `set_material_property` | Inspect and edit materials |
| Particles | `edit_particles` | Set a ParticleSystem's lifetime, emission, bursts, shape, size and color over time by plain names, and get an image of it at given times without entering Play Mode |
| Animation | `get_animator_parameters` / `get_animation_clips` | Animator parameters and clips |
| Animation | `create_animation_clip` / `create_animator_controller` | Clips from keyframes (values or sprite swaps); controllers with parameters, states and transitions |
| PlayMode | `enter_play_mode` / `exit_play_mode` / `get_play_mode_state` / `step_frames` | Control Play Mode |
| PlayMode | `set_time_control` | Pause and change the time scale; advance paused games with `step_frames` |
| Runtime | `get_runtime_value` | Read any field or property, including private and non-serialized ones |
| Runtime | `wait_for` | Wait for an object, value, UI text or log; `met: false` on timeout |
| Editor | `execute_menu_item` | Run an Editor menu item (off by default; `Tools > Allow MCP Menu Execution`) |
| Input | `simulate_keyboard` / `simulate_mouse` | Keyboard and mouse input (Input System). Depending on *Play Mode Input Behavior*, the Game View may need focus |
| Input | `simulate_ui_click` / `simulate_ui_drag` / `simulate_ui_text_input` | Operate uGUI and UI Toolkit. List UI Toolkit elements with `get_canvas_info` and pass `element` |
| Automation | `get_interactables` | What can be operated on screen (uGUI, UI Toolkit, clickable world objects), with the reason if unreachable |
| Automation | `run_scenario` | Run steps in one call, stop at the first failure with a screenshot; save them as regression tests |
| Automation | `run_monkey_test` | Operate at random, watch for console errors and save a replay scenario |
| Input | `simulate_gamepad` / `simulate_touch` / `simulate_ui_gesture` | Gamepad; tap, swipe, pinch; hover, double click, wheel |
| Edit | `undo` / `redo` | Undo and redo |
| Build | `get_build_settings` / `build_project` | Build settings and builds |

Arguments that point at a scene object accept a hierarchy path (`Canvas/Panel/Button`) or `#<instanceId>`, which `get_scene_hierarchy` and `create_gameobject` return.

## Building scenes and prefabs

Agents tend to write scripts that create objects at runtime. This server tells clients to build content in the Editor instead (MCP `instructions`), and gives them the tools to do it:

- `build_objects` creates, changes or deletes many objects in one call, in the open scene or directly inside a prefab asset. Nested children, primitives, lights, cameras, sprites, uGUI controls (TextMeshPro when its resources are imported), prefab instances and ProBuilder shapes are supported, with components and their values. References take a hierarchy path or an asset path, including objects created in the same call. If any object fails, nothing is changed
- `create_sprite` draws simple sprites (rounded rectangle, ellipse, polygon, star; gradient and border). Rectangles get 9-slice borders for UI
- `create_material` creates a material with the render pipeline's lit shader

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

To change an existing prefab, pass the same `target` and address objects with `path` (`""` is the root). In the scene, pass `"save": true` to save it. ProBuilder shapes: Cube, Prism, Stair, CurvedStair, Cylinder, Cone, Pipe, Plane, Door, Arch, Sphere, Torus, and Polygon (a floor plan of `{x, z}` points extruded by `height`).

## Automated testing (scenarios and monkey tests)

Enter Play Mode first.

1. `get_interactables` shows what can be operated on the current screen
2. Pass the steps to `run_scenario`; write checks as `wait_for` steps and keep them with `savePath`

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

Rerun saved scenarios by giving `run_scenario` a file or folder as `path`.

When `run_monkey_test` finds an error it saves the operations under `McpScenarios/monkey/`, ready to replay with `run_scenario`. A game that depends on randomness or real time may not behave the same way again.

- By default, elements whose name contains quit / exit / logout / delete / purchase / buy are never operated (`exclude`). On screens that spend money or call a server, narrow the target with `include`
- Custom UI Toolkit elements that only register callbacks are not listed

## Configuration

Create a settings asset with `Create` > `MCPServerSetting` in the Project window.

- **Port**: set it in the asset. If it is already in use (for example by a second Editor), the server picks a free port for that session and updates the client registration. You can also use `Tools` > `Randomize MCP Server Port` to choose a fixed one. It updates a `unity-mcp` entry in your project's `.mcp.json` too; reconnect your client afterwards
- **List All Tools**: list every tool from the start instead of loading groups with `load_tools`
- **Disabled Tools**: tool names or categories (`verify` `test` `compile` `console` `scene` `prefab` `asset` `material` `animation` `playmode` `runtime` `input` `automation` `edit` `menu` `build` `status` `code` `tools` `package` `profiling` `docs`, `custom` for your own). Disabled tools are hidden and rejected

Use `Tools` > `Restart MCP Server` to restart the server.

## Security

- Every request needs `Authorization: Bearer <token>`. The token is stored in `UserSettings/UnityMcpAuthToken`, outside version control
- Requests with an `Origin` header (browsers) or a non-loopback `Host` are rejected
- `execute_csharp` runs arbitrary code with the Editor's permissions. Enable `Tools` > `Allow MCP C# Execution` only while you need it

## Connections

- Several clients can connect at the same time
- The automatic Claude Code registration is removed when the Editor quits and added again on the next start. Entries you added by hand are left alone
- `Tools` > `Register MCP Client (Claude Code)` / `Unregister MCP Client (Claude Code)` do it manually
- Protocol: MCP 2026-07-28 and 2025-03-26 (Streamable HTTP), detected per request. Tools, resources (`unity://project`, `unity://scene/hierarchy`, `unity://console/errors`, `unity://compile`) and prompts (`fix_compile_errors`, `build_scene`, `playtest`, `profile`)

## Custom tools

Put `[McpTool]` on a class that implements `IMcpTool`, in an Editor assembly. It is registered when the server starts.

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

Requirements, explicit registration, protocol examples and troubleshooting are in the [package documentation](Packages/jp.xeon.unity-mcp-server/Documentation~/index.md) (Japanese).

## Development

Run the package's EditMode and PlayMode tests on several Unity versions (Windows, PowerShell 7):

```powershell
./tools/Test-UnityVersions.ps1                               # 6000.0 / 6000.6 / 6000.7
./tools/Test-UnityVersions.ps1 -Versions 6000.0, 6000.7.0f1  # by release line or exact version
./tools/Test-UnityVersions.ps1 -Clean                        # discard the cache first
```

Each version gets its own temporary project, so you can keep the development project open. The exit code is 0 only when every requested version passes. Add `tools/unity-test/manifest-<line>.json` to cover another release line.

## Support

> [!NOTE]
> Issues and pull requests are, as a rule, handled in Japanese only. You are welcome to write in English, but expect a slower response.

## License

[MIT OR Apache-2.0](Packages/jp.xeon.unity-mcp-server/LICENSE.md)

## Author

Xeon ([@AraiYuhki](https://github.com/AraiYuhki))
