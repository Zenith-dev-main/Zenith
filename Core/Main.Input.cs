// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Settings;

namespace Zenith.Core;

public partial class Main
{
    public enum FaceButton { Auto, Y, B, X, A, Disabled }
    public static Key OpenKey = Key.Z;
    public static FaceButton OpenButton = FaceButton.Y;
    public static Vector3 VRMenuPosition = new(0f, 0.02f, 0f);
    public static Vector3 VRMenuRotation = Vector3.zero;
    private static readonly Vector3 DesktopPosition = new(-0.12f, -0.02f, 0.8f);

    private const int DesktopPriority = 25;
    private static readonly DesktopCursor WindowCursor = new();
    private static Camera? PCamera;
    private static readonly FaceButtonGate MenuFace = new();
    private static GameObject? FingerPointer;
    private static Material? PointerMaterial;
    private static Transform? PointerIndex, PointerMiddle;
    private static bool Touching;
    private static float PreviousDepth;
    private static int PositionReturnAlignment;
    private static Transform? Palm;
    private static bool RightPalm;
    private static Quaternion PalmBase, PalmTurn;
    private static Vector3 PalmOffset;

    private static void CheckOpen(Keyboard? keyboard)
    {
        WindowCursor.Set(Mouse.current != null && GUIManager.HasVisibleWindows);
        bool face = ControllerInputPoller.instance != null && OpenButton switch
        {
            FaceButton.A => InputLib.RightControllerAButton,
            FaceButton.B => InputLib.RightControllerBButton,
            FaceButton.X => InputLib.LeftControllerXButton,
            FaceButton.Y => InputLib.LeftControllerYButton,
            _ => false
        };
        if (ControllerSettings.WandMode)
        {
            if (OpenButton is FaceButton.A or FaceButton.B) face = InputLib.RightControllerAButton || InputLib.RightControllerBButton;
            else if (OpenButton is FaceButton.X or FaceButton.Y) face = InputLib.LeftControllerXButton || InputLib.LeftControllerYButton;
        }
        bool vr = MenuFace.Tick(face, ControllerInputPoller.instance != null && ControllerSettings.VROpenEnabled, (int)OpenButton + (ControllerSettings.WandMode ? 100 : 0));
        bool pc = !TextInputActive && Application.isFocused && keyboard != null && keyboard[OpenKey].wasPressedThisFrame;
        if (!pc && !vr) return;
        bool close = IsMenuOpen && OnPC == pc;
        if (IsMenuOpen) RemoveMenu();
        if (close) return;
        OnPC = pc;
        CreateMenu();
    }

    internal static Camera? DesktopCamera() => PCamera = DesktopCameraLib.Get();
    private static void ShowCursor() => DesktopCursor.Tick(Mouse.current != null);
    private static void RestoreCursor() => DesktopCursor.Tick(false);

    private static bool DesktopOpen() => IsMenuOpen && OnPC && MenuMain != null && MenuMain.activeInHierarchy;

    private static void InitializeDesktopInput()
    {
        DesktopPanels.Register("Zenith", DesktopOpen);
        DesktopPointer.Register("Zenith", DesktopPriority, DesktopPointerOverMenu);
    }

    private static void ShutdownDesktopInput()
    {
        DesktopPointer.Remove("Zenith");
        DesktopPanels.Remove("Zenith");
        RestoreCursor();
        WindowCursor.Set(false);
        DesktopCameraLib.Clear();
        PCamera = null;
    }

