using System.Collections.Generic;
using UnityMcp.Models;

namespace UnityMcp
{
    /// <summary>
    /// 組み込みツールの分類と影響範囲の一覧。
    /// 分類は設定でまとめて無効化する単位、影響範囲はツール注釈になる。
    /// </summary>
    public static class ToolCatalog
    {
        /// <summary>ここに無いツール（利用者が追加したもの）の分類名</summary>
        public const string CustomCategory = "custom";

        private enum Effect
        {
            ReadOnly,
            Additive,
            Destructive
        }

        private static readonly Dictionary<string, (string Category, Effect Effect)> Entries = new();

        static ToolCatalog()
        {
            Add("tools", Effect.ReadOnly, "load_tools");
            Add("tools", Effect.Destructive, "call_tool");
            Add("package", Effect.Destructive, "manage_packages");
            Add("profiling", Effect.ReadOnly, "profile_frames");
            Add("docs", Effect.ReadOnly, "lookup_api");
            Add("particles", Effect.Destructive, "edit_particles");
            Add("code", Effect.Destructive, "execute_csharp");
            Add("menu", Effect.Destructive, "execute_menu_item");
            Add("runtime", Effect.ReadOnly, "get_runtime_value", "wait_for", "get_interactables");
            Add("automation", Effect.Destructive, "run_scenario", "run_monkey_test");
            Add("verify", Effect.Additive, "verify_changes");
            Add("verify", Effect.ReadOnly, "get_verification_result");
            Add("status", Effect.ReadOnly, "check_status");
            Add("test", Effect.Additive, "run_editmode_tests", "run_playmode_tests");
            Add("test", Effect.ReadOnly, "get_editmode_test_results", "get_playmode_test_results");
            Add("compile", Effect.Additive, "compile_and_wait");
            Add("compile", Effect.ReadOnly, "get_compile_errors");
            Add("console", Effect.ReadOnly, "get_console_logs");
            Add("scene", Effect.ReadOnly,
                "get_scene_hierarchy", "get_component_info", "get_canvas_info", "raycast", "take_screenshot");
            Add("scene", Effect.Additive, "create_gameobject", "duplicate_gameobject", "add_component");
            Add("scene", Effect.Destructive,
                "delete_gameobject", "move_gameobject", "remove_component", "set_component_property",
                "set_rect_transform", "build_objects", "open_scene", "save_scene", "save_scene_as", "bake_navmesh", "bake_lighting");
            Add("prefab", Effect.ReadOnly, "get_prefab_hierarchy", "get_prefab_component_info");
            Add("prefab", Effect.Destructive, "create_prefab", "set_prefab_component_property");
            Add("asset", Effect.ReadOnly, "get_asset_list", "find_missing_references", "read_script", "validate_script", "get_asset_properties");
            Add("asset", Effect.Destructive, "edit_script", "set_asset_properties");
            Add("asset", Effect.Additive, "import_asset");
            Add("asset", Effect.Destructive, "create_script", "create_asset", "create_material", "create_sprite", "move_asset", "delete_asset");
            Add("material", Effect.ReadOnly, "get_material_properties");
            Add("material", Effect.Destructive, "set_material_property");
            Add("animation", Effect.ReadOnly, "get_animator_parameters", "get_animation_clips");
            Add("animation", Effect.Destructive, "create_animation_clip", "create_animator_controller");
            Add("playmode", Effect.ReadOnly, "get_play_mode_state");
            Add("playmode", Effect.Additive, "enter_play_mode", "exit_play_mode", "step_frames",
                "set_time_control");
            Add("input", Effect.Destructive,
                "simulate_keyboard", "simulate_mouse", "simulate_ui_click", "simulate_ui_drag",
                "simulate_ui_text_input", "simulate_ui_gesture", "simulate_gamepad", "simulate_touch");
            Add("edit", Effect.Destructive, "undo", "redo");
            Add("build", Effect.ReadOnly, "get_build_settings");
            Add("build", Effect.Destructive, "build_project");
        }

        /// <summary>
        /// ツールの分類名を返す
        /// </summary>
        public static string GetCategory(string toolName)
        {
            return Entries.TryGetValue(toolName, out var entry) ? entry.Category : CustomCategory;
        }

        /// <summary>
        /// ツール注釈を返す。影響範囲が分からない利用者追加のツールはnull。
        /// </summary>
        public static ToolAnnotations GetAnnotations(string toolName)
        {
            if (!Entries.TryGetValue(toolName, out var entry))
            {
                return null;
            }

            return new ToolAnnotations(entry.Effect == Effect.ReadOnly, entry.Effect == Effect.Destructive);
        }

        private static void Add(string category, Effect effect, params string[] toolNames)
        {
            foreach (var toolName in toolNames)
            {
                Entries.Add(toolName, (category, effect));
            }
        }
    }
}
