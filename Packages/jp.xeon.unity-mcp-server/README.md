# Unity MCP Server

An MCP server that runs inside the Unity Editor, so that AI agents can edit, verify and play-test your project.

Unity Editor の中で動く MCP サーバーです。AI エージェントがプロジェクトの編集、検証、プレイテストを行えます。

- [README (English)](https://github.com/AraiYuhki/UnityMcpServer/blob/master/README.md)
- [README（日本語）](https://github.com/AraiYuhki/UnityMcpServer/blob/master/README.ja.md)
- [Documentation / 詳細ドキュメント（日本語）](Documentation~/index.md)
- [Changelog](CHANGELOG.md)

## Install

`Window` > `Package Manager` > `+` > `Add package from git URL...`

```
https://github.com/AraiYuhki/UnityMcpServer.git?path=Packages/jp.xeon.unity-mcp-server
```

The server starts with the Editor on `http://localhost:7000/mcp/`. Claude Code is registered automatically; for other clients use `Tools` > `Copy MCP Client Config` (contains the token — do not commit it).

## License

[MIT OR Apache-2.0](LICENSE.md)
