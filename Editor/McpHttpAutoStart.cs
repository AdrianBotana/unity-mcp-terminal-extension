using System;
using MCPForUnity.Editor.Services;
using MCPForUnity.Editor.Services.Transport;
using UnityEditor;
using UnityEngine;

namespace ClaudeTerminal.Editor
{
    [InitializeOnLoad]
    internal static class McpHttpAutoStart
    {
        public const string EnabledPrefKey = "ClaudeTerminal_AutoStartMcpHttp";

        private const double InitialDelaySeconds = 3.0;
        private const double RetryIntervalSeconds = 2.0;
        private const int MaxAttempts = 30;

        private static int _attempts;
        private static double _nextAttemptAt;
        private static bool _hooked;
        private static bool _started;
        private static bool _inFlight;

        static McpHttpAutoStart()
        {
            if (Application.isBatchMode) return;
            if (!EditorPrefs.GetBool(EnabledPrefKey, false)) return;

            _nextAttemptAt = EditorApplication.timeSinceStartup + InitialDelaySeconds;
            EditorApplication.update += Tick;
            _hooked = true;
        }

        private static void Tick()
        {
            if (_started) { Unhook(); return; }
            if (_inFlight) return;

            if (EditorApplication.timeSinceStartup < _nextAttemptAt) return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                _nextAttemptAt = EditorApplication.timeSinceStartup + RetryIntervalSeconds;
                return;
            }

            _attempts++;
            if (_attempts > MaxAttempts)
            {
                Debug.LogWarning("[McpHttpAutoStart] Gave up after max attempts; HTTP bridge not started.");
                Unhook();
                return;
            }

            try
            {
                if (!EditorConfigurationCache.Instance.UseHttpTransport)
                {
                    Unhook();
                    return;
                }

                var transport = MCPServiceLocator.TransportManager;
                if (transport.IsRunning(TransportMode.Http))
                {
                    _started = true;
                    Unhook();
                    return;
                }

                _inFlight = true;
                _nextAttemptAt = EditorApplication.timeSinceStartup + RetryIntervalSeconds;

                var task = transport.StartAsync(TransportMode.Http);
                task.ContinueWith(t =>
                {
                    try
                    {
                        if (t.IsFaulted)
                        {
                            var ex = t.Exception?.GetBaseException();
                            Debug.LogWarning($"[McpHttpAutoStart] StartAsync faulted (attempt {_attempts}): {ex?.Message}");
                            return;
                        }
                        if (!t.Result)
                        {
                            Debug.LogWarning($"[McpHttpAutoStart] StartAsync returned false (attempt {_attempts}); will retry.");
                            return;
                        }
                        _started = true;
                        Debug.Log("[McpHttpAutoStart] HTTP bridge started.");
                    }
                    finally
                    {
                        _inFlight = false;
                    }
                });
            }
            catch (Exception ex)
            {
                _inFlight = false;
                Debug.LogWarning($"[McpHttpAutoStart] attempt {_attempts} failed: {ex.Message}");
                _nextAttemptAt = EditorApplication.timeSinceStartup + RetryIntervalSeconds;
            }
        }

        private static void Unhook()
        {
            if (!_hooked) return;
            EditorApplication.update -= Tick;
            _hooked = false;
        }
    }
}
