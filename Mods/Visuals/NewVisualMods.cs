// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Visuals;

public static class NewVisualMods
{
    private static readonly Dictionary<Transform, LineRenderer> triggers = new();
    private static readonly List<Transform> staleTriggers = new();
    private static readonly HashSet<Transform> activeTriggers = new();
    private static readonly HashSet<GameObject> cosmetics = new();
    private static float nextTriggerScan, nextCosmeticScan;
    private static Transform? triggerRoot;

    [MenuButton("Show Room Triggers", ButtonType.Toggle, Category = "Visual", Order = 102, Description = "Outlines room transition trigger volumes")]
    public static void ShowRoomTriggers()
    {
        if (Time.unscaledTime < nextTriggerScan) return;
        PortTools.Register(Cleanup);
        nextTriggerScan = Time.unscaledTime + 1f;
        if (triggerRoot == null)
        {
            GameObject root = GameObject.Find("Environment Objects/TriggerZones_Prefab/JoinRoomTriggers_Prefab");
            if (root != null) triggerRoot = root.transform;
        }
        activeTriggers.Clear();
        if (triggerRoot != null)
            foreach (Transform child in triggerRoot)
            {
                if (!child.gameObject.activeInHierarchy) continue;
                activeTriggers.Add(child);
                if (!triggers.TryGetValue(child, out LineRenderer? line) || line == null)
                    triggers[child] = line = PortTools.Line("Zenith Room Trigger", 0.025f, 16);
                Collider collider = child.GetComponent<Collider>();
                Bounds b = collider != null ? collider.bounds : new Bounds(child.position, child.lossyScale);
                Vector3 min = b.min, max = b.max;
                for (int i = 0; i < BoxPath.Length; i++)
                {
                    int c = BoxPath[i];
                    line.SetPosition(i, new Vector3((c & 1) == 0 ? min.x : max.x, (c & 2) == 0 ? min.y : max.y, (c & 4) == 0 ? min.z : max.z));
                }
                line.startColor = line.endColor = Color.red;
            }
        staleTriggers.Clear();
        foreach (var pair in triggers)
            if (pair.Key == null || !activeTriggers.Contains(pair.Key)) staleTriggers.Add(pair.Key!);
        foreach (Transform key in staleTriggers)
        {
            if (triggers[key] != null) Object.Destroy(triggers[key].gameObject);
            triggers.Remove(key);
        }
    }
    private static readonly int[] BoxPath = { 0, 1, 3, 2, 0, 4, 5, 1, 5, 7, 3, 7, 6, 2, 6, 4 };
    [MenuDisable("Show Room Triggers")]
    public static void StopRoomTriggers()
    {
        foreach (var line in triggers.Values) if (line != null) Object.Destroy(line.gameObject);
        triggers.Clear(); activeTriggers.Clear(); staleTriggers.Clear(); triggerRoot = null; nextTriggerScan = 0f;
    }

    [MenuButton("Hide Head Cosmetics", ButtonType.Toggle, Category = "Visual", Order = 104, Description = "Hides your local head cosmetics while enabled")]
    public static void HideHeadCosmetics()
    {
        if (VRRig.LocalRig == null || Time.unscaledTime < nextCosmeticScan) return;
        PortTools.Register(Cleanup);
        nextCosmeticScan = Time.unscaledTime + 0.5f;
        VRRig rig = VRRig.LocalRig;
        Transform? headCosmetics = rig.mainCamera != null ? rig.mainCamera.transform.Find("HeadCosmetics") : null;
        Transform head = rig.transform.Find("rig/head");
        foreach (GameObject cosmetic in rig.cosmetics)
            if (cosmetic != null && cosmetic.activeSelf && ((headCosmetics != null && cosmetic.transform.parent == headCosmetics) || (head != null && cosmetic.transform.parent == head)))
            {
                cosmetics.Add(cosmetic);
                cosmetic.SetActive(false);
            }
    }
    [MenuDisable("Hide Head Cosmetics")]
    public static void RestoreHeadCosmetics()
    {
        foreach (GameObject cosmetic in cosmetics) if (cosmetic != null) cosmetic.SetActive(true);
        cosmetics.Clear(); nextCosmeticScan = 0f;
    }

    private static void Cleanup()
    {
        StopRoomTriggers(); RestoreHeadCosmetics();
    }
}
