using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
        public const string ResumePrefKey = "ClaudeTerminal_ResumeSession";
        public const string SkipPermsPrefKey = "ClaudeTerminal_SkipPermissions";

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

            var layout = (TerminalLayout)EditorPrefs.GetInt(LayoutPrefKey, 0);
            int claudePaneCount = GetClaudePaneCount(layout);
            bool resume = EditorPrefs.GetBool(ResumePrefKey, false);

            List<string> sessionIds = null;
            if (resume)
            {
                sessionIds = FindRecentSessionIds(projectRoot, claudePaneCount);
            }

            string runStateDir = Path.Combine(projectRoot, "Library", "MCPForUnity", "RunState");
            string d = $"-d \"{projectRoot}\"";
            string mcp = $"cmd /k \"{scriptPath.Replace("\"", "\"\"")}\"";

            var claudeCmds = new List<string>();
            for (int i = 0; i < claudePaneCount; i++)
            {
                bool skipPerms = EditorPrefs.GetBool(SkipPermsPrefKey, true);
                string claudeArgs = skipPerms ? "--dangerously-skip-permissions" : "";
                if (sessionIds != null && i < sessionIds.Count)
                {
                    claudeArgs = $"--resume {sessionIds[i]} {claudeArgs}".Trim();
                }

                string waitScriptPath = Path.Combine(scriptsDir, $"wait-for-mcp-{i}.cmd");
                File.WriteAllText(
                    waitScriptPath,
                    "@echo off\r\n" +
                    "echo Waiting for MCP server...\r\n" +
                    ":wait\r\n" +
                    $"if exist \"{runStateDir}\\mcp_http_*.pid\" goto ready\r\n" +
                    "timeout /t 1 /nobreak >nul\r\n" +
                    "goto wait\r\n" +
                    ":ready\r\n" +
                    "echo MCP server detected. Starting Claude Code...\r\n" +
                    $"claude {claudeArgs}\r\n");

                claudeCmds.Add($"cmd /k \"{waitScriptPath.Replace("\"", "\"\"")}\"");
            }

            string wtArgs = BuildLayoutArgs(d, mcp, claudeCmds);

            return new ProcessStartInfo
            {
                FileName = wtPath,
                Arguments = wtArgs,
                UseShellExecute = false,
                CreateNoWindow = true
            };
        }

        private static string BuildLayoutArgs(string d, string mcpCmd, List<string> claudeCmds)
        {
            var layout = (TerminalLayout)EditorPrefs.GetInt(LayoutPrefKey, 0);

            switch (layout)
            {
                // +----------+----------+
                // | MCP      | Claude 1 |
                // +----------+----------+
                // | Claude 3 | Claude 2 |
                // +----------+----------+
                case TerminalLayout.Grid2x2:
                    return string.Join(" ; ",
                        $"new-tab {d} {mcpCmd}",
                        $"split-pane -V -s 0.5 {d} {claudeCmds[0]}",
                        "move-focus left",
                        $"split-pane -H -s 0.5 {d} {claudeCmds[2]}",
                        "move-focus right",
                        $"split-pane -H -s 0.5 {d} {claudeCmds[1]}");

                // +----------+----------+
                // |          | Claude 1 |
                // |   MCP    +----------+
                // |          | Claude 2 |
                // +----------+----------+
                case TerminalLayout.MainPlus2Side:
                    return string.Join(" ; ",
                        $"new-tab {d} {mcpCmd}",
                        $"split-pane -V -s 0.4 {d} {claudeCmds[0]}",
                        $"split-pane -H {d} {claudeCmds[1]}");

                // +----------+----------+
                // |          |          |
                // |   MCP    |  Claude  |
                // |          |          |
                // +----------+----------+
                case TerminalLayout.SideBySide:
                    return string.Join(" ; ",
                        $"new-tab {d} {mcpCmd}",
                        $"split-pane -V {d} {claudeCmds[0]}");

                // +--------------------+
                // |       MCP          |
                // +--------------------+
                // |      Claude        |
                // +--------------------+
                case TerminalLayout.VerticalTopDown:
                    return string.Join(" ; ",
                        $"new-tab {d} {mcpCmd}",
                        $"split-pane -H {d} {claudeCmds[0]}");

                // +--------------------+
                // |       MCP          |
                // +--------------------+
                case TerminalLayout.Single:
                    return $"new-tab {d} {mcpCmd}";

                default:
                    goto case TerminalLayout.Grid2x2;
            }
        }

        private static int GetClaudePaneCount(TerminalLayout layout)
        {
            switch (layout)
            {
                case TerminalLayout.Grid2x2: return 3;
                case TerminalLayout.MainPlus2Side: return 2;
                case TerminalLayout.SideBySide: return 1;
                case TerminalLayout.VerticalTopDown: return 1;
                case TerminalLayout.Single: return 0;
                default: return 3;
            }
        }

        private static List<string> FindRecentSessionIds(string projectRoot, int count)
        {
            if (count <= 0)
                return new List<string>();

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string projectPath = Path.GetFullPath(projectRoot);
            string projectHash = projectPath.Replace(":\\", "--").Replace("\\", "-").Replace("/", "-");
            string sessionsDir = Path.Combine(userProfile, ".claude", "projects", projectHash);

            if (!Directory.Exists(sessionsDir))
                return new List<string>();

            return new DirectoryInfo(sessionsDir)
                .GetFiles("*.jsonl")
                .OrderByDescending(f => f.LastWriteTime)
                .Take(count)
                .Select(f => Path.GetFileNameWithoutExtension(f.Name))
                .ToList();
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
