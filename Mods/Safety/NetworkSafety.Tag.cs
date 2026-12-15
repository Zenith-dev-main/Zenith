// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using GorillaGameModes;
using Photon.Pun;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Safety;

internal sealed partial class NetworkSafety
{
    internal static event Action<VRRig>? TagRequested;
    private static float nextAttempt, nextNotice;
    private static bool extended = true;

    [MenuButton("Tag Method", ButtonType.Option, Category = "Settings", Order = 34, Options = new[] { "Extended Reach", "Normal Reach" },
        Description = "Extended Reach lets the private infection host tag across the room. Otherwise tags require normal hand contact.")]
    public static void SetTagMethod() => extended = ButtonManager.GetButton("Tag Method")?.OptionIndex == 0;

    private static bool HostInfection(GorillaTagManager manager) =>
        PhotonNetwork.CurrentRoom?.IsVisible == false && PhotonNetwork.IsMasterClient &&
        NetworkSystem.Instance != null && NetworkSystem.Instance.IsMasterClient && !manager.isCurrentlyTag &&
        manager.currentInfected != null;

    internal static void TagHost()
    {
        if (GorillaGameManager.instance is GorillaTagManager manager && HostInfection(manager))
            manager.AddInfectedPlayer(NetworkSystem.Instance.LocalPlayer);
        else SafetyMods.Toast("Tag Self requires hosting a private infection round.");
    }

    internal static bool AllowTagMod(string name)
    {
        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null && NetworkSystem.Instance != null &&
            GorillaGameManager.instance is GorillaTagManager) return true;
        ButtonManager.SetEnabled(name, false);
        SafetyMods.Toast("Join a tag or infection room first.");
        return false;
    }

    internal static string? TagReadiness()
    {
        if (!PhotonNetwork.InRoom || NetworkSystem.Instance == null || GorillaTagger.Instance == null ||
            NetworkSystem.Instance.LocalPlayer == null || VRRig.LocalRig == null || !VRRig.LocalRig.enabled)
            return "Waiting for a room and local tracking.";
        if (GorillaGameManager.instance is not GorillaTagManager manager) return "This mode does not support tagging.";
        if (extended && HostInfection(manager)) return null;
        return manager.LocalIsTagged(NetworkSystem.Instance.LocalPlayer) ? null : "You need to be tagged first.";
    }

    internal static bool CanTagTarget(VRRig rig)
    {
        if (rig == null || rig == VRRig.LocalRig || rig.isLocal || rig.isOfflineVRRig || rig.Creator == null ||
            !rig.gameObject.activeInHierarchy || TagReadiness() != null) return false;
        var manager = (GorillaTagManager)GorillaGameManager.instance;
        if (manager.LocalIsTagged(rig.Creator)) return false;
        if (extended && HostInfection(manager)) return true;
        if (!manager.LocalCanTag(NetworkSystem.Instance.LocalPlayer, rig.Creator)) return false;
        var tagger = GorillaTagger.Instance;
        if (tagger.leftHandTransform == null || tagger.rightHandTransform == null) return false;
        float reach = Mathf.Min(2f, tagger.maxTagDistance);
        Vector3 target = rig.transform.position;
        return reach > 0 && Mathf.Min((tagger.leftHandTransform.position - target).sqrMagnitude,
            (tagger.rightHandTransform.position - target).sqrMagnitude) <= reach * reach;
    }

    internal static bool TryTag(VRRig rig, bool notify = false)
    {
        if (Time.unscaledTime < nextAttempt) return false;
        if (!CanTagTarget(rig))
        {
            if (notify && Time.unscaledTime >= nextNotice)
            {
                nextNotice = Time.unscaledTime + 3;
                SafetyMods.Toast(TagReadiness() ?? "Player ineligible or out of reach. Extended Reach requires a private infection host.");
            }
            return false;
        }
        if (!TryRPC()) return false;
        nextAttempt = Time.unscaledTime + 0.3f;
        var manager = (GorillaTagManager)GorillaGameManager.instance;
        if (extended && HostInfection(manager)) manager.AddInfectedPlayer(rig.Creator);
        else GameMode.ReportTag(rig.Creator);
        TagRequested?.Invoke(rig);
        return true;
    }
}
