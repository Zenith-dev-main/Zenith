using UnityEngine;
using Zenith.Core;
using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Mods.Settings;

public static class MenuDesignSettings
{
    [Serializable]
    private sealed class Preference
    {
        public string Design = "OG";
    }

    private static string SavePath => Path.Combine(FileManager.RootFolder, "menu-design.json");

    internal static void Initialize()
    {
        var button = ButtonManager.GetButton("Menu Design");
        if (button == null) return;
        button.Attribute.Options = MenuDesigns.Names;
        int selected = 0;
        try
        {
            if (File.Exists(SavePath) && new FileInfo(SavePath).Length <= 4096)
            {
                var saved = JsonUtility.FromJson<Preference>(File.ReadAllText(SavePath));
                selected = Mathf.Max(0, Array.IndexOf(button.Attribute.Options, saved?.Design));
            }
        }
        catch (Exception ex) { Debug.LogWarning("[Zenith] Could not load menu design: " + ex.GetType().Name); }
        button.OptionIndex = selected;
        Apply(selected);
    }

    [MenuButton("Menu Design", ButtonType.Option, Category = "Settings", Order = 10, Options = new[] { "OG", "Frame", "ChudOS" }, RememberState = false, Notify = false, Description = "Switch the menu's shape and navigation. Color themes stay separate. Saves automatically.")]
    public static void Select()
    {
        Apply(ButtonManager.GetButton("Menu Design")?.OptionIndex ?? 0);
        if (ButtonManager.Restoring) return;
        try
        {
            Directory.CreateDirectory(FileManager.RootFolder);
            string temp = SavePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(new Preference { Design = MenuDesigns.Current.Name }, true));
            if (File.Exists(SavePath)) File.Replace(temp, SavePath, null);
            else File.Move(temp, SavePath);
        }
        catch (Exception ex) { Debug.LogWarning("[Zenith] Could not save menu design: " + ex.GetType().Name); }
    }

    private static void Apply(int index)
    {
        MenuDesigns.Select(index);
        Core.Main.ButtonPageLimit = MenuLayout.PageSize(MenuThemes.Layout);
        CategoryManager.SetPageLimit(Core.Main.ButtonPageLimit);
        Core.Main.RequestRefresh();
    }
}
