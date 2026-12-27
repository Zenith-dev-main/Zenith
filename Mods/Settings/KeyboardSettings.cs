// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Mods.Settings;

public static class KeyboardSettings
{
    internal static int Style, Placement, Language, Appearance, Spacing, Numbers;
    internal static float Size = 1f;
    internal static bool Panel => Style == 1 || Style == 3;
    internal static bool ShowNumbers => Numbers == 1 || Numbers == 0 && Panel;

    private static int Index(string name) => ButtonManager.GetButton(name)!.OptionIndex;

    [MenuButton("Keyboard Style", ButtonType.Option, Category = "Settings", Order = 18, Options = new[] { "Classic", "Side Panel", "Compact", "Wide" }, Notify = false)]
    public static void SetStyle() => Style = Index("Keyboard Style");

    [MenuButton("Keyboard Placement", ButtonType.Option, Category = "Settings", Order = 19, Options = new[] { "Right", "Left", "Below" }, Notify = false)]
    public static void SetPlacement() => Placement = Index("Keyboard Placement");

    [MenuButton("Keyboard Size", ButtonType.Option, Category = "Settings", Order = 20, Options = new[] { "Normal", "Small", "Large" }, Notify = false)]
    public static void SetSize() => Size = Index("Keyboard Size") switch { 1 => 0.85f, 2 => 1.15f, _ => 1f };

    [MenuButton("Keyboard Language", ButtonType.Option, Category = "Settings", Order = 21, Options = new[] { "English", "Portuguese", "Spanish", "French", "German", "Italian", "Polish" }, Notify = false)]
    public static void SetLanguage() => Language = Index("Keyboard Language");

    [MenuButton("Keyboard Keys", ButtonType.Option, Category = "Settings", Order = 22, Options = new[] { "Theme", "Accent", "Text Only" }, Notify = false)]
    public static void SetAppearance() => Appearance = Index("Keyboard Keys");

    [MenuButton("Keyboard Spacing", ButtonType.Option, Category = "Settings", Order = 23, Options = new[] { "Normal", "Tight", "Wide" }, Notify = false)]
    public static void SetSpacing() => Spacing = Index("Keyboard Spacing");

    [MenuButton("Keyboard Numbers", ButtonType.Option, Category = "Settings", Order = 24, Options = new[] { "Auto", "Show", "Hide" }, Notify = false)]
    public static void SetNumbers() => Numbers = Index("Keyboard Numbers");
}
