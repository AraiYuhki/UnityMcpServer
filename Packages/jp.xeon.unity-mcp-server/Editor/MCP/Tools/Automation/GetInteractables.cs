using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace UnityMcp.Tools.Automation
{
    /// <summary>
    /// 今の画面で操作できる要素の一覧を返すツール。
    /// </summary>
    public class GetInteractables : IMcpTool
    {
        private const int MaxItems = 200;

        public string Name => "get_interactables";

        public string Description =>
            "List what can be operated on screen now (uGUI, UI Toolkit, clickable world objects): path, actions, " +
            "screen rect, and 'blocked' if a user could not reach it. Start here before operating a UI.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"include\":{\"type\":\"string\",\"description\":\"Regex on path, element and label\"}," +
            "\"exclude\":{\"type\":\"string\"}" +
            "},\"required\":[]}";

        public Task<object> Execute(string args)
        {
            var parameters = JsonConvert.DeserializeObject<GetInteractablesArgs>(args ?? "{}") ?? new GetInteractablesArgs();
            var items = InteractableFinder.Find(parameters.Include, parameters.Exclude);
            return Task.FromResult<object>(new
            {
                totalCount = items.Count,
                items = items.Take(MaxItems).ToArray()
            });
        }
    }

    internal class GetInteractablesArgs
    {
        [JsonProperty("include")]
        public string Include { get; set; }

        [JsonProperty("exclude")]
        public string Exclude { get; set; }
    }
}
