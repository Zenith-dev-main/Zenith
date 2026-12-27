// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;

namespace Zenith.Libraries;

internal sealed class DesktopCursor
{
    private const string Key = "Astra.Companions.DesktopCursor.v1";
    private static readonly DesktopCursor Menu = new();
    private bool owned;

    internal static void Tick(bool visible) => Menu.Set(visible);

    private static object[]? State()
    {
        var state = AppDomain.CurrentDomain.GetData(Key) as object[];
        return state != null && state.Length == 3 && state[0] is HashSet<object>
            && state[1] is int && state[2] is bool ? state : null;
    }

    internal void Set(bool visible)
    {
        if (!visible || !Application.isFocused)
        {
            if (owned) Release();
            return;
        }
        if (Mouse.current?.rightButton.isPressed == true) return;
        if (!owned)
        {
            var state = State();
            if (state == null || ((HashSet<object>)state[0]).Count == 0)
            {
                state = new object[] { new HashSet<object>(), (int)Cursor.lockState, Cursor.visible };
                AppDomain.CurrentDomain.SetData(Key, state);
            }
            ((HashSet<object>)state[0]).Add(this);
            owned = true;
        }
        if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
        if (!Cursor.visible) Cursor.visible = true;
    }

    private void Release()
    {
        owned = false;
        var state = State();
        if (state == null) return;
        var owners = (HashSet<object>)state[0];
        if (!owners.Remove(this) || owners.Count > 0 || Cursor.lockState != CursorLockMode.None) return;
        Cursor.lockState = (CursorLockMode)(int)state[1];
        Cursor.visible = (bool)state[2];
    }
}
