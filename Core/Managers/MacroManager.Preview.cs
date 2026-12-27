// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Mods.Movement;
using UnityEngine;

namespace Zenith.Core.Managers;
public static partial class MacroManager
{
    internal static int PlaybackRevision { get; private set; }
    internal static float LastPlaybackApplyAt { get; private set; }
    internal static bool HasInjectedPose => poseTargets.Length > 0;

    internal static bool BoundedCorrection = false;
    internal static float CorrectionSpeed = 4f;
    private static bool CorrectPlayback(ref Vector3 destination)
    {
        if (!BoundedCorrection || Photon.Pun.PhotonNetwork.InRoom)
            return true;
        Vector3 current = GorillaTagger.Instance.bodyCollider.transform.position;
        if (Vector3.Distance(current, destination) > .5f || Physics.Linecast(current, destination, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore))
        {
            Stop();
            Report("Bounded macro correction stopped at an obstruction or excessive drift.");
            return false;
        }

        destination = Vector3.MoveTowards(current, destination, Mathf.Clamp(CorrectionSpeed, .2f, 10f) * Mathf.Min(Time.unscaledDeltaTime, .04f));
        return true;
    }
}
