// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using GorillaGameModes;
using Photon.Pun;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;

namespace Zenith.Mods.Safety;

internal sealed partial class NetworkSafety
{
    internal static event Action<VRRig>? TagRequested;
    private static float nextAttempt, nextNotice;
    private static readonly Dictionary<int, float> TagCooldowns = new();
    internal static bool ExtendedTags => ButtonManager.GetButton("Tag Method")?.OptionIndex == 1;
    internal static bool ModdedRoomGuard { get; private set; }
    private const string GuardNotice = "Tag tools require a private MODDED room while Modded Tag Guard is on.";

    [MenuButton("Modded Tag Guard", ButtonType.Toggle, Category = "Settings", Order = 32, DefaultEnabled = false, runOption = RunOption.Once, Notify = false,
        Description = "ON: private MODDED rooms only. OFF: allow tag tools in other rooms and show a warning")]
    public static void ModdedTagGuard() => ModdedRoomGuard = true;

    [MenuDisable("Modded Tag Guard")]
    public static void DisableModdedTagGuard()
    {
        ModdedRoomGuard = false;
        if (!ButtonManager.Restoring)
            NotifyLib.SendNotificationALL("WARNING: Modded Tag Guard is OFF. Tag tools can run in non-modded rooms. Using them can result in a ban.", 7000);
    }

    [MenuButton("Tag Method", ButtonType.Option, Category = "Settings", Order = 34, Options = new[] { "Normal Reach", "Extended Reach" },
        Description = "Normal Reach uses hand distance. Extended Reach lets you request tags on distant eligible players.")]
    public static void SetTagMethod() => nextNotice = 0f;

    private static bool GuardAllowsRoom()
    {
        if (!ModdedRoomGuard) return true;
        var room = PhotonNetwork.CurrentRoom;
        return room != null && !room.IsVisible && room.CustomProperties?["gameMode"] is string mode &&
            mode.IndexOf("MODDED", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool HostInfection(GorillaTagManager manager) =>
        PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null && GuardAllowsRoom() && PhotonNetwork.IsMasterClient &&
        NetworkSystem.Instance != null && NetworkSystem.Instance.IsMasterClient && !manager.isCurrentlyTag &&
        manager.currentInfected != null;

    internal static void TagHost()
    {
        if (GorillaGameManager.instance is GorillaTagManager manager && HostInfection(manager))
            manager.AddInfectedPlayer(NetworkSystem.Instance.LocalPlayer);
        else SafetyMods.Toast("Tag Self requires hosting an infection round.");
    }

    internal static bool AllowTagMod(string name)
    {
        bool ready = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null && NetworkSystem.Instance != null &&
            GorillaGameManager.instance is GorillaTagManager;
        if (ready && GuardAllowsRoom()) return true;
        ButtonManager.SetEnabled(name, false);
        SafetyMods.Toast(ready ? GuardNotice : "Join a tag or infection room first.");
        return false;
    }

    internal static string? TagReadiness()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null || NetworkSystem.Instance == null || GorillaTagger.Instance == null ||
            NetworkSystem.Instance.LocalPlayer == null || VRRig.LocalRig == null || !VRRig.LocalRig.enabled)
            return "Waiting for a room and local tracking.";
        if (!GuardAllowsRoom()) return GuardNotice;
        if (GorillaGameManager.instance is not GorillaTagManager manager) return "This mode does not support tagging.";
        if (ExtendedTags && HostInfection(manager)) return null;
        return manager.LocalIsTagged(NetworkSystem.Instance.LocalPlayer) ? null : "You need to be tagged first.";
    }

    internal static bool CanTagTarget(VRRig? rig) => TagRejection(rig) == null;

    private static string? TagRejection(VRRig? rig)
    {
        var reason = TagReadiness();
        if (reason != null) return reason;
        if (rig == null || rig == VRRig.LocalRig || rig.isLocal || rig.isOfflineVRRig || rig.Creator == null ||
            !rig.gameObject.activeInHierarchy) return "Select another active player.";

        var manager = (GorillaTagManager)GorillaGameManager.instance;
        if (manager.LocalIsTagged(rig.Creator)) return "That player is already tagged.";
        bool extended = ExtendedTags;
        if (extended && HostInfection(manager)) return null;
        if (!manager.LocalCanTag(NetworkSystem.Instance.LocalPlayer, rig.Creator)) return "That player cannot currently be tagged.";

        var tagger = GorillaTagger.Instance;
        if (tagger.leftHandTransform == null || tagger.rightHandTransform == null) return "Player tracking is not ready.";
        Vector3 target = rig.transform.position;
        float left = (tagger.leftHandTransform.position - target).sqrMagnitude;
        float right = (tagger.rightHandTransform.position - target).sqrMagnitude;
        if (!float.IsFinite(left) || !float.IsFinite(right)) return "Player tracking is not ready.";
        if (!extended && (!float.IsFinite(tagger.maxTagDistance) || tagger.maxTagDistance <= 0f)) return "Tag reach is not available.";
        return WithinTagReach(extended, tagger.maxTagDistance, left, right) ? null : "The selected player is outside normal hand reach.";
    }

    private static bool WithinTagReach(bool useExtended, float maxDistance, float leftSquared, float rightSquared)
    {
        if (!float.IsFinite(leftSquared) || !float.IsFinite(rightSquared)) return false;
        if (useExtended) return true;
        float reach = Math.Min(2f, maxDistance);
        return reach > 0 && Math.Min(leftSquared, rightSquared) <= reach * reach;
    }

    internal static bool TryTag(VRRig rig, bool notify = false)
    {
        float now = Time.unscaledTime;
        if (now < nextAttempt && ReferenceEquals(rpcRoom, PhotonNetwork.CurrentRoom)) return false;
        var reason = TagRejection(rig);
        if (reason != null)
        {
            if (notify && now >= nextNotice)
            {
                nextNotice = now + 3f;
                SafetyMods.Toast(reason);
            }
            return false;
        }
        int actor = rig.Creator.ActorNumber;
        if (ReferenceEquals(rpcRoom, PhotonNetwork.CurrentRoom) && TagCooldowns.TryGetValue(actor, out float next) && now < next) return false;
        if (!TryRPC()) return false;
        TagCooldowns[actor] = now + 0.5f;
        nextAttempt = now + 0.3f;
        var manager = (GorillaTagManager)GorillaGameManager.instance;
        if (ExtendedTags && HostInfection(manager)) manager.AddInfectedPlayer(rig.Creator);
        else GameMode.ReportTag(rig.Creator);
        TagRequested?.Invoke(rig);
        return true;
    }
}
