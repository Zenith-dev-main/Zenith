// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Mods.Settings;
using Zenith.Stuff;
using Zenith.Libraries;

namespace Zenith.Core.AGUI;

public static partial class ArrayListGUI
{
    private static GUIStyle? RowStyle, HeaderStyle, FooterStyle;
    private static GUIContent[] Labels = Array.Empty<GUIContent>();
    private static readonly GUIContent Header = new(), Footer = new();
    private static Texture2D? RowTexture, HeaderTexture;
    private static float PanelWidth, FpsElapsed, MetricElapsed;
    private static int Frames, Fps, LastStyle = -1;
    private static float[] Widths = Array.Empty<float>();
    private static Color CachedStart, CachedEnd;
    private static Color RowFill, HeaderFill;
    private static float CachedStrength, CachedOpacity;
    private static int CachedGradient, TextureStyle = -1;
    private static bool CachedSolid, CachedRgb;
    private static long RenderTicks;
    private static int RenderSamples;
    private static bool Initialized, Dirty = true, HeaderDirty = true, CachedLeft;
    private static Color CachedAccent, CachedPanel;
    private const float Margin = 10f, Padding = 12f;

    internal static void Initialize()
    {
        if (Initialized) return;
        Initialized = true;
        ButtonManager.OnEnabledModsChanged += Invalidate;
        TranslationManager.Changed += Invalidate;
        DesktopPointer.Register("Zenith.Array", PointerPriority, ContainsPointer);
        Invalidate();
    }

    internal static void Invalidate() => Dirty = HeaderDirty = true;

    private static string HeaderText(string fps)
    {
        string text = Constantss.ArrayListName + " | " + Labels.Length + " " + TranslationManager.T("ACTIVE");
        return ArraySettings.ShowFps ? text + " | FPS: " + fps : text;
    }

