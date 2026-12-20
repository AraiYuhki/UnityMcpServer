using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UnityMcp.Tools.Runtime
{
    /// <summary>
    /// シリアライズされない値も含め、実行中のオブジェクトのメンバーを読むツール。
    /// </summary>
    public class GetRuntimeValue : IMcpTool
    {
        public string Name => "get_runtime_value";

        public string Description =>
            "Read a field or property (private or not serialized too) of a component or GameObject, e.g. game state in Play Mode.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"gameObjectPath\":{\"type\":\"string\",\"description\":\"Hierarchy path or '#<instanceId>'.\"}," +
            "\"componentType\":{\"type\":\"string\",\"description\":\"Component type; the GameObject if omitted\"}," +
            "\"member\":{\"type\":\"string\",\"description\":\"e.g. 'hp', 'velocity.x', 'items[0].name'\"}" +
            "},\"required\":[\"gameObjectPath\",\"member\"]}";

        public Task<object> Execute(string args)
        {
            var parameters = JsonConvert.DeserializeObject<GetRuntimeValueArgs>(args ?? "{}") ?? new GetRuntimeValueArgs();
            if (string.IsNullOrEmpty(parameters.Member))
            {
                throw new InvalidOperationException("member is required.");
            }

            var target = RuntimeTarget.Resolve(parameters.GameObjectPath, parameters.ComponentType);
            var value = RuntimeMemberReader.Read(target, parameters.Member);
            return Task.FromResult<object>(new GetRuntimeValueResult(RuntimeValueFormatter.Format(value)));
        }
    }

    internal class GetRuntimeValueArgs
    {
        [JsonProperty("gameObjectPath")]
        public string GameObjectPath { get; set; }

        [JsonProperty("componentType")]
        public string ComponentType { get; set; }

        [JsonProperty("member")]
        public string Member { get; set; }
    }

    internal class GetRuntimeValueResult
    {
        public GetRuntimeValueResult(JToken value)
        {
            Value = value;
        }

        [JsonProperty("value")]
        public JToken Value { get; private set; }
    }
}
