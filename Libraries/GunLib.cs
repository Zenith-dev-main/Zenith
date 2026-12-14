using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Zenith.Core;
using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Libraries;

public static class GunLib
{
    public static GameObject? Pointer;
    public static RaycastHit LastHit;
    public static bool HasHit;
    public static bool Enabled;
    private static LineRenderer? Line;
    private static Material? PointerMaterial;
    private static RaycastHit[] Hits = new RaycastHit[32];
    private static bool LeftHand;
    private static bool Desktop => !XRSettings.isDeviceActive || Mouse.current?.rightButton.isPressed == true;
    public static Transform? AimHand => GorillaTagger.Instance == null ? null :
        LeftHand ? GorillaTagger.Instance.leftHandTransform : GorillaTagger.Instance.rightHandTransform;

    public static bool AimPressed => !Main.IsMenuOpen && (Desktop
        ? Application.isFocused && Mouse.current?.rightButton.isPressed == true
        : ControllerInputPoller.instance != null && (LeftHand ? InputLib.LeftGrab : InputLib.RightGrab));

    public static bool SelectPressed => !Main.IsMenuOpen && (Desktop
        ? Application.isFocused && Mouse.current?.leftButton.isPressed == true
        : ControllerInputPoller.instance != null && (LeftHand ? InputLib.LeftTrigger : InputLib.RightTrigger));

    [MenuButton("Gun Hand", ButtonType.Option, Category = "Settings", Order = 152, Options = new[] { "Right", "Left" }, Notify = false)]
    public static void SetHand()
    {
        LeftHand = ButtonManager.GetButton("Gun Hand")?.OptionIndex == 1;
        var example = ButtonManager.GetButton("Pointer Test");
        if (example != null) example.Attribute.Controls = LeftHand ? "(LG)(LT) / (RMB)(LMB)" : "(RG)(RT) / (RMB)(LMB)";
        Hide();
    }

    public static bool UpdateGun(Transform? hand, bool active, bool select, out Vector3 point, float distance = 80f)
        => Aim(hand, active, false, distance, out point) && select;

    public static bool UpdateRigGun(Transform? hand, bool active, bool select, ref VRRig? target, float distance = 80f)
    {
        target = null;
        if (!Aim(hand, active, true, distance, out _) || !select) return false;
        VRRig rig = LastHit.collider.GetComponentInParent<VRRig>();
        if (rig == null || VRRigCache.ActiveRigs == null || !VRRigCache.ActiveRigs.Contains(rig)) return false;
        target = rig;
        return true;
    }

    private static bool Aim(Transform? hand, bool active, bool rigs, float distance, out Vector3 point)
    {
        point = default;
        if (!active || Main.IsMenuOpen || !(distance > 0f) || float.IsInfinity(distance))
        {
            Hide();
            return false;
        }

        Ray ray;
        Vector3 start;
        if (Desktop && Mouse.current != null)
        {
            Camera? camera = Main.DesktopCamera();
            Vector2 mouse = Mouse.current.position.ReadValue();
            if (!Application.isFocused || camera == null || !camera.isActiveAndEnabled || !camera.pixelRect.Contains(mouse))
            {
                Hide();
                return false;
            }
            ray = camera.ScreenPointToRay(mouse);
            start = ray.origin - camera.transform.up * 0.05f;
        }
        else if (hand != null)
        {
            start = hand.position;
            ray = new Ray(start, hand.forward);
        }
        else
        {
            Hide();
            return false;
        }

        distance = Mathf.Min(distance, 500f);
        if (!(ray.origin.sqrMagnitude < float.PositiveInfinity) || !(ray.direction.sqrMagnitude > 0f) ||
            !FindSurface(ray, distance, rigs))
        {
            Hide();
            return false;
        }

        point = HasHit ? LastHit.point : ray.GetPoint(distance);
        if (Line == null || Pointer == null) Create();
        Line!.enabled = true;
        Line.startColor = Main.MenuOutlineColor;
        Line.SetPosition(0, start);
        Line.SetPosition(1, point);
        Pointer!.transform.position = point;
        if (!Pointer.activeSelf) Pointer.SetActive(true);
        Enabled = true;
        return HasHit;
    }

    private static bool FindSurface(Ray ray, float distance, bool rigs)
    {
        HasHit = false;
        LastHit = default;
        var triggers = rigs ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;
        int count;
        while ((count = Physics.RaycastNonAlloc(ray, Hits, distance, Physics.DefaultRaycastLayers, triggers)) == Hits.Length)
        {
            if (Hits.Length == 512) return false;
            Hits = new RaycastHit[Hits.Length * 2];
        }

        Transform? player = GTPlayer.Instance == null ? null : GTPlayer.Instance.transform;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = Hits[i];
            if (HasHit && hit.distance >= LastHit.distance) continue;
            Collider collider = hit.collider;
            if (collider == null || player != null && collider.transform.IsChildOf(player)) continue;
            VRRig rig = collider.GetComponentInParent<VRRig>();
            if (rig != null && (rig == VRRig.LocalRig || rig.isLocal || rig.isOfflineVRRig)) continue;
            if (collider.isTrigger && rig == null) continue;
            HasHit = true;
            LastHit = hit;
        }
        return true;
    }

    private static void Create()
    {
        CleanupVisuals();
        Line = new GameObject(Constantss.Name + " Line").AddComponent<LineRenderer>();
        Line.positionCount = 2;
        Line.useWorldSpace = true;
        Line.startWidth = 0.008f;
        Line.endWidth = 0.004f;
        Line.endColor = Color.white;
        Pointer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Pointer.name = Constantss.Name + " Pointer";
        Pointer.layer = 2;
        Pointer.transform.SetParent(Line.transform, false);
        Pointer.transform.localScale = Vector3.one * 0.035f;
        Collider collider = Pointer.GetComponent<Collider>();
        collider.enabled = false;
        UnityEngine.Object.Destroy(collider);
        Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
        if (shader == null) return;
        PointerMaterial = new Material(shader);
        Line.sharedMaterial = PointerMaterial;
        Pointer.GetComponent<Renderer>().sharedMaterial = PointerMaterial;
    }

    public static void Hide()
    {
        if (Line != null) Line.enabled = false;
        if (Pointer != null && Pointer.activeSelf) Pointer.SetActive(false);
        LastHit = default;
        HasHit = Enabled = false;
    }

    private static void CleanupVisuals()
    {
        if (Line != null) UnityEngine.Object.Destroy(Line.gameObject);
        else if (Pointer != null) UnityEngine.Object.Destroy(Pointer);
        if (PointerMaterial != null) UnityEngine.Object.Destroy(PointerMaterial);
        PointerMaterial = null;
        Pointer = null;
        Line = null;
    }

    public static void Cleanup()
    {
        Hide();
        CleanupVisuals();
    }
}
