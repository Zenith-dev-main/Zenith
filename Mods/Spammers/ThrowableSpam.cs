// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zenith.Mods.Spammers;

public static class ThrowableSpam
{
    private static float nextThrow, nextNotice, interval = .25f;
    private static int input;
    private static bool inputUnavailable;
    internal static bool LeftHand;
    public static string Status => ProjectileCatalog.Status;
    [MenuButton("Snowball Spam", ButtonType.Toggle, Category = "Spammers", Order = 0, Controls = "(RT / LMB)", Description = "Repeated native snowballs when available; otherwise shows local-only snowballs.")]
    public static void Snowballs() => Tick("Snowball");
    [MenuEnable("Snowball Spam")]
    public static void StartSnowballs() { ButtonManager.SetEnabled("Water Balloon Spam", false); Reset(); }
    [MenuDisable("Snowball Spam")]
    public static void StopSnowballs() => Reset();
    [MenuButton("Water Balloon Spam", ButtonType.Toggle, Category = "Spammers", Order = 1, Controls = "(RT / LMB)", Description = "Repeated native water balloons when available; otherwise shows local-only balloons.")]
    public static void Balloons() => Tick("Water Balloon");
    [MenuEnable("Water Balloon Spam")]
    public static void StartBalloons() { ButtonManager.SetEnabled("Snowball Spam", false); Reset(); }
    [MenuDisable("Water Balloon Spam")]
    public static void StopBalloons() => Reset();
    [MenuButton("Throwable Interval", ButtonType.Option, Category = "Settings", Order = 247, Options = new[] { "0.25s", "0.5s", "1s" }, Notify = false)]
    public static void SetInterval() => interval = new[] { .25f, .5f, 1f }[ButtonManager.GetButton("Throwable Interval")!.OptionIndex];
    [MenuButton("Throwable Hand", ButtonType.Option, Category = "Settings", Order = 328, Options = new[] { "Right", "Left" }, Notify = false)]
    public static void SetHand() { LeftHand = ButtonManager.GetButton("Throwable Hand")!.OptionIndex == 1; Reset(); }
    [MenuButton("Throwable Input", ButtonType.Option, Category = "Settings", Order = 329, Options = new[] { "RT", "LT", "RG", "LG", "A", "B", "X", "Y", "RJ", "LJ" }, Notify = false)]
    public static void SetInput()
    {
        input = ButtonManager.GetButton("Throwable Input")!.OptionIndex;
        inputUnavailable = false;
        string controls = "(" + new[] { "RT", "LT", "RG", "LG", "A", "B", "X", "Y", "RJ", "LJ" }[input] + " / LMB)";
        foreach (string name in new[] { "Snowball Spam", "Water Balloon Spam" })
            if (ButtonManager.GetButton(name) is { } button) button.Attribute.Controls = controls;
    }
    [MenuButton("Throwable Status", ButtonType.Press, Category = "Spammers", Order = 10, Notify = false)]
    public static void ShowStatus() => NotifyLib.SendNotificationALL(Status, 4500);
    private static bool Held()
    {
        if (Zenith.Core.Main.IsMenuOpen || Zenith.Core.Main.TextInputActive) return false;
        var mouse = Mouse.current;
        if (Application.isFocused && !Zenith.Core.Main.IsMenuOpen && !Zenith.Core.Main.TextInputActive && mouse?.leftButton.isPressed == true && !GUIManager.ContainsPointer(new Vector2(mouse.position.ReadValue().x, Screen.height - mouse.position.ReadValue().y))) return true;
        if (inputUnavailable || ControllerInputPoller.instance == null) return false;
        try { return ModInput.Held(input); }
        catch (Exception) { inputUnavailable = true; return false; }
    }
    private static void Tick(string name)
    {
        if (!CreativeTools.Ready || !Held() || Time.unscaledTime < nextThrow) return;
        nextThrow = Time.unscaledTime + interval;
        if (ProjectileCatalog.Release(ProjectileCatalog.Find(name, LeftHand), LeftHand)) return;
        if (ProjectileCatalog.LocalFallbackAvailable)
        {
            Transform hand = LeftHand ? CreativeTools.Left : CreativeTools.Right;
            LocalProjectileFallback.Spawn(name == "Water Balloon", hand.position, CreativeTools.Body.linearVelocity + hand.forward * 7f);
        }
        if (Time.unscaledTime >= nextNotice)
        { nextNotice = Time.unscaledTime + 8f; CreativeTools.Notice(Status + (ProjectileCatalog.LocalFallbackAvailable ? " Local-only preview." : "")); }
    }
    internal static void Reset() { nextThrow = 0f; inputUnavailable = false; ProjectileCatalog.CancelPending(); }
}
