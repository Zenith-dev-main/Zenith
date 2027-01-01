// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Newtonsoft.Json;
using UnityEngine;
using Zenith.Mods.Settings;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

internal static class MenuPreferences
{
    [Serializable]
    private sealed class Options
    {
        public string[] Names = Array.Empty<string>();
        public string[] Values = Array.Empty<string>();
        public PalmSettings? LeftPalm, RightPalm;
        public PalmPose? LeftDefault, RightDefault;
        public int[]? FlowStart, FlowEnd;
        public bool AlignmentDefaulted;
    }

    private static readonly string[] Names =
    {
        "VR Menu Opening", "Trolling Pose Speed", "Trolling Pose Intensity", "Pose Arm Length",
        "Receive Head Pats", "Menu Font", "Menu Language", "Auto Translate Boards", "Show FPS", "Show Controls", "Menu Hand", "Menu Alignment", "Menu Size", "Array List", "GUI Input", "HTC Wand Mode",
        "Text Style", "Text Style Scope", "Rot Level", "Behavior Rot", "Rot Fly", "Rot Speed Boost", "Rot Platforms", "Rot Low Gravity", "Rot Grappling Hooks", "Rot Holdables",
        "Array List Style", "Array List Side", "Array List FPS", "Array List Performance", "Array List Page Buttons", "Array List Rows",
        "Flow Fill", "Flow Gradient", "Flow Start Color", "Flow End Color", "Flow Color Strength", "Flow Opacity", "Flow Animation", "Flow RGB", "Flow RGB Speed",
        "Close GUI Input", "Canvas Notifications", "Desktop Keyboard", "Remember Last Category", "Click Sounds",
        "Click Vibrations", "Favorite Input", "Gun Hand", "Soundboard Bind Input", "Button Help", "Soundboard Text Scrolling", "Soundboard Scroll Speed",
        "Modded Tag Guard", "Tag Method", "Sound Pack", "Click Sound", "Click Volume", "Menu Open Sound", "Open Sound", "Open Volume", "Notification FX",
        "Keyboard Style", "Keyboard Placement", "Keyboard Size", "Keyboard Language", "Keyboard Keys", "Keyboard Spacing", "Keyboard Numbers",
        "Jarvis Provider", "ChudGPT Model", "Jarvis Activation", "Jarvis Input", "Jarvis Wake Word", "Jarvis Voice", "Jarvis Volume",
        "Jarvis Spoken Replies", "Jarvis Notifications", "Jarvis Menu Controls", "Jarvis Dictate Notifications",
        "Jarvis Listening Time", "Jarvis Silence Time", "Jarvis Recognition", "Jarvis Speech Input"
    };

    private static string? LastSaved;
    private static bool Loading;
    internal static bool PlacementSaved { get; private set; }
    private static bool TagMethodSaved, TagGuardSaved, WandSaved, FontSaved, HeadPatsSaved, FavoriteSaved, VROpenSaved;
    private static readonly HashSet<string> SavedArrayOptions = new(StringComparer.Ordinal);
    internal static bool LanguageSaved { get; private set; }
    internal static bool PreferLocalOption(string name, bool newerPreferences) => name == "Menu Alignment" || newerPreferences &&
        (VROpenSaved && name == "VR Menu Opening" || FavoriteSaved && name == "Favorite Input" || HeadPatsSaved && name == "Receive Head Pats" || FontSaved && name == "Menu Font" || LanguageSaved && name == "Menu Language" || TagMethodSaved && name == "Tag Method" || TagGuardSaved && name == "Modded Tag Guard" || WandSaved && name == "HTC Wand Mode" || SavedArrayOptions.Contains(name) ||
         name is "Text Style" or "Text Style Scope" or "Behavior Rot" || name.StartsWith("Rot ", StringComparison.Ordinal) ||
         PlacementSaved && name is "Menu Hand" or "Menu Alignment" or "Menu Size");
    internal static PalmSettings LeftPalm { get; private set; } = new();
    internal static PalmSettings RightPalm { get; private set; } = new();
    internal static PalmSettings CurrentPalm => MenuSettings.RightPalm ? RightPalm : LeftPalm;
    internal static PalmPose? LeftDefault, RightDefault;
    internal static PalmPose? CurrentDefault => MenuSettings.RightPalm ? RightDefault : LeftDefault;
    internal static string CurrentName(string name) => name == "Menu Position" ? "Menu Alignment" : string.Equals(name, "Forzone", StringComparison.OrdinalIgnoreCase) ? "Frozone" : name;
    internal static string CurrentValue(string name, string value) => name == "Menu Position" && value == "Align to Palm" && PlacementSaved ? "Pos Alignment" : value;

    internal static void ResetPalm()
    {
        if (MenuSettings.RightPalm) RightPalm = new();
        else LeftPalm = new();
    }

    private static PalmSettings LoadPalm(PalmSettings? palm)
    {
        palm ??= new();
        if (palm.Size == 0) palm.Size = 1;
        palm.Normalize();
        return palm;
    }

