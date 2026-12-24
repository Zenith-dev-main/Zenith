using UnityEngine;

namespace Zenith.Core;

internal sealed class MenuDesignProfile
{
    internal readonly string Name;
    internal bool Docked, SearchBar;
    internal string LeaveText = "Leave";
    internal float PanelRadius = 52, RowRadius = 23, Gap = 20;
    internal Rect Panel = new(86, 116, 652, 874), Content = new(122, 350, 580, 590);
    internal Rect Discord = new(86, 0, 94, 86), Leave = new(214, 0, 396, 86), Search = new(644, 0, 94, 86);
    internal Rect Previous = new(0, 366, 72, 374), Next = new(752, 366, 72, 374), Home = new(202, 1028, 420, 92);
    internal int[] Pages = { 5, 7, 3, 8 };
    internal Rect[] Decorations = Array.Empty<Rect>();

    internal MenuDesignProfile(string name) => Name = name;
    internal int PageSize(int layout) => Pages[layout >= 0 && layout < Pages.Length ? layout : 0];

    internal Rect Slot(int index, int layout)
    {
        int columns = layout == 3 ? 2 : 1;
        int rows = PageSize(layout) / columns;
        float gap = !Docked && layout == 1 ? 14 : Gap;
        float width = (Content.width - gap * (columns - 1)) / columns;
        float height = (Content.height - gap * (rows - 1)) / rows;
        return new Rect(Content.x + index % columns * (width + gap), Content.y + index / columns * (height + gap), width, height);
    }
}

internal static class MenuDesigns
{
    internal static readonly MenuDesignProfile[] Profiles =
    {
        new("OG"),
        new("Frame")
        {
            Docked = true, PanelRadius = 28, RowRadius = 18, Gap = 12,
            Panel = new Rect(110, 116, 604, 874), Content = new Rect(136, 340, 552, 610), Leave = new Rect(132, 0, 560, 86),
            Discord = new Rect(110, 1040, 168, 80), Home = new Rect(328, 1040, 168, 80), Search = new Rect(546, 1040, 168, 80),
            Previous = new Rect(0, 220, 96, 680), Next = new Rect(728, 220, 96, 680), Pages = new[] { 8, 10, 4, 8 },
            Decorations = new[]
            {
                new Rect(70, 78, 88, 16), new Rect(70, 78, 16, 80),
                new Rect(666, 78, 88, 16), new Rect(738, 78, 16, 80),
                new Rect(70, 1006, 88, 16), new Rect(70, 942, 16, 80),
                new Rect(666, 1006, 88, 16), new Rect(738, 942, 16, 80),
                new Rect(206, 1006, 412, 16)
            }
        },
        new("ChudOS")
        {
            Docked = true, SearchBar = true, LeaveText = "Disconnect",
            PanelRadius = 8, RowRadius = 5, Gap = 20,
            Panel = new Rect(86, 0, 652, 1120), Content = new Rect(122, 434, 580, 536),
            Leave = new Rect(122, 24, 474, 88), Discord = new Rect(616, 24, 86, 88),
            Search = new Rect(122, 340, 580, 74),
            Previous = new Rect(122, 1028, 100, 72), Home = new Rect(242, 1028, 340, 72), Next = new Rect(602, 1028, 100, 72),
            Pages = new[] { 4, 6, 3, 8 }
        }
    };

    internal static int BackSlots(bool settingsGroup, int layout) => Current.Docked && settingsGroup ? layout == 3 ? 2 : 1 : 0;

    internal static int Selected { get; private set; }
    internal static MenuDesignProfile Current => Profiles[Selected];
    internal static string[] Names => Profiles.Select(profile => profile.Name).ToArray();
    internal static void Select(int index) => Selected = Mathf.Clamp(index, 0, Profiles.Length - 1);
}
