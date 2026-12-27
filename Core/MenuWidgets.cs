// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Zenith.Core;

internal static class MenuWidgets
{
    private static readonly Dictionary<string, Texture2D> Icons = new();
    private static Font? RegularFont, BoldFont;
    private static readonly string[] StudioFonts = { "Original", "Segoe UI", "Verdana", "Consolas" };

    internal static Font Typeface(bool heavy)
    {
        int selected = DesignStore.Option("appearance.font",StudioFonts,Zenith.Mods.Settings.ExpansionPreferences.MenuFont);
        if (selected > 0) return Managers.ExpansionFonts.GetFont(selected);
        if (heavy && BoldFont != null) return BoldFont;
        if (!heavy && RegularFont != null) return RegularFont;
        string[] names = heavy ? new[] { "Segoe UI Semibold", "Segoe UI", "Arial" } : new[] { "Segoe UI", "Arial" };
        Font font = Font.CreateDynamicFontFromOSFont(names, 48);
        if (font == null) return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (heavy) BoldFont = font;
        else RegularFont = font;
        return font;
    }

    internal static RectTransform Child(Transform parent, string name)
    {
        GameObject obj = new(name, typeof(RectTransform), typeof(CanvasRenderer));
        obj.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    internal static void Place(RectTransform rect, Rect bounds)
    {
        rect.sizeDelta = bounds.size;
        rect.anchoredPosition = new Vector2(bounds.center.x - MenuLayout.Width / 2, MenuLayout.Height / 2 - bounds.center.y);
    }

    internal static Text Label(Transform parent, string name)
    {
        Text text = Child(parent, name).gameObject.AddComponent<Text>();
        text.raycastTarget = false;
        text.supportRichText = false;
        text.alignment = TextAnchor.MiddleCenter;
        text.alignByGeometry = true;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        return text;
    }

    internal static void SetLabel(Text text, string value, int size, bool heavy, Color color, bool fit = true)
    {
        text.font = Typeface(heavy);
        text.fontStyle = heavy ? FontStyle.Bold : FontStyle.Normal;
        text.fontSize = size;
        text.resizeTextMinSize = Mathf.Min(12, size);
        text.resizeTextMaxSize = size;
        text.resizeTextForBestFit = fit;
        text.color = color;
        text.text = value;
    }

    internal static Texture2D? Icon(string name)
    {
        if (Icons.TryGetValue(name, out var icon) && icon != null) return icon;
        using var stream = typeof(MenuWidgets).Assembly.GetManifestResourceStream("Zenith.Icons." + name + ".png");
        if (stream == null) return null;
        using MemoryStream bytes = new();
        stream.CopyTo(bytes);
        icon = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        if (!icon.LoadImage(bytes.ToArray(), true))
        {
            Object.Destroy(icon);
            return null;
        }
        Icons[name] = icon;
        return icon;
    }

    internal static void Release()
    {
        foreach (var icon in Icons.Values) if (icon != null) Object.Destroy(icon);
        Icons.Clear();
        if (RegularFont != null) Object.Destroy(RegularFont);
        if (BoldFont != null) Object.Destroy(BoldFont);
        RegularFont = BoldFont = null;
    }
}
