// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;

namespace Zenith.Core;

internal static class MenuLayout
{
    internal const float Width = 824, Height = 1120;
    internal static Rect Panel => MenuDesigns.Current.Panel;
    internal static Rect Discord => MenuDesigns.Current.Discord;
    internal static Rect Leave => MenuDesigns.Current.Leave;
    internal static Rect Search => MenuDesigns.Current.Search;
    internal static Rect Previous => MenuDesigns.Current.Previous;
    internal static Rect Next => MenuDesigns.Current.Next;
    internal static Rect Home => MenuDesigns.Current.Home;
    internal static readonly Rect Settings = new(122, 1028, 280, 92);
    internal static readonly Rect SmallHome = new(422, 1028, 280, 92);
    internal static Rect Keyboard { get; private set; }

    internal static Rect PlaceKeyboard(float width, float height, int placement)
    {
        float x = placement == 1 ? -width - 32 : Width + 32;
        Keyboard = placement == 2
            ? new Rect((Width - width) / 2, Height + 32, width, height)
            : new Rect(x, (Height - height) / 2, width, height);
        return Keyboard;
    }

    internal static Rect DesktopBounds(bool keyboard)
    {
        if (DesignStore.Open) return keyboard ? Rect.MinMaxRect(Mathf.Min(0,Keyboard.xMin),Mathf.Min(0,Keyboard.yMin),Mathf.Max(1530,Keyboard.xMax),Mathf.Max(Height,Keyboard.yMax)) : new Rect(0,0,1530,Height);
        if (!keyboard) return new Rect(0, 0, Width, Height);
        return Rect.MinMaxRect(Mathf.Min(0, Keyboard.xMin), Mathf.Min(0, Keyboard.yMin),
            Mathf.Max(Width, Keyboard.xMax), Mathf.Max(Height, Keyboard.yMax));
    }

    internal static float ButtonRadius(Rect bounds, float radius) => radius >= 999 ? Mathf.Min(bounds.height,bounds.width) * .5f : Mathf.Min(radius, bounds.height * 0.30f, bounds.width * 0.4f);

    internal static int PageSize(int layout) => MenuDesigns.Current.PageSize(layout);

    internal static Rect GetSlot(int index, int layout)
    {
        return MenuDesigns.Current.Slot(index, layout);
    }

    internal static Rect Option(Rect slot, int direction)
    {
        float width = Mathf.Min(slot.width * 0.18f, slot.height, 80);
        if (direction < 0) return new Rect(slot.x, slot.y, width, slot.height);
        if (direction > 0) return new Rect(slot.xMax - width, slot.y, width, slot.height);
        float inset = width + (slot.width < 300 ? 6 : 10);
        return new Rect(slot.x + inset, slot.y, slot.width - inset * 2, slot.height);
    }

    internal static bool Contains(Rect box, float radius, Vector2 point)
    {
        if (!box.Contains(point)) return false;
        float dx = Mathf.Max(0, Mathf.Abs(point.x - box.center.x) - box.width / 2 + radius);
        float dy = Mathf.Max(0, Mathf.Abs(point.y - box.center.y) - box.height / 2 + radius);
        return dx * dx + dy * dy <= radius * radius;
    }
}
