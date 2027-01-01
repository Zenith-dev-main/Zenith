// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Mods.Settings;
using UnityEngine;

namespace Zenith.Core;

public partial class Main
{
    internal static bool FlowColorsOpen { get; private set; }
    internal static bool FlowColorEnd { get; private set; }

    internal static void OpenFlowColors()
    {
        CloseNames();
        CloseJarvisControls();
        if (SearchManager.Active) { SearchManager.Close(); CategoryManager.SearchChanged(); }
        SoundboardControlOpen = PositionOpen = false;
        FlowColorsOpen = true;
        SelectFlowColor(false);
        MenuFeedback.OpenUI();
    }

    internal static void SelectFlowColor(bool end)
    {
        FlowColorEnd = end;
        var button = ButtonManager.GetButton(end ? "Flow End Color" : "Flow Start Color")!;
        if (button.OptionIndex != 9)
        {
            Color32 current = end ? ArraySettings.EndColor : ArraySettings.StartColor;
            if (end) ArraySettings.CustomEnd = current; else ArraySettings.CustomStart = current;
        }
        ButtonManager.SetOption(button, 9);
        MenuPreferences.Save(); RequestRefresh();
    }

    internal static void CloseFlowColors()
    {
        FlowColorsOpen = false;
        RequestRefresh();
    }

    internal static void BackToFlow()
    {
        CloseFlowColors();
        CategoryManager.Open(SettingsGroups.Flow);
    }
}
