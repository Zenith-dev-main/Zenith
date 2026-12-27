// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Safety;

internal static class ModHealthMonitor
{
    private const string Name = "Mod Health Monitor";
    private static Rect window = new(60, 60, 350, 240);
    private static float started, worst;
    private static int frames, errors;
    private static string status = "";

    [MenuEnable(Name)]
    public static void Open()
    {
        Reset();
        MenuFeedback.OpenUI();
        GUIManager.Register(Name, value => ButtonManager.SetEnabled(Name, value), () => ButtonManager.GetButton(Name)?.Enabled == true, GUIWindow, () => window);
        Application.logMessageReceived += OnLog;
    }

    [MenuButton(Name, ButtonType.Toggle, Category = "Safety", Order = 10, Description = "Show frame timing, active mods and Zenith errors on desktop")]
    public static void Tick()
    {
        frames++;
        worst = Mathf.Max(worst, Time.unscaledDeltaTime);
        float elapsed = Time.unscaledTime - started;
        if (elapsed < 1f) return;
        status = $"{frames / elapsed:0} FPS    |    Slowest frame {worst * 1000f:0.0} ms";
        started = Time.unscaledTime;
        frames = 0;
        worst = 0;
    }

    private static void Reset()
    {
        started = Time.unscaledTime;
        frames = errors = 0;
        worst = 0;
        status = "Measuring frames...";
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        if (type is not (LogType.Exception or LogType.Error)) return;
        if (message?.Contains(Constantss.GUID) == true || stack?.Contains("Zenith.") == true) errors++;
    }

    private static void GUIWindow() => window = MenuHelper.MakeWindow(962410, window, Contents, "Zenith | Mod Health");

    private static void Contents(int id)
    {
        MenuHelper.Label(status);
        MenuHelper.Label(PortTools.Ready ? "Player ready" : "Waiting for player");
        MenuHelper.Label($"Active mods: {ButtonManager.EnabledMods.Count}    |    Errors: {errors}");
        MenuHelper.Space();
        if (MenuHelper.Button("Reset Stats")) Reset();
        if (MenuHelper.Button("Close")) ButtonManager.SetEnabled(Name, false);
        GUI.DragWindow();
    }

    [MenuDisable(Name)]
    public static void Close()
    {
        Application.logMessageReceived -= OnLog;
        GUIManager.Unregister(Name);
    }
}
