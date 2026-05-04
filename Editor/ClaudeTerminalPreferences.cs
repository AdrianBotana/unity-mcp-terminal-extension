using UnityEditor;
using UnityEngine;

namespace ClaudeTerminal.Editor
{
    internal static class ClaudeTerminalPreferences
    {
        private static readonly string[] LayoutLabels =
        {
            "Grid 2x2  (MCP + 3 Claude)",
            "Main + 2 Side  (MCP + 2 Claude)",
            "Side by Side  (MCP + Claude)",
            "Vertical Top-Down  (MCP + Claude)",
            "Single  (MCP only)"
        };

        private static readonly Color McpColor = new Color(0.18f, 0.55f, 0.34f, 0.85f);
        private static readonly Color ClaudeColor = new Color(0.85f, 0.45f, 0.20f, 0.85f);
        private static readonly Color BorderColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        private static readonly Color LabelShadow = new Color(0f, 0f, 0f, 0.5f);

        private static GUIStyle centeredLabel;
        private static GUIStyle headerStyle;

        [SettingsProvider]
        private static SettingsProvider CreateProvider()
        {
            return new SettingsProvider("Preferences/Claude Terminal", SettingsScope.User)
            {
                label = "Claude Terminal",
                guiHandler = OnGUI,
                keywords = new[] { "claude", "terminal", "mcp", "layout", "split" }
            };
        }

        private static void EnsureStyles()
        {
            if (centeredLabel != null) return;

            centeredLabel = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white },
                fontSize = 11
            };

            headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13
            };
        }

        private static void OnGUI(string searchContext)
        {
            EnsureStyles();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Terminal Layout", headerStyle);
            EditorGUILayout.Space(6);

            int current = EditorPrefs.GetInt(MultiSplitTerminalLauncher.LayoutPrefKey, 0);
            int selected = EditorGUILayout.Popup("Layout", current, LayoutLabels);

            if (selected != current)
            {
                EditorPrefs.SetInt(MultiSplitTerminalLauncher.LayoutPrefKey, selected);
            }

            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("Session", headerStyle);
            EditorGUILayout.Space(6);

            bool resumeCurrent = EditorPrefs.GetBool(MultiSplitTerminalLauncher.ResumePrefKey, false);
            bool resumeNew = EditorGUILayout.Toggle("Resume previous sessions", resumeCurrent);

            if (resumeNew != resumeCurrent)
            {
                EditorPrefs.SetBool(MultiSplitTerminalLauncher.ResumePrefKey, resumeNew);
            }

            bool skipCurrent = EditorPrefs.GetBool(MultiSplitTerminalLauncher.SkipPermsPrefKey, true);
            bool skipNew = EditorGUILayout.Toggle("Skip permissions", skipCurrent);

            if (skipNew != skipCurrent)
            {
                EditorPrefs.SetBool(MultiSplitTerminalLauncher.SkipPermsPrefKey, skipNew);
            }

            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("MCP", headerStyle);
            EditorGUILayout.Space(6);

            bool autoStartCurrent = EditorPrefs.GetBool(McpHttpAutoStart.EnabledPrefKey, false);
            bool autoStartNew = EditorGUILayout.Toggle(
                new GUIContent("Auto-start HTTP bridge",
                    "Starts the MCP For Unity HTTP bridge automatically on every Unity load. " +
                    "Useful for headless flows that need MCP available without manual start. " +
                    "Requires UseHttpTransport enabled in MCP For Unity settings."),
                autoStartCurrent);

            if (autoStartNew != autoStartCurrent)
            {
                EditorPrefs.SetBool(McpHttpAutoStart.EnabledPrefKey, autoStartNew);
            }

            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("Preview", EditorStyles.miniLabel);
            EditorGUILayout.Space(2);

            Rect area = GUILayoutUtility.GetRect(0, 140, GUILayout.ExpandWidth(true));
            area.width = Mathf.Min(area.width, 360);

            DrawLayoutPreview(area, (TerminalLayout)selected);
        }

        private static void DrawLayoutPreview(Rect area, TerminalLayout layout)
        {
            EditorGUI.DrawRect(area, new Color(0.12f, 0.12f, 0.12f, 1f));

            float pad = 3f;
            Rect inner = new Rect(
                area.x + pad, area.y + pad,
                area.width - pad * 2, area.height - pad * 2);

            switch (layout)
            {
                case TerminalLayout.Grid2x2:
                    DrawGrid2x2(inner);
                    break;
                case TerminalLayout.MainPlus2Side:
                    DrawMainPlus2Side(inner);
                    break;
                case TerminalLayout.SideBySide:
                    DrawSideBySide(inner);
                    break;
                case TerminalLayout.VerticalTopDown:
                    DrawVerticalTopDown(inner);
                    break;
                case TerminalLayout.Single:
                    DrawSingle(inner);
                    break;
            }

            DrawBorder(area, BorderColor);
        }

        private static void DrawGrid2x2(Rect r)
        {
            float hw = r.width * 0.5f;
            float hh = r.height * 0.5f;
            float g = 2f;

            DrawPane(new Rect(r.x, r.y, hw - g, hh - g), "MCP", McpColor);
            DrawPane(new Rect(r.x + hw + g, r.y, hw - g, hh - g), "Claude", ClaudeColor);
            DrawPane(new Rect(r.x, r.y + hh + g, hw - g, hh - g), "Claude", ClaudeColor);
            DrawPane(new Rect(r.x + hw + g, r.y + hh + g, hw - g, hh - g), "Claude", ClaudeColor);
        }

        private static void DrawMainPlus2Side(Rect r)
        {
            float lw = r.width * 0.6f;
            float rw = r.width * 0.4f;
            float hh = r.height * 0.5f;
            float g = 2f;

            DrawPane(new Rect(r.x, r.y, lw - g, r.height), "MCP", McpColor);
            DrawPane(new Rect(r.x + lw + g, r.y, rw - g, hh - g), "Claude", ClaudeColor);
            DrawPane(new Rect(r.x + lw + g, r.y + hh + g, rw - g, hh - g), "Claude", ClaudeColor);
        }

        private static void DrawSideBySide(Rect r)
        {
            float hw = r.width * 0.5f;
            float g = 2f;

            DrawPane(new Rect(r.x, r.y, hw - g, r.height), "MCP", McpColor);
            DrawPane(new Rect(r.x + hw + g, r.y, hw - g, r.height), "Claude", ClaudeColor);
        }

        private static void DrawVerticalTopDown(Rect r)
        {
            float hh = r.height * 0.5f;
            float g = 2f;

            DrawPane(new Rect(r.x, r.y, r.width, hh - g), "MCP", McpColor);
            DrawPane(new Rect(r.x, r.y + hh + g, r.width, hh - g), "Claude", ClaudeColor);
        }

        private static void DrawSingle(Rect r)
        {
            DrawPane(r, "MCP", McpColor);
        }

        private static void DrawPane(Rect rect, string label, Color color)
        {
            EditorGUI.DrawRect(rect, color);
            DrawBorder(rect, BorderColor);

            Rect shadowRect = new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height);
            centeredLabel.normal.textColor = LabelShadow;
            GUI.Label(shadowRect, label, centeredLabel);

            centeredLabel.normal.textColor = Color.white;
            GUI.Label(rect, label, centeredLabel);
        }

        private static void DrawBorder(Rect rect, Color color)
        {
            float t = 1f;
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, t), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - t, rect.width, t), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, t, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - t, rect.y, t, rect.height), color);
        }
    }
}
