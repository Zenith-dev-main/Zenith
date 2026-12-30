// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using Object = UnityEngine.Object;

namespace Zenith.Mods.OP;

internal sealed class OwnedLucyModes : BetaFeature
{
    private static readonly string[] Modes = { "Owned Lucy Orbit", "Owned Lucy Escort", "Owned Lucy Waypoint" };
    private HalloweenGhostChaser? ghost;
    private float speed, catchDistance;
    private HalloweenGhostChaser.ChaseState state;
    private Transform? follow;
    private NetPlayer? target;
    private Vector3 saved, waypoint;
    private Quaternion rotation;
    private bool selected;

    private static void Start(string name)
    {
        foreach (string other in Modes) if (other != name) ButtonManager.SetEnabled(other, false);
        foreach (string other in new[] { "Grab Lucy", "Move Lucy Gun", "Freeze Lucy", "Pet Lucy", "Lucy Physics" }) ButtonManager.SetEnabled(other, false);
        Enable<OwnedLucyModes>(name);
    }

    [MenuButton("Owned Lucy Orbit", ButtonType.Toggle, Category = "OP", Order = 340, runOption = RunOption.Once, Description = "Orbit a locally owned Lucy around you.")]
    public static void Orbit() => Start("Owned Lucy Orbit");
    [MenuDisable("Owned Lucy Orbit")]
    public static void StopOrbit() => Disable("Owned Lucy Orbit");
    [MenuButton("Owned Lucy Escort", ButtonType.Toggle, Category = "OP", Order = 341, runOption = RunOption.Once, Description = "Keep a locally owned Lucy beside you without a catch target.")]
    public static void Escort() => Start("Owned Lucy Escort");
    [MenuDisable("Owned Lucy Escort")]
    public static void StopEscort() => Disable("Owned Lucy Escort");
    [MenuButton("Owned Lucy Waypoint", ButtonType.Toggle, Category = "OP", Order = 342, runOption = RunOption.Once, Controls = "(RG/RMB)(RT/LMB)", Description = "Aim at a point to send a locally owned Lucy there.")]
    public static void Waypoint() => Start("Owned Lucy Waypoint");
    [MenuDisable("Owned Lucy Waypoint")]
    public static void StopWaypoint() => Disable("Owned Lucy Waypoint");

    protected override void Setup()
    {
        float nearest = 100f;
        foreach (HalloweenGhostChaser candidate in Object.FindObjectsByType<HalloweenGhostChaser>(FindObjectsSortMode.None))
        {
            if (candidate == null || !candidate.IsLocallyOwned) continue;
            float distance = (candidate.transform.position - CreativeTools.Position).sqrMagnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            ghost = candidate;
        }
        if (ghost == null) { Unavailable("No locally owned Lucy is available in this scene."); return; }
        speed = ghost.currentSpeed; catchDistance = ghost.catchDistance; state = ghost.currentState;
        follow = ghost.followTarget; target = ghost.targetPlayer;
        saved = ghost.transform.position; rotation = ghost.transform.rotation;
        waypoint = saved;
        ghost.currentSpeed = 0f; ghost.catchDistance = 0f;
    }

    protected override void Tick()
    {
        if (ghost == null || !ghost.IsLocallyOwned) { Unavailable("Lucy ownership changed."); return; }
        if (Mode == "Owned Lucy Waypoint" && Place(out Vector3 point, out _)) { waypoint = point + Vector3.up * 0.6f; selected = true; }
        ghost.currentSpeed = 0f; ghost.catchDistance = 0f;
    }

    private void LateUpdate()
    {
        if (!enabled || ghost == null || !ghost.IsLocallyOwned || !CreativeTools.Ready) return;
        Vector3 desired = ghost.transform.position;
        if (Mode == "Owned Lucy Orbit")
        {
            float angle = Time.unscaledTime * 0.8f;
            desired = CreativeTools.Position + Vector3.up * 1.2f + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.3f;
        }
        else if (Mode == "Owned Lucy Escort") desired = CreativeTools.Position + CreativeTools.Head.right * 1.2f + Vector3.up * 1.1f;
        else if (selected) desired = Vector3.MoveTowards(ghost.transform.position, waypoint, Time.unscaledDeltaTime * 2f);
        ghost.transform.position = desired;
    }

    protected override void Cleanup()
    {
        if (ghost != null && ghost.IsLocallyOwned)
        {
            ghost.currentSpeed = speed; ghost.catchDistance = catchDistance; ghost.currentState = state;
            ghost.followTarget = follow!; ghost.targetPlayer = target!;
            ghost.transform.SetPositionAndRotation(saved, rotation);
            ghost.ResetPath();
        }
        if (Mode == "Owned Lucy Waypoint") GunLib.Hide();
    }
}
