// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zenith.Mods.Rig;

public static class TrollingPoses
{
    internal static float Speed = 1f, Power = 1f, ArmReach = 1.1f;

    [MenuButton("Behind Back Hands", ButtonType.Toggle, Category = "Rig", Order = 900, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableBehindBackHands() => RigRuntime.Enable<BehindBackHandsPose>("Behind Back Hands");
    [MenuDisable("Behind Back Hands")]
    public static void DisableBehindBackHands() => RigRuntime.Disable("Behind Back Hands");

    [MenuButton("Arms Forward", ButtonType.Toggle, Category = "Rig", Order = 901, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableArmsForward() => RigRuntime.Enable<ArmsForwardPose>("Arms Forward");
    [MenuDisable("Arms Forward")]
    public static void DisableArmsForward() => RigRuntime.Disable("Arms Forward");

    [MenuButton("Hands Up", ButtonType.Toggle, Category = "Rig", Order = 902, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableHandsUp() => RigRuntime.Enable<HandsUpPose>("Hands Up");
    [MenuDisable("Hands Up")]
    public static void DisableHandsUp() => RigRuntime.Disable("Hands Up");

    [MenuButton("Prayer Hands", ButtonType.Toggle, Category = "Rig", Order = 903, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnablePrayerHands() => RigRuntime.Enable<PrayerHandsPose>("Prayer Hands");
    [MenuDisable("Prayer Hands")]
    public static void DisablePrayerHands() => RigRuntime.Disable("Prayer Hands");

    [MenuButton("Crossed Arms", ButtonType.Toggle, Category = "Rig", Order = 904, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableCrossedArms() => RigRuntime.Enable<CrossedArmsPose>("Crossed Arms");
    [MenuDisable("Crossed Arms")]
    public static void DisableCrossedArms() => RigRuntime.Disable("Crossed Arms");

    [MenuButton("Helicopter Arms", ButtonType.Toggle, Category = "Rig", Order = 905, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableHelicopterArms() => RigRuntime.Enable<HelicopterArmsPose>("Helicopter Arms");
    [MenuDisable("Helicopter Arms")]
    public static void DisableHelicopterArms() => RigRuntime.Disable("Helicopter Arms");

    [MenuButton("Swimmer Rig", ButtonType.Toggle, Category = "Rig", Order = 906, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableSwimmerRig() => RigRuntime.Enable<SwimmerRigPose>("Swimmer Rig");
    [MenuDisable("Swimmer Rig")]
    public static void DisableSwimmerRig() => RigRuntime.Disable("Swimmer Rig");

    [MenuButton("Backwards Ghost", ButtonType.Toggle, Category = "Rig", Order = 907, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableBackwardsGhost() => RigRuntime.Enable<BackwardsGhostPose>("Backwards Ghost");
    [MenuDisable("Backwards Ghost")]
    public static void DisableBackwardsGhost() => RigRuntime.Disable("Backwards Ghost");

    [MenuButton("Cover Face", ButtonType.Toggle, Category = "Rig", Order = 909, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableCoverFace() => RigRuntime.Enable<CoverFacePose>("Cover Face");
    [MenuDisable("Cover Face")]
    public static void DisableCoverFace() => RigRuntime.Disable("Cover Face");

    [MenuButton("Crawl Rig", ButtonType.Toggle, Category = "Rig", Order = 910, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableCrawlRig() => RigRuntime.Enable<CrawlRigPose>("Crawl Rig");
    [MenuDisable("Crawl Rig")]
    public static void DisableCrawlRig() => RigRuntime.Disable("Crawl Rig");

    [MenuButton("Creeping Ghost", ButtonType.Toggle, Category = "Rig", Order = 911, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableCreepingGhost() => RigRuntime.Enable<CreepingGhostPose>("Creeping Ghost");
    [MenuDisable("Creeping Ghost")]
    public static void DisableCreepingGhost() => RigRuntime.Disable("Creeping Ghost");

    [MenuButton("Frozen Hands", ButtonType.Toggle, Category = "Rig", Order = 913, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableFrozenHands() => RigRuntime.Enable<FrozenHandsPose>("Frozen Hands");
    [MenuDisable("Frozen Hands")]
    public static void DisableFrozenHands() => RigRuntime.Disable("Frozen Hands");

    [MenuButton("Hands Behind Head", ButtonType.Toggle, Category = "Rig", Order = 914, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableHandsBehindHead() => RigRuntime.Enable<HandsBehindHeadPose>("Hands Behind Head");
    [MenuDisable("Hands Behind Head")]
    public static void DisableHandsBehindHead() => RigRuntime.Disable("Hands Behind Head");

    [MenuButton("Hands Low", ButtonType.Toggle, Category = "Rig", Order = 915, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableHandsLow() => RigRuntime.Enable<HandsLowPose>("Hands Low");
    [MenuDisable("Hands Low")]
    public static void DisableHandsLow() => RigRuntime.Disable("Hands Low");

    [MenuButton("Hands Together", ButtonType.Toggle, Category = "Rig", Order = 916, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableHandsTogether() => RigRuntime.Enable<HandsTogetherPose>("Hands Together");
    [MenuDisable("Hands Together")]
    public static void DisableHandsTogether() => RigRuntime.Disable("Hands Together");

    [MenuButton("Hanging Ghost", ButtonType.Toggle, Category = "Rig", Order = 917, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableHangingGhost() => RigRuntime.Enable<HangingGhostPose>("Hanging Ghost");
    [MenuDisable("Hanging Ghost")]
    public static void DisableHangingGhost() => RigRuntime.Disable("Hanging Ghost");


    [MenuButton("Long Arm Pose", ButtonType.Toggle, Category = "Rig", Order = 921, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableLongArmPose() => RigRuntime.Enable<LongArmPosePose>("Long Arm Pose");
    [MenuDisable("Long Arm Pose")]
    public static void DisableLongArmPose() => RigRuntime.Disable("Long Arm Pose");

    [MenuButton("Mirror Hands", ButtonType.Toggle, Category = "Rig", Order = 922, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableMirrorHands() => RigRuntime.Enable<MirrorHandsPose>("Mirror Hands");
    [MenuDisable("Mirror Hands")]
    public static void DisableMirrorHands() => RigRuntime.Disable("Mirror Hands");

    [MenuButton("Neck Snap", ButtonType.Toggle, Category = "Rig", Order = 923, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableNeckSnap() => RigRuntime.Enable<NeckSnapPose>("Neck Snap");
    [MenuDisable("Neck Snap")]
    public static void DisableNeckSnap() => RigRuntime.Disable("Neck Snap");

    [MenuButton("Orbiting Ghost", ButtonType.Toggle, Category = "Rig", Order = 924, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableOrbitingGhost() => RigRuntime.Enable<OrbitingGhostPose>("Orbiting Ghost");
    [MenuDisable("Orbiting Ghost")]
    public static void DisableOrbitingGhost() => RigRuntime.Disable("Orbiting Ghost");

    [MenuButton("Peekaboo Ghost", ButtonType.Toggle, Category = "Rig", Order = 925, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnablePeekabooGhost() => RigRuntime.Enable<PeekabooGhostPose>("Peekaboo Ghost");
    [MenuDisable("Peekaboo Ghost")]
    public static void DisablePeekabooGhost() => RigRuntime.Disable("Peekaboo Ghost");

    [MenuButton("Pointing Ghost", ButtonType.Toggle, Category = "Rig", Order = 926, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnablePointingGhost() => RigRuntime.Enable<PointingGhostPose>("Pointing Ghost");
    [MenuDisable("Pointing Ghost")]
    public static void DisablePointingGhost() => RigRuntime.Disable("Pointing Ghost");

    [MenuButton("Possessed Ghost", ButtonType.Toggle, Category = "Rig", Order = 927, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnablePossessedGhost() => RigRuntime.Enable<PossessedGhostPose>("Possessed Ghost");
    [MenuDisable("Possessed Ghost")]
    public static void DisablePossessedGhost() => RigRuntime.Disable("Possessed Ghost");

    [MenuButton("Sleep Rig", ButtonType.Toggle, Category = "Rig", Order = 928, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableSleepRig() => RigRuntime.Enable<SleepRigPose>("Sleep Rig");
    [MenuDisable("Sleep Rig")]
    public static void DisableSleepRig() => RigRuntime.Disable("Sleep Rig");

    [MenuButton("Slow Reach", ButtonType.Toggle, Category = "Rig", Order = 929, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableSlowReach() => RigRuntime.Enable<SlowReachPose>("Slow Reach");
    [MenuDisable("Slow Reach")]
    public static void DisableSlowReach() => RigRuntime.Disable("Slow Reach");

    [MenuButton("Spazz Head", ButtonType.Toggle, Category = "Rig", Order = 930, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableSpazzHead() => RigRuntime.Enable<SpazzHeadPose>("Spazz Head");
    [MenuDisable("Spazz Head")]
    public static void DisableSpazzHead() => RigRuntime.Disable("Spazz Head");

    [MenuButton("Trailing Ghost", ButtonType.Toggle, Category = "Rig", Order = 931, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableTrailingGhost() => RigRuntime.Enable<TrailingGhostPose>("Trailing Ghost");
    [MenuDisable("Trailing Ghost")]
    public static void DisableTrailingGhost() => RigRuntime.Disable("Trailing Ghost");

    [MenuButton("Wave Pose", ButtonType.Toggle, Category = "Rig", Order = 932, runOption = RunOption.Once, Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableWavePose() => RigRuntime.Enable<WavePosePose>("Wave Pose");
    [MenuDisable("Wave Pose")]
    public static void DisableWavePose() => RigRuntime.Disable("Wave Pose");

    [MenuButton("Fan", ButtonType.Toggle, Category = "Rig", Order = 933, runOption = RunOption.Once, Controls = "X / F (Wand: RT)", Description = "Avatar pose; releases for menu interaction and restores tracking when disabled.")]
    public static void EnableFan() => RigRuntime.Enable<FanPose>("Fan");
    [MenuDisable("Fan")]
    public static void DisableFan() => RigRuntime.Disable("Fan");

    [MenuButton("Trolling Pose Speed", ButtonType.Option, Category = "Settings", Order = 3600, ForCategory = "Rig", Options = new[] { "1x", "0.5x", "1.5x", "2x" }, Notify = false)]
    public static void SetSpeed() => Speed = new[] { 1f, .5f, 1.5f, 2f }[ButtonManager.GetButton("Trolling Pose Speed")!.OptionIndex];
    [MenuButton("Trolling Pose Intensity", ButtonType.Option, Category = "Settings", Order = 3601, ForMods = new[] { "Spazz Head" }, Options = new[] { "Normal", "Low", "High" }, Notify = false)]
    public static void SetPower() => Power = new[] { 1f, .5f, 1.5f }[ButtonManager.GetButton("Trolling Pose Intensity")!.OptionIndex];
    [MenuButton("Pose Arm Length", ButtonType.Option, Category = "Settings", Order = 3602, ForMods = new[] { "Behind Back Hands", "Arms Forward" }, Options = new[] { "Long", "Short", "Extra Long", "Maximum" }, Notify = false)]
    public static void SetReach() => ArmReach = new[] { 1.1f, .65f, 1.5f, 2f }[ButtonManager.GetButton("Pose Arm Length")!.OptionIndex];
}

internal abstract class TrollingPose : RigBehaviour
{
    protected abstract string Mode { get; }
    private Vector3 anchor, leftAnchor, rightAnchor, leftPosition, rightPosition;
    private Quaternion leftRotation, rightRotation;
    private readonly CreativeTools.Session session = new();
    private Transform? leftModel, rightModel, leftTracker, rightTracker;
    private readonly Vector3[] trail = new Vector3[20];
    private int trailIndex;
    private float nextTrail;

    protected override void OnEnable()
    {
        var rig = VRRig.LocalRig;
        anchor = rig.transform.position;
        session.Changed();
        leftAnchor = rig.leftHand.rigTarget.position;
        rightAnchor = rig.rightHand.rigTarget.position;
        leftTracker = CreativeTools.Left;
        rightTracker = CreativeTools.Right;
        leftModel = rig.leftHandTransform;
        rightModel = rig.rightHandTransform;
        if (leftModel != null) { leftPosition = leftModel.localPosition; leftRotation = leftModel.localRotation; }
        if (rightModel != null) { rightPosition = rightModel.localPosition; rightRotation = rightModel.localRotation; }
        for (int i = 0; i < trail.Length; i++) trail[i] = anchor;
    }

    protected override void LateUpdate()
    {
        if (session.Changed()) { ButtonManager.SetEnabled(Mode, false); return; }
        if (Core.Main.IsMenuOpen || Mode == "Fan" && !(Mods.Settings.ControllerSettings.WandMode ? InputLib.RightTrigger : InputLib.LeftControllerXButton) && !(ModInput.DesktopAllowed && Keyboard.current?.fKey.isPressed == true))
        { RigRuntime.RestorePose(); return; }
        var rig = VRRig.LocalRig;
        var head = CreativeTools.Head;
        float scale = CreativeTools.Scale, time = Time.unscaledTime * TrollingPoses.Speed;
        Vector3 center = CreativeTools.Position;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 left = CreativeTools.Left.position, r = CreativeTools.Right.position;
        RigRuntime.ToggleRig(false);
        rig.transform.SetPositionAndRotation(center + Vector3.up * (.15f * scale), Quaternion.LookRotation(forward));
        if (rig.head.rigTarget != head) rig.head.rigTarget.SetPositionAndRotation(head.position, head.rotation);
        GhostPose(center, forward, right, head, scale, time, ref left, ref r);
        Vector3 jitter = new(Mathf.Sin(time * 29), Mathf.Sin(time * 37 + 1), Mathf.Sin(time * 41 + 2));
        switch (Mode)
        {
            case "Spazz Head":
                if (rig.head.rigTarget != head)
                    rig.head.rigTarget.rotation = head.rotation * Quaternion.Euler(jitter * 40f * TrollingPoses.Power);
                break;
            case "Hands Low":
                left = center + (-right * .2f - Vector3.up * .5f) * scale;
                r = center + (right * .2f - Vector3.up * .5f) * scale;
                break;
            case "Hands Together":
                left = center + (forward * .35f - right * .035f) * scale;
                r = center + (forward * .35f + right * .035f) * scale;
                break;
            case "Wave Pose":
                r = head.position + (right * .35f + Vector3.up * (.25f + .12f * Mathf.Sin(time * 7))) * scale;
                break;
            case "Long Arm Pose":
                left = center + (left - center) * 1.5f;
                r = center + (r - center) * 1.5f;
                break;
            case "Behind Back Hands":
                left = center + (-forward * TrollingPoses.ArmReach - right * .18f - Vector3.up * .08f) * scale;
                r = center + (-forward * TrollingPoses.ArmReach + right * .18f - Vector3.up * .08f) * scale;
                break;
            case "Arms Forward":
                left = center + (forward * TrollingPoses.ArmReach - right * .18f + Vector3.up * .12f) * scale;
                r = center + (forward * TrollingPoses.ArmReach + right * .18f + Vector3.up * .12f) * scale;
                break;
            case "Hands Up":
                left = head.position + (-right * .25f + Vector3.up * .45f) * scale;
                r = head.position + (right * .25f + Vector3.up * .45f) * scale;
                break;
            case "Prayer Hands":
                left = center + (forward * .3f - right * .025f + Vector3.up * .15f) * scale;
                r = center + (forward * .3f + right * .025f + Vector3.up * .15f) * scale;
                break;
            case "Crossed Arms":
                left = center + (forward * .17f + right * .2f + Vector3.up * .15f) * scale;
                r = center + (forward * .17f - right * .2f + Vector3.up * .15f) * scale;
                break;
            case "Helicopter Arms":
                left = center + (right * Mathf.Cos(time * 5) + forward * Mathf.Sin(time * 5)) * .7f * scale;
                r = center - (right * Mathf.Cos(time * 5) + forward * Mathf.Sin(time * 5)) * .7f * scale;
                break;
            case "Swimmer Rig":
                left = center + (forward * Mathf.Sin(time * 3) + Vector3.up * Mathf.Cos(time * 3) - right * .22f) * .6f * scale;
                r = center + (-forward * Mathf.Sin(time * 3) - Vector3.up * Mathf.Cos(time * 3) + right * .22f) * .6f * scale;
                break;
            case "Mirror Hands":
                (left, r) = (r, left);
                break;
            case "Crawl Rig":
                rig.transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(65, 0, 0);
                left = center + (forward * .45f - right * .35f - Vector3.up * .35f) * scale;
                r = center + (forward * .45f + right * .35f - Vector3.up * .35f) * scale;
                break;
            case "Sleep Rig":
                rig.transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0, 0, 85);
                break;
            case "Fan":
                left = center + (Vector3.up * Mathf.Cos(time * 15f) + right * Mathf.Sin(time * 15f)) * (2f * scale);
                r = center + (-Vector3.up * Mathf.Cos(time * 15f) + right * Mathf.Sin(time * 15f)) * (2f * scale);
                break;
        }
        PoseHand(rig.leftHand.rigTarget, CreativeTools.Left, left, head.rotation);
        PoseHand(rig.rightHand.rigTarget, CreativeTools.Right, r, head.rotation);
        PoseHand(rig.leftHandTransform, CreativeTools.Left, left, head.rotation);
        PoseHand(rig.rightHandTransform, CreativeTools.Right, r, head.rotation);
    }
    private void GhostPose(Vector3 center, Vector3 forward, Vector3 right, Transform head, float scale, float time, ref Vector3 left, ref Vector3 hand)
    {
        var rig = VRRig.LocalRig;
        Vector3 offset = Vector3.zero, headPoint = head.position;
        Quaternion turn = Quaternion.LookRotation(forward), headTurn = head.rotation;
        bool full = false, changeHead = false;
        switch (Mode)
        {
            case "Trailing Ghost":
                if (Time.unscaledTime >= nextTrail)
                {
                    nextTrail = Time.unscaledTime + .08f;
                    trail[trailIndex] = center;
                    trailIndex = (trailIndex + 1) % trail.Length;
                }
                offset = Vector3.ClampMagnitude(trail[trailIndex] - center, 3f * scale);
                full = true;
                break;
            case "Peekaboo Ghost":
                offset = Vector3.up * (-.55f + (.5f + .5f * Mathf.Sin(time * 1.5f)) * .6f) * scale;
                headTurn *= Quaternion.Euler(0, 0, 12 * Mathf.Sin(time));
                full = true;
                break;
            case "Hanging Ghost":
                offset = Vector3.up * .9f * scale;
                turn *= Quaternion.Euler(0, 0, 180);
                left = head.position + (-right * .2f + Vector3.up * .5f) * scale;
                hand = head.position + (right * .2f + Vector3.up * .5f) * scale;
                full = true;
                break;
            case "Backwards Ghost":
                turn *= Quaternion.Euler(0, 180, 0);
                left = center + (right * .35f - forward * .2f) * scale;
                hand = center + (-right * .35f - forward * .2f) * scale;
                full = true;
                break;
            case "Creeping Ghost":
                offset = Vector3.down * .3f * scale;
                turn *= Quaternion.Euler(70, 0, 0);
                headTurn *= Quaternion.Euler(-20, 0, 0);
                left = center + (forward * .45f - right * .3f - Vector3.up * .3f) * scale;
                hand = center + (forward * .45f + right * .3f - Vector3.up * .3f) * scale;
                full = true;
                break;
            case "Possessed Ghost":
                turn *= Quaternion.Euler(0, 0, Mathf.Sin(time * 1.1f) * 20);
                headTurn *= Quaternion.Euler(15, 0, 45);
                left = center + (-right * .5f + Vector3.up * (.2f + Mathf.Sin(time * 1.5f) * .2f)) * scale;
                hand = center + (right * .5f + Vector3.up * (.2f - Mathf.Sin(time * 1.5f) * .2f)) * scale;
                full = true;
                break;
            case "Orbiting Ghost":
                offset = (right * Mathf.Cos(time * .7f) + forward * Mathf.Sin(time * .7f)) * .9f * scale;
                turn = Quaternion.LookRotation(-offset.normalized);
                headTurn = Quaternion.LookRotation(head.position - (head.position + offset), Vector3.up);
                full = true;
                break;
            case "Frozen Hands":
                left = leftAnchor;
                hand = rightAnchor;
                break;
            case "Hands Behind Head":
                left = head.position + (-forward * .12f - right * .16f + Vector3.up * .03f) * scale;
                hand = head.position + (-forward * .12f + right * .16f + Vector3.up * .03f) * scale;
                break;
            case "Cover Face":
                left = head.position + (forward * .13f - right * .07f) * scale;
                hand = head.position + (forward * .13f + right * .07f) * scale;
                break;
            case "Pointing Ghost":
                left = center + (-right * .2f - Vector3.up * .35f) * scale;
                hand = head.position + (forward * .85f + right * .12f - Vector3.up * .12f) * scale;
                break;
            case "Neck Snap":
                headTurn *= Quaternion.Euler(115, 0, 0);
                changeHead = true;
                break;
            case "Slow Reach":
                float reach = .25f + (.5f + .5f * Mathf.Sin(time * .9f)) * .6f;
                left = center + (forward * reach - right * .13f + Vector3.up * .1f) * scale;
                hand = center + (forward * reach + right * .13f + Vector3.up * .1f) * scale;
                break;
        }
        if (full)
        {
            rig!.enabled = false;
            rig.transform.SetPositionAndRotation(center + offset, turn);
            left += offset;
            hand += offset;
            headPoint += offset;
            changeHead = true;
        }
        if (changeHead && rig!.head.rigTarget != head)
            rig.head.rigTarget.SetPositionAndRotation(headPoint, headTurn);
    }
    private static void PoseHand(Transform target, Transform tracking, Vector3 position, Quaternion turn)
    {
        if (target != null && target != tracking) target.SetPositionAndRotation(position, turn);
    }
    protected override void OnDisable()
    {
        if (leftModel != null && leftModel != leftTracker) leftModel.SetLocalPositionAndRotation(leftPosition, leftRotation);
        if (rightModel != null && rightModel != rightTracker) rightModel.SetLocalPositionAndRotation(rightPosition, rightRotation);
        RigRuntime.RestorePose();
    }
}
internal sealed class BehindBackHandsPose : TrollingPose { protected override string Mode => "Behind Back Hands"; }
internal sealed class ArmsForwardPose : TrollingPose { protected override string Mode => "Arms Forward"; }
internal sealed class HandsUpPose : TrollingPose { protected override string Mode => "Hands Up"; }
internal sealed class PrayerHandsPose : TrollingPose { protected override string Mode => "Prayer Hands"; }
internal sealed class CrossedArmsPose : TrollingPose { protected override string Mode => "Crossed Arms"; }
internal sealed class HelicopterArmsPose : TrollingPose { protected override string Mode => "Helicopter Arms"; }
internal sealed class SwimmerRigPose : TrollingPose { protected override string Mode => "Swimmer Rig"; }
internal sealed class BackwardsGhostPose : TrollingPose { protected override string Mode => "Backwards Ghost"; }
internal sealed class CoverFacePose : TrollingPose { protected override string Mode => "Cover Face"; }
internal sealed class CrawlRigPose : TrollingPose { protected override string Mode => "Crawl Rig"; }
internal sealed class CreepingGhostPose : TrollingPose { protected override string Mode => "Creeping Ghost"; }
internal sealed class FrozenHandsPose : TrollingPose { protected override string Mode => "Frozen Hands"; }
internal sealed class HandsBehindHeadPose : TrollingPose { protected override string Mode => "Hands Behind Head"; }
internal sealed class HandsLowPose : TrollingPose { protected override string Mode => "Hands Low"; }
internal sealed class HandsTogetherPose : TrollingPose { protected override string Mode => "Hands Together"; }
internal sealed class HangingGhostPose : TrollingPose { protected override string Mode => "Hanging Ghost"; }
internal sealed class LongArmPosePose : TrollingPose { protected override string Mode => "Long Arm Pose"; }
internal sealed class MirrorHandsPose : TrollingPose { protected override string Mode => "Mirror Hands"; }
internal sealed class NeckSnapPose : TrollingPose { protected override string Mode => "Neck Snap"; }
internal sealed class OrbitingGhostPose : TrollingPose { protected override string Mode => "Orbiting Ghost"; }
internal sealed class PeekabooGhostPose : TrollingPose { protected override string Mode => "Peekaboo Ghost"; }
internal sealed class PointingGhostPose : TrollingPose { protected override string Mode => "Pointing Ghost"; }
internal sealed class PossessedGhostPose : TrollingPose { protected override string Mode => "Possessed Ghost"; }
internal sealed class SleepRigPose : TrollingPose { protected override string Mode => "Sleep Rig"; }
internal sealed class SlowReachPose : TrollingPose { protected override string Mode => "Slow Reach"; }
internal sealed class SpazzHeadPose : TrollingPose { protected override string Mode => "Spazz Head"; }
internal sealed class TrailingGhostPose : TrollingPose { protected override string Mode => "Trailing Ghost"; }
internal sealed class WavePosePose : TrollingPose { protected override string Mode => "Wave Pose"; }
internal sealed class FanPose : TrollingPose { protected override string Mode => "Fan"; }
