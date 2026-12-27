// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;

namespace Zenith.Core;

internal sealed class MenuDesignProfile
{
    internal readonly string Name;
    internal bool Docked, SearchBar, Concept, HomeLabel;
    internal Rect Title = new(116, 140, 592, 106), Status = new(116, 236, 592, 57), CategoryLine = new(122, 291, 580, 44);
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
        },
        new("Classic")
        {
            Docked = true, Concept = true, HomeLabel = true, PanelRadius = 8, RowRadius = 5, Gap = 12,
            Panel = new Rect(86, 100, 652, 920), Content = new Rect(122, 434, 580, 546),
            Title = new Rect(122, 118, 580, 98), Status = new Rect(122, 214, 580, 46), CategoryLine = new Rect(122, 268, 580, 36),
            Leave = new Rect(132, 0, 560, 86), Discord = new Rect(86, 1040, 120, 80), Search = new Rect(618, 1040, 120, 80),
            Previous = new Rect(122, 316, 580, 46), Next = new Rect(122, 370, 580, 46), Home = new Rect(222, 1040, 380, 80),
            Pages = new[] { 6, 8, 4, 8 }
        },
        new("Compact")
        {
            Docked = true, Concept = true, HomeLabel = true, PanelRadius = 8, RowRadius = 5, Gap = 10,
            Panel = new Rect(86, 100, 652, 920), Content = new Rect(122, 380, 580, 600),
            Title = new Rect(122, 118, 580, 98), Status = new Rect(122, 214, 580, 46), CategoryLine = new Rect(122, 268, 580, 36),
            Leave = new Rect(132, 0, 560, 86), Discord = new Rect(86, 1040, 120, 80), Search = new Rect(618, 1040, 120, 80),
            Previous = new Rect(122, 316, 282, 46), Next = new Rect(420, 316, 282, 46), Home = new Rect(222, 1040, 380, 80),
            Pages = new[] { 8, 10, 5, 8 }
        },
        new("Dock")
        {
            Docked = true, Concept = true, HomeLabel = true, PanelRadius = 8, RowRadius = 5, Gap = 12,
            Panel = new Rect(86, 0, 652, 1120), Content = new Rect(122, 354, 580, 620),
            Title = new Rect(122, 124, 580, 110), Status = new Rect(122, 238, 580, 48), CategoryLine = new Rect(122, 300, 580, 36),
            Leave = new Rect(226, 35, 372, 66), Discord = new Rect(122, 32, 94, 72), Search = new Rect(608, 32, 94, 72),
            Previous = new Rect(122, 1010, 100, 74), Home = new Rect(242, 1010, 340, 74), Next = new Rect(602, 1010, 100, 74),
            Pages = new[] { 6, 8, 4, 8 }
        },
        new("Rounded")
        {
            Docked = true, Concept = true, HomeLabel = true, PanelRadius = 24, RowRadius = 16, Gap = 14,
            Panel = new Rect(86, 100, 652, 920), Content = new Rect(122, 332, 580, 580),
            Title = new Rect(122, 118, 580, 98), Status = new Rect(122, 214, 580, 46), CategoryLine = new Rect(122, 268, 580, 36),
            Leave = new Rect(132, 0, 560, 86), Discord = new Rect(86, 1040, 120, 80), Search = new Rect(618, 1040, 120, 80),
            Previous = new Rect(122, 932, 282, 48), Next = new Rect(420, 932, 282, 48), Home = new Rect(222, 1040, 380, 80),
            Pages = new[] { 5, 7, 3, 8 }
        },
        new("Flat")
        {
            Docked = true, Concept = true, HomeLabel = false, PanelRadius = 8, RowRadius = 5, Gap = 12,
            Panel = new Rect(86, 0, 652, 1120), Content = new Rect(122, 332, 580, 646),
            Title = new Rect(122, 118, 580, 98), Status = new Rect(122, 214, 580, 46), CategoryLine = new Rect(122, 268, 580, 36),
            Leave = new Rect(132, 17, 560, 86),
            Previous = new Rect(122, 1028, 80, 72), Discord = new Rect(214, 1028, 80, 72),
            Home = new Rect(306, 1028, 212, 72), Search = new Rect(530, 1028, 80, 72),
            Next = new Rect(622, 1028, 80, 72),
            Pages = new[] { 6, 8, 4, 8 }
        }
    };

    internal static int BackSlots(bool settingsGroup, int layout) => Current.Docked && settingsGroup ? layout == 3 ? 2 : 1 : 0;
    internal static Rect MapContent(Rect bounds)
    {
        MenuDesignProfile profile = Current;
        if (!profile.Concept) return bounds;
        Rect content = profile.Content;
        float scaleX = content.width / 580f, scaleY = content.height / 590f;
        return new Rect(content.x + (bounds.x - 122f) * scaleX, content.y + (bounds.y - 350f) * scaleY,
            bounds.width * scaleX, bounds.height * scaleY);
    }

    internal static int Selected { get; private set; }
    internal static MenuDesignProfile Current => DesignStore.Preview ?? (Selected < Profiles.Length ? Profiles[Selected] : DesignStore.CustomProfiles[Selected - Profiles.Length]);
    internal static string[] Names => Profiles.Select(profile => profile.Name).Concat(DesignStore.Saved.Select(d => d.Name)).ToArray();
    internal static void Select(int index) => Selected = Mathf.Clamp(index, 0, Profiles.Length + DesignStore.Saved.Count - 1);
}
