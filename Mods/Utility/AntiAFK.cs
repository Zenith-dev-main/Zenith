// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Stuff;
using GorillaNetworking;

namespace Zenith.Mods.Utility;

public static class AntiAFK
{
    private static PhotonNetworkController? afkController;
    private static bool previousAFK;

    [MenuButton("Anti AFK", ButtonType.Toggle, Category = "Utility", Order = 4, messageEnable = "Gives AFK kick a break from working [Enabled: Anti AFK]", messageDisable = "Restarts everything for AFK [Disable: Anti AFK]", runOption = RunOption.Update)]
    public static void AntiAFKMod()
    {
        var controller = PhotonNetworkController.Instance;
        if (controller == null) { ReleaseAntiAFK(); return; }
        if (afkController != controller)
        {
            ReleaseAntiAFK(); afkController = controller; previousAFK = controller.disableAFKKick;
        }
        if (!controller.disableAFKKick) controller.disableAFKKick = true;
    }

    [MenuDisable("Anti AFK")]
    public static void ReleaseAntiAFK()
    {
        if (afkController != null) afkController.disableAFKKick = previousAFK;
        afkController = null;
    }
}
