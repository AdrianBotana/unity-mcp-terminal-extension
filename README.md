# Unity MCP Terminal Extension

A companion plugin for [MCP for Unity](https://github.com/CoplayDev/unity-mcp) that launches the MCP server inside **Windows Terminal** with configurable split-pane layouts, so you get your MCP server and multiple [Claude Code](https://docs.anthropic.com/en/docs/claude-code) instances in a single window.

I built this because I wanted my entire AI workflow — MCP server + Claude Code sessions — visible at a glance without juggling separate terminal windows.

## Layouts

Choose a layout from **Edit > Preferences > Claude Terminal**:

| Layout | Panes | Description |
|---|---|---|
| **Grid 2x2** | 4 | MCP + 3 Claude instances |
| **Main + 2 Side** | 3 | Large MCP pane + 2 Claude on the right |
| **Side by Side** | 2 | MCP left, Claude right |
| **Vertical Top-Down** | 2 | MCP top, Claude bottom |
| **Single** | 1 | MCP only (no Claude splits) |

The preferences panel includes a visual preview of each layout.

## MCP HTTP Auto-Start (optional)

Toggle **Auto-start HTTP bridge** under **Edit > Preferences > Claude Terminal > MCP** to start the MCP for Unity HTTP bridge automatically on every Unity load. Useful for headless flows where MCP needs to be available without manual start. Disabled by default. Requires `UseHttpTransport` enabled in MCP for Unity settings.

## Requirements

- **Windows Terminal** (`wt.exe`) — pre-installed on Windows 11, available from the [Microsoft Store](https://aka.ms/terminal) for Windows 10
- **[MCP for Unity](https://github.com/CoplayDev/unity-mcp)** (v9.3.1+) — the MCP server this extension wraps
- **[Claude Code](https://docs.anthropic.com/en/docs/claude-code)** — Anthropic's CLI for Claude, launched in each split pane
- **Unity 2021.3+**

If Windows Terminal is not installed, the extension falls back to the default `cmd.exe` behavior.

## Installation

### Option 1: Git URL (recommended)

In Unity, go to **Window > Package Manager > + > Add package from git URL** and enter:

```
https://github.com/AdrianBotana/unity-mcp-terminal-extension.git
```

### Option 2: Local folder

Clone this repo and add it as a local package via **Window > Package Manager > + > Add package from disk**, then select the `package.json` file.

## How It Works

The extension uses the official `ITerminalLauncher` interface and `MCPServiceLocator.Register()` API from MCP for Unity to inject a custom terminal launcher on every editor domain reload. No files in the MCP for Unity package are modified, so it survives MCP package updates cleanly.

Each Claude pane runs with `--dangerously-skip-permissions` in the project directory, ready to work immediately.

## Related

- [MCP for Unity](https://github.com/CoplayDev/unity-mcp) — The MCP server that connects AI assistants to Unity
- [Model Context Protocol](https://modelcontextprotocol.io/) — The open protocol powering AI-editor integrations
- [Claude Code](https://docs.anthropic.com/en/docs/claude-code) — Anthropic's agentic coding CLI

## License

MIT
