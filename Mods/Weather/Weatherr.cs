// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Stuff;
using Zenith.Core.Managers;

namespace Zenith.Mods.Weather;

public static class Weatherr
{
    [MenuButton("Time", ButtonType.Option, Category = "Weather", Order = 0, Options = new[] { "Morning", "10AM", "Day", "Evening", "Night" })]
    public static void Timer()
    {
        var button = ButtonManager.GetButton("Time");
        if (button == null) return;

        var manager = BetterDayNightManager.instance;
        if (manager == null) return;

        int index = button.OptionIndex;
        switch (index)
        {
            case 0: manager.SetTimeOfDay(1, true); break;
            case 1: manager.SetTimeOfDay(3, true); break;
            case 2: manager.SetTimeOfDay(4, true); break;
            case 3: manager.SetTimeOfDay(6, true); break;
            case 4: manager.SetTimeOfDay(0, true); break;
        }
    }
}
