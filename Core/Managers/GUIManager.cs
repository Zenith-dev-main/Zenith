// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;

namespace Zenith.Core.Managers;

public static class GUIManager
{
    public static bool PCView;
    public static bool ArrayListEnabled = true;
    public static Key GUIInput = Key.Q;
    public static Key CloseAllInput = Key.E;
    public static readonly Key[] Inputs = { Key.Tab, Key.CapsLock, Key.Escape, Key.LeftShift, Key.Q, Key.E };
    private static readonly Dictionary<string, (Action<bool> Set, Func<bool> Get, Action? CreateGUI, Func<Rect>? Bounds)> Windows = new();
    private static (Action<bool> Set, Func<bool> Get, Action? CreateGUI, Func<Rect>? Bounds)[] Active = Array.Empty<(Action<bool>, Func<bool>, Action?, Func<Rect>?)>();

    public static void Register(string name, Action<bool> setter, Func<bool> getter, Action? createGUI = null, Func<Rect>? bounds = null)
    {
        Windows[name] = (setter, getter, createGUI, bounds);
        Active = Windows.Values.ToArray();
    }

    public static void Unregister(string name)
    {
        if (Windows.Remove(name)) Active = Windows.Values.ToArray();
    }

    public static bool ContainsPointer(Vector2 position)
    {
        foreach (var window in Active)
            if (window.Bounds != null && window.Get() && window.Bounds().Contains(position)) return true;
        return false;
    }

    public static bool HasVisibleWindows
    {
        get
        {
            foreach (var window in Active)
                if (window.CreateGUI != null && window.Get()) return true;
            return false;
        }
    }

    public static void CreateGUIs()
    {
        foreach (var window in Active)
            if (window.CreateGUI != null && window.Get()) window.CreateGUI();
    }

    internal static void Shutdown()
    {
        foreach (var window in Active)
        {
            try { if (window.Get()) window.Set(false); }
            catch (Exception ex) { Debug.LogException(ex); }
        }
        Windows.Clear();
        Active = Array.Empty<(Action<bool>, Func<bool>, Action?, Func<Rect>?)>();
    }

    public static void Toggle(string name) { if (Windows.TryGetValue(name, out var window)) window.Set(!window.Get()); }
    public static void CloseAll() { foreach (var window in Active) window.Set(false); }
    public static void ToggleAll()
    {
        bool anyOpen = false;
        foreach (var window in Active) if (window.Get()) { anyOpen = true; break; }
        foreach (var window in Active) window.Set(!anyOpen);
    }

    public static void Tick()
    {
        Keyboard? keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.qKey.wasPressedThisFrame && (GUIInput == Key.Q || CloseAllInput == Key.Q) &&
            ButtonManager.GetButton("Portal Gun")?.Enabled == true && Mods.Movement.PortalGun.Switching) return;
        if (keyboard[CloseAllInput].wasPressedThisFrame) CloseAll();
        else if (GUIInput != CloseAllInput && keyboard[GUIInput].wasPressedThisFrame) ToggleAll();
    }

    public static void SetOpenKey(int index) => GUIInput = Inputs[UnityEngine.Mathf.Clamp(index, 0, Inputs.Length - 1)];
    public static void SetCloseKey(int index) => CloseAllInput = Inputs[UnityEngine.Mathf.Clamp(index, 0, Inputs.Length - 1)];
}
