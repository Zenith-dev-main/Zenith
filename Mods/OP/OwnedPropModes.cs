// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.OP;

internal sealed class OwnedPropModes : BetaFeature
{
    private sealed class Prop
    {
        internal TransferrableObject Item = null!;
        internal Rigidbody? Body;
        internal bool Kinematic, Gravity;
        internal Vector3 Saved;
    }

    private static readonly string[] Modes = { "Owned Prop Orbit", "Owned Prop Formation", "Owned Prop Recall", "Prop Path Recorder", "Prop Slingshot" };
    private readonly List<Prop> selected = new(8);
    private readonly Vector3[] path = new Vector3[64];
    private bool selecting, action, recording, replaying;
    private int length, frame;
    private float nextSample, nextNotice;

    private static void Start(string name)
    {
        ButtonManager.SetEnabled("Prop Control Gun", false);
        foreach (string mode in Modes) if (mode != name) ButtonManager.SetEnabled(mode, false);
        Enable<OwnedPropModes>(name);
    }

    [MenuButton("Owned Prop Orbit", ButtonType.Toggle, Category = "OP", Order = 320, runOption = RunOption.Once, Controls = "(RG/RMB)(RT/LMB)", Description = "Select a dropped prop you own and orbit it around you.")]
    public static void Orbit() => Start("Owned Prop Orbit");
    [MenuDisable("Owned Prop Orbit")]
    public static void StopOrbit() => Disable("Owned Prop Orbit");
    [MenuButton("Owned Prop Formation", ButtonType.Toggle, Category = "OP", Order = 321, runOption = RunOption.Once, Controls = "(RG/RMB)(RT/LMB)", Description = "Select up to eight owned dropped props to arrange them around you.")]
    public static void Formation() => Start("Owned Prop Formation");
    [MenuDisable("Owned Prop Formation")]
    public static void StopFormation() => Disable("Owned Prop Formation");
    [MenuButton("Owned Prop Recall", ButtonType.Toggle, Category = "OP", Order = 322, runOption = RunOption.Once, Controls = "(RG/RMB)(RT/LMB) (A/Space)", Description = "Select an owned dropped prop, then return it to its saved position with A.")]
    public static void Recall() => Start("Owned Prop Recall");
    [MenuDisable("Owned Prop Recall")]
    public static void StopRecall() => Disable("Owned Prop Recall");
    [MenuButton("Prop Path Recorder", ButtonType.Toggle, Category = "OP", Order = 323, runOption = RunOption.Once, Controls = "(RG/RMB)(RT/LMB) (A/Space)", Description = "Select an owned prop. Hold A to record a hand path; release to replay it.")]
    public static void Record() => Start("Prop Path Recorder");
    [MenuDisable("Prop Path Recorder")]
    public static void StopRecord() => Disable("Prop Path Recorder");
    [MenuButton("Prop Slingshot", ButtonType.Toggle, Category = "OP", Order = 324, runOption = RunOption.Once, Controls = "(RG/RMB)(RT/LMB) (A/Space)", Description = "Select an owned dropped prop and launch it along your aim with A.")]
    public static void Slingshot() => Start("Prop Slingshot");
    [MenuDisable("Prop Slingshot")]
    public static void StopSlingshot() => Disable("Prop Slingshot");

    protected override void Tick()
    {
        if (GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, out _) && CreativeTools.Pressed(true, ref selecting)) Select();
        else if (!GunLib.SelectPressed) selecting = false;
        for (int i = selected.Count - 1; i >= 0; i--)
            if (selected[i].Item == null || !selected[i].Item.IsMyItem() || selected[i].Item.currentState is not TransferrableObject.PositionState.Dropped and not TransferrableObject.PositionState.None)
            { Restore(selected[i]); selected.RemoveAt(i); }
        if (selected.Count == 0) return;
        bool pressed = CreativeTools.Pressed(A, ref action);
        float now = Time.unscaledTime;
        if (Mode == "Owned Prop Orbit" || Mode == "Owned Prop Formation")
        {
            int count = selected.Count;
            for (int i = 0; i < count; i++)
            {
                float angle = now * 1.2f + i * Mathf.PI * 2f / count;
                selected[i].Item.transform.position = CreativeTools.Position + Vector3.up * 1.2f + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.9f;
            }
        }
        else if (Mode == "Owned Prop Recall" && pressed) selected[0].Item.transform.position = selected[0].Saved;
        else if (Mode == "Prop Slingshot" && pressed)
        {
            Prop prop = selected[0];
            selected.RemoveAt(0);
            Restore(prop);
            if (prop.Body != null) prop.Body.linearVelocity = GunLib.AimHand.forward * 8f + CreativeTools.Body.linearVelocity;
        }
        else if (Mode == "Prop Path Recorder") Path(now);
    }

    private void Select()
    {
        if (!GunLib.HasHit || GunLib.LastHit.collider == null) return;
        var item = GunLib.LastHit.collider.GetComponentInParent<TransferrableObject>();
        if (item == null || !item.IsMyItem() || item.currentState is not TransferrableObject.PositionState.Dropped and not TransferrableObject.PositionState.None)
        {
            if (Time.unscaledTime >= nextNotice) { CreativeTools.Notice("Select a dropped prop you own."); nextNotice = Time.unscaledTime + 2f; }
            return;
        }
        foreach (Prop prop in selected) if (prop.Item == item) return;
        if (Mode != "Owned Prop Formation") { foreach (Prop prop in selected) Restore(prop); selected.Clear(); }
        if (selected.Count >= 8) return;
        Rigidbody? body = item.GetComponent<Rigidbody>();
        if (Mode == "Prop Slingshot" && body == null) { CreativeTools.Notice("This prop has no physics body to launch."); return; }
        var chosen = new Prop { Item = item, Body = body, Saved = item.transform.position };
        if (body != null) { chosen.Kinematic = body.isKinematic; chosen.Gravity = body.useGravity; if (Mode is "Owned Prop Orbit" or "Owned Prop Formation" or "Prop Path Recorder") { body.isKinematic = true; body.useGravity = false; } }
        selected.Add(chosen);
        length = frame = 0; recording = replaying = false;
        CreativeTools.Notice(item.name + " selected.");
    }

    private void Path(float now)
    {
        Prop prop = selected[0];
        if (A)
        {
            if (!recording) { recording = true; replaying = false; length = frame = 0; nextSample = 0f; }
            prop.Item.transform.position = CreativeTools.Right.position;
            if (now >= nextSample && length < path.Length) { nextSample = now + 0.08f; path[length++] = CreativeTools.Right.position; }
        }
        else if (recording) { recording = false; replaying = length > 1; frame = 0; nextSample = now; }
        if (!replaying || now < nextSample) return;
        nextSample = now + 0.08f;
        prop.Item.transform.position = path[frame++];
        if (frame >= length) { frame = 0; replaying = false; }
    }

    private static void Restore(Prop prop)
    {
        if (prop.Body != null) { prop.Body.isKinematic = prop.Kinematic; prop.Body.useGravity = prop.Gravity; }
    }

    protected override void Cleanup()
    {
        foreach (Prop prop in selected) Restore(prop);
        selected.Clear();
        GunLib.Hide();
    }
}
