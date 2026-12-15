// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using Newtonsoft.Json;
using UnityEngine;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

public static class TranslationManager
{
    private static readonly string[] Codes = { "en", "es", "fr", "de", "pt", "it" };
    private static Dictionary<string, string>? entries;
    public static string Language { get; private set; } = "en";
    public static event Action? Changed;

    [MenuButton("Overlay Language", ButtonType.Option, Category = "Settings", ForMods = new[] { "Overlay" }, Order = 146, Options = new[] { "English", "Español", "Français", "Deutsch", "Português", "Italiano" }, Notify = false)]
    public static void SetLanguage()
    {
        int index = Mathf.Clamp(ButtonManager.GetButton("Overlay Language")?.OptionIndex ?? 0, 0, Codes.Length - 1);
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
        Language = entries == null ? "en" : code;
        Changed?.Invoke();
    }

    public static string T(string text) => entries != null && !string.IsNullOrEmpty(text) && entries.TryGetValue(text, out var value) ? value : text;
    public static string UI(string text) => T(text);
    public static string Board(string text) => T(text);
}
