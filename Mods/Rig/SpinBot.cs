// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;

namespace Zenith.Mods.Rig;

internal sealed class SpinBot : RigBehaviour
{
    private float yaw;

    protected override void OnEnable() => yaw = RigRuntime.RigRotation.eulerAngles.y;

    protected override void LateUpdate()
    {
        yaw = (yaw + 1350f * Time.deltaTime) % 360f;
        RigRuntime.RigRotation = Quaternion.Euler(0f, yaw, 0f);
    }
}
