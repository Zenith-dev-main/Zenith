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
    }

    private static readonly string[] Names =
    {
        "Menu Language", "Auto Translate Boards", "Show FPS", "Show Controls", "Menu Hand", "Menu Position", "Menu Size", "Array List", "GUI Input",
        "Close GUI Input", "Canvas Notifications", "Desktop Keyboard", "Remember Last Category", "Click Sounds",
        "Click Vibrations", "Gun Hand", "Soundboard Bind Input", "Button Help", "Soundboard Text Scrolling", "Soundboard Scroll Speed",
        "Tag Method", "Sound Pack", "Click Sound", "Click Volume", "Menu Open Sound", "Open Sound", "Open Volume", "Notification FX",
        "Keyboard Style", "Keyboard Placement", "Keyboard Size", "Keyboard Language", "Keyboard Keys", "Keyboard Spacing", "Keyboard Numbers"
    };

    private static string? LastSaved;
    internal static bool PlacementSaved { get; private set; }
    internal static PalmSettings LeftPalm { get; private set; } = new();
    internal static PalmSettings RightPalm { get; private set; } = new();
    internal static PalmSettings CurrentPalm => MenuSettings.RightPalm ? RightPalm : LeftPalm;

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
        try
        {
            var file = new FileInfo(FileManager.SettingsPath);
            if (!file.Exists || file.Length > 16384) return;
            LastSaved = File.ReadAllText(file.FullName);
            var saved = JsonUtility.FromJson<Options>(LastSaved);
            if (saved?.Names == null || saved.Values == null || saved.Names.Length != saved.Values.Length) return;
            PlacementSaved = saved.LeftPalm != null && saved.RightPalm != null;
            LeftPalm = LoadPalm(saved.LeftPalm);
            RightPalm = LoadPalm(saved.RightPalm);
            bool legacyKeyboard = !saved.Names.Contains("Keyboard Style");
            foreach (string name in Names)
            {
                if (legacyKeyboard && name == "Desktop Keyboard") continue;
                int index = Array.IndexOf(saved.Names, name);
                var button = ButtonManager.GetButton(name);
                if (index < 0 || button == null) continue;
                string value = saved.Values[index];
                if (button.Type == ButtonType.Toggle && bool.TryParse(value, out bool enabled)) ButtonManager.SetEnabled(button, enabled);
                if (button.Type != ButtonType.Option) continue;
                int option = Array.IndexOf(button.Attribute.Options, value);
                if (option >= 0) ButtonManager.ChangeOption(button, option - button.OptionIndex);
            }
        }
        catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Could not load preferences: {ex.Message}"); }
    }

    internal static void Save()
    {
        try
        {
            var saved = new Options { Names = Names, Values = new string[Names.Length], LeftPalm = LeftPalm, RightPalm = RightPalm };
            for (int i = 0; i < Names.Length; i++)
            {
                var button = ButtonManager.GetButton(Names[i]);
                if (button != null) saved.Values[i] = button.Type == ButtonType.Toggle ? button.Enabled.ToString() : button.Option;
            }
            string json = JsonUtility.ToJson(saved, true);
            if (json == LastSaved) return;
            string path = FileManager.SettingsPath;
            Directory.CreateDirectory(FileManager.RootFolder);
            File.WriteAllText(path + ".tmp", json);
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
            LastSaved = json;
            PlacementSaved = true;
        }
        catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Could not save preferences: {ex.Message}"); }
    }
}
