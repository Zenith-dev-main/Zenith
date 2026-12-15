// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using BlockShot = Zenith.Mods.Expansion.BuilderBlockLib.BlockShot;

namespace Zenith.Mods.Expansion;

internal static class BuilderTools
{
    private const string Workshop = "Builder Blueprint Workshop";
    private const string Edit = "Block Edit Gun";
    private const string WindowKey = "Zenith Local Blocks";
    private static readonly CreativeTools.Session Session = new();
    private static readonly Queue<BlockShot> Pending = new();
    private static Rect window = new(90, 90, 400, 370);
    private static Renderer? selected;
    private static float next;
    private static bool pressed, visible;
    private static string mode = "", status = "";
    private static string BlueprintPath => Path.Combine(FileManager.RootFolder, "BuilderBlueprint.json");

    private static void Open(string tool)
    {
        string previous = mode;
        mode = tool;
        if (previous != "") ButtonManager.SetEnabled(previous, false);
        else Session.Changed();
        if (previous != Workshop && previous != "") GunLib.Hide();
        if (mode != Workshop)
        {
            PortTools.ClaimPointer(mode);
            foreach (string other in PointerTools) ButtonManager.SetEnabled(other, false);
        }
        Select(null);
        visible = true;
        pressed = true;
        status = "";
        GUIManager.Register(WindowKey, value => visible = value, () => visible, CreateGUI, () => window);
        PortTools.Register(Cleanup, Tick);
    }

    private static readonly string[] PointerTools = { "Surface Inspector", "Move Lucy Gun", "Prop Control Gun", "Cosmetic Inspector" };

    private static void Tick()
    {
        if (Session.Changed()) { ButtonManager.SetEnabled(mode, false); return; }
        if (!CreativeTools.Ready) return;
        try
        {
            if (Pending.Count > 0 && Time.unscaledTime >= next)
            {
                BuilderBlockLib.Place(Pending.Dequeue());
                next = Time.unscaledTime + Beta4Preferences.BuilderInterval;
            }
            if (mode == Workshop) return;
            bool desktop = Mouse.current?.rightButton.isPressed == true;
            bool aim = GunLib.AimPressed;
            if (desktop)
            {
                Vector2 mouse = Mouse.current!.position.ReadValue();
                if (GUIManager.ContainsPointer(new Vector2(mouse.x, Screen.height - mouse.y))) aim = false;
            }
            bool sceneHit = GunLib.UpdateGun(GunLib.AimHand, aim, GunLib.SelectPressed, out Vector3 point, 16f);
            if (!CreativeTools.Pressed(GunLib.Enabled && GunLib.SelectPressed, ref pressed)) return;
            Transform? from = desktop ? Zenith.Core.Main.DesktopCamera()?.transform : GunLib.AimHand;
            if (from == null) return;
            Vector3 normal = sceneHit ? GunLib.LastHit.normal : Vector3.up;
            var block = BuilderBlockLib.Pick(from.position, ref point, ref normal);
            if (mode == Edit)
            {
                if (block == null && selected != null && sceneHit)
                {
                    selected.transform.position = point + normal * 0.09f;
                    Select(null);
                }
                else Select(block);
                return;
            }
            if (block == null && !sceneHit) return;
            Build(point, normal);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            ButtonManager.SetEnabled(mode, false);
        }
    }

    private static void Select(Renderer? block)
    {
        BuilderBlockLib.Highlight(selected, false);
        selected = block;
        BuilderBlockLib.Highlight(selected, true);
    }

