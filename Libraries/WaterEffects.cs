// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using Photon.Pun;
using UnityEngine;

namespace Zenith.Libraries;

internal static class WaterEffects
{
    private static float nextSplash;

    internal static void Splash(Vector3 position, Quaternion rotation, float scale = 1f, float radius = .5f, bool bigSplash = true, bool enteringWater = false, bool Local = true)
    {
        if (GTPlayer.Instance == null || Time.time < nextSplash) return;
        scale = Mathf.Clamp(scale, .00001f, 1f);
        radius = Mathf.Clamp(radius, .0001f, .5f);
        if (Local)
        {
            if (ObjectPools.instance == null) return;
            var water = GTPlayer.Instance.waterParams;
            ObjectPools.instance.Instantiate(water.rippleEffect, position, rotation, water.rippleEffectScale * radius * 2f);
            ObjectPools.instance.Instantiate(water.splashEffect, position, rotation, scale).GetComponent<WaterSplashEffect>()?.PlayEffect(bigSplash, enteringWater, scale);
            nextSplash = Time.time + .1f;
            return;
        }
        if (NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom) return;
        var tagger = GorillaTagger.Instance;
        if (tagger == null || tagger.myVRRig == null || tagger.bodyCollider == null) return;
        if ((tagger.bodyCollider.transform.position - position).sqrMagnitude >= 8.5f) return;
        nextSplash = Time.time + .25f;
        tagger.myVRRig.SendRPC("RPC_PlaySplashEffect", RpcTarget.All, new object[] { position, rotation, scale, radius, bigSplash, enteringWater });
    }
}