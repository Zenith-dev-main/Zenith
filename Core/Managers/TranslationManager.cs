// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Newtonsoft.Json;
using UnityEngine;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

public static class TranslationManager
{
    private static readonly string[] Codes = { "en", "es", "fr", "de", "pt", "it", "pl" };
    private static Dictionary<string, string>? entries;
    public static string Language { get; private set; } = "en";
    public static event Action? Changed;

    [MenuButton("Menu Language", ButtonType.Option, Category = "Settings", Order = -20, Options = new[] { "English", "Español", "Français", "Deutsch", "Português", "Italiano", "Polski" }, Notify = false)]
    public static void SetLanguage()
    {
        int index = Mathf.Clamp(ButtonManager.GetButton("Menu Language")?.OptionIndex ?? 0, 0, Codes.Length - 1);
        string code = Codes[index];
        if (code == Language) return;
        entries = null;
        if (index != 0)
        {
            try
            {
                using var stream = typeof(TranslationManager).Assembly.GetManifestResourceStream("Zenith.Languages." + code + ".json");
                if (stream != null)
                {
                    using var reader = new StreamReader(stream);
                    entries = JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd());
                }
            }
            catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Language dictionary: {ex.Message}"); }
        }
        if (entries == null && index != 0)
        {
            Debug.LogWarning($"[{Constantss.GUID}] Missing translations for {code}.");
            ButtonManager.GetButton("Menu Language")!.OptionIndex = 0;
        }
        Language = entries == null ? "en" : code;
        Changed?.Invoke();
    }

    public static string T(string text) => entries != null && !string.IsNullOrEmpty(text) && entries.TryGetValue(text, out var value) ? value : text;
    public static string UI(string text)
    {
        string translated = T(text);
        if (translated != text || Language == "en" || string.IsNullOrEmpty(text)) return translated;
        if (text.StartsWith("[Playing] ", StringComparison.Ordinal)) return "[" + T("Playing") + "] " + text.Substring(10);
        if (text.StartsWith("[Selected] ", StringComparison.Ordinal)) return "[" + T("Selected") + "] " + text.Substring(11);
        int split = text.IndexOf(':');
        if (split < 1) return text;
        string prefix = text.Substring(0, split);
        string suffix = text.Substring(split + 1).TrimStart();
        if (prefix == "Selected" || prefix == "Playing") return T(prefix) + ": " + (suffix == "No Sounds" || suffix == "None" ? T(suffix) : suffix);
        return T(prefix) + ": " + T(suffix);
    }

    [MenuButton("Auto Translate Boards", ButtonType.Toggle, Category = "Settings", Order = 37, runOption = RunOption.Once, Notify = false,
        Description = "Translate matching board lines with the built-in dictionary. Other text stays as written.")]
    [MenuDisable("Auto Translate Boards")]
    public static void RefreshBoards() => Changed?.Invoke();

    public static string Board(string text)
    {
        if (entries == null || string.IsNullOrEmpty(text) || ButtonManager.GetButton("Auto Translate Boards")?.Enabled != true) return text;
        if (entries.TryGetValue(text, out var translated)) return translated;
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string key = lines[i].Trim();
            if (key.Length != 0 && entries.TryGetValue(key, out var value)) lines[i] = lines[i].Replace(key, value);
        }
        return string.Join("\n", lines);
    }
}
