using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityMcp.Tools.Console;
#if MCP_UITOOLKIT
using UnityEngine.UIElements;
using UnityMcp.Tools.UiToolkit;
#endif

namespace UnityMcp.Tools.Runtime
{
    /// <summary>
    /// wait_for の条件を1回評価する。対象がまだ無いことは、失敗ではなく未達とする。
    /// </summary>
    internal class WaitCondition
    {
        private const double Tolerance = 0.0001;

        private readonly WaitForArgs args;
        private readonly long sinceToken;

        public WaitCondition(WaitForArgs args)
        {
            this.args = args;
            sinceToken = args.SinceToken ?? ConsoleLogCache.CurrentToken;
            RequireSomething();
        }

        /// <summary>最後に観測した値。対象が無い場合はその理由。</summary>
        public JToken Actual { get; private set; }

        public bool Evaluate()
        {
            if (!string.IsNullOrEmpty(args.LogContains))
            {
                return FindLog();
            }

            var found = TryObserve(out var value);
            Actual = value;
            if (args.Gone)
            {
                return !found;
            }

            return found && Satisfies(value);
        }

        private void RequireSomething()
        {
            if (string.IsNullOrEmpty(args.LogContains) && string.IsNullOrEmpty(args.GameObjectPath))
            {
                throw new InvalidOperationException("Specify gameObjectPath or logContains.");
            }
        }

        private bool FindLog()
        {
            var entry = ConsoleLogCache.GetEntriesSince(sinceToken)
                .FirstOrDefault(e => e.Message.Contains(args.LogContains));
            Actual = entry == null ? null : new JValue(entry.Message);
            return entry != null;
        }

        private bool TryObserve(out JToken value)
        {
            try
            {
                value = Observe();
                return true;
            }
            catch (InvalidOperationException exception)
            {
                value = new JValue(exception.Message);
                return false;
            }
        }

        private JToken Observe()
        {
#if MCP_UITOOLKIT
            if (!string.IsNullOrEmpty(args.Element))
            {
                return ObserveElement();
            }
#endif
            var target = RuntimeTarget.Resolve(args.GameObjectPath, args.ComponentType);
            if (!string.IsNullOrEmpty(args.Member))
            {
                return RuntimeValueFormatter.Format(RuntimeMemberReader.Read(target, args.Member));
            }

            var go = target is UnityEngine.Component component ? component.gameObject : (UnityEngine.GameObject)target;
            if (!go.activeInHierarchy)
            {
                throw new InvalidOperationException($"'{args.GameObjectPath}' is inactive.");
            }

            return new JValue(true);
        }

#if MCP_UITOOLKIT
        private JToken ObserveElement()
        {
            var go = (UnityEngine.GameObject)RuntimeTarget.Resolve(args.GameObjectPath, null);
            var element = UiToolkitElements.Require(go, args.Element);
            if (element.resolvedStyle.display == DisplayStyle.None)
            {
                throw new InvalidOperationException($"UI element '{args.Element}' is hidden.");
            }

            return new JValue(UiToolkitElements.TextOf(element) ?? string.Empty);
        }
#endif

        private bool Satisfies(JToken value)
        {
            if (args.EqualsValue != null && !Matches(args.EqualsValue, value))
            {
                return false;
            }

            if (args.Contains != null && !value.ToString().Contains(args.Contains))
            {
                return false;
            }

            return IsInRange(value);
        }

        private bool IsInRange(JToken value)
        {
            if (args.GreaterThan == null && args.LessThan == null)
            {
                return true;
            }

            if (!IsNumber(value))
            {
                return false;
            }

            var number = value.Value<double>();
            return !(number <= args.GreaterThan) && !(number >= args.LessThan);
        }

        private static bool Matches(JToken expected, JToken actual)
        {
            if (IsNumber(expected) && IsNumber(actual))
            {
                return Math.Abs(expected.Value<double>() - actual.Value<double>()) <= Tolerance;
            }

            if (expected is JObject expectedObject && actual is JObject actualObject)
            {
                return expectedObject.Properties().All(p => Matches(p.Value, actualObject[p.Name] ?? JValue.CreateNull()));
            }

            // 数値や真偽値を文字列で渡すクライアントもあるため、表示上の文字列でも比較する
            return JToken.DeepEquals(expected, actual)
                   || string.Equals(expected.ToString(), actual.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNumber(JToken token)
        {
            return token.Type == JTokenType.Integer || token.Type == JTokenType.Float;
        }
    }
}
