// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Newtonsoft.Json;
using UnityEngine;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

public static partial class FileManager
{
    public static string MenuStatePath => Path.Combine(RootFolder, "menu-state.json");
    private static bool MenuStateLoaded;

    public sealed class SavedMenuState
    {
        public int SchemaVersion;
        public List<SavedButton> Buttons = new();
    }

    public sealed class SavedButton
    {
        public string Name = "";
        public bool? Enabled;
        public string? Option;
    }

    private static bool CanSave(ButtonManager.ButtonData button) =>
        button.Attribute.RememberState && button.Type != ButtonType.Press &&
        !string.Equals(button.Category, "Detected", StringComparison.OrdinalIgnoreCase);

    public static void SaveMenuState()
    {
        if (!ButtonManager.Initialized || ButtonManager.Restoring) return;
        try
        {
            var state = new SavedMenuState { SchemaVersion = 1 };
            foreach (var button in ButtonManager.Buttons)
            {
                if (!CanSave(button)) continue;
                var saved = new SavedButton { Name = button.Name };
                if (button.Type == ButtonType.Option) saved.Option = button.Option;
                else saved.Enabled = button.Enabled;
                state.Buttons.Add(saved);
            }
            if (state.Buttons.Count == 0) return;

            Directory.CreateDirectory(RootFolder);
            string temp = MenuStatePath + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(state, Formatting.Indented));
            if (File.Exists(MenuStatePath)) File.Replace(temp, MenuStatePath, null);
            else File.Move(temp, MenuStatePath);
            MenuStateLoaded = true;
            MenuFeedback.Confirm();
            NotifyLib.SendNotificationALL("Menu state saved!", 3000);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[{Constantss.GUID}] Save menu state: {ex.Message}");
            NotifyLib.SendWarning("Couldn't save your menu state.", 3500);
        }
    }

    internal static void ResetMenuState() => MenuStateLoaded = false;

    public static void LoadMenuState()
    {
        if (MenuStateLoaded || !ButtonManager.Initialized || !File.Exists(MenuStatePath)) return;
        MenuStateLoaded = true;
        try
        {
            if (new FileInfo(MenuStatePath).Length > 1024 * 1024) throw new InvalidDataException("Menu state is too large.");
            var state = JsonConvert.DeserializeObject<SavedMenuState>(File.ReadAllText(MenuStatePath),
                new JsonSerializerSettings { MaxDepth = 8, TypeNameHandling = TypeNameHandling.None });
            if (state?.SchemaVersion != 1 || state.Buttons == null) throw new InvalidDataException("Invalid or unsupported menu state.");

            var entries = new Dictionary<string, SavedButton>(StringComparer.OrdinalIgnoreCase);
            foreach (var saved in state.Buttons)
                if (saved != null && !string.IsNullOrWhiteSpace(saved.Name)) entries[MenuPreferences.CurrentName(saved.Name)] = saved;

            bool newerPreferences = File.Exists(SettingsPath) && File.GetLastWriteTimeUtc(SettingsPath) > File.GetLastWriteTimeUtc(MenuStatePath);
            int restored = 0;
            ButtonManager.Restoring = true;
            foreach (var button in ButtonManager.Buttons)
            {
                if (button.Type != ButtonType.Option || !CanSave(button) || !entries.TryGetValue(button.Name, out var saved) || saved.Option == null) continue;
                if (MenuPreferences.PreferLocalOption(button.Name, newerPreferences)) continue;
                string value = MenuPreferences.CurrentValue(saved.Name, saved.Option);
                int index = Array.IndexOf(button.Attribute.Options, value);
                if (index >= 0 && ButtonManager.SetOption(button, index)) restored++;
            }
            foreach (var button in ButtonManager.Buttons)
            {
                if (button.Type != ButtonType.Toggle || !CanSave(button) || !entries.TryGetValue(button.Name, out var saved) ||
                    saved.Option != null || !saved.Enabled.HasValue) continue;
                if (MenuPreferences.PreferLocalOption(button.Name, newerPreferences)) continue;
                if (saved.Enabled.Value && Mods.Safety.SessionSafety.Protected(button) && Mods.Safety.SessionSafety.On("Safe State Restore", false)) continue;
                ButtonManager.SetEnabled(button, saved.Enabled.Value);
                if (button.Enabled == saved.Enabled.Value) restored++;
            }
            if (restored > 0) NotifyLib.SendNotificationALL("Saved menu state loaded!", 3000);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[{Constantss.GUID}] Load menu state: {ex.Message}");
            NotifyLib.SendWarning("Couldn't load your saved menu state.", 3500);
        }
        finally { ButtonManager.Restoring = false; }
    }
}
