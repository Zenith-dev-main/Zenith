// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.UI;
using Zenith.Mods.Settings;

namespace Zenith.Core;

internal sealed class SongLabel
{
    private readonly RectTransform viewport;
    private readonly Text label;
    private readonly int size;
    private readonly bool bold;
    private float travel, start, speed;

    internal SongLabel(Transform parent, string name, Rect bounds, int fontSize, bool heavy)
    {
        size = fontSize;
        bold = heavy;
        viewport = MenuWidgets.Child(parent, name);
        MenuWidgets.Place(viewport, bounds);
        viewport.gameObject.AddComponent<RectMask2D>();
        label = MenuWidgets.Label(viewport, "Text");
    }

    internal void Show(bool visible)
    {
        if (viewport.gameObject.activeSelf != visible) viewport.gameObject.SetActive(visible);
    }

    internal void Place(Rect bounds)
    {
        MenuWidgets.Place(viewport, bounds);
        label.rectTransform.sizeDelta = viewport.sizeDelta;
        if (travel <= 0) label.rectTransform.anchoredPosition = Vector2.zero;
    }

    internal void Set(string value, Color ink)
    {
        Show(true);
        if (label.text != value) start = Time.unscaledTime;
        bool scroll = MenuSettings.Scrolling;
        label.rectTransform.sizeDelta = viewport.sizeDelta;
        MenuWidgets.SetLabel(label, value, size, bold, ink, !scroll);
        float width = scroll ? Mathf.Ceil(label.preferredWidth) + 6 : 0;
        travel = Mathf.Max(0, width - viewport.sizeDelta.x);
        speed = MenuSettings.SongSpeed;
        if (travel > 0) label.rectTransform.sizeDelta = new Vector2(width, viewport.sizeDelta.y);
        else label.rectTransform.anchoredPosition = Vector2.zero;
        Tick();
    }

    internal void Tick()
    {
        if (travel <= 0) return;
        float duration = travel / speed;
        float time = Mathf.Repeat(Time.unscaledTime - start, duration + 2.5f);
        float offset = Mathf.Clamp(time - 1.5f, 0, duration) * speed;
        label.rectTransform.anchoredPosition = new Vector2(travel / 2 - offset, 0);
    }
}
