// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Safety;

internal static class ModErrorProtection
{
    private const string Name = "Mod Error Protection";
    private static readonly Dictionary<string, ButtonManager.ButtonData> Methods = new(StringComparer.Ordinal);
    private static readonly HashSet<ButtonManager.ButtonData> Failed = new();
    private static bool handling;

    [MenuButton(Name, ButtonType.Toggle, Category = "Safety", Order = 12, DefaultEnabled = true, runOption = RunOption.Once,
        Description = "Stop an enabled mod when an error stack identifies its button method")]
    public static void Enable()
    {
        foreach (var button in ButtonManager.Buttons)
        {
            if (button.Type != ButtonType.Toggle || button.Name == Name || button.Category.Equals("Settings", StringComparison.OrdinalIgnoreCase)) continue;
            var method = button.Run.Method;
            string? owner = method.DeclaringType?.FullName;
            if (owner != null && owner.StartsWith("Zenith.Mods.", StringComparison.Ordinal))
                Methods[owner + "." + method.Name] = button;
        }
        ButtonManager.OnEnabledModsChanged += RemoveStopped;
        Application.logMessageReceived += OnLog;
    }

    [MenuDisable(Name)]
    public static void Disable()
    {
        Application.logMessageReceived -= OnLog;
        ButtonManager.OnEnabledModsChanged -= RemoveStopped;
        PortTools.RemoveTick(StopFailed);
        Methods.Clear();
        Failed.Clear();
    }

    private static void RemoveStopped()
    {
        if (Failed.Count > 0) Failed.RemoveWhere(button => !button.Enabled);
    }

    private static void OnLog(string message, string trace, LogType type)
    {
        if (handling || type is not (LogType.Error or LogType.Exception) || string.IsNullOrEmpty(trace) || !trace.Contains("Zenith.Mods.")) return;
        foreach (string line in trace.Split('\n'))
        {
            int end = line.IndexOf("()", StringComparison.Ordinal);
            if (end < 0 || end + 2 < line.Length && !char.IsWhiteSpace(line[end + 2])) continue;
            string method = line.Substring(0, end).Trim().Replace(':', '.');
            if (method.StartsWith("at ", StringComparison.Ordinal)) method = method.Substring(3).TrimStart();
            if (!Methods.TryGetValue(method, out var button) || !button.Enabled) continue;
            if (Failed.Add(button) && Failed.Count == 1) PortTools.Register(Disable, StopFailed);
            return;
        }
    }

    private static void StopFailed()
    {
        PortTools.RemoveTick(StopFailed);
        if (Failed.Count == 0) return;
        handling = true;
        try
        {
            foreach (var button in Failed.ToArray())
            {
                if (!button.Enabled || !Failed.Contains(button)) continue;
                ButtonManager.SetEnabled(button, false);
                if (!button.Enabled) SafetyMods.Warning($"Stopped {button.Name} after a mod error.");
            }
        }
        finally
        {
            Failed.Clear();
            handling = false;
        }
    }
}