    internal static void Load()
    {
        Loading = true;
        SavedArrayOptions.Clear();
        LanguageSaved = PlacementSaved = TagMethodSaved = TagGuardSaved = WandSaved = FontSaved = HeadPatsSaved = FavoriteSaved = VROpenSaved = false;
        try
        {
            var file = new FileInfo(FileManager.SettingsPath);
            if (!file.Exists || file.Length > 16384) return;
            LastSaved = File.ReadAllText(file.FullName);
            var saved = JsonConvert.DeserializeObject<Options>(LastSaved, new JsonSerializerSettings { MaxDepth = 8, TypeNameHandling = TypeNameHandling.None });
            if (saved?.Names == null || saved.Values == null || saved.Names.Length != saved.Values.Length) return;
            PlacementSaved = saved.LeftPalm != null && saved.RightPalm != null;
            ArraySettings.LoadColors(saved.FlowStart, saved.FlowEnd);
            LeftDefault = saved.LeftDefault?.Valid() == true ? saved.LeftDefault : null;
            RightDefault = saved.RightDefault?.Valid() == true ? saved.RightDefault : null;
            LeftPalm = LoadPalm(saved.LeftPalm);
            RightPalm = LoadPalm(saved.RightPalm);
            bool legacyKeyboard = !saved.Names.Contains("Keyboard Style");
            foreach (string name in Names)
            {
                if (name == "Menu Alignment" && !saved.AlignmentDefaulted) continue;
                if (legacyKeyboard && name == "Desktop Keyboard") continue;
                int index = Array.IndexOf(saved.Names, name);
                if (index < 0 && name == "Menu Alignment") index = Array.IndexOf(saved.Names, "Menu Position");
                var button = ButtonManager.GetButton(name);
                if (index < 0 || button == null) continue;
                string value = CurrentValue(saved.Names[index], saved.Values[index]);
                if (button.Type == ButtonType.Toggle && bool.TryParse(value, out bool enabled))
                {
                    ButtonManager.SetEnabled(button, enabled);
                    if (name == "Modded Tag Guard" && button.Enabled == enabled) TagGuardSaved = true;
                    if (name == "VR Menu Opening" && button.Enabled == enabled) VROpenSaved = true;
                    if (name == "HTC Wand Mode" && button.Enabled == enabled) WandSaved = true;
                    if (button.Enabled == enabled) RememberArrayOption(name);
                }
                if (button.Type != ButtonType.Option) continue;
                int option = Array.IndexOf(button.Attribute.Options, value);
                if (option >= 0)
                {
                    ButtonManager.ChangeOption(button, option - button.OptionIndex);
                    if (name == "Menu Language" && button.OptionIndex == option) LanguageSaved = true;
                    if (name == "Favorite Input" && button.OptionIndex == option) FavoriteSaved = true;
                    if (name == "Menu Font" && button.OptionIndex == option) FontSaved = true;
                    if (name == "Receive Head Pats" && button.OptionIndex == option) HeadPatsSaved = true;
                    if (name == "Tag Method" && button.OptionIndex == option) TagMethodSaved = true;
                    if (button.OptionIndex == option) RememberArrayOption(name);
                }
            }
        }
        catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Could not load preferences: {ex.Message}"); }
        finally { Loading = false; }
    }

    internal static void Save()
    {
        if (Loading || ButtonManager.Restoring) return;
        try
        {
            var saved = new Options
            {
                Names = Names, Values = new string[Names.Length], LeftPalm = LeftPalm, RightPalm = RightPalm,
                LeftDefault = LeftDefault, RightDefault = RightDefault, FlowStart = ArraySettings.StartRgb, FlowEnd = ArraySettings.EndRgb,
                AlignmentDefaulted = true
            };
            for (int i = 0; i < Names.Length; i++)
            {
                var button = ButtonManager.GetButton(Names[i]);
                if (button != null) saved.Values[i] = button.Type == ButtonType.Toggle ? button.Enabled.ToString() : button.Option;
            }
            string json = JsonConvert.SerializeObject(saved, Formatting.Indented);
            if (json == LastSaved) return;
            string path = FileManager.SettingsPath;
            Directory.CreateDirectory(FileManager.RootFolder);
            File.WriteAllText(path + ".tmp", json);
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
            LastSaved = json;
            foreach (string name in Names) RememberArrayOption(name);
            PlacementSaved = true;
            LanguageSaved = ButtonManager.GetButton("Menu Language") != null;
            FavoriteSaved = ButtonManager.GetButton("Favorite Input") != null;
            FontSaved = ButtonManager.GetButton("Menu Font") != null;
            HeadPatsSaved = ButtonManager.GetButton("Receive Head Pats") != null;
            TagGuardSaved = ButtonManager.GetButton("Modded Tag Guard") != null;
            TagMethodSaved = ButtonManager.GetButton("Tag Method") != null;
            VROpenSaved = ButtonManager.GetButton("VR Menu Opening") != null;
            WandSaved = ButtonManager.GetButton("HTC Wand Mode") != null;
        }
        catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Could not save preferences: {ex.Message}"); }
    }

    private static void RememberArrayOption(string name)
    {
        if (name.StartsWith("Array List", StringComparison.Ordinal) || name.StartsWith("Flow ", StringComparison.Ordinal)) SavedArrayOptions.Add(name);
    }
}
