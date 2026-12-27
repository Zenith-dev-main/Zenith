// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Libraries;
using Zenith.Stuff;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Movement;

internal static class PlatformTrails
{
    private static readonly Trail Ice = new(24, true);
    private static readonly Trail Spam = new(72, false);
    private static float nextIce, nextSpam;

    [MenuButton("Frozone", ButtonType.Toggle, Category = "Movement", Order = 17, Controls = "(LG / RG)", runOption = RunOption.FixedUpdate, Description = "Leave short-lived ice platforms under your hands.")]
    public static void Frozone()
    {
        Ice.Expire();
        if (!CreativeTools.Ready || Time.time < nextIce) return;
        if (!InputLib.LeftGrab && !InputLib.RightGrab) return;
        nextIce = Time.time + 0.1f;
        if (InputLib.LeftGrab) Ice.Place(CreativeTools.Left, 0.05f);
        if (InputLib.RightGrab) Ice.Place(CreativeTools.Right, -0.05f);
    }

    [MenuDisable("Frozone")]
    public static void StopIce() { nextIce = 0f; Ice.Clear(); }

    [MenuButton("Platform Spam", ButtonType.Toggle, Category = "Movement", Order = 19, Controls = "(RG)", Description = "Leave a visual trail behind your right hand.")]
    public static void PlatformSpam()
    {
        Spam.Expire();
        if (!CreativeTools.Ready || !InputLib.RightGrab || Time.time < nextSpam) return;
        nextSpam = Time.time + 1f / 60f;
        Spam.Place(CreativeTools.Right, 0f);
    }

    [MenuDisable("Platform Spam")]
    public static void StopSpam() { nextSpam = 0f; Spam.Clear(); }

    private sealed class Trail
    {
        private readonly bool solid;
        private readonly GameObject?[] items;
        private readonly float[] until;
        private int first, count;

        internal Trail(int capacity, bool solid)
        {
            this.solid = solid;
            items = new GameObject?[capacity];
            until = new float[capacity];
        }

        internal void Expire()
        {
            while (count > 0 && Time.time >= until[first])
            {
                if (items[first] != null) items[first]!.SetActive(false);
                first = (first + 1) % items.Length;
                count--;
            }
        }

        internal void Place(Transform hand, float offset)
        {
            if (count == items.Length) return;
            int index = (first + count) % items.Length;
            var item = items[index];
            if (item == null)
            {
                item = GameObject.CreatePrimitive(PrimitiveType.Cube);
                items[index] = item;
                item.name = solid ? "Zenith Ice" : "Zenith Platform Trail";
                if (solid) item.AddComponent<GorillaSurfaceOverride>().overrideIndex = 61;
                else item.GetComponent<BoxCollider>().enabled = false;
                item.transform.localScale = solid ? new Vector3(0.015f, 0.28f, 0.28f) : new Vector3(0.025f, 0.3f, 0.4f);
                var renderer = item.GetComponent<Renderer>();
                renderer.sharedMaterial = CreativeTools.Material;
                CreativeTools.Paint(renderer, solid ? Color.white : Color.black);
            }
            item.transform.SetPositionAndRotation(hand.position + hand.right * offset, hand.rotation);
            item.SetActive(true);
            until[index] = Time.time + 1f;
            count++;
        }

        internal void Clear()
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) Object.Destroy(items[i]);
                items[i] = null;
            }
            first = count = 0;
        }
    }
}
