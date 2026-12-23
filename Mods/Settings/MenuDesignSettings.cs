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
        public string Backing = "Solid";
    }

    internal static bool SolidBacking { get; private set; } = true;

    private static string SavePath => Path.Combine(FileManager.RootFolder, "menu-design.json");

    internal static void Initialize()
    {
        var button = ButtonManager.GetButton("Menu Design");
        if (button == null) return;
        button.Attribute.Options = MenuDesigns.Names;
        int selected = 0;
        SolidBacking = true;
        try
        {
            if (File.Exists(SavePath) && new FileInfo(SavePath).Length <= 4096)
            {
                var saved = JsonUtility.FromJson<Preference>(File.ReadAllText(SavePath));
                selected = Mathf.Max(0, Array.IndexOf(button.Attribute.Options, saved?.Design));
                SolidBacking = saved?.Backing != "Thin";
            }
        }
        catch (Exception ex) { Debug.LogWarning("[Zenith] Could not load menu design: " + ex.GetType().Name); }
        var backing = ButtonManager.GetButton("Menu Backing");
        if (backing != null) backing.OptionIndex = SolidBacking ? 0 : 1;
        button.OptionIndex = selected;
        Apply(selected);
    }

    [MenuButton("Menu Design", ButtonType.Option, Category = "Settings", Order = 10, Options = new[] { "OG", "Frame", "ChudOS" }, RememberState = false, Notify = false, Description = "Switch the menu's shape and navigation. Color themes stay separate. Saves automatically.")]
    public static void Select()
    {
        Apply(ButtonManager.GetButton("Menu Design")?.OptionIndex ?? 0);
        Save();
    }

    [MenuButton("Menu Backing", ButtonType.Option, Category = "Settings", Order = 11, Options = new[] { "Solid", "Thin" }, RememberState = false, Notify = false, Description = "Solid adds thickness and rear branding. Thin removes the shell and rear branding. Saves automatically.")]
    public static void Backing()
    {
        SolidBacking = ButtonManager.GetButton("Menu Backing")?.OptionIndex != 1;
        Core.Main.RequestRefresh();
        Save();
    }

    private static void Save()
    {
        if (ButtonManager.Restoring) return;
        try
        {
            Directory.CreateDirectory(FileManager.RootFolder);
            string temp = SavePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(new Preference { Design = MenuDesigns.Current.Name, Backing = SolidBacking ? "Solid" : "Thin" }, true));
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