    private static void Build(Vector3 point, Vector3 normal)
    {
        Vector3 origin = CreativeTools.Position - Vector3.up * 0.4f;
        Vector3 direction = Vector3.ProjectOnPlane(point - origin, Vector3.up).normalized;
        if (direction.sqrMagnitude < 0.01f) direction = Quaternion.Euler(0, CreativeTools.Head.eulerAngles.y, 0) * Vector3.forward;
        Quaternion rotation = Quaternion.LookRotation(direction);
        int count = mode == "Place Block Gun" ? 1 : mode == "Block Wall Builder" ? 20 : 16;
        if (BuilderBlockLib.Count + Pending.Count + count > BuilderBlockLib.Limit)
        {
            status = "Not enough space. Undo or clear some blocks.";
            return;
        }
        status = "";
        for (int i = 0; i < count; i++)
        {
            Vector3 size = Vector3.one * 0.18f;
            Vector3 at = point + normal * 0.09f;
            switch (mode)
            {
                case "Block Wall Builder":
                    at += rotation * new Vector3((i % 5 - 2) * 0.18f, (i / 5) * 0.18f, 0f);
                    break;
                case "Block Bridge Builder":
                    at = Vector3.Lerp(origin, point, (i + 0.5f) / count);
                    Vector3 span = point - origin;
                    size = new Vector3(0.6f, 0.1f, Mathf.Max(0.1f, span.magnitude / count));
                    if (span.sqrMagnitude > 0.01f && Vector3.Cross(span, Vector3.up).sqrMagnitude > 0.001f)
                        rotation = Quaternion.LookRotation(span);
                    break;
                case "Block Stair Builder":
                    at = origin + direction * ((i + 1) * 0.2f) + Vector3.up * ((i + 1) * 0.09f);
                    size = new Vector3(0.55f, 0.09f, 0.2f);
                    break;
            }
            Pending.Enqueue(new BlockShot(at, rotation, size));
        }
    }

    private static void CreateGUI() => window = MenuHelper.MakeWindow(871500, window, Window, mode);

    private static void Window(int id)
    {
        MenuHelper.Label("Local preview only. Blocks have no collision.");
        MenuHelper.Label("Switch tools directly to keep your build. Turning off clears it.");
        MenuHelper.Label("Blocks: " + BuilderBlockLib.Count + " / 128   Queued: " + Pending.Count);
        if (mode == Workshop)
        {
            if (MenuHelper.Button("Save Blueprint")) Save();
            if (MenuHelper.Button("Load Blueprint (replace preview)")) Load();
        }
        else
        {
            MenuHelper.Label("Grip + trigger or right + left mouse button.");
            if (mode == Edit)
            {
                MenuHelper.Label(selected == null ? "Select a local block." : "Aim at a surface and press again to move.");
                if (selected != null)
                {
                    if (MenuHelper.Button("Rotate 90 degrees")) selected.transform.Rotate(0f, 90f, 0f);
                    if (MenuHelper.Button("Remove Selected")) { BuilderBlockLib.Remove(selected); selected = null; }
                }
            }
        }
        if (MenuHelper.Button("Cancel Pending Build")) Pending.Clear();
        if (MenuHelper.Button("Undo Last Block")) { Select(null); BuilderBlockLib.Undo(); }
        if (MenuHelper.Button("Clear Preview")) Clear();
        if (status != "") MenuHelper.Label(status);
        GUI.DragWindow();
    }

    [Serializable]
    private sealed class Blueprint
    {
        public BlockShot[] Pieces = Array.Empty<BlockShot>();
    }

    private static void Save()
    {
        if (Pending.Count > 0) { status = "Finish or cancel the queued build first."; return; }
        if (BuilderBlockLib.Count == 0) { status = "Build a preview first."; return; }
        try
        {
            string file = BlueprintPath;
            Directory.CreateDirectory(FileManager.RootFolder);
            File.WriteAllText(file + ".tmp", JsonUtility.ToJson(new Blueprint { Pieces = BuilderBlockLib.Capture() }));
            if (File.Exists(file)) File.Replace(file + ".tmp", file, null);
            else File.Move(file + ".tmp", file);
            status = "Saved BuilderBlueprint.json.";
        }
        catch (Exception ex) { status = "Save failed: " + ex.Message; }
    }

