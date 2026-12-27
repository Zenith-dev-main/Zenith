// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace Zenith.Core.Managers;

public static class SearchManager
{
    private static readonly List<ButtonManager.ButtonData> Matches = new();
    public static string Query { get; private set; } = "";
    public static bool Active { get; private set; }
    public static bool Typing { get; private set; }
    public static bool KeyboardVisible => Typing;
    public static IReadOnlyList<ButtonManager.ButtonData> Results => Matches;

    public static void Toggle()
    {
        if (Typing) { Blur(); return; }
        Active = Typing = true;
        Rebuild();
        CategoryManager.SearchChanged();
    }

    public static void Blur()
    {
        Typing = false;
        if (Query.Length == 0) Active = false;
        CategoryManager.SearchChanged();
    }

    public static void Close() { Active = Typing = false; Query = ""; Matches.Clear(); }
    public static void RefreshLanguage() => Rebuild();
    public static void Key(string value)
    {
        if (!Typing) return;
        if (value == "Done") { Blur(); return; }
        if (value == "Del") { if (Query.Length == 0) return; Query = Query.Substring(0, Query.Length - 1); }
        else if (value == "Clear") Query = "";
        else if (value == "Space") { if (Query.Length >= 32) return; Query += " "; }
        else if (value.Length == 1 && !char.IsControl(value[0]) && !char.IsSurrogate(value[0]) && Query.Length < 32) Query += value.ToLowerInvariant();
        else return;
        Rebuild();
        CategoryManager.SearchChanged();
    }

    private static bool Contains(string? value, string query) => !string.IsNullOrEmpty(value) && CultureInfo.InvariantCulture.CompareInfo.IndexOf(value, query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    internal static void Rebuild()
    {
        Matches.Clear();
        string query = Query.Trim();
        if (!Active || query.Length == 0) return;
        string category = CategoryManager.GroupName(query);
        bool Match(string value) => Contains(value, query) || Contains(TranslationManager.T(value), query) || Contains(MenuTextStyle.Format(TranslationManager.T(value), value), query);
        Predicate<string> optionMatches = Match;
        foreach (var button in ButtonManager.Buttons)
            if (Match(button.Name) || button == SettingsGroups.Position && (Match("Save pos") || Match("Palm Position")) ||
                Match(button.Attribute.Description) || Contains(button.Attribute.Controls, query) ||
                Match(button.Category) || Match(CategoryManager.GroupName(button.Category)) || Match(SettingsGroups.Group(button)) ||
                Contains(CategoryManager.GroupName(button.Category), category) || Array.Exists(button.Attribute.Options, optionMatches)) Matches.Add(button);
    }
}
