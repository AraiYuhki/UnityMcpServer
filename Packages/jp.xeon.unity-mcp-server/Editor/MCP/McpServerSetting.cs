using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityMcp
{
    /// <summary>
    /// MCPサーバーの設定を保持するScriptableObject
    /// Assets/Create/MCPServerSettingから作成可能
    /// </summary>
    [CreateAssetMenu(fileName = "MCPServerSetting", menuName = "MCPServerSetting")]
    public class McpServerSetting : ScriptableObject
    {
        /// <summary>
        /// サーバーが待ち受けるポート番号
        /// </summary>
        [SerializeField] private int port = 7000;

        public int Port => port;

        /// <summary>
        /// 無効にするツール。ツール名か分類名（scene, asset, input など。ToolCatalog参照）を指定する。
        /// </summary>
        [SerializeField] private string[] disabledTools = new string[0];

        public IReadOnlyList<string> DisabledTools => disabledTools ?? new string[0];

        /// <summary>
        /// 全ツールを最初から一覧に載せる。オフなら、よく使うものだけを載せ、残りは load_tools で読み込む。
        /// </summary>
        [SerializeField] private bool listAllTools;

        public bool ListAllTools => listAllTools;

        /// <summary>
        /// プロジェクト内の設定アセットを返す。無ければnull。
        /// </summary>
        public static McpServerSetting LoadFromProject()
        {
            var guids = AssetDatabase.FindAssets($"t:{nameof(McpServerSetting)}");
            if (guids is not { Length: > 0 })
            {
                return null;
            }

            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<McpServerSetting>(path);
        }

        /// <summary>
        /// ポート番号を変更する。アセットの保存は呼び出し側で行う。
        /// </summary>
        public void SetPort(int value)
        {
            port = value;
            EditorUtility.SetDirty(this);
        }
    }
}