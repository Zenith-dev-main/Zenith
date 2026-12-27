// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using UnityEngine;
using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using Zenith.Mods.Expansion;
using Zenith.Mods.Preview;
using Zenith.Stuff;

namespace Zenith.Mods.Room;

internal sealed class RoomDiagnostics : PreviewFeature
{
    private const int Samples = 40;
    private readonly float[] pings = new float[Samples];
    private readonly Vector3[] points = new Vector3[Samples];
    private readonly Queue<string> changes = new();
    private int index, samples, previousPing, master;
    private float next, lastHigh, cooldown, mean, jitter;
    private bool high, announced;
    private LineRenderer? graph;
    private TextMesh? label;
    protected override bool PersistAcrossSession => true;

    [MenuButton("Ping History Graph", ButtonType.Toggle, Category = "Room", Order = 1021, runOption = RunOption.Once, Description = "View 40 recent ping samples on your right wrist.")]
    public static void StartGraph() => Enable<RoomDiagnostics>("Ping History Graph");
    [MenuDisable("Ping History Graph")]
    public static void StopGraph() => Disable("Ping History Graph");

    [MenuButton("Host Migration History", ButtonType.Toggle, Category = "Room", Order = 1312, runOption = RunOption.Once, Description = "See host changes in this room by actor number.")]
    public static void StartHistory() => Enable<RoomDiagnostics>("Host Migration History");
    [MenuDisable("Host Migration History")]
    public static void StopHistory() => Disable("Host Migration History");

    [MenuButton("Connection Quality Monitor", ButtonType.Toggle, Category = "Room", Order = 1314, runOption = RunOption.Once, Description = "Check ping, average latency and jitter.")]
    public static void StartQuality() => Enable<RoomDiagnostics>("Connection Quality Monitor");
    [MenuDisable("Connection Quality Monitor")]
    public static void StopQuality() => Disable("Connection Quality Monitor");

    [MenuButton("Ping Alarm", ButtonType.Toggle, Category = "Room", Order = 3032, runOption = RunOption.Once, Description = "Warn above 200ms and notify on recovery.")]
    public static void StartAlarm() => Enable<RoomDiagnostics>("Ping Alarm");
    [MenuDisable("Ping Alarm")]
    public static void StopAlarm() => Disable("Ping Alarm");

    [MenuButton("Room Timer", ButtonType.Toggle, Category = "Room", Order = 3044, runOption = RunOption.Once, Description = "View current room time and session time on your right wrist.")]
    public static void StartTimer() => Enable<RoomDiagnostics>("Room Timer");
    [MenuDisable("Room Timer")]
    public static void StopTimer() => Disable("Room Timer");

    protected override void Setup()
    {
        if (Mode is "Host Migration History" or "Connection Quality Monitor") Open();
        if (Mode is "Room Timer" or "Ping History Graph") label = Label("", CreativeTools.Right.position, 0.003f);
        if (Mode == "Ping History Graph") graph = Line(Mode, Samples);
    }

    protected override void SessionChanged()
    {
        next = 0;
        high = announced = false;
        changes.Clear();
        Array.Clear(pings, 0, Samples);
        index = master = samples = 0;
        mean = jitter = 0;
    }

    private static string Clock(float seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";

    protected override void Tick()
    {
        float now = Time.unscaledTime;
        if (now >= next)
        {
            next = now + (Mode is "Ping History Graph" or "Connection Quality Monitor" ? Beta4Preferences.DiagnosticInterval : .5f);
            int ping = PhotonNetwork.IsConnected ? PhotonNetwork.GetPing() : 0;
            switch (Mode)
            {
                case "Host Migration History":
                    int actor = PhotonNetwork.InRoom ? PhotonNetwork.MasterClient?.ActorNumber ?? 0 : 0;
                    Status = actor == 0 ? "Not in a room" : $"Current host: #{actor}";
                    if (master > 0 && actor > 0 && master != actor)
                    {
                        if (changes.Count >= 30) changes.Dequeue();
                        changes.Enqueue($"{Clock(RoomNotebook.RoomSeconds)}   #{master} -> #{actor}");
                    }
                    master = actor;
                    break;
                case "Connection Quality Monitor":
                    Status = PhotonNetwork.IsConnected ? $"Ping: {ping} ms" : "Offline";
                    if (!PhotonNetwork.IsConnected) { samples = 0; mean = jitter = 0; break; }
                    if (samples > 0) jitter = Mathf.Lerp(jitter, Mathf.Abs(ping - previousPing), .2f);
                    mean += (ping - mean) / Mathf.Min(++samples, 30);
                    previousPing = ping;
                    break;
                case "Room Timer":
                    if (label != null) label.text = $"Room {Clock(RoomNotebook.RoomSeconds)}  |  Session {Clock(RoomNotebook.SessionSeconds)}";
                    break;
                case "Ping History Graph":
                    pings[index] = ping;
                    index = (index + 1) % Samples;
                    if (label != null)
                    {
                        label.text = PhotonNetwork.IsConnected ? ping + " ms" : "Offline";
                        label.color = ping < 80 ? Color.green : ping < 160 ? Color.yellow : Color.red;
                    }
                    break;
                case "Ping Alarm":
                    if (!PhotonNetwork.IsConnected) { high = announced = false; break; }
                    if (ping > 200)
                    {
                        lastHigh = now;
                        if (high) break;
                        high = true;
                        announced = now >= cooldown;
                        if (!announced) break;
                        cooldown = now + 30;
                        NotifyLib.SendWarning("High ping: " + ping + " ms");
                    }
                    else if (high && now - lastHigh > 3)
                    {
                        high = false;
                        if (announced) CreativeTools.Notice("Ping recovered: " + ping + " ms");
                        announced = false;
                    }
                    break;
            }
        }
        if (label == null) return;
        float scale = CreativeTools.Scale;
        Vector3 hand = CreativeTools.Right.position;
        var origin = hand + Vector3.up * (.27f * scale);
        var direction = origin - CreativeTools.Head.position;
        var rotation = direction.sqrMagnitude > .0001f ? Quaternion.LookRotation(direction) : CreativeTools.Head.rotation;
        label.transform.SetPositionAndRotation(hand + Vector3.up * ((graph == null ? .19f : .4f) * scale), rotation);
        label.transform.localScale = Vector3.one * scale;
        if (graph == null) return;
        float top = 100;
        for (int i = 0; i < Samples; i++) top = Mathf.Max(top, pings[i]);
        Vector3 across = rotation * Vector3.right;
        for (int i = 0; i < Samples; i++)
        {
            float value = pings[(index + i) % Samples] / top;
            points[i] = origin + across * ((i / (float)(Samples - 1) - .5f) * .22f * scale) + Vector3.up * (value * .08f * scale);
        }
        graph.SetPositions(points);
        graph.startWidth = graph.endWidth = .005f * scale;
        graph.endColor = label.color;
    }

    protected override void Panel()
    {
        if (Mode == "Host Migration History")
        {
            if (changes.Count == 0) Text("No host changes yet.");
            foreach (string change in changes) Text(change);
            if (Button("Clear history")) changes.Clear();
        }
        else if (samples > 0)
        {
            Text($"Rolling mean: {mean:F0} ms");
            Text($"Jitter estimate: {jitter:F0} ms");
        }
    }
}
