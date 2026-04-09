using MCPForUnity.Editor.Services;
using MCPForUnity.Editor.Services.Server;
using UnityEditor;

namespace ClaudeTerminal.Editor
{
    /// <summary>
    /// Registers a custom <see cref="ServerManagementService"/> that uses
    /// <see cref="MultiSplitTerminalLauncher"/> so the MCP server opens in
    /// Windows Terminal with configurable split panes.
    /// Runs on every domain reload via <see cref="InitializeOnLoadAttribute"/>.
    /// </summary>
    [InitializeOnLoad]
    internal static class McpTerminalOverride
    {
        static McpTerminalOverride()
        {
            var launcher = new MultiSplitTerminalLauncher();

            var service = new ServerManagementService(
                processDetector: null,
                pidFileManager: null,
                processTerminator: null,
                commandBuilder: null,
                terminalLauncher: launcher);

            MCPServiceLocator.Register<IServerManagementService>(service);
        }
    }
}
