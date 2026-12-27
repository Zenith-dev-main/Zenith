// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

internal static class MenuTextStyle
{
    private static readonly Dictionary<string, string> cache = new(StringComparer.Ordinal);
    private static readonly char[] markup = { '<', '>', '\n', '\r' };
    private static readonly Dictionary<string, string> rotten = new(StringComparer.Ordinal)
    {
        ["Enabled Mods"] = "Still Running", ["Recently Used"] = "Cached Decisions",
        ["Shaders"] = "Rendering Questionably", ["Reset Appearance"] = "Undo The Damage",
        ["Movement"] = "Locomotion.old", ["Visual"] = "Pixels Pending", ["Soundboard"] = "Audio Archaeology"
    };
    private static int revision = -1;
    internal static int Mode => ButtonManager.GetButton("Text Style")?.OptionIndex ?? 0;

    [MenuButton("Text Style", ButtonType.Option, Category = "Settings", Order = 38, Notify = false,
        Options = new[] { "Normal", "Furry", "Pirate", "Robot", "British", "Reversed", "Alternating", "UwU", "Code Rot" })]
    public static void Changed()
    {
        cache.Clear();
        AGUI.ArrayListGUI.Invalidate();
        SearchManager.RefreshLanguage();
        Main.RequestRefresh();
    }
    [MenuButton("Text Style Scope", ButtonType.Option, Category = "Settings", Order = 39, Notify = false,
        Options = new[] { "Labels", "Labels & Categories" })]
    public static void ScopeChanged() => Changed();
    [MenuButton("Reset Text Style", ButtonType.Press, Category = "Settings", Order = 40, Notify = false)]
    public static void Reset()
    {
        if (ButtonManager.GetButton("Text Style") is { } style) ButtonManager.SetOption(style, 0);
        Changed();
    }
    internal static bool Protected(string key) => key.StartsWith("Rot ", StringComparison.Ordinal) || key.StartsWith("Code Rot", StringComparison.Ordinal) ||
        key.StartsWith("Text Style", StringComparison.Ordinal) || key.StartsWith("Reset Text", StringComparison.Ordinal) || key.StartsWith("Back", StringComparison.Ordinal) ||
        key is "Home" or "Close" or "Search" or "Settings" or "Safety" or "Detected" or "Behavior Rot" or "Shuffle Affected Mods" or "Yes" or "No" or "Disable All Mods" or "Leave Room";

    internal static string Format(string text, string key, bool category = false)
    {
        if (string.IsNullOrEmpty(text) || Protected(key) || text.Length > 160 || text.IndexOfAny(markup) >= 0) return text;
        if (category && ButtonManager.GetButton("Text Style Scope")?.OptionIndex != 1 && !CodeRot.TextEvent) return text;
        int mode = CodeRot.TextEvent ? CodeRot.TextMode : Mode;
        if (mode == 0 || TranslationManager.Language != "en" && mode is not (3 or 5 or 6 or 8)) return text;
        int current = CodeRot.Revision * 16 + mode;
        if (revision != current) { cache.Clear(); revision = current; }
        if (cache.TryGetValue(text, out string? value)) return value;
        value = Transform(text, key, mode);
        if (cache.Count >= 2048) cache.Clear();
        cache[text] = value;
        return value;
    }
    private static string Transform(string text, string key, int mode)
    {
        switch (mode)
        {
            case 1: return Cute(text);
            case 2: return "Arr, " + text + "!";
            case 3: return text.ToUpperInvariant().Replace(' ', '_');
            case 4: return text + ", mate";
            case 5:
                var positions = StringInfo.ParseCombiningCharacters(text);
                var reverse = new StringBuilder(text.Length);
                for (int i = positions.Length - 1; i >= 0; i--)
                    reverse.Append(text, positions[i], (i + 1 < positions.Length ? positions[i + 1] : text.Length) - positions[i]);
                return reverse.ToString();
            case 6:
                var mixed = new StringBuilder(text.Length);
                var elements = StringInfo.GetTextElementEnumerator(text);
                bool upper = false;
                while (elements.MoveNext())
                {
                    string element = elements.GetTextElement();
                    mixed.Append(upper ? element.ToUpperInvariant() : element.ToLowerInvariant());
                    if (char.IsLetter(element, 0)) upper = !upper;
                }
                return mixed.ToString();
            case 7: return Cute(text) + " >w<";
            case 8:
                if (rotten.TryGetValue(key, out string? replacement)) return replacement;
                return CodeRot.Level switch { 0 => text.Replace(' ', '_'), 1 => text + " [DEPRECATED]", _ => text.ToUpperInvariant().Replace(' ', '_') + ".old" };
            default: return text;
        }
    }
    private static string Cute(string text) => text.Replace('r', 'w').Replace('l', 'w').Replace('R', 'W').Replace('L', 'W');
}
