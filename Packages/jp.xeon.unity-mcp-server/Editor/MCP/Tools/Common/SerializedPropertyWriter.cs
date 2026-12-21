using System;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityMcp.Tools.Common;

namespace UnityMcp.Tools
{
    /// <summary>
    /// JSONの値をSerializedPropertyへ書き込む共通ユーティリティ
    /// </summary>
    public static class SerializedPropertyWriter
    {
        public static void Apply(SerializedProperty prop, JToken valueToken)
        {
            Apply(prop, valueToken, GameObjectLocator.Find);
        }

        /// <summary>
        /// 参照フィールドに階層パスを渡したときは findObject で探す
        /// </summary>
        public static void Apply(SerializedProperty prop, JToken valueToken, Func<string, GameObject> findObject)
        {
            if (prop.propertyType == SerializedPropertyType.ObjectReference)
            {
                ApplyObjectReference(prop, valueToken, findObject);
                return;
            }

            switch (prop.propertyType)
            {
                case SerializedPropertyType.Integer:
                    prop.intValue = valueToken.Value<int>();
                    break;
                case SerializedPropertyType.Boolean:
                    prop.boolValue = valueToken.Value<bool>();
                    break;
                case SerializedPropertyType.Float:
                    prop.floatValue = valueToken.Value<float>();
                    break;
                case SerializedPropertyType.String:
                    prop.stringValue = valueToken.Value<string>();
                    break;
                case SerializedPropertyType.Enum:
                    ApplyEnumValue(prop, valueToken);
                    break;
                case SerializedPropertyType.Vector2:
                    prop.vector2Value = ParseVector2(valueToken);
                    break;
                case SerializedPropertyType.Vector3:
                    prop.vector3Value = ParseVector3(valueToken);
                    break;
                case SerializedPropertyType.Vector4:
                    prop.vector4Value = ParseVector4(valueToken);
                    break;
                case SerializedPropertyType.Color:
                    prop.colorValue = ParseColor(valueToken);
                    break;
                case SerializedPropertyType.Quaternion:
                    prop.quaternionValue = Quaternion.Euler(ParseVector3(valueToken));
                    break;
                case SerializedPropertyType.LayerMask:
                    prop.intValue = LayerMaskParser.Parse(valueToken);
                    break;
                case SerializedPropertyType.AnimationCurve:
                    prop.animationCurveValue = CurveAndGradient.ParseCurve(valueToken);
                    break;
                case SerializedPropertyType.Gradient:
                    prop.gradientValue = CurveAndGradient.ParseGradient(valueToken);
                    break;
                case SerializedPropertyType.ArraySize:
                    prop.intValue = valueToken.Value<int>();
                    break;
                case SerializedPropertyType.Generic:
                    ApplyGeneric(prop, valueToken, findObject);
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Unsupported property type: {prop.propertyType}");
            }
        }

        // 配列は全体を置き換え、構造体は指定したフィールドだけを変える
        private static void ApplyGeneric(SerializedProperty prop, JToken valueToken, Func<string, GameObject> findObject)
        {
            if (prop.isArray)
            {
                ApplyArray(prop, valueToken, findObject);
                return;
            }

            if (valueToken is not JObject json)
            {
                throw new InvalidOperationException($"'{prop.propertyPath}' takes an object of its fields.");
            }

            foreach (var field in json.Properties())
            {
                var child = SerializedPropertyFinder.FindRelative(prop, field.Name)
                            ?? throw new InvalidOperationException($"Field '{field.Name}' not found in '{prop.propertyPath}'.");
                Apply(child, field.Value, findObject);
            }
        }

        private static void ApplyArray(SerializedProperty prop, JToken valueToken, Func<string, GameObject> findObject)
        {
            if (valueToken is not JArray array)
            {
                throw new InvalidOperationException($"'{prop.propertyPath}' takes an array.");
            }

            prop.arraySize = array.Count;
            for (var i = 0; i < array.Count; i++)
            {
                Apply(prop.GetArrayElementAtIndex(i), array[i], findObject);
            }
        }

        private static void ApplyEnumValue(SerializedProperty prop, JToken valueToken)
        {
            var valueName = valueToken.Value<string>();
            for (var i = 0; i < prop.enumNames.Length; i++)
            {
                if (string.Equals(prop.enumNames[i], valueName, StringComparison.OrdinalIgnoreCase))
                {
                    prop.enumValueIndex = i;
                    return;
                }
            }

            if (int.TryParse(valueName, out var index))
            {
                prop.enumValueIndex = index;
                return;
            }

            throw new InvalidOperationException(
                $"Invalid enum value: '{valueName}'. Valid values: {string.Join(", ", prop.enumNames)}");
        }

        private static Vector2 ParseVector2(JToken token)
        {
            if (token.Type == JTokenType.Object)
            {
                return new Vector2(
                    token.Value<float>("x"),
                    token.Value<float>("y"));
            }

            throw new InvalidOperationException("Vector2 value must be an object with 'x' and 'y' fields.");
        }

        private static Vector3 ParseVector3(JToken token)
        {
            if (token.Type == JTokenType.Object)
            {
                return new Vector3(
                    token.Value<float>("x"),
                    token.Value<float>("y"),
                    token.Value<float>("z"));
            }

            throw new InvalidOperationException("Vector3 value must be an object with 'x', 'y', and 'z' fields.");
        }

        private static Vector4 ParseVector4(JToken token)
        {
            if (token.Type == JTokenType.Object)
            {
                return new Vector4(
                    token.Value<float>("x"),
                    token.Value<float>("y"),
                    token.Value<float>("z"),
                    token.Value<float>("w"));
            }

            throw new InvalidOperationException("Vector4 value must be an object with 'x', 'y', 'z', and 'w' fields.");
        }

        private static Color ParseColor(JToken token)
        {
            if (token.Type == JTokenType.String)
            {
                if (ColorUtility.TryParseHtmlString(token.Value<string>(), out var color))
                {
                    return color;
                }

                throw new InvalidOperationException(
                    "Color string must be a valid HTML color (e.g. '#FF0000', 'red').");
            }

            if (token.Type == JTokenType.Object)
            {
                return new Color(
                    token.Value<float>("r"),
                    token.Value<float>("g"),
                    token.Value<float>("b"),
                    token["a"] != null ? token.Value<float>("a") : 1f);
            }

            throw new InvalidOperationException(
                "Color value must be an HTML string (e.g. '#FF0000') or object with 'r','g','b','a' fields.");
        }

        private static void ApplyObjectReference(SerializedProperty prop, JToken valueToken, Func<string, GameObject> findObject)
        {
            var value = valueToken.Type == JTokenType.Null ? null : valueToken.Value<string>();
            prop.objectReferenceValue = string.IsNullOrEmpty(value) || value == "null"
                ? null
                : ObjectReferenceResolver.Resolve(prop, value, findObject);
        }
    }
}
