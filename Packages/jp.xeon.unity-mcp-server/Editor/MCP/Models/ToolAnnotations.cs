using Newtonsoft.Json;

namespace UnityMcp.Models
{
    /// <summary>
    /// MCPのツール注釈。クライアントが確認の要否などを判断するためのヒント。
    /// </summary>
    public class ToolAnnotations
    {
        [JsonProperty("readOnlyHint")]
        public bool ReadOnlyHint { get; private set; }

        [JsonProperty("destructiveHint")]
        public bool DestructiveHint { get; private set; }

        [JsonProperty("openWorldHint")]
        public bool OpenWorldHint => false;

        public ToolAnnotations(bool readOnlyHint, bool destructiveHint)
        {
            ReadOnlyHint = readOnlyHint;
            DestructiveHint = destructiveHint;
        }
    }
}
