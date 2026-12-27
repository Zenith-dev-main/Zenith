// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core;
using Zenith.Stuff;

namespace Zenith.Mods.Settings;

public static class DesignStudio
{
    [MenuButton("Design Studio", ButtonType.Press, Category = "Settings", Order = 9, Notify = false, Description = "Create and edit custom menu designs. Import/export JSON through Zenith/Designs.")]
    public static void Open() => DesignStore.Show();
}
