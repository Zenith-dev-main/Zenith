// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;

namespace Zenith.Mods.Fun;

internal static class VapeUtil
{
    internal static bool Ready
    {
        get
        {
            var player = GTPlayer.Instance;
            if (player == null) return false;
            return player.bodyCollider != null && player.headCollider != null &&
                player.LeftHand.controllerTransform != null && player.RightHand.controllerTransform != null &&
                Finite(player.scale) && player.scale > 0f;
        }
    }

    internal static Transform Head => GTPlayer.Instance.headCollider.transform;
    internal static Transform Left => GTPlayer.Instance.LeftHand.controllerTransform;
    internal static Transform Right => GTPlayer.Instance.RightHand.controllerTransform;
    internal static float Scale => Mathf.Clamp(GTPlayer.Instance.scale, 0.2f, 3f);
    internal static Color Accent => VRRig.LocalRig != null ? VRRig.LocalRig.playerColor : new Color(0.25f, 0.85f, 1f);

    internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    internal static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
}
