// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using ButtonData = Zenith.Core.Managers.ButtonManager.ButtonData;

namespace Zenith.Core.Managers;

public static class CategoryManager
{
    public const string Home = "Home";
    public const string EnabledMods = "Enabled Mods";
    public const string Favorites = "Favorites";
    public const string RecentlyUsed = "Recently Used";
    private const int RecentLimit = 20;
    private static readonly List<ButtonData> Recent = new();
    private static ButtonData[] recentView = Array.Empty<ButtonData>();
    public const string Main = "Main";
    private static readonly string[] DefaultOrder = { Main, EnabledMods, Favorites, RecentlyUsed, "Safety", "Movement", "Player", "Rig", "Visual", "Shaders", "Weather", "Fun", "Spammers", "Overpowered", "Holdables", "Room", "Soundboard", "Macros", "Detected", "Settings" };
    private static readonly List<string> Categories = new();
    private static int SettingsPage, SettingsLimit;
    private static readonly Dictionary<string, List<ButtonData>> Groups = new(StringComparer.OrdinalIgnoreCase);

    public static string CurrentCategory { get; private set; } = Home;
    public static int PageNumber { get; private set; }
    public static int PageLimit = 5;
    private static int GroupLimit => Mathf.Max(1, PageLimit - (SettingsGroups.Position != null ? 1 : 0));
    private static int Limit => IsSettingsRoot ? GroupLimit : Mathf.Max(1, PageLimit - MenuDesigns.BackSlots(IsSettingsGroup, Zenith.Mods.Settings.MenuThemes.Layout));
    public static bool IsHome => !SearchManager.Active && CurrentCategory == Home;
    internal static bool IsSettingsRoot => !SearchManager.Active && CurrentCategory == SettingsGroups.Root;
    internal static bool IsSettingsGroup => !SearchManager.Active && SettingsGroups.IsGroup(CurrentCategory);
    internal static string CategoryLabel => SettingsGroups.Name(CurrentCategory);
    public static bool IsSearching => SearchManager.Active && SearchManager.Query.Length > 0;
    public static event Action? OnPageChanged;

    internal static bool IsReserved(string name) => string.IsNullOrWhiteSpace(name) ||
        string.Equals(name, Home, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, EnabledMods, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, Favorites, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, RecentlyUsed, StringComparison.OrdinalIgnoreCase);

    private static string RecentPath => Path.Combine(FileManager.RootFolder, "recently-used.txt");
    private static bool IsMod(ButtonData button) =>
        !string.Equals(button.Category, "Settings", StringComparison.OrdinalIgnoreCase);

