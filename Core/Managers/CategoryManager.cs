using UnityEngine;
using ButtonData = Zenith.Core.Managers.ButtonManager.ButtonData;

namespace Zenith.Core.Managers;

public static class CategoryManager
{
    public const string Home = "Home";
    public const string EnabledMods = "Enabled Mods";
    public const string Favorites = "Favorites";
    public const string Main = "Main";
    public const string Placeholder1 = "Placeholder 1";
    public const string Placeholder2 = "Placeholder 2";
    private static readonly string[] DefaultOrder = { Main, EnabledMods, Favorites, "Soundboard", "Settings", Placeholder1, Placeholder2 };
    private static readonly List<string> Categories = new();
    private static readonly Dictionary<string, List<ButtonData>> Groups = new(StringComparer.OrdinalIgnoreCase);

    public static string CurrentCategory { get; private set; } = Home;
    public static int PageNumber { get; private set; }
    public static int PageLimit = 5;
    private static int Limit => Mathf.Max(1, PageLimit);
    public static bool IsHome => !SearchManager.Active && CurrentCategory == Home;
    public static event Action? OnPageChanged;

    internal static bool IsReserved(string name) => string.IsNullOrWhiteSpace(name) ||
        string.Equals(name, Home, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, EnabledMods, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, Favorites, StringComparison.OrdinalIgnoreCase);

    public static void Initialize()
    {
        Groups.Clear();
        Categories.Clear();
        Groups.Add(Placeholder1, new());
        Groups.Add(Placeholder2, new());
        foreach (var button in ButtonManager.Buttons)
        {
            if (!Groups.TryGetValue(button.Category, out var group))
                Groups.Add(button.Category, group = new());
            group.Add(button);
        }
        var player = ButtonManager.GetButton("SB Control");
        if (player != null && player.Category != Main && Groups.TryGetValue(Main, out var main)) main.Insert(0, player);
        foreach (string name in DefaultOrder)
            if (name == EnabledMods || name == Favorites || Groups.ContainsKey(name)) Categories.Add(name);
        foreach (string name in ButtonManager.GetCategories())
            if (!Categories.Contains(name, StringComparer.OrdinalIgnoreCase))
                Categories.Add(name);

        FavoritesManager.Load();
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
            if (CurrentCategory == EnabledMods) return ButtonManager.EnabledMods;
            if (CurrentCategory == Favorites) return FavoritesManager.Buttons;
            return Groups.TryGetValue(CurrentCategory, out var group) ? group : Array.Empty<ButtonData>();
        }
    }

    public static int TotalPages
    {
        get
        {
            int count = IsHome ? Categories.Count : CurrentButtons.Count;
            return Mathf.Max(1, (count + Limit - 1) / Limit);
        }
    }

    public static IReadOnlyList<string> GetVisibleCategories() => Categories.Skip(PageNumber * Limit).Take(Limit).ToList();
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

    public static void Open(string category)
    {
        string? found = Categories.FirstOrDefault(c => string.Equals(c, category, StringComparison.OrdinalIgnoreCase));
        if (found == null) return;
        SearchManager.Close();
        CurrentCategory = found;
        PageNumber = 0;
        OnPageChanged?.Invoke();
    }

    public static void Back() { SearchManager.Close(); CurrentCategory = Home; PageNumber = 0; OnPageChanged?.Invoke(); }
    public static void SearchChanged() { PageNumber = 0; OnPageChanged?.Invoke(); }
    public static void SetPageLimit(int limit) { PageLimit = Mathf.Clamp(limit, 1, 12); Refresh(); }
    public static void NextPage() { PageNumber = (PageNumber + 1) % TotalPages; OnPageChanged?.Invoke(); }
    public static void PreviousPage() { PageNumber = (PageNumber + TotalPages - 1) % TotalPages; OnPageChanged?.Invoke(); }
}
