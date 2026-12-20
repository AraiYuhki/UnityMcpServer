using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace UnityMcp.Tools.Console
{
    /// <summary>
    /// Unity ConsoleのログエントリをキャッシュからAIに返すツール
    /// </summary>
    public class GetConsoleLogs : IMcpTool
    {
        public string Name => "get_console_logs";

        public string Description =>
            "Console logs (latest 1000, kept across reloads). Pass a previous 'nextToken' as 'sinceToken' to get only newer entries.";

        public string InputSchema =>
            "{\"type\":\"object\",\"properties\":{" +
            "\"logTypes\":{\"type\":\"array\",\"items\":{\"type\":\"string\",\"enum\":[\"Log\",\"Warning\",\"Error\",\"Assert\",\"Exception\"]}," +
            "\"description\":\"All if omitted\"}," +
            "\"maxCount\":{\"type\":\"integer\",\"description\":\"Newest N\",\"default\":100}," +
            "\"filter\":{\"type\":\"string\",\"description\":\"Substring of the message\"}," +
            "\"sinceToken\":{\"type\":\"integer\",\"description\":\"Only ids >= this\"}," +
            "\"onlyErrors\":{\"type\":\"boolean\",\"description\":\"Errors, exceptions and asserts\",\"default\":false}," +
            "\"onlyExceptions\":{\"type\":\"boolean\",\"description\":\"Exceptions only\",\"default\":false}," +
            "\"includeStackTrace\":{\"type\":\"boolean\",\"description\":\"Include stack traces (long)\",\"default\":false}" +
            "},\"required\":[]}";

        public Task<object> Execute(string args)
        {
            var parameters = ParseArgs(args);
            var allEntries = SelectSource(parameters.SinceToken);
            var totalCount = allEntries.Length;

            var filtered = ApplyFilters(allEntries, parameters);
            var trimmed = TrimToMaxCount(filtered, parameters.MaxCount);
            if (!parameters.IncludeStackTrace)
            {
                trimmed = trimmed.ConvertAll(entry => entry.WithoutStackTrace());
            }

            var truncated = parameters.SinceToken > 0 && ConsoleLogCache.OldestToken > parameters.SinceToken;

            return Task.FromResult<object>(
                new ConsoleLogResult(totalCount, trimmed, ConsoleLogCache.CurrentToken, truncated));
        }

        private static LogEntry[] SelectSource(long sinceToken)
        {
            if (sinceToken <= 0)
            {
                return ConsoleLogCache.GetEntries();
            }

            return ConsoleLogCache.GetEntriesSince(sinceToken);
        }

        private static GetConsoleLogsArgs ParseArgs(string args)
        {
            if (string.IsNullOrEmpty(args))
            {
                return new GetConsoleLogsArgs();
            }

            return JsonConvert.DeserializeObject<GetConsoleLogsArgs>(args) ?? new GetConsoleLogsArgs();
        }

        private static List<LogEntry> ApplyFilters(LogEntry[] entries, GetConsoleLogsArgs parameters)
        {
            var result = new List<LogEntry>();

            foreach (var entry in entries)
            {
                if (IsIncluded(entry, parameters))
                {
                    result.Add(entry);
                }
            }

            return result;
        }

        private static bool IsIncluded(LogEntry entry, GetConsoleLogsArgs parameters)
        {
            if (parameters.OnlyExceptions && !entry.IsException())
            {
                return false;
            }

            if (parameters.OnlyErrors && !entry.IsError())
            {
                return false;
            }

            if (!MatchesTypeFilter(entry, parameters.LogTypes))
            {
                return false;
            }

            return MatchesTextFilter(entry, parameters.Filter);
        }

        private static bool MatchesTypeFilter(LogEntry entry, List<string> logTypes)
        {
            if (logTypes == null || logTypes.Count == 0)
            {
                return true;
            }

            return logTypes.Contains(entry.Type);
        }

        private static bool MatchesTextFilter(LogEntry entry, string filter)
        {
            if (string.IsNullOrEmpty(filter))
            {
                return true;
            }

            return entry.Message.Contains(filter);
        }

        private static List<LogEntry> TrimToMaxCount(List<LogEntry> entries, int maxCount)
        {
            if (maxCount <= 0 || entries.Count <= maxCount)
            {
                return entries;
            }

            return entries.GetRange(entries.Count - maxCount, maxCount);
        }
    }

    internal class GetConsoleLogsArgs
    {
        [JsonProperty("logTypes")]
        public List<string> LogTypes { get; set; } = new();

        [JsonProperty("maxCount")]
        public int MaxCount { get; set; } = 100;

        [JsonProperty("filter")]
        public string Filter { get; set; } = string.Empty;

        [JsonProperty("sinceToken")]
        public long SinceToken { get; set; }

        [JsonProperty("onlyErrors")]
        public bool OnlyErrors { get; set; }

        [JsonProperty("onlyExceptions")]
        public bool OnlyExceptions { get; set; }

        [JsonProperty("includeStackTrace")]
        public bool IncludeStackTrace { get; set; }
    }
}
