// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Settings;

namespace Zenith.Core.AGUI;

public static partial class ArrayListGUI
{
    private static readonly ArrayPages Pages = new();
    private static readonly DesktopCursor PageCursor = new();
    private static readonly GUIContent PageText = new(), PreviousText = new("<"), NextText = new(">");
    private static GUIStyle? PagerStyle;
    private static Rect Bounds, PreviousButton, NextButton;
    private static Vector2 Pointer;
    private static bool Hovering;
    private static Color PagerAccent;
    private static int ShownPage = -1, ShownPages = -1;
    private const int PointerPriority = 90;

    private static bool ContainsPointer(Vector2 point) => GUIManager.ArrayListEnabled && Pages.TotalPages > 1 && Bounds.Contains(point);

    private static void PageInput()
    {
        var mouse = Mouse.current;
        bool ready = GUIManager.ArrayListEnabled && Pages.TotalPages > 1 && mouse != null && Application.isFocused;
        PageCursor.Set(ready && !mouse!.rightButton.isPressed && Keyboard.current?.leftAltKey.isPressed == true);
        Hovering = false;
        if (!ready || mouse!.rightButton.isPressed) return;
        Vector2 screen = mouse.position.ReadValue();
        Pointer = new Vector2(screen.x, Screen.height - screen.y);
        if (!Bounds.Contains(Pointer) || DesktopPointer.Blocked(PointerPriority, Pointer)) return;
        Hovering = true;
        if (ArraySettings.PageButtons && mouse.leftButton.wasPressedThisFrame)
        {
            if (PreviousButton.Contains(Pointer)) ChangePage(-1);
            else if (NextButton.Contains(Pointer)) ChangePage(1);
        }
        float scroll = mouse.scroll.ReadValue().y;
        if (scroll != 0) ChangePage(scroll > 0 ? -1 : 1);
    }

    private static void ChangePage(int direction)
    {
        Pages.Step(direction);
        MenuFeedback.Play();
    }

    private static void ConsumePageInput(Event current)
    {
        if (!Application.isFocused || Mouse.current?.rightButton.isPressed == true || Pages.TotalPages <= 1 || !Bounds.Contains(current.mousePosition)) return;
        if (DesktopPointer.Blocked(PointerPriority, current.mousePosition)) return;
        if (current.type == EventType.ScrollWheel || current.type == EventType.MouseDown && current.button == 0 && ArraySettings.PageButtons &&
            (PreviousButton.Contains(current.mousePosition) || NextButton.Contains(current.mousePosition))) current.Use();
    }

    private static bool Layout(float width, float top, float step, float metric, bool left, out float x, out float bottom)
    {
        x = left ? Margin : Screen.width - Margin - width;
        int capacity = Mathf.FloorToInt((Screen.height - Margin - top - metric) / step);
        int requested = ArraySettings.PageRows;
        bool multiple = Labels.Length > (requested > 0 ? Mathf.Min(capacity, requested) : capacity);
        float pager = multiple ? ArraySettings.PageButtons ? 36 : 24 : 0;
        capacity = Mathf.FloorToInt((Screen.height - Margin - top - metric - pager) / step);
        bottom = top;
        if (width < 100 || capacity < 1 || Labels.Length == 0)
        {
            Bounds = PreviousButton = NextButton = default;
            Pages.Configure(0, 1, 0);
            return false;
        }
        Pages.Configure(Labels.Length, capacity, requested);
        bottom = top + Pages.Count * step;
        float height = bottom + pager - Margin;
        Bounds = new Rect(x, Margin, width, height);
        PreviousButton = Pages.TotalPages > 1 && ArraySettings.PageButtons ? new Rect(x, bottom + 3, 34, 28) : default;
        NextButton = Pages.TotalPages > 1 && ArraySettings.PageButtons ? new Rect(x + width - 34, bottom + 3, 34, 28) : default;
        return true;
    }

    private static float Pager(float x, float y, float width)
    {
        if (Pages.TotalPages <= 1) return y;
        if (ShownPage != Pages.Page || ShownPages != Pages.TotalPages)
        {
            PageText.text = (Pages.Page + 1) + " / " + Pages.TotalPages;
            ShownPage = Pages.Page; ShownPages = Pages.TotalPages;
        }
        PagerStyle ??= new GUIStyle(HeaderStyle!) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
        PagerStyle.normal.textColor = Main.TextColor;
        if (ArraySettings.PageButtons)
        {
            PagerButton(PreviousButton, PreviousText);
            PagerButton(NextButton, NextText);
        }
        GUI.Label(new Rect(x + 38, y + 3, width - 76, 24), PageText, PagerStyle);
        return y + (ArraySettings.PageButtons ? 36 : 24);
    }

    private static void PagerButton(Rect box, GUIContent text)
    {
        bool hover = Hovering && box.Contains(Pointer);
        GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, PagerAccent, 0, 6);
        GUI.DrawTexture(new Rect(box.x + 1, box.y + 1, box.width - 2, box.height - 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
            Color.Lerp(Main.ButtonColor, PagerAccent, hover ? 0.45f : 0.12f), 0, 5);
        GUI.Label(box, text, PagerStyle);
    }
}
