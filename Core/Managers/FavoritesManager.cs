// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Stuff;
using ButtonData = Zenith.Core.Managers.ButtonManager.ButtonData;

namespace Zenith.Core.Managers;

internal static class FavoritesManager
{
    [Serializable]
    private sealed class FavoritesFile
    {
        public string[] Names = Array.Empty<string>();
    }

    private static string SavePath => Path.Combine(FileManager.RootFolder, "favorites.json");
    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase);
    internal static IReadOnlyList<ButtonData> Buttons { get; private set; } = Array.Empty<ButtonData>();
    internal static bool Contains(ButtonData button) => Names.Contains(button.Name);

    internal static void Load()
    {
        Names.Clear();
        try
        {
            if (File.Exists(SavePath) && new FileInfo(SavePath).Length <= 262144)
            {
                var saved = JsonUtility.FromJson<FavoritesFile>(File.ReadAllText(SavePath));
                foreach (string name in saved?.Names ?? Array.Empty<string>())
                    if (!string.IsNullOrWhiteSpace(name) && ButtonManager.GetButton(MenuPreferences.CurrentName(name)) is { } button) Names.Add(button.Name);
            }
        }
        catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Could not load favorites: {ex.Message}"); }
        Buttons = ButtonManager.Buttons.Where(Contains).ToArray();
    }

    internal static void Toggle(ButtonData button)
    {
        if (!Names.Add(button.Name)) Names.Remove(button.Name);
        Buttons = ButtonManager.Buttons.Where(Contains).ToArray();
        try
        {
            Directory.CreateDirectory(FileManager.RootFolder);
            var saved = new FavoritesFile { Names = Buttons.Select(b => b.Name).ToArray() };
            string temporary = SavePath + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(saved, true));
            if (File.Exists(SavePath)) File.Replace(temporary, SavePath, null);
            else File.Move(temporary, SavePath);
        }
        catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Could not save favorites: {ex.Message}"); }
    }
}
