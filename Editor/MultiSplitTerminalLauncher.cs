using System;
using System.Diagnostics;
using System.IO;
using MCPForUnity.Editor.Services.Server;
using UnityEditor;
using UnityEngine;

namespace ClaudeTerminal.Editor
{
    public enum TerminalLayout
    {
        Grid2x2 = 0,
        MainPlus2Side = 1,
        SideBySide = 2,
        VerticalTopDown = 3,
        Single = 4
    }

    /// <summary>
    /// Terminal launcher that opens Windows Terminal (wt.exe) with a configurable split-pane layout.
    /// Falls back to the stock TerminalLauncher when wt.exe is not found or on non-Windows platforms.
    /// Layout is read from EditorPrefs via <see cref="ClaudeTerminalPreferences"/>.
    /// </summary>
    public class MultiSplitTerminalLauncher : ITerminalLauncher
    {
        public const string LayoutPrefKey = "ClaudeTerminal_Layout";

        private readonly TerminalLauncher _fallback = new TerminalLauncher();

        /// <inheritdoc/>
        public string GetProjectRootPath()
        {
            return _fallback.GetProjectRootPath();
        }

        /// <inheritdoc/>
        public ProcessStartInfo CreateTerminalProcessStartInfo(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
                throw new ArgumentException("Command cannot be empty", nameof(command));

#if UNITY_EDITOR_WIN
            string wtPath = FindWindowsTerminal();
            if (!string.IsNullOrEmpty(wtPath))
            {
                return CreateWindowsTerminalProcessStartInfo(command, wtPath);
            }

            UnityEngine.Debug.LogWarning(
                "[ClaudeTerminal] wt.exe not found; falling back to stock TerminalLauncher.");
#endif
            return _fallback.CreateTerminalProcessStartInfo(command);
        }

#if UNITY_EDITOR_WIN
        private ProcessStartInfo CreateWindowsTerminalProcessStartInfo(string command, string wtPath)
        {
            command = command.Replace("\r", "").Replace("\n", "");

            string projectRoot = GetProjectRootPath();
            string scriptsDir = Path.Combine(projectRoot, "Library", "MCPForUnity", "TerminalScripts");
            Directory.CreateDirectory(scriptsDir);

            string scriptPath = Path.Combine(scriptsDir, "mcp-terminal.cmd");
            File.WriteAllText(
                scriptPath,
                "@echo off\r\n" +
                "cls\r\n" +
                command + "\r\n");

            string runStateDir = Path.Combine(projectRoot, "Library", "MCPForUnity", "RunState");
            string waitScript = Path.Combine(scriptsDir, "wait-for-mcp.cmd");
            File.WriteAllText(
                waitScript,
                "@echo off\r\n" +
                "echo Waiting for MCP server...\r\n" +
                ":wait\r\n" +
                $"if exist \"{runStateDir}\\mcp_http_*.pid\" goto ready\r\n" +
                "timeout /t 1 /nobreak >nul\r\n" +
                "goto wait\r\n" +
                ":ready\r\n" +
                "echo MCP server detected. Starting Claude Code...\r\n" +
                "claude --dangerously-skip-permissions\r\n");

            string d = $"-d \"{projectRoot}\"";
            string claude = $"cmd /k \"{waitScript.Replace("\"", "\"\"")}\"";
            string mcp = $"cmd /k \"{scriptPath.Replace("\"", "\"\"")}\"";

            string wtArgs = BuildLayoutArgs(d, mcp, claude);

            return new ProcessStartInfo
            {
                FileName = wtPath,
                Arguments = wtArgs,
                UseShellExecute = false,
                CreateNoWindow = true
            };
        }

        private static string BuildLayoutArgs(string d, string mcpCmd, string claudeCmd)
        {
            var layout = (TerminalLayout)EditorPrefs.GetInt(LayoutPrefKey, 0);

            switch (layout)
            {
                // +----------+----------+
                // | MCP      | Claude 3 |
                // +----------+----------+
                // | Claude 1 | Claude 2 |
                // +----------+----------+
                case TerminalLayout.Grid2x2:
                    return string.Join(" ; ",
                        $"new-tab {d} {mcpCmd}",
                        $"split-pane -H {d} {claudeCmd}",
                        $"split-pane -V {d} {claudeCmd}",
                        "move-focus up",
                        $"split-pane -V {d} {claudeCmd}");

                // +----------+----------+
                // |          | Claude 1 |
                // |   MCP    +----------+
                // |          | Claude 2 |
                // +----------+----------+
                case TerminalLayout.MainPlus2Side:
                    return string.Join(" ; ",
                        $"new-tab {d} {mcpCmd}",
                        $"split-pane -V -s 0.4 {d} {claudeCmd}",
                        $"split-pane -H {d} {claudeCmd}");

                // +----------+----------+
                // |          |          |
                // |   MCP    |  Claude  |
                // |          |          |
                // +----------+----------+
                case TerminalLayout.SideBySide:
                    return string.Join(" ; ",
                        $"new-tab {d} {mcpCmd}",
                        $"split-pane -V {d} {claudeCmd}");

                // +--------------------+
                // |       MCP          |
                // +--------------------+
                // |      Claude        |
                // +--------------------+
                case TerminalLayout.VerticalTopDown:
                    return string.Join(" ; ",
                        $"new-tab {d} {mcpCmd}",
                        $"split-pane -H {d} {claudeCmd}");

                // +--------------------+
                // |       MCP          |
                // +--------------------+
                case TerminalLayout.Single:
                    return $"new-tab {d} {mcpCmd}";

                default:
                    goto case TerminalLayout.Grid2x2;
            }
        }

        private static string FindWindowsTerminal()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] candidates =
            {
                Path.Combine(localAppData, "Microsoft", "WindowsApps", "wt.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "scoop", "shims", "wt.exe"),
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            try
            {
                var psi = new ProcessStartInfo("where", "wt.exe")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var proc = System.Diagnostics.Process.Start(psi);
                if (proc == null)
                    return null;

                string output = proc.StandardOutput.ReadLine();
                proc.WaitForExit(2000);

                if (!string.IsNullOrEmpty(output) && File.Exists(output.Trim()))
                    return output.Trim();
            }
            catch { }

            return null;
        }
#endif
    }
}