    private static void Load()
    {
        try
        {
            var file = new FileInfo(BlueprintPath);
            if (!file.Exists) { status = "Save a blueprint first."; return; }
            if (file.Length > 131072) { status = "Blueprint too large."; return; }
            var pieces = JsonUtility.FromJson<Blueprint>(File.ReadAllText(file.FullName))?.Pieces;
            if (pieces == null || pieces.Length is 0 or > BuilderBlockLib.Limit || pieces.Any(piece => !piece.Valid()))
            {
                status = "Invalid blueprint. Preview kept.";
                return;
            }
            Clear();
            foreach (var piece in pieces) Pending.Enqueue(piece);
            status = "Loaded " + pieces.Length + " blocks.";
        }
        catch (Exception ex) { status = "Load failed: " + ex.Message; }
    }

    private static void Clear()
    {
        Pending.Clear();
        selected = null;
        BuilderBlockLib.Clear();
        status = "";
        next = 0f;
    }

    private static void Close(string name)
    {
        if (mode == name) Cleanup();
    }

    private static void Cleanup()
    {
        if (mode == "") return;
        if (mode != Workshop) GunLib.Hide();
        mode = "";
        visible = false;
        PortTools.RemoveTick(Tick);
        GUIManager.Unregister(WindowKey);
        Clear();
    }

    [MenuButton("Place Block Gun", ButtonType.Toggle, Category = "OP", Order = 1200, runOption = RunOption.Once, RememberState = false, Controls = "(RG)(RT)", Description = "Place a non-solid local preview block.")]
    public static void EnablePlace() => Open("Place Block Gun");
    [MenuDisable("Place Block Gun")]
    public static void DisablePlace() => Close("Place Block Gun");

    [MenuButton("Block Wall Builder", ButtonType.Toggle, Category = "OP", Order = 1201, runOption = RunOption.Once, RememberState = false, Controls = "(RG)(RT)", Description = "Preview a five by four wall at your pointer.")]
    public static void EnableWall() => Open("Block Wall Builder");
    [MenuDisable("Block Wall Builder")]
    public static void DisableWall() => Close("Block Wall Builder");

    [MenuButton("Block Bridge Builder", ButtonType.Toggle, Category = "OP", Order = 1202, runOption = RunOption.Once, RememberState = false, Controls = "(RG)(RT)", Description = "Preview a local bridge to a selected surface.")]
    public static void EnableBridge() => Open("Block Bridge Builder");
    [MenuDisable("Block Bridge Builder")]
    public static void DisableBridge() => Close("Block Bridge Builder");

    [MenuButton("Block Stair Builder", ButtonType.Toggle, Category = "OP", Order = 1203, runOption = RunOption.Once, RememberState = false, Controls = "(RG)(RT)", Description = "Preview sixteen local steps facing the pointer.")]
    public static void EnableStairs() => Open("Block Stair Builder");
    [MenuDisable("Block Stair Builder")]
    public static void DisableStairs() => Close("Block Stair Builder");

    [MenuButton("Block Edit Gun", ButtonType.Toggle, Category = "OP", Order = 1204, runOption = RunOption.Once, RememberState = false, Controls = "(RG)(RT)", Description = "Select, rotate, move or remove your local blocks.")]
    public static void EnableEditor() => Open("Block Edit Gun");
    [MenuDisable("Block Edit Gun")]
    public static void DisableEditor() => Close("Block Edit Gun");

    [MenuButton("Builder Blueprint Workshop", ButtonType.Toggle, Category = "OP", Order = 1205, runOption = RunOption.Once, RememberState = false, Description = "Save or rebuild up to 128 preview blocks locally.")]
    public static void EnableBlueprints() => Open("Builder Blueprint Workshop");
    [MenuDisable("Builder Blueprint Workshop")]
    public static void DisableBlueprints() => Close("Builder Blueprint Workshop");
}
