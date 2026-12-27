// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.IO;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using Photon.Pun;
using UnityEngine;
namespace Zenith.Mods.Expansion;
internal sealed class PlayerStudy : ExpansionWindowFeature
{
    private int actor = -1;
    private VRRig? target;
    private Vector3 last;
    private float next, radius = 5f, sampledAt;
    private Vector3 relative;
    private string note = "", status = "Select a player.";
    private TextMesh? indicator;
    private LineRenderer? arrow;
    private readonly Queue<GameObject> heat = new();
    private readonly Dictionary<AudioSource, float> volumes = new();
    protected override void Setup()
    {
        if (Mode == "Proximity Audio Rules") status = "Mute distant players locally.";
        OpenWindow(872500 + Array.IndexOf(Modes, Mode), Mode);
        indicator = Label("", CreativeTools.Position);
        indicator.richText = false;
        arrow = Line("Player Motion Arrow");
    }
    protected override void Tick()
    {
        if (Mode == "Proximity Audio Rules")
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Beta4Preferences.PlayerInterval;
            UpdateVolumes();
            return;
        }
        target = null;
        foreach (var rig in VRRigCache.ActiveRigs)
        {
            if (rig == null || rig.isLocal || rig.Creator == null) continue;
            if (Mode == "Tag Threat Compass")
            {
                if (TagManager.IsTagged(rig) && (target == null || (rig.transform.position - CreativeTools.Position).sqrMagnitude < (target.transform.position - CreativeTools.Position).sqrMagnitude)) target = rig;
            }
            else if (rig.Creator.ActorNumber == actor) target = rig;
        }
        if (target == null) { if (indicator != null) indicator.gameObject.SetActive(false); if (arrow != null) arrow.enabled = false; return; }
        if (arrow == null) return;
        arrow.enabled = true;
        Vector3 point = target.transform.position;
        if (indicator != null)
        {
            indicator.gameObject.SetActive(true);
            indicator.transform.SetPositionAndRotation(point + Vector3.up * .7f, CreativeTools.Head.rotation);
        }
        bool velocity = Mode == "Relative Velocity Arrows";
        arrow.SetPosition(0, velocity ? point : CreativeTools.Position);
        arrow.SetPosition(1, velocity ? point + relative : point);
        float now = Time.unscaledTime;
        if (now < next) return;
        next = now + Beta4Preferences.PlayerInterval;
        if (indicator != null) indicator.text = Mode == "Player Scale Labels" ? target.scaleFactor.ToString("F2") + "x" : target.Creator.NickName;
        if (velocity)
        {
            float elapsed = Mathf.Max(.001f, now - sampledAt);
            relative = Vector3.ClampMagnitude((point - last) / elapsed - CreativeTools.Body.linearVelocity, 5f) * .3f;
            sampledAt = now;
            arrow.SetPosition(1, point + relative);
        }
        if (Mode == "Line-of-Sight Indicator")
        {
            bool obstructed = Physics.Linecast(CreativeTools.Head.position, point, out _, GorillaLocomotion.GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore);
            arrow.startColor = arrow.endColor = obstructed ? Color.red : Color.green;
            status = obstructed ? "World geometry blocks the selected player." : "Clear line of sight.";
        }
        if (Mode == "Player Movement Heatmap" && (point - last).sqrMagnitude > 0.01f)
        {
            var marker = Shape("Motion Sample", PrimitiveType.Sphere, point, Vector3.one * 0.08f); heat.Enqueue(marker);
            if (heat.Count > 128) { var old = heat.Dequeue(); Objects.Remove(old); Destroy(old); }
        }
        last = point;
    }

    private void UpdateVolumes()
    {
        foreach (var rig in VRRigCache.ActiveRigs)
        {
            if (rig == null || rig.isLocal) continue;
            bool outside = (rig.transform.position - CreativeTools.Position).sqrMagnitude > radius * radius;
            foreach (var source in rig.GetComponentsInChildren<AudioSource>())
            {
                if (outside)
                {
                    if (!volumes.ContainsKey(source)) volumes.Add(source, source.volume);
                    source.volume = 0;
                }
                else if (volumes.Remove(source, out float volume) && source.volume == 0) source.volume = volume;
            }
        }
    }
    protected override void Window(int id)
    {
        MenuHelper.Label(status);
        if (Mode == "Proximity Audio Rules") { radius = MenuHelper.Slider(radius, 1f, 20f); MenuHelper.Label("Local audio radius: " + radius.ToString("F1") + "m"); GUI.DragWindow(); return; }
        foreach (var rig in VRRigCache.ActiveRigs)
        {
            if (rig == null || rig.isLocal || rig.Creator == null) continue;
            if (MenuHelper.Button(rig.Creator.NickName)) { actor = rig.Creator.ActorNumber; last = rig.transform.position; relative = Vector3.zero; sampledAt = Time.unscaledTime; next = sampledAt + Beta4Preferences.PlayerInterval; status = "Selected actor " + actor; }
            if (Mode == "Team Roster Overlay") MenuHelper.Label(rig.Creator.NickName + " | " + (TagManager.IsTagged(rig) ? "tagged" : "untagged"));
        }
        if (Mode == "Local Player Notes")
        {
            note = GUILayout.TextArea(note, 2048);
            if (MenuHelper.Button("Save Local Note")) File.WriteAllText(Path.Combine(FileManager.RootFolder, "PlayerNote-" + actor + ".txt"), note);
            if (MenuHelper.Button("Load Local Note")) { string path = Path.Combine(FileManager.RootFolder, "PlayerNote-" + actor + ".txt"); if (File.Exists(path) && new FileInfo(path).Length < 8192) note = File.ReadAllText(path); }
        }
        if (Mode == "Player Bookmarks" && target != null && MenuHelper.Button("Save Selected Bookmark"))
            File.WriteAllText(Path.Combine(FileManager.RootFolder, "PlayerBookmark.json"), Newtonsoft.Json.JsonConvert.SerializeObject(new { name = target.Creator.NickName, actor, expires = "this room only" }));
        if (Mode == "Player Pose Snapshot" && target != null && MenuHelper.Button("Capture Local Pose Markers"))
        {
            foreach (Vector3 point in new[] { target.transform.position, target.headMesh.transform.position, target.leftHandTransform.position, target.rightHandTransform.position }) heat.Enqueue(Shape("Pose Snapshot", PrimitiveType.Sphere, point, Vector3.one * 0.07f));
            while (heat.Count > 64) { var old = heat.Dequeue(); Objects.Remove(old); Destroy(old); }
        }
        GUI.DragWindow();
    }
    protected override void Cleanup() { foreach (var pair in volumes) if (pair.Key != null && pair.Key.volume == 0) pair.Key.volume = pair.Value; volumes.Clear(); base.Cleanup(); }
    private static readonly string[] Modes = { "Player Bookmarks", "Relative Velocity Arrows", "Tag Threat Compass", "Line-of-Sight Indicator", "Player Movement Heatmap", "Player Pose Snapshot", "Proximity Audio Rules", "Player Scale Labels", "Team Roster Overlay", "Local Player Notes" };
    [MenuButton("Player Bookmarks", ButtonType.Toggle, Category = "Player", Order = 1500, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start0() => Enable<PlayerStudy>("Player Bookmarks");
    [MenuDisable("Player Bookmarks")]
    public static void Stop0() => Disable("Player Bookmarks");
    [MenuButton("Relative Velocity Arrows", ButtonType.Toggle, Category = "Player", Order = 1501, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start1() => Enable<PlayerStudy>("Relative Velocity Arrows");
    [MenuDisable("Relative Velocity Arrows")]
    public static void Stop1() => Disable("Relative Velocity Arrows");
    [MenuButton("Tag Threat Compass", ButtonType.Toggle, Category = "Player", Order = 1502, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start2() => Enable<PlayerStudy>("Tag Threat Compass");
    [MenuDisable("Tag Threat Compass")]
    public static void Stop2() => Disable("Tag Threat Compass");
    [MenuButton("Line-of-Sight Indicator", ButtonType.Toggle, Category = "Player", Order = 1503, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start3() => Enable<PlayerStudy>("Line-of-Sight Indicator");
    [MenuDisable("Line-of-Sight Indicator")]
    public static void Stop3() => Disable("Line-of-Sight Indicator");
    [MenuButton("Player Movement Heatmap", ButtonType.Toggle, Category = "Player", Order = 1504, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start4() => Enable<PlayerStudy>("Player Movement Heatmap");
    [MenuDisable("Player Movement Heatmap")]
    public static void Stop4() => Disable("Player Movement Heatmap");
    [MenuButton("Player Pose Snapshot", ButtonType.Toggle, Category = "Player", Order = 1505, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start5() => Enable<PlayerStudy>("Player Pose Snapshot");
    [MenuDisable("Player Pose Snapshot")]
    public static void Stop5() => Disable("Player Pose Snapshot");
    [MenuButton("Proximity Audio Rules", ButtonType.Toggle, Category = "Player", Order = 1506, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start6() => Enable<PlayerStudy>("Proximity Audio Rules");
    [MenuDisable("Proximity Audio Rules")]
    public static void Stop6() => Disable("Proximity Audio Rules");
    [MenuButton("Player Scale Labels", ButtonType.Toggle, Category = "Player", Order = 1507, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start7() => Enable<PlayerStudy>("Player Scale Labels");
    [MenuDisable("Player Scale Labels")]
    public static void Stop7() => Disable("Player Scale Labels");
    [MenuButton("Team Roster Overlay", ButtonType.Toggle, Category = "Player", Order = 1508, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start8() => Enable<PlayerStudy>("Team Roster Overlay");
    [MenuDisable("Team Roster Overlay")]
    public static void Stop8() => Disable("Team Roster Overlay");
    [MenuButton("Local Player Notes", ButtonType.Toggle, Category = "Player", Order = 1509, runOption = RunOption.Once, Description = "Select a player in the window. Visuals, notes and audio changes stay on your client.")]
    public static void Start9() => Enable<PlayerStudy>("Local Player Notes");
    [MenuDisable("Local Player Notes")]
    public static void Stop9() => Disable("Local Player Notes");
}
