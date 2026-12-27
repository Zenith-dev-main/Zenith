// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Mods.Settings;
using UnityEngine;
using GorillaLocomotion.Swimming;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Movement;

internal sealed class ExpansionMovement : BetaFeature
{
    private Vector3 previousLeft, previousRight, anchor, first;
    private bool heldLeft, heldRight, hasFirst, attached;
    private GameObject? rightRocket, leftRocket;
    private LineRenderer? tether;
    private GameObject? volume, conveyor;
    private readonly List<Transform> anchors = new();
    private Collider[]? nearby;
    private Transform? branch;
    private float nextScan;

    protected override void Setup()
    {
        previousLeft = CreativeTools.Left.position; previousRight = CreativeTools.Right.position;
        if (Mode == "Bubble Locomotion")
        {
            tether = Line("Bubble Rim", 48, true);
        }
        if (Mode == "Rideable Rockets")
        {
            leftRocket = Shape("Left Rocket", PrimitiveType.Capsule, CreativeTools.Left.position, new Vector3(0.12f, 0.3f, 0.12f));
            rightRocket = Shape("Right Rocket", PrimitiveType.Capsule, CreativeTools.Right.position, new Vector3(0.12f, 0.3f, 0.12f));
        }
        if (Mode == "Air Swim")
        {
            var template = Object.FindObjectsByType<WaterVolume>(FindObjectsSortMode.None).FirstOrDefault(v => !v.transform.IsChildOf(transform));
            if (template == null) { Unavailable("load a map containing water before enabling this feature."); return; }
            volume = Object.Instantiate(template.gameObject, transform, true);
            volume.name = "Zenith Personal Swim Volume";
            Objects.Add(volume);
            foreach (Renderer renderer in volume.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            foreach (AudioSource audio in volume.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
            volume.transform.position = CreativeTools.Position;
            var collider = volume.GetComponentInChildren<Collider>();
            if (collider == null) { Unavailable("the native water volume has no collider."); return; }
            Vector3 size = collider.bounds.size;
            float factor = 8f / Mathf.Max(0.1f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)));
            volume.transform.localScale *= Mathf.Clamp(factor, 0.1f, 100f);
        }
    }

    protected override void Tick()
    {
        if (Mode == "Rideable Rockets")
        {
            if (leftRocket != null) { leftRocket.SetActive(LG); leftRocket.transform.SetPositionAndRotation(CreativeTools.Left.position, CreativeTools.Left.rotation); }
            if (rightRocket != null) { rightRocket.SetActive(RG); rightRocket.transform.SetPositionAndRotation(CreativeTools.Right.position, CreativeTools.Right.rotation); }
        }
        if (Mode == "Bubble Locomotion" && tether != null) CreativeTools.Circle(tether, CreativeTools.Head.position - Vector3.up * 0.2f, Forward, 0.9f * CreativeTools.Scale);
        if (Mode == "Air Swim")
        {
            if (volume == null) { Unavailable("water is no longer loaded."); return; }
            volume.transform.position = CreativeTools.Position;
        }
        if (Mode is not ("Zipline Launcher" or "Bungee Anchor" or "Nailgun Climbing" or "Wind Tunnel Builder" or "Moving Walkway") || !Place(out var point, out var normal)) return;
        if (Mode == "Nailgun Climbing")
        {
            while (anchors.Count >= ExpansionSettings.GeometryLimit)
            {
                var oldest = anchors[0].gameObject;
                Objects.Remove(oldest);
                Object.Destroy(oldest);
                anchors.RemoveAt(0);
            }
            var peg = Shape("Climbing Peg", PrimitiveType.Cube, point + normal * 0.10f, new Vector3(0.3f, 0.12f, 0.3f), true);
            peg.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
            anchors.Add(peg.transform);
            return;
        }
        if (Mode is "Moving Walkway" or "Wind Tunnel Builder")
        {
            bool solid = Mode == "Moving Walkway";
            if (conveyor == null)
            {
                conveyor = Shape(Mode, PrimitiveType.Cube, point, solid ? new Vector3(1.4f, 0.12f, 4f) : new Vector3(2f, 2f, 4f), solid);
                conveyor.GetComponent<Renderer>().enabled = solid;
            }
            conveyor.transform.SetPositionAndRotation(point + Vector3.up * (solid ? 0.06f : 1f), Quaternion.LookRotation(Forward));
            if (tether == null) tether = Line("Direction");
            tether.SetPosition(0, point + Vector3.up * 0.2f);
            tether.SetPosition(1, point + Forward * 3f + Vector3.up * 0.2f);
            return;
        }
        if (Mode == "Bungee Anchor")
        {
            anchor = point;
            attached = true;
            if (tether == null) tether = Line("Bungee");
            tether.enabled = true;
            tether.SetPosition(0, anchor);
            tether.SetPosition(1, CreativeTools.Position);
            return;
        }
        if (!hasFirst)
        {
            first = point;
            hasFirst = true;
            attached = false;
            if (tether != null) tether.enabled = false;
            CreativeTools.Notice("First anchor set. Pick a second point over 1m away.");
            return;
        }
        if ((first - point).sqrMagnitude <= 1f) return;
        anchor = point;
        hasFirst = false;
        if (tether == null) tether = Line("Zipline");
        tether.enabled = true;
        tether.SetPosition(0, first);
        tether.SetPosition(1, anchor);
    }

