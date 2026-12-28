// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;

namespace Zenith.Mods.OP;

internal sealed class WaterGun : BetaFeature
{
    private readonly GameObject[] drops = new GameObject[18];
    private readonly Vector3[] velocity = new Vector3[18];
    private readonly float[] expires = new float[18];
    private int next;

    [MenuButton("Water Gun", ButtonType.Toggle, Category = "OP", Order = 310, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Aim and fire a local water splash effect.")]
    public static void EnableWater() => Enable<WaterGun>("Water Gun");

    [MenuDisable("Water Gun")]
    public static void DisableWater() => Disable("Water Gun");

    protected override void Setup()
    {
        for (int i = 0; i < drops.Length; i++)
        {
            drops[i] = Shape("Water Drop", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .025f);
            drops[i].SetActive(false);
            CreativeTools.Paint(drops[i].GetComponent<Renderer>(), new Color(.2f, .7f, 1f));
        }
    }

    protected override void Tick()
    {
        float now = Time.unscaledTime;
        for (int i = 0; i < drops.Length; i++)
        {
            if (!drops[i].activeSelf) continue;
            if (now >= expires[i]) { drops[i].SetActive(false); continue; }
            velocity[i] += Vector3.down * (Time.deltaTime * 3f);
            drops[i].transform.position += velocity[i] * Time.deltaTime;
        }
        if (!Place(out Vector3 point, out _) || now < nextAction) return;
        nextAction = now + .12f;
        for (int i = 0; i < 6; i++)
        {
            int index = next++ % drops.Length;
            drops[index].transform.position = point;
            velocity[index] = (UnityEngine.Random.onUnitSphere + Vector3.up) * UnityEngine.Random.Range(.3f, 1.1f);
            expires[index] = now + .45f;
            drops[index].SetActive(true);
        }
    }

    protected override void Cleanup() => GunLib.Hide();
}