    private static void Prepare(int style, bool left)
    {
        if (RowStyle == null)
        {
            RowStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, padding = new RectOffset(), clipping = TextClipping.Clip, wordWrap = false };
            HeaderStyle = new GUIStyle(RowStyle);
            FooterStyle = new GUIStyle(RowStyle) { fontSize = 13, fontStyle = FontStyle.Bold };
        }
        if (style != LastStyle)
        {
            RowStyle.fontSize = style is 1 or 4 ? 15 : 14;
            RowStyle.fontStyle = style == 4 ? FontStyle.Normal : FontStyle.Bold;
            HeaderStyle!.fontSize = 15;
            LastStyle = style;
            Dirty = true;
        }
        var alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        RowStyle.alignment = HeaderStyle!.alignment = FooterStyle!.alignment = alignment;
        RowStyle.normal.textColor = style == 1 ? Color.Lerp(Main.MenuOutlineColor, Color.white, 0.3f) : Main.TextColor;
        HeaderStyle.normal.textColor = style == 1 ? RowStyle.normal.textColor : Main.TextColor;
        FooterStyle.alignment = TextAnchor.MiddleCenter;
        FooterStyle.normal.textColor = Color.white;
        if (!Dirty) return;
        Dirty = false;
        Labels = ButtonManager.GetEnabledNames().Select(name => new GUIContent(ButtonManager.GetButton(name)?.Category is "Safety" or "Detected" ? TranslationManager.T(name) : MenuTextStyle.Format(TranslationManager.T(name), name))).ToArray();
        Header.text = HeaderText("99999");
        PanelWidth = HeaderStyle.CalcSize(Header).x;
        Widths = new float[Labels.Length];
        for (int i = 0; i < Labels.Length; i++)
        {
            Widths[i] = RowStyle.CalcSize(Labels[i]).x;
            PanelWidth = Mathf.Max(PanelWidth, Widths[i]);
        }
        if (ArraySettings.ShowPerformance)
        {
            Footer.text = "Array: 0.000 ms | Menu: 0.000 ms";
            PanelWidth = Mathf.Max(PanelWidth, FooterStyle.CalcSize(Footer).x);
        }
        PanelWidth = Mathf.Max(190, Mathf.Ceil(PanelWidth + Padding * 2 + 4));
        HeaderDirty = true;
    }

    private static void PrepareTextures(int style, bool left)
    {
        Color accent = Main.MenuOutlineColor, panel = Main.MenuColor;
        bool rgb = style == 0 && ArraySettings.Rgb;
        Color start = style == 4 ? Color.Lerp(accent, Color.white, 0.4f) : rgb ? Color.white : ArraySettings.StartColor;
        Color end = style == 4 ? panel : rgb ? new Color(0.08f, 0.08f, 0.08f) : ArraySettings.EndColor;
        float strength = style == 4 ? 0.18f : ArraySettings.Strength;
        float opacity = style == 4 ? 0.62f : ArraySettings.Opacity;
        int gradient = style == 4 ? 1 : ArraySettings.Gradient;
        bool solid = style == 0 && ArraySettings.Solid;
        if (RowTexture != null && HeaderTexture != null && accent == CachedAccent && panel == CachedPanel && left == CachedLeft &&
            start == CachedStart && end == CachedEnd && strength == CachedStrength && opacity == CachedOpacity && gradient == CachedGradient &&
            solid == CachedSolid && rgb == CachedRgb && TextureStyle == style) return;
        CachedAccent = accent; CachedPanel = panel; CachedLeft = left;
        CachedStart = start; CachedEnd = end; CachedStrength = strength; CachedOpacity = opacity;
        CachedGradient = gradient; CachedSolid = solid; CachedRgb = rgb; TextureStyle = style;
        RowTexture ??= Texture("Zenith Array Rows");
        HeaderTexture ??= Texture("Zenith Array Header");
        var row = new Color[64];
        var header = new Color[64];
        panel.a = opacity;
        for (int i = 0; i < row.Length; i++)
        {
            float fade = Mathf.Clamp01(1f - i / 16f);
            int x = left ? i : 63 - i;
            float t = i / 63f;
            if (gradient == 2) t = 1 - t;
            else if (gradient == 3) t = Mathf.Abs(t * 2 - 1);
            Color color = solid ? start : Color.Lerp(start, end, gradient == 0 ? 1 - fade * fade : t);
            row[x] = Color.Lerp(panel, color, strength);
            header[x] = Color.Lerp(panel, color, Mathf.Min(1, strength + 0.2f));
            if (style == 0 && i == 0) row[x] = start;
            row[x].a = header[x].a = opacity;
        }
        RowFill = row[32]; HeaderFill = header[32];
        RowTexture.SetPixels(row); RowTexture.Apply(false);
        HeaderTexture.SetPixels(header); HeaderTexture.Apply(false);
    }

    private static Texture2D Texture(string name) => new(64, 1, TextureFormat.RGBA32, false)
    {
        name = name, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
    };

    private static Color Contrast(Color fill, Color tint)
    {
        fill.r *= tint.r; fill.g *= tint.g; fill.b *= tint.b;
        Color color = Color.Lerp(Main.MenuColor, fill, fill.a);
        return color.r * 0.299f + color.g * 0.587f + color.b * 0.114f > 0.55f ? Color.black : Color.white;
    }

    internal static void Tick()
    {
        PageInput();
        if (!GUIManager.ArrayListEnabled || !ArraySettings.ShowFps) { Frames = 0; FpsElapsed = 0; return; }
        float elapsed = Time.unscaledDeltaTime;
        if (elapsed <= 0 || float.IsNaN(elapsed) || float.IsInfinity(elapsed)) return;
        Frames++;
        FpsElapsed += elapsed;
        if (FpsElapsed < 0.5f) return;
        int fps = Mathf.RoundToInt(Frames / FpsElapsed);
        if (fps != Fps) { Fps = fps; HeaderDirty = true; }
        Frames = 0; FpsElapsed = 0;
    }

    public static void CreateArray()
    {
        if (!GUIManager.ArrayListEnabled || Event.current == null) return;
        ConsumePageInput(Event.current);
        if (Event.current.type != EventType.Repaint) return;
        bool performance = ArraySettings.ShowPerformance, left = ArraySettings.Left;
        long started = performance ? Stopwatch.GetTimestamp() : 0;
        int style = ArraySettings.Style;
        Prepare(style, left);
        if (HeaderDirty) { Header.text = HeaderText(Fps > 0 ? Fps.ToString() : "--"); HeaderDirty = false; }
        float width = Mathf.Min(PanelWidth, Screen.width - Margin * 2);
        float step = style == 0 ? 28 : style == 3 ? 25 : style == 4 ? 30 : 21;
        float top = style == 1 ? 41 : 44;
        if (!Layout(width, top, step, performance ? 42 : 0, left, out float x, out float bottom)) return;
        Color previous = GUI.color;
        int previousDepth = GUI.depth;
        try
        {
            GUI.color = Color.white;
            GUI.depth = -20;
            if (style is 0 or 4) PrepareTextures(style, left);
            if (style == 3)
            {
                GUI.DrawTexture(Bounds, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Main.MenuOutlineColor, 0, 6);
                GUI.DrawTexture(new Rect(Bounds.x + 1, Bounds.y + 1, Bounds.width - 2, Bounds.height - 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Main.MenuColor, 0, 5);
            }
            Color tint = Color.white;
            if (style == 0)
            {
                tint = ArraySettings.Rgb ? Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * ArraySettings.RgbSpeed, 1), 0.72f, 1) : Color.white;
                float pulse = ArraySettings.Pulse ? 0.94f + 0.06f * Mathf.Sin(Time.unscaledTime * 1.25f) : 1;
                tint.r *= pulse; tint.g *= pulse; tint.b *= pulse;
                RowStyle!.normal.textColor = Contrast(RowFill, tint);
                HeaderStyle!.normal.textColor = Contrast(HeaderFill, tint);
                GUI.DrawTexture(new Rect(x, Margin, width, 30), HeaderTexture, ScaleMode.StretchToFill, true, 0, tint, 0, 5);
            }
            GUI.Label(new Rect(x + Padding, Margin, width - Padding * 2, 28), Header, HeaderStyle);
            for (int i = 0; i < Pages.Count; i++)
            {
                int index = Pages.Start + i;
                float y = top + i * step;
                float rowWidth = style == 2 ? Mathf.Min(width, Widths[index] + Padding * 2 + 4) : width;
                float rowX = left ? x : x + width - rowWidth;
                if (style is 0 or 4)
                    GUI.DrawTexture(new Rect(rowX, y, rowWidth, step - 3), RowTexture, ScaleMode.StretchToFill, true, 0, style == 0 ? tint : Color.white, 0, style == 4 ? 9 : 5);
                else if (style is 2 or 3)
                {
                    float edge = left ? rowX : rowX + rowWidth - 3;
                    if (style == 3) edge = left ? rowX + 7 : rowX + rowWidth - 10;
                    GUI.DrawTexture(new Rect(edge, y + 6, 3, style == 3 ? 8 : step - 10), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Main.MenuOutlineColor, 0, 0);
                }
                GUI.Label(new Rect(rowX + Padding, y, rowWidth - Padding * 2, step - 1), Labels[index], RowStyle);
            }
            PagerAccent = style == 0 ? CachedRgb ? tint : CachedStart : Main.MenuOutlineColor;
            bottom = Pager(x, bottom, width);
            if (performance)
            {
                var bubble = new Rect(x, bottom + 8, width, 34);
                GUI.DrawTexture(bubble, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, PagerAccent, 0, 8);
                GUI.DrawTexture(new Rect(bubble.x + 1, bubble.y + 1, bubble.width - 2, bubble.height - 2), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, true, 0, new Color32(12, 12, 16, 255), 0, 7);
                GUI.Label(new Rect(bubble.x + 10, bubble.y, bubble.width - 20, bubble.height), Footer, FooterStyle);
            }
        }
        finally
        {
            GUI.color = previous;
            GUI.depth = previousDepth;
            if (performance)
            {
                RenderTicks += Stopwatch.GetTimestamp() - started;
                RenderSamples++;
                if (Time.unscaledTime >= MetricElapsed)
                {
                    Footer.text = "Array: " + (RenderTicks * 1000d / Stopwatch.Frequency / RenderSamples).ToString("0.000") +
                        " ms | Menu: " + MenuTiming.Milliseconds.ToString("0.000") + " ms";
                    MetricElapsed = Time.unscaledTime + 0.5f;
                    RenderTicks = 0; RenderSamples = 0;
                }
            }
        }
    }

    internal static void Shutdown()
    {
        if (Initialized)
        {
            ButtonManager.OnEnabledModsChanged -= Invalidate;
            TranslationManager.Changed -= Invalidate;
        }
        if (RowTexture != null) UnityEngine.Object.Destroy(RowTexture);
        if (HeaderTexture != null) UnityEngine.Object.Destroy(HeaderTexture);
        RowTexture = HeaderTexture = null;
        RowStyle = HeaderStyle = FooterStyle = null;
        Labels = Array.Empty<GUIContent>();
        Header.text = Footer.text = PageText.text = "";
        PagerStyle = null; Pages.Reset(); Bounds = PreviousButton = NextButton = default;
        ShownPage = ShownPages = -1; TextureStyle = -1; Widths = Array.Empty<float>();
        DesktopPointer.Remove("Zenith.Array"); PageCursor.Set(false); MenuTiming.Reset();
        Initialized = false; Dirty = HeaderDirty = true;
        LastStyle = -1; Frames = Fps = RenderSamples = 0;
        FpsElapsed = MetricElapsed = 0; RenderTicks = 0;
    }
}
