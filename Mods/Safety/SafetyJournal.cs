// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Mods.Safety;

internal static class SafetyJournal
{
    private static readonly object Gate = new();
    private static bool listening;
    private static DateTime nextError;
    internal static string Folder => Path.Combine(FileManager.RootFolder, "Diagnostics");
    internal static void Record(string action, string detail)
    {
        if (!SessionSafety.On("Local Safety Journal")) return;
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);
                string file = Path.Combine(Folder, "safety.jsonl");
                if (File.Exists(file) && new FileInfo(file).Length > 2 * 1024 * 1024)
                {
                    string previous = file + ".previous";
                    if (File.Exists(previous)) File.Delete(previous);
                    File.Move(file, previous);
                }
                File.AppendAllText(file, JsonConvert.SerializeObject(new { utc = DateTime.UtcNow.ToString("O"), action,
                    detail = detail.Length > 512 ? detail.Substring(0, 512) : detail }) + Environment.NewLine);
            }
        }
        catch { }
    }
    [MenuButton("Local Safety Journal", ButtonType.Toggle, Category = "Safety", Order = 26, DefaultEnabled = true, runOption = RunOption.Once,
        Description = "Keep a bounded local action timeline without player IDs, room codes or uploads")]
    public static void Enable()
    {
        if (listening) return;
        listening = true;
        Application.logMessageReceived += OnLog;
        Record("start", Constantss.Version);
        Record("patch-status", PatchLoader.SafetyStatus);
        foreach (var entry in BepInEx.Bootstrap.Chainloader.PluginInfos)
            Record("loaded-plugin", entry.Key + " " + entry.Value.Metadata.Version);
        if (BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("ChudOS.Menu"))
            SafetyMods.Warning("ChudOS is also loaded. Zenith's protections cannot control another menu's patches or actions.");
    }
    [MenuDisable("Local Safety Journal")]
    public static void Disable()
    {
        Application.logMessageReceived -= OnLog;
        listening = false;
    }
    private static void OnLog(string message, string trace, LogType type)
    {
        if (type is not (LogType.Error or LogType.Exception) || DateTime.UtcNow < nextError) return;
        nextError = DateTime.UtcNow.AddSeconds(2);
        Record("error", trace.Contains("Zenith.") ? "Zenith stack present; inspect Player.log locally" : "Game or another plugin; inspect Player.log locally");
    }
    [MenuButton("Export Safety Report", ButtonType.Press, Category = "Safety", Order = 27, Notify = false,
        Description = "Write room classification, active mods and Harmony owners to Diagnostics without player identifiers")]
    public static void Export()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var lines = new List<string> { "Zenith " + Constantss.Version, "UTC: " + DateTime.UtcNow.ToString("O"),
                "Room: " + SessionSafety.RoomKind(), "Patches: " + PatchLoader.SafetyStatus, "Active: " + string.Join(", ", ButtonManager.GetEnabledNames()) };
            lines.AddRange(PatchLoader.Audit);
            foreach (var method in Harmony.GetAllPatchedMethods().OrderBy(m => m.DeclaringType?.FullName).ThenBy(m => m.Name))
            {
                var info = Harmony.GetPatchInfo(method);
                if (info != null) lines.Add(method.DeclaringType?.FullName + "." + method.Name + " | " + string.Join(", ", info.Owners));
            }
            File.WriteAllLines(Path.Combine(Folder, "safety-report.txt"), lines);
            Record("report", "safety-report.txt");
            SafetyMods.Toast("Safety report saved in Zenith's Diagnostics folder.");
        }
        catch (Exception ex) { Debug.LogWarning("[Zenith] Safety report failed: " + ex.GetType().Name); }
    }
}
