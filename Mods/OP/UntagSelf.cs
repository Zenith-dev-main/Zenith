// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries.Notifications;
using Zenith.Stuff;

namespace Zenith.Mods.OP;

public static class UntagSelf
{
    [MenuButton("Untag Self", ButtonType.Press, Category = "OP", Order = 311, Description = "Remove your infection when you are the tag room master.")]
    public static void Remove()
    {
        if (NetworkSystem.Instance == null || !NetworkSystem.Instance.IsMasterClient || GorillaGameManager.instance is not GorillaTagManager manager)
        {
            NotifyLib.MessageToast("Untag Self needs the tag room master.", 3500);
            return;
        }
        var player = NetworkSystem.Instance.LocalPlayer;
        if (player == null || !manager.currentInfected.Remove(player))
        {
            NotifyLib.MessageToast("You are not infected.", 3000);
            return;
        }
        manager.UpdateInfectionState();
        NotifyLib.MessageToast("Untagged.", 3000);
    }
}
