using UnityEngine;

namespace Zenith.Core;

internal sealed class MenuDesignProfile
{
    internal readonly string Name;
    internal bool Docked;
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
            Content = new Rect(114, 340, 596, 610), Leave = new Rect(122, 0, 580, 86),
            Discord = new Rect(86, 1040, 204, 80), Home = new Rect(310, 1040, 204, 80), Search = new Rect(534, 1040, 204, 80),
            Previous = new Rect(0, 220, 72, 680), Next = new Rect(752, 220, 72, 680), Pages = new[] { 8, 10, 4, 8 },
            Decorations = new[]
            {
                new Rect(60, 96, 80, 18), new Rect(60, 96, 18, 80),
                new Rect(684, 96, 80, 18), new Rect(746, 96, 18, 80),
                new Rect(60, 1004, 80, 18), new Rect(60, 950, 18, 72),
                new Rect(684, 1004, 80, 18), new Rect(746, 950, 18, 72),
                new Rect(184, 1004, 456, 18)
            }
        }
    };

    internal static int Selected { get; private set; }
    internal static MenuDesignProfile Current => Profiles[Selected];
    internal static string[] Names => Profiles.Select(profile => profile.Name).ToArray();
    internal static void Select(int index) => Selected = Mathf.Clamp(index, 0, Profiles.Length - 1);
}