    private void FindBranch()
    {
        Vector3 position = CreativeTools.Position;
        float range = ExpansionSettings.MovementRange;
        nearby ??= new Collider[128];
        int count = Physics.OverlapSphereNonAlloc(position, range, nearby, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
        float nearest = range * range;
        Vector3 forward = Forward;
        branch = null;
        for (int i = 0; i < count; i++)
        {
            for (Transform t = nearby[i].transform; t != null; t = t.parent)
            {
                if (t.name.IndexOf("branch", StringComparison.OrdinalIgnoreCase) < 0) continue;
                Vector3 delta = t.position - position;
                if (delta.sqrMagnitude < nearest && Vector3.Dot(delta, forward) > 0f)
                {
                    nearest = delta.sqrMagnitude;
                    branch = t;
                }
                break;
            }
        }
        Array.Clear(nearby, 0, count);
    }

    protected override void PhysicsTick()
    {
        Rigidbody body = CreativeTools.Body;
        Vector3 left = CreativeTools.Left.position, right = CreativeTools.Right.position;
        float dt = Mathf.Max(Time.fixedDeltaTime, 0.001f), power = ExpansionSettings.MovementPower;
        Vector3 lv = Vector3.ClampMagnitude((left - previousLeft) / dt - body.linearVelocity, 15f), rv = Vector3.ClampMagnitude((right - previousRight) / dt - body.linearVelocity, 15f);
        previousLeft = left; previousRight = right;
        if (Zenith.Core.Main.IsMenuOpen) return;
        bool ground = (Mode is "Airplane" or "Bird Fly" or "Parkour Vault" or "Moving Walkway") && CreativeTools.Ground(out _);
        switch (Mode)
        {
            case "Airplane":
                if (!ground && Vector3.Distance(left, right) > 1.1f * CreativeTools.Scale && !LG && !RG)
                {
                    Vector3 direction = (CreativeTools.Left.forward + CreativeTools.Right.forward).normalized;
                    body.linearVelocity = Vector3.Lerp(body.linearVelocity, direction * power, 1f - Mathf.Exp(-2f * dt));
                }
                break;
            case "Bird Fly":
                if (!ground && Time.unscaledTime >= nextAction && lv.y < -1.2f && rv.y < -1.2f && Vector3.Distance(left, right) > 0.8f)
                { body.AddForce(Vector3.up * Mathf.Min(power, -(lv.y + rv.y)), ForceMode.VelocityChange); nextAction = Time.unscaledTime + 0.4f; }
                break;
            case "Bubble Locomotion":
                if (body.useGravity) body.AddForce(-Physics.gravity, ForceMode.Acceleration);
                Vector3 center = CreativeTools.Head.position - Vector3.up * 0.2f;
                if (LG && Vector3.Distance(left, center) > 0.65f * CreativeTools.Scale) body.AddForce((left - center).normalized * power, ForceMode.Acceleration);
                if (RG && Vector3.Distance(right, center) > 0.65f * CreativeTools.Scale) body.AddForce((right - center).normalized * power, ForceMode.Acceleration);
                break;
            case "Rideable Rockets":
                if (LG) body.AddForce(CreativeTools.Left.up * power, ForceMode.Acceleration);
                if (RG) body.AddForce(CreativeTools.Right.up * power, ForceMode.Acceleration);
                break;
            case "Auto Walk":
                Vector3 desired = Forward * power * 0.5f; desired.y = body.linearVelocity.y;
                body.linearVelocity = Vector3.MoveTowards(body.linearVelocity, desired, power * dt);
                break;
            case "Auto Branch":
                if (!RG) { branch = null; nextScan = 0f; break; }
                if (Time.unscaledTime >= nextScan)
                {
                    nextScan = Time.unscaledTime + 0.25f;
                    FindBranch();
                }
                if (branch != null)
                    body.linearVelocity = Vector3.ClampMagnitude((branch.position + Vector3.up * 0.5f - CreativeTools.Position) * 3f, power);
                break;
            case "Nailgun Climbing":
                if (!LG && !RG) break;
                foreach (var peg in anchors)
                {
                    Vector3 offsetToPeg = peg.position - left;
                    if (!LG || offsetToPeg.sqrMagnitude >= 0.09f)
                    {
                        offsetToPeg = peg.position - right;
                        if (!RG || offsetToPeg.sqrMagnitude >= 0.09f) continue;
                    }
                    body.linearVelocity = Vector3.ClampMagnitude(offsetToPeg * 18f - Physics.gravity * dt, power);
                    break;
                }
                break;
            case "Moving Walkway":
                if (ground && conveyor != null && conveyor.GetComponent<Collider>().bounds.SqrDistance(CreativeTools.Position - Vector3.up * 0.4f) < 0.3f)
                    body.AddForce(conveyor.transform.forward * power, ForceMode.Acceleration);
                break;
            case "Wind Tunnel Builder":
                if (conveyor != null && ExpansionMath.InsideUnitBox(conveyor.transform.InverseTransformPoint(CreativeTools.Position)))
                    body.AddForce(conveyor.transform.forward * power, ForceMode.Acceleration);
                break;
            case "Controller Flick":
                if (CreativeTools.Pressed(X, ref heldLeft)) { anchor = lv; nextAction = Time.unscaledTime + 0.2f; }
                if (Time.unscaledTime < nextAction) body.AddForce(-anchor * power * 0.2f, ForceMode.Acceleration);
                break;
            case "Wall Kick":
                if (CreativeTools.Pressed(A, ref heldRight) && Physics.SphereCast(CreativeTools.Position, 0.18f, Forward, out var wall, 0.7f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(wall.normal.y) < 0.6f)
                    body.linearVelocity = wall.normal * power + Vector3.up * power * 0.65f;
                break;
            case "Ledge Hang":
                if (!RG) { attached = false; break; }
                if (!attached && Physics.Raycast(right + Vector3.up * 0.3f + Forward * 0.15f, Vector3.down, out var ledge, 0.6f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore) && ledge.normal.y > 0.6f) { anchor = ledge.point; attached = true; }
                if (attached) body.linearVelocity = Vector3.ClampMagnitude((anchor - right) * 15f - Physics.gravity * dt, power);
                break;
            case "Parkour Vault":
                if (CreativeTools.Pressed(A, ref heldRight) && ground && Physics.Raycast(CreativeTools.Position, Forward, out _, 0.8f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore) && !Physics.Raycast(CreativeTools.Head.position, Forward, 1f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore))
                    body.linearVelocity = Forward * Mathf.Min(power, 8f) + Vector3.up * 4f;
                break;
            case "Zipline Launcher":
                if (hasFirst || tether == null) break;
                Vector3 segment = anchor - first;
                float progress = Vector3.Dot(right - first, segment) / Mathf.Max(0.01f, segment.sqrMagnitude);
                Vector3 near = first + segment * Mathf.Clamp01(progress);
                if (progress >= 0.98f) { attached = false; break; }
                if (RG && (attached || Vector3.Distance(right, near) < 0.4f)) { attached = true; body.linearVelocity = segment.normalized * power + Vector3.ClampMagnitude((near - right) * 12f, power); }
                else attached = false;
                break;
            case "Bungee Anchor":
                if (!attached || tether == null) break;
                tether.SetPosition(0, anchor); tether.SetPosition(1, CreativeTools.Position);
                Vector3 offset = anchor - CreativeTools.Position;
                float stretch = offset.magnitude - ExpansionSettings.MovementRange;
                if (stretch > 0f) body.AddForce(offset.normalized * Mathf.Min(stretch * power, 60f) - body.linearVelocity * 0.3f, ForceMode.Acceleration);
                if (B) { attached = false; tether.enabled = false; }
                break;
        }
    }

    protected override void Cleanup()
    {
        if (Mode is "Zipline Launcher" or "Bungee Anchor" or "Nailgun Climbing" or "Moving Walkway" or "Wind Tunnel Builder") GunLib.Hide();
    }
}
