using System;
using System.Collections.Generic;
using UnityEditor.Animations;

namespace UnityMcp.Tools.Animation
{
    /// <summary>
    /// ステート間の遷移と条件を追加する。
    /// </summary>
    internal static class AnimatorTransitions
    {
        private const string AnyState = "Any";

        public static void Add(AnimatorStateMachine machine, IReadOnlyDictionary<string, AnimatorState> states, ControllerTransition spec)
        {
            var destination = CreateAnimatorController.Find(states, spec.To);
            var transition = string.Equals(spec.From, AnyState, StringComparison.OrdinalIgnoreCase)
                ? machine.AddAnyStateTransition(destination)
                : CreateAnimatorController.Find(states, spec.From).AddTransition(destination);

            transition.duration = spec.Duration;
            transition.hasExitTime = spec.ExitTime.HasValue;
            transition.exitTime = spec.ExitTime ?? 0f;
            foreach (var condition in spec.Conditions ?? new List<ControllerCondition>())
            {
                transition.AddCondition(ParseMode(condition.Mode), condition.Threshold, condition.Parameter);
            }
        }

        private static AnimatorConditionMode ParseMode(string mode)
        {
            return Enum.TryParse<AnimatorConditionMode>(mode, true, out var parsed)
                ? parsed
                : throw new InvalidOperationException($"Unknown condition mode '{mode}'.");
        }
    }
}
