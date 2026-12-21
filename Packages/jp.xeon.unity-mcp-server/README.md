# Unity MCP Server

Unity Editor の中で動く MCP サーバーです。AI エージェントがプロジェクトの編集、検証、プレイテストを行えます。

An MCP server that runs inside the Unity Editor, so that AI agents can edit, verify and play-test your project.

- [README（日本語）](https://github.com/AraiYuhki/UnityMcpServer/blob/master/README.md) / [English](https://github.com/AraiYuhki/UnityMcpServer/blob/master/README.en.md)
- [詳細ドキュメント](Documentation~/index.md)
- [変更履歴](CHANGELOG.md) / [Changelog (English)](https://github.com/AraiYuhki/UnityMcpServer/blob/master/CHANGELOG.en.md)

## 導入 / Install

OpenUPM: `https://package.openupm.com`（Scope: `jp.xeon`）から `jp.xeon.unity-mcp-server` / Git URL: `Window` > `Package Manager` > `+` > `Install package from git URL...`

```
https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server
```

Editor を起動すると、サーバーも `http://localhost:7000/mcp/` で起動します。Claude Code には自動で登録されます。その他のクライアントは `Tools` > `Setup MCP Client` か `Tools` > `Copy MCP Client Config` で設定してください（トークンを含むため、コミットしないでください）。

The server starts with the Editor on `http://localhost:7000/mcp/`. Claude Code is registered automatically; for other clients use `Tools` > `Setup MCP Client` or `Tools` > `Copy MCP Client Config` (contains the token — do not commit it).

## ライセンス / License

[MIT OR Apache-2.0](LICENSE.md)
