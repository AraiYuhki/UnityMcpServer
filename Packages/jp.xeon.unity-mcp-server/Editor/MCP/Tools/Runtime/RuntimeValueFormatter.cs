using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace UnityMcp.Tools.Runtime
{
    /// <summary>
    /// 読み取った値を、循環参照などで失敗しないJSONにする。
    /// </summary>
    public static class RuntimeValueFormatter
    {
        private const int MaxItems = 20;

        public static JToken Format(object value)
        {
            return Format(value, 0);
        }

        private static JToken Format(object value, int depth)
        {
            switch (value)
            {
                case null:
                    return JValue.CreateNull();
                case Object unityObject:
                    return FormatUnityObject(unityObject);
                case string or bool or int or long or byte or short or uint:
                    return JToken.FromObject(value);
                case float or double:
                    return FormatNumber(System.Convert.ToDouble(value));
                case IEnumerable items when depth == 0:
                    return FormatItems(items);
                default:
                    return FormatStruct(value);
            }
        }

        private static JToken FormatStruct(object value)
        {
            return value switch
            {
                Vector2 v => Components(v.x, v.y),
                Vector3 v => Components(v.x, v.y, v.z),
                Vector4 v => Components(v.x, v.y, v.z, v.w),
                Quaternion q => Components(q.eulerAngles.x, q.eulerAngles.y, q.eulerAngles.z),
                Color c => new JValue("#" + ColorUtility.ToHtmlStringRGBA(c)),
                _ => new JValue(value.ToString())
            };
        }

        private static JToken Components(params float[] values)
        {
            var names = new[] { "x", "y", "z", "w" };
            var result = new JObject();
            for (var i = 0; i < values.Length; i++)
            {
                result[names[i]] = FormatNumber(values[i]);
            }

            return result;
        }

        private static JToken FormatNumber(double number)
        {
            // NaN と Infinity は JSON にできない
            return double.IsNaN(number) || double.IsInfinity(number) ? new JValue(number.ToString()) : new JValue(number);
        }

        private static JToken FormatUnityObject(Object unityObject)
        {
            // 破棄済みのオブジェクトは、参照が残っていても null と等しくなる
            if (unityObject == null)
            {
                return JValue.CreateNull();
            }

            return new JObject { ["name"] = unityObject.name, ["type"] = unityObject.GetType().Name };
        }

        private static JToken FormatItems(IEnumerable items)
        {
            var array = new JArray();
            var count = 0;
            foreach (var item in items)
            {
                if (count < MaxItems)
                {
                    array.Add(Format(item, 1));
                }

                count++;
            }

            return new JObject { ["count"] = count, ["items"] = array };
        }
    }
}
