// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

// Table lookup adapted from hamburbur-org/hamburbur Libs/BuilderBlockLib.cs (93a115f).

using GorillaTagScripts;
using UnityEngine;
using Zenith.Libraries;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Expansion;

internal static class BuilderBlockLib
{
    internal const int Limit = 128;
    private static readonly List<Renderer> Blocks = new();
    private static readonly Bounds Cube = new(Vector3.zero, Vector3.one);
    internal static int Count => Blocks.Count;

    public static bool TryGetTable(out BuilderTable table)
    {
        table = null!;
        var rig = VRRig.LocalRig;
        return rig != null && rig.zoneEntity != null &&
            BuilderTable.TryGetBuilderTableForZone(rig.zoneEntity.currentZone, out table) &&
            table != null && table.isTableMutable && table.GetTableState() == BuilderTable.TableState.Ready;
    }

    [Serializable]
    internal struct BlockShot
    {
        public Vector3 Position, Size;
        public Quaternion Rotation;

        internal BlockShot(Vector3 position, Quaternion rotation, Vector3 size)
        {
            Position = position;
            Rotation = rotation;
            Size = size;
        }

        internal bool Valid()
        {
            float length = Quaternion.Dot(Rotation, Rotation);
            return CreativeTools.Finite(Position) && Position.sqrMagnitude < 100000000f &&
                CreativeTools.Finite(Size) && Size.x is > 0f and <= 4f && Size.y is > 0f and <= 4f &&
                Size.z is > 0f and <= 4f && length is > 0.9f and < 1.1f;
        }
    }

    internal static void Place(BlockShot shot)
    {
        if (Count >= Limit || !shot.Valid()) return;
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = "Zenith Local Block";
        obj.layer = 2;
        var collider = obj.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        var renderer = obj.GetComponent<Renderer>();
        Blocks.Add(renderer);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = CreativeTools.Material;
        obj.transform.SetPositionAndRotation(shot.Position, shot.Rotation.normalized);
        obj.transform.localScale = shot.Size;
        Highlight(renderer, false);
    }

    internal static void Highlight(Renderer? block, bool selected)
    {
        if (block != null) CreativeTools.Paint(block, selected ? Color.yellow : CreativeTools.Theme);
    }

    internal static Renderer? Pick(Vector3 origin, ref Vector3 point, ref Vector3 normal)
    {
        Vector3 direction = point - origin;
        float closest = direction.magnitude;
        if (closest < 0.001f) return null;
        direction /= closest;
        Renderer? result = null;
        foreach (var block in Blocks)
        {
            if (block == null) continue;
            var t = block.transform;
            Vector3 local = t.InverseTransformVector(direction);
            var ray = new Ray(t.InverseTransformPoint(origin), local);
            if (!Cube.IntersectRay(ray, out float hit) || hit < 0f) continue;
            float distance = hit / local.magnitude;
            if (distance >= closest) continue;
            closest = distance;
            point = origin + direction * distance;
            Vector3 p = ray.GetPoint(hit);
            int axis = Mathf.Abs(p.y) > Mathf.Abs(p.x) ? 1 : 0;
            if (Mathf.Abs(p.z) > Mathf.Abs(p[axis])) axis = 2;
            Vector3 face = Vector3.zero;
            face[axis] = Mathf.Sign(p[axis]);
            normal = t.TransformDirection(face);
            result = block;
        }
        return result;
    }

    internal static BlockShot[] Capture() => Blocks.Where(block => block != null).Select(block =>
        new BlockShot(block.transform.position, block.transform.rotation, block.transform.localScale)).ToArray();

    internal static void Remove(Renderer block)
    {
        if (Blocks.Remove(block) && block != null) Object.Destroy(block.gameObject);
    }

    internal static void Undo()
    {
        if (Count > 0) Remove(Blocks[Count - 1]);
    }

    internal static void Clear()
    {
        foreach (var block in Blocks) if (block != null) Object.Destroy(block.gameObject);
        Blocks.Clear();
    }
}
