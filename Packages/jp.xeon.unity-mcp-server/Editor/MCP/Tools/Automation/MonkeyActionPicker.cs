using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// 操作できる要素やキーから、次の1手を乱数で選ぶ。手順はシナリオと同じ形なので、そのまま再実行できる。
    /// </summary>
    internal class MonkeyActionPicker
    {
        private const float MinDrag = 100f;

        // 入力欄で不具合の出やすい値
        private static readonly string[] Texts =
        {
            "", " ", "a", "Test 123", "-1", "999999999999", "日本語テキスト", "😀", "<b>x</b>", "'\"\\%{0}", new string('x', 300)
        };

        private readonly System.Random random;
        private readonly IReadOnlyList<string> keys;
        private readonly bool randomTaps;

        public MonkeyActionPicker(int seed, IReadOnlyList<string> keys, bool randomTaps)
        {
            random = new System.Random(seed);
            this.keys = keys ?? Array.Empty<string>();
            this.randomTaps = randomTaps;
        }

        /// <summary>手が無ければnull</summary>
        public ScenarioStep Pick(IReadOnlyList<Interactable> targets)
        {
            var choices = new List<Func<ScenarioStep>>(targets.Select<Interactable, Func<ScenarioStep>>(t => () => Operate(t)));
            if (keys.Count > 0)
            {
                choices.Add(TapKey);
            }

            if (randomTaps)
            {
                choices.Add(TapScreen);
            }

            return choices.Count == 0 ? null : choices[random.Next(choices.Count)]();
        }

        private ScenarioStep Operate(Interactable target)
        {
            var action = target.Actions[random.Next(target.Actions.Count)];
            switch (action)
            {
                case "text":
                    return InputText(target);
                case "drag":
                    return Drag(target);
                case "scroll":
                    return Scroll(target);
                default:
                    return Click(target);
            }
        }

        private ScenarioStep Click(Interactable target)
        {
            // たまに長押しとダブルクリックを混ぜる
            var roll = random.Next(10);
            if (roll == 0)
            {
                return new ScenarioStep("simulate_ui_gesture", Arguments(target, ("action", "double_click")));
            }

            var action = roll == 1 ? "hold" : "click";
            return new ScenarioStep("simulate_ui_click", Arguments(target, ("action", action), ("holdMs", 600)));
        }

        private ScenarioStep InputText(Interactable target)
        {
            var text = Texts[random.Next(Texts.Length)];
            return new ScenarioStep("simulate_ui_text_input",
                Arguments(target, ("text", text), ("submit", random.Next(2) == 0)));
        }

        private ScenarioStep Drag(Interactable target)
        {
            var to = new
            {
                x = target.X + Offset(target.Width),
                y = target.Y + Offset(target.Height)
            };
            return new ScenarioStep("simulate_ui_drag", Arguments(target, ("to", to), ("steps", 3)));
        }

        private ScenarioStep Scroll(Interactable target)
        {
            var delta = new { x = 0, y = random.Next(2) == 0 ? -3 : 3 };
            return new ScenarioStep("simulate_ui_gesture", Arguments(target, ("action", "scroll"), ("delta", delta)));
        }

        private float Offset(float size)
        {
            return (float)(random.NextDouble() * 2 - 1) * Mathf.Max(size, MinDrag);
        }

        private ScenarioStep TapKey()
        {
            return new ScenarioStep("simulate_keyboard", new { keys = new[] { keys[random.Next(keys.Count)] } });
        }

        private ScenarioStep TapScreen()
        {
            var position = new { x = random.Next(Screen.width), y = random.Next(Screen.height) };
            return new ScenarioStep("simulate_mouse", new { action = "click", position });
        }

        private static Dictionary<string, object> Arguments(Interactable target, params (string Key, object Value)[] extras)
        {
            var arguments = new Dictionary<string, object> { ["gameObjectPath"] = target.GameObjectPath };
            if (target.Element != null)
            {
                arguments["element"] = target.Element;
            }

            foreach (var (key, value) in extras)
            {
                arguments[key] = value;
            }

            return arguments;
        }
    }
}