    private static bool DesktopPoint(Camera camera, Vector2 screen, out Vector2 point)
    {
        point = default;
        if (MenuMain == null || !camera.pixelRect.Contains(screen) || !MenuFacing.Front(MenuMain.transform, camera)) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)MenuMain.transform, screen, camera, out var local)) return false;
        point = PanelPoint(local);
        return true;
    }

    private static bool DesktopPointerOverMenu(Vector2 gui)
    {
        if (GUIManager.ContainsPointer(gui)) return true;
        if (!DesktopOpen() || View == null) return false;
        var camera = DesktopCamera();
        if (camera == null || !DesktopPoint(camera, new Vector2(gui.x, Screen.height - gui.y), out var point)) return false;
        return DesignStore.Open && new Rect(880,0,650,1120).Contains(point) || MenuLayout.Panel.Contains(point) || View.KeyboardVisible && MenuLayout.Keyboard.Contains(point)
            || MenuLayout.Discord.Contains(point) || MenuLayout.Leave.Contains(point) || MenuLayout.Search.Contains(point)
            || MenuLayout.Previous.Contains(point) || MenuLayout.Next.Contains(point) || point.y >= MenuLayout.Home.y && View.Hit(point) != null;
    }

    private static void FitDesktop()
    {
        if (PCamera == null || MenuMain == null || View == null) return;
        Transform menu = MenuMain.transform;
        if (menu.parent != PCamera.transform)
        {
            menu.SetParent(PCamera.transform, false);
            menu.localRotation = Quaternion.identity;
            MenuMain.GetComponent<Canvas>().worldCamera = PCamera;
        }
        float depth = Mathf.Max(DesktopPosition.z, PCamera.nearClipPlane + 0.08f);
        float height = 2f * (PCamera.orthographic ? PCamera.orthographicSize : depth * Mathf.Tan(PCamera.fieldOfView * Mathf.Deg2Rad * 0.5f));
        float width = height * PCamera.aspect;
        Rect bounds = MenuLayout.DesktopBounds(View.KeyboardVisible);
        float fit = Mathf.Min(height * 0.90f / bounds.height, width * 0.94f / bounds.width);
        float scale = Mathf.Min(0.74f / MenuLayout.Height, fit);
        if (scale <= 0 || float.IsInfinity(scale) || float.IsNaN(scale)) return;
        Vector3 pos = DesktopPosition;
        pos.z = depth;
        if (View.KeyboardVisible || DesignStore.Open)
        {
            pos.x = (MenuLayout.Width / 2 - bounds.center.x) * scale;
            pos.y = (bounds.center.y - MenuLayout.Height / 2) * scale;
        }
        else
        {
            pos.x = Mathf.Max(pos.x, (bounds.width * scale - width * 0.96f) / 2);
            pos.y = Mathf.Max(pos.y, (bounds.height * scale - height * 0.96f) / 2);
        }
        if (menu.localPosition != pos) menu.localPosition = pos;
        if (menu.localScale.x != scale) menu.localScale = Vector3.one * scale;
    }

    private static Vector2 PanelPoint(Vector3 local) => new(local.x + MenuLayout.Width / 2, MenuLayout.Height / 2 - local.y);

    private static void DesktopInput()
    {
        if (!Application.isFocused || View == null) { RestoreCursor(); return; }
        Camera? camera = DesktopCamera();
        if (camera == null) { RemoveMenu(); return; }
        ShowCursor();
        FitDesktop();
        Mouse? mouse = Mouse.current;
        if (mouse == null) return;
        Vector2 screen = mouse.position.ReadValue();
        Vector2 gui = new(screen.x, Screen.height - screen.y);
        if (GUIManager.ContainsPointer(gui) || DesktopPointer.Blocked(DesktopPriority, gui) || !DesktopPoint(camera, screen, out var point))
        {
            View.Hover(null);
            return;
        }
        var button = View.Hit(point);
        View.Hover(button);
        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (button != null) button.Press();
            else if (TextInputActive && (!View.KeyboardVisible || !MenuLayout.Keyboard.Contains(point))) BlurTextInput();
        }
        else if (MenuLayout.Panel.Contains(point) && !SoundboardControlOpen && (PositionOpen || CategoryManager.TotalPages > 1))
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (PositionOpen && wheel != 0) View.ChangeAxis(wheel > 0 ? -1 : 1);
            else if (wheel > 0) CategoryManager.PreviousPage();
            else if (wheel < 0) CategoryManager.NextPage();
        }
    }

    private static bool HandsReady() => GorillaTagger.Instance != null && GorillaTagger.Instance.leftHandTransform != null
        && GorillaTagger.Instance.rightHandTransform != null && GorillaTagger.Instance.headCollider != null;

    internal static void PositionHand()
    {
        if (MenuMain == null || OnPC || !HandsReady()) return;
        var tagger = GorillaTagger.Instance;
        RightPalm = MenuSettings.RightPalm;
        Palm = RightPalm ? tagger.rightHandTransform : tagger.leftHandTransform;
        Transform menu = MenuMain.transform;
        menu.SetParent(Palm, false);
        UpdatePlacement(false);
        ClearPointer();
        FingerPointer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        FingerPointer.name = "Zenith Finger";
        FingerPointer.layer = 2;
        var collider = FingerPointer.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        FingerPointer.transform.localScale = Vector3.one * 0.013f;
        PointerIndex = PointerMiddle = null;
        UpdatePointerPosition();
        if (PointerMaterial == null)
        {
            Shader shader = Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
            if (shader != null) PointerMaterial = new Material(shader) { color = MenuOutlineColor };
        }
        if (PointerMaterial != null) FingerPointer.GetComponent<Renderer>().sharedMaterial = PointerMaterial;
    }

    private static void FaceHead(bool initial)
    {
        var head = GorillaTagger.Instance.headCollider.transform;
        Vector3 direction = Palm!.position - head.position;
        if (!MenuSettings.FaceHead) direction.y = 0;
        if (direction.sqrMagnitude < 0.0001f) direction = head.forward;
        Vector3 up = MenuSettings.FaceHead ? head.up : Vector3.up;
        Quaternion target = Quaternion.Inverse(Palm.rotation) * Quaternion.LookRotation(direction, up) * Quaternion.Euler(VRMenuRotation);
        PalmBase = initial ? target : Quaternion.RotateTowards(PalmBase, target, 720f * Time.unscaledDeltaTime);
        ApplyPalmPose();
    }

    private static float[] RotationValues(Quaternion value) => new[] { value.x, value.y, value.z, value.w };
    private static Quaternion Rotation(float[] q) => new Quaternion(q[0], q[1], q[2], q[3]).normalized;

    internal static PalmPose? CurrentPalmPose()
    {
        if (OnPC || !IsMenuOpen || MenuMain == null || Palm == null || !HandsReady() ||
            MenuSettings.Mode != MenuSettings.Alignment.Palm || RightPalm != MenuSettings.RightPalm ||
            Palm != (RightPalm ? GorillaTagger.Instance.rightHandTransform : GorillaTagger.Instance.leftHandTransform)) return null;
        var menu = MenuMain.transform;
        if (menu.parent != Palm) return null;
        var local = menu.localPosition;
        var pose = new PalmPose
        {
            X = local.x, Y = local.y, Z = local.z, Rotation = RotationValues(menu.localRotation),
            Scale = menu.localScale.x, SizeFactor = MenuSettings.Size
        };
        return pose.Valid() ? pose : null;
    }

    internal static void UpdatePlacement(bool recenter)
    {
        if (OnPC || MenuMain == null || Palm == null || !HandsReady()) return;
        PreviousDepth = -1000;
        Touching = true;
        var menu = MenuMain.transform;
        var mode = MenuSettings.Mode;
        bool preset = mode == MenuSettings.Alignment.Default;
        if (preset && MenuPreferences.CurrentDefault is { } pose)
        {
            menu.localPosition = new Vector3(pose.X, pose.Y, pose.Z);
            menu.localRotation = Rotation(pose.Rotation);
            menu.localScale = Vector3.one * (pose.Scale * (MenuSettings.Size / pose.SizeFactor));
            StudioBaseScale = menu.localScale;
            ApplyStudioPlacement();
            return;
        }

        var pos = preset ? PalmSettings.Preset(RightPalm) : MenuPreferences.CurrentPalm;
        bool useOffsets = mode != MenuSettings.Alignment.Palm;
        PalmOffset = useOffsets ? new Vector3(-pos.Side, pos.Height, -0.068f - pos.Distance) : Vector3.back * 0.068f;
        PalmTurn = useOffsets ? Quaternion.Euler(PalmSettings.Angle(pos.Pitch), PalmSettings.Angle(pos.Yaw), PalmSettings.Angle(pos.Roll)) : Quaternion.identity;
        menu.localScale = Vector3.one * (0.00044f * MenuSettings.Size * (useOffsets ? pos.Size : 1f));
        StudioBaseScale = menu.localScale;
        bool useBase = preset || (mode == MenuSettings.Alignment.Position && !recenter);
        if (useBase && pos.BaseRotation != null)
        {
            PalmBase = Rotation(pos.BaseRotation);
            ApplyPalmPose();
            return;
        }
        FaceHead(true);
        if (mode == MenuSettings.Alignment.Position) pos.BaseRotation = RotationValues(PalmBase);
    }

    private static void ApplyPalmPose()
    {
        Transform menu = MenuMain!.transform;
        menu.localRotation = PalmBase * PalmTurn;
        menu.localPosition = VRMenuPosition + PalmBase * PalmOffset;
        ApplyStudioPlacement();
    }

    private static Vector3 StudioBaseScale = Vector3.one * .00044f;

    private static void ApplyStudioPlacement()
    {
        if (MenuMain == null || OnPC || DesignStore.Active is not {} doc) return;
        var menu = MenuMain.transform;
        if (!doc.UseSavedAlignment)
        {
            menu.localPosition = VRMenuPosition + Vector3.back * .068f;
            menu.localRotation = PalmBase;
        }
        menu.localPosition += doc.Offset;
        menu.localRotation *= Quaternion.Euler(doc.Angles);
        menu.localScale = StudioBaseScale * (doc.PhysicalScale);
    }

    private static void HandInput()
    {
        if (!HandsReady() || MenuMain == null || View == null) { RemoveMenu(); return; }
        if (FingerPointer == null || Palm != (RightPalm ? GorillaTagger.Instance.rightHandTransform : GorillaTagger.Instance.leftHandTransform)) PositionHand();
        else if (MenuSettings.FaceHead) FaceHead(false);
        if (FingerPointer == null) return;
        UpdatePointerPosition();
        if (!MenuFacing.Front(MenuMain.transform, GorillaTagger.Instance.headCollider.transform.position))
        {
            View.Hover(null);
            Touching = true;
            PreviousDepth = -1000;
            return;
        }
        Vector3 local = MenuMain.transform.InverseTransformPoint(FingerPointer.transform.position);
        var button = View.Hit(PanelPoint(local));
        float depth = local.z * MenuMain.transform.localScale.z;
        View.Hover(depth >= -0.042f && depth <= 0.012f ? button : null);
        if (depth < -0.016f) Touching = false;
        bool tap = !Touching && PreviousDepth < -0.007f && depth >= -0.007f && depth < 0.035f;
        PreviousDepth = depth;
        if (!tap) return;
        Touching = true;
        button?.Press(!RightPalm);
    }

    private static void ClearPointer()
    {
        if (FingerPointer != null) { FingerPointer.SetActive(false); Destroy(FingerPointer); }
        FingerPointer = null;
        PointerIndex = PointerMiddle = null;
    }

    private static void UpdatePointerPosition()
    {
        if (FingerPointer == null) return;
        var hand = RightPalm ? GorillaTagger.Instance.leftHandTransform : GorillaTagger.Instance.rightHandTransform;
        FingerPointer.transform.position = hand.position + hand.rotation * new Vector3(0, -0.1f, 0);
        if (PointerIndex == null || PointerMiddle == null)
        {
            var rig = VRRig.LocalRig;
            PointerIndex = RightPalm ? rig?.leftIndex?.fingerBone3 : rig?.rightIndex?.fingerBone3;
            PointerMiddle = RightPalm ? rig?.leftMiddle?.fingerBone3 : rig?.rightMiddle?.fingerBone3;
        }
        if (PointerIndex == null || PointerMiddle == null) return;
        Vector3 index = PointerIndex.position, middle = PointerMiddle.position;
        float gap = Vector3.Distance(index, middle);
        if (gap < 0.004f || gap > 0.08f) return;
        FingerPointer.transform.position = (index + middle) * 0.5f;
        FingerPointer.transform.localScale = Vector3.one * Mathf.Clamp(gap * 0.45f, 0.006f, 0.012f);
    }
}
