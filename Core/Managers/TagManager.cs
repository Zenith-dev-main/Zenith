// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

namespace Zenith.Core.Managers;

public sealed class TagManager
{
    public static TagManager Instance { get; } = new();
    private readonly HashSet<VRRig> taggedRigs = new();
    private TagManager() { }

    public HashSet<VRRig> TaggedRigs
    {
        get
        {
            taggedRigs.Clear();
            if (VRRigCache.ActiveRigs != null)
            {
                foreach (VRRig rig in VRRigCache.ActiveRigs)
                {
                    if (IsTagged(rig)) taggedRigs.Add(rig);
                }
            }
            return taggedRigs;
        }
    }

    public static bool IsTagged(VRRig? rig)
    {
        return rig != null && rig.Creator != null && GorillaGameManager.instance is GorillaTagManager manager && manager.LocalIsTagged(rig.Creator);
    }
}