    private static void LoadRecent()
    {
        Recent.Clear();
        try
        {
            if (!File.Exists(RecentPath) || new FileInfo(RecentPath).Length > 262144) return;
            foreach (string name in File.ReadLines(RecentPath))
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                var button = ButtonManager.GetButton(MenuPreferences.CurrentName(name));
                if (button == null || !IsMod(button) || Recent.Contains(button)) continue;
                Recent.Add(button);
                if (Recent.Count == RecentLimit) break;
            }
        }
        catch (Exception ex) { Debug.LogWarning($"[Zenith] Could not load recent mods: {ex.Message}"); }
    }

    internal static void RecordUse(ButtonData button)
    {
        if (!IsMod(button) || (Recent.Count > 0 && Recent[0] == button)) return;
        Recent.Remove(button);
        Recent.Insert(0, button);
        if (Recent.Count > RecentLimit) Recent.RemoveAt(RecentLimit);
        try
        {
            Directory.CreateDirectory(FileManager.RootFolder);
            string temporary = RecentPath + ".tmp";
            File.WriteAllLines(temporary, Recent.Select(b => b.Name));
            if (File.Exists(RecentPath)) File.Replace(temporary, RecentPath, null);
            else File.Move(temporary, RecentPath);
        }
        catch (Exception ex) { Debug.LogWarning($"[Zenith] Could not save recent mods: {ex.Message}"); }
    }

    internal static string GroupName(string category)
    {
        if (string.Equals(category, "Visuals", StringComparison.OrdinalIgnoreCase)) return "Visual";
        if (string.Equals(category, "OP", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(category, "Overpowered", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(category, "Overpowerd", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(category, "Overpoewrd", StringComparison.OrdinalIgnoreCase)) return "Overpowered";
        return category;
    }

    public static void Initialize()
    {
        Groups.Clear();
        recentView = Array.Empty<ButtonData>();
        Categories.Clear();
        foreach (var button in ButtonManager.Buttons)
        {
            string category = GroupName(button.Category);
            if (!Groups.TryGetValue(category, out var group))
                Groups.Add(category, group = new());
            group.Add(button);
        }
        var player = ButtonManager.GetButton("SB Control");
        if (player != null && player.Category != Main && Groups.TryGetValue(Main, out var main)) main.Insert(0, player);
        var macros = ButtonManager.GetButton("Macros GUI");
        if (macros != null && macros.Category != "Macros" && Groups.TryGetValue("Macros", out var tools)) tools.Add(macros);
        if (Groups.TryGetValue("Shaders", out var shaders))
        {
            var controls = new[] { "Shader Preset", "Shader Effects", "Shader Preset Quality", "Shader Strength", "VR Stylized Effects", "Reload Shader Packs", "Reset Graphics" }
                .Select(ButtonManager.GetButton).Where(b => b != null).Cast<ButtonData>().ToArray();
            shaders.InsertRange(1, controls);
        }
        foreach (string name in DefaultOrder)
            if (name == EnabledMods || name == Favorites || name == RecentlyUsed || name == "Detected" || Groups.ContainsKey(name)) Categories.Add(name);
        foreach (string name in ButtonManager.GetCategories())
            if (!Categories.Contains(name, StringComparer.OrdinalIgnoreCase))
                Categories.Add(name);

        SettingsGroups.Initialize();
        FavoritesManager.Load();
        LoadRecent();
        ButtonManager.OnButtonsChanged -= UpdateSearch;
        ButtonManager.OnButtonsChanged += UpdateSearch;
        ButtonManager.OnEnabledModsChanged -= RefreshEnabled;
        ButtonManager.OnEnabledModsChanged += RefreshEnabled;
        Back();
    }

    private static IReadOnlyList<ButtonData> CurrentButtons
    {
        get
        {
            if (SearchManager.Active) return SearchManager.Results;
            if (IsSettingsRoot) return Array.Empty<ButtonData>();
            if (CurrentCategory == EnabledMods) return ButtonManager.EnabledMods;
            if (CurrentCategory == Favorites) return FavoritesManager.Buttons;
            if (CurrentCategory == RecentlyUsed) return recentView;
            if (SettingsGroups.IsGroup(CurrentCategory)) return SettingsGroups.Buttons(CurrentCategory);
            return Groups.TryGetValue(CurrentCategory, out var group) ? group : Array.Empty<ButtonData>();
        }
    }

    public static int TotalPages
    {
        get
        {
            int count = IsHome ? Categories.Count : IsSettingsRoot ? SettingsGroups.Names.Count : CurrentButtons.Count;
            return Mathf.Max(1, (count + Limit - 1) / Limit);
        }
    }

    public static IReadOnlyList<string> GetVisibleCategories() => (IsSettingsRoot ? SettingsGroups.Names : Categories).Skip(PageNumber * Limit).Take(Limit).ToList();
    public static IReadOnlyList<ButtonData> GetVisibleButtons() => CurrentButtons.Skip(PageNumber * Limit).Take(Limit).ToList();

    public static bool IsFavorite(ButtonData button) => FavoritesManager.Contains(button);
    public static void ToggleFavorite(ButtonData button)
    {
        if (ButtonManager.GetButton(button.Name) != button) return;
        FavoritesManager.Toggle(button);
        Refresh();
    }

    private static void UpdateSearch()
    {
        if (!SearchManager.Active) return;
        SearchManager.Rebuild();
        Refresh();
    }

    private static void RefreshEnabled()
    {
        if (!SearchManager.Active && CurrentCategory == EnabledMods) Refresh();
    }

    private static void Refresh()
    {
        PageNumber = Mathf.Clamp(PageNumber, 0, TotalPages - 1);
        OnPageChanged?.Invoke();
    }

    internal static bool ConfirmingDetected { get; private set; }
    private static int detectedPage;

    internal static void ConfirmDetected(bool enter)
    {
        if (!ConfirmingDetected) return;
        ConfirmingDetected = false;
        if (enter) Enter("Detected", detectedPage);
        else OnPageChanged?.Invoke();
    }

    public static void Open(string category, int page = 0)
    {
        if (string.Equals(category, "Detected", StringComparison.OrdinalIgnoreCase))
        {
            detectedPage = page;
            ConfirmingDetected = true;
            if (SearchManager.Typing) SearchManager.Blur();
            MenuFeedback.Warning();
            OnPageChanged?.Invoke();
            return;
        }
        Enter(category, page);
    }

    private static void Enter(string category, int page)
    {
        category = GroupName(category);
        string? found = Categories.FirstOrDefault(c => string.Equals(c, category, StringComparison.OrdinalIgnoreCase));
        if (found == null && SettingsGroups.IsGroup(category)) found = category;
        if (found == null) return;
        if (SettingsGroups.IsGroup(found))
        {
            SettingsPage = IsSettingsRoot ? PageNumber : SettingsGroups.IndexOf(found) / GroupLimit;
            SettingsLimit = GroupLimit;
        }
        SearchManager.Close();
        ConfirmingDetected = false;
        CurrentCategory = found;

        if (found == RecentlyUsed) recentView = Recent.ToArray();
        PageNumber = Mathf.Clamp(page, 0, TotalPages - 1);
        OnPageChanged?.Invoke();
    }

    public static void GoHome() => Back();
    internal static void OpenSettings()
    {
        int page = 0;
        if (IsSettingsGroup) page = SettingsLimit == GroupLimit ? SettingsPage : SettingsGroups.IndexOf(CurrentCategory) / GroupLimit;
        Open(SettingsGroups.Root, page);
    }
    public static void Back() { ConfirmingDetected = false; SearchManager.Close(); CurrentCategory = Home; PageNumber = 0; OnPageChanged?.Invoke(); }
    public static void SearchChanged() { PageNumber = 0; OnPageChanged?.Invoke(); }
    public static void SetPageLimit(int limit) { PageLimit = Mathf.Clamp(limit, 1, 12); Refresh(); }
    public static void NextPage()
    {
        if (ConfirmingDetected) return;
        if (TotalPages > 1) MenuFeedback.Play();
        PageNumber = (PageNumber + 1) % TotalPages;
        OnPageChanged?.Invoke();
    }

    public static void PreviousPage()
    {
        if (ConfirmingDetected) return;
        if (TotalPages > 1) MenuFeedback.Back();
        PageNumber = (PageNumber + TotalPages - 1) % TotalPages;
        OnPageChanged?.Invoke();
    }
}
