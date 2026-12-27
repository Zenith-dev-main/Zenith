// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Mods.Settings;

namespace Zenith.Core;

public partial class Main
{
    public static Color MenuColor, MenuOutlineColor, ButtonColor, PressedColor;
    public static Color BottonPressedColor { get => PressedColor; set => PressedColor = value; }
    public static Color TextColor, MutedTextColor, ActiveTextColor, HeaderColor;
    public static Color PrimaryColorValue => MenuOutlineColor;
    public static Color TextColorValue => TextColor;
    public static void RefreshKeyboardLayout() => RequestRefresh();
    public static void RefreshExpansionAppearance() => RefreshAppearance();
    public static void ApplyMenuPosition() { if (OnPC) RequestRefresh(); else PositionHand(); }
    public static void ApplyMenuTheme(MenuThemes.Palette theme) => ApplyTheme(theme);
    public static float Outlinethick = 8f;

    public static void ApplyTheme(MenuThemes.Palette theme)
    {
        theme = DesignStore.Palette(theme);
        MenuColor = theme.Panel;
        MenuOutlineColor = theme.Accent;
        PressedColor = theme.Pressed;
        ButtonColor = theme.Button;
        TextColor = theme.Text;
        MutedTextColor = theme.Muted;
        HeaderColor = Color.Lerp(theme.Panel, theme.Button, 0.65f);
        ActiveTextColor = theme.OnPressed;
        GlobalStyles.Configure(theme.Panel, theme.Button, theme.Accent, theme.Text, theme.OnAccent);
        RefreshAppearance();
    }

    public static void RefreshAppearance()
    {
        if (PointerMaterial != null) PointerMaterial.color = MenuOutlineColor;
        RequestRefresh();
    }
}
