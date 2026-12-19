using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Core.AGUI;

public static class ArrayListGUI
{
    // ---- Tweakables ----
    private static bool LeftSide = true;          // false = right side of the screen
    private const float Margin = 10f;
    private const float TopOffset = 10f;
    private const float RowHeight = 26f;
    private const float RowGap = 2f;
    private const float HeaderHeight = 30f;
    private const float PadX = 12f;
    private const float Radius = 5f;
    private const float AccentWidth = 3f;
    private const float FadeWidth = 70f;
    private const float FlowSpeed = 0.2f;
    private const float FlowSpread = 0.07f;

    // ---- Theme color wave ----
    private const float HueDrift = 0.03f;         // how much the hue wanders (0 = pure single color)
    private const float Contrast = 0.55f;         // how far the wave swings between dark and light
    private const float MinBrightness = 0.5f;     // keeps very dark themes visible

    private static readonly Color RowBg = new(0.07f, 0.05f, 0.06f, 0.82f);
    private static readonly Color HeaderBg = new(0.10f, 0.03f, 0.04f, 0.92f);

    private static GUIStyle? RowStyle;
    private static GUIStyle? HeaderStyle;
    private static Texture2D? Fade;

    private static GUIContent[] Labels = Array.Empty<GUIContent>();
    private static readonly GUIContent Header = new();
    private static float PanelWidth;
    private static bool Dirty = true;

    private static float Fps = 60f;
    private static int ShownFps = -1;
    private static float NextFpsUpdate;

    static ArrayListGUI()
    {
        ButtonManager.OnEnabledModsChanged += MarkDirty;
        TranslationManager.Changed += MarkDirty;
    }

    private static void MarkDirty() => Dirty = true;

    private static void EnsureResources()
    {
        if (Fade == null)
        {
            // horizontal white -> transparent gradient, tinted at draw time
            Fade = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
            {
                float a = 1f - x / 63f;
                Fade.SetPixel(x, 0, new Color(1f, 1f, 1f, a * a));
            }
            Fade.Apply();
            UnityEngine.Object.DontDestroyOnLoad(Fade);
        }

        RowStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(0, 0, 0, 0),
            wordWrap = false,
            clipping = TextClipping.Overflow
        };
        RowStyle.normal.textColor = Color.white;

        HeaderStyle ??= new GUIStyle(RowStyle) { fontSize = 15 };
        HeaderStyle.normal.textColor = Color.white;
    }

    private static string HeaderText(int fps) =>
        $"{Constantss.ArrayListName} | {Labels.Length} {TranslationManager.T("ACTIVE")} | FPS: {fps}";

    private static void Rebuild()
    {
        Dirty = false;
        Labels = ButtonManager.GetEnabledNames()
            .Select(name => new GUIContent(TranslationManager.T(name)))
            .ToArray();

        float widest = 0f;
        foreach (GUIContent label in Labels)
            widest = Mathf.Max(widest, RowStyle!.CalcSize(label).x);

        // measure header with a worst-case FPS so the panel never resizes
        Header.text = HeaderText(999);
        widest = Mathf.Max(widest, HeaderStyle!.CalcSize(Header).x);

        PanelWidth = Mathf.Ceil(widest + PadX * 2 + AccentWidth);
        ShownFps = -1; // force header text refresh
    }

    private static void UpdateFps()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt > 0f) Fps = Mathf.Lerp(Fps, 1f / dt, 0.05f);

        if (Time.unscaledTime < NextFpsUpdate && ShownFps >= 0) return;
        NextFpsUpdate = Time.unscaledTime + 0.25f;

        int fps = Mathf.RoundToInt(Fps);
        if (fps == ShownFps) return;
        ShownFps = fps;
        Header.text = HeaderText(fps);
    }

    // Flowing wave built from the current menu theme color (re-read every frame, so theme changes apply live)
    private static Color Accent(float t)
    {
        Color.RGBToHSV(Main.MenuOutlineColor, out float h, out float s, out float v);
        v = Mathf.Max(v, MinBrightness);

        // smooth 0..1 wave that scrolls with time and row index
        float wave = (Mathf.Sin(t * Mathf.PI * 2f) + 1f) * 0.5f;

        Color dark = Color.HSVToRGB(Mathf.Repeat(h - HueDrift, 1f), s, v * (1f - Contrast * 0.6f));
        Color light = Color.Lerp(Color.HSVToRGB(Mathf.Repeat(h + HueDrift, 1f), s, v), Color.white, Contrast * 0.6f);

        return Color.Lerp(dark, light, wave);
    }

    private static void RoundedBox(Rect r, Color c, float radius)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
    }

    private static void FadeBox(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Fade, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;
    }

    public static void CreateArray()
    {
        if (!GUIManager.ArrayListEnabled || Event.current.type != EventType.Repaint) return;

        EnsureResources();
        if (Dirty) Rebuild();
        if (Labels.Length == 0) return;
        UpdateFps();

        Color prev = GUI.color;
        GUI.color = Color.white;

        float time = Time.realtimeSinceStartup * FlowSpeed;
        float x = LeftSide ? Margin : Screen.width - Margin - PanelWidth;
        float y = TopOffset;

        // ---- Header ----
        Color hc = Accent(time);
        Rect header = new(x, y, PanelWidth, HeaderHeight);
        RoundedBox(header, HeaderBg, Radius + 1f);
        // colored gradient wash from the left
        FadeBox(new Rect(header.x + 2f, header.y + 2f, header.width * 0.9f, header.height - 4f),
                new Color(hc.r, hc.g, hc.b, 0.55f));
        GUI.Label(new Rect(header.x + PadX, header.y, header.width - PadX, header.height), Header, HeaderStyle);
        y = header.yMax + 4f;

        // ---- Rows ----
        for (int i = 0; i < Labels.Length && y + RowHeight <= Screen.height; i++, y += RowHeight + RowGap)
        {
            Color c = Accent(time + (i + 1) * FlowSpread);
            Rect row = new(x, y, PanelWidth, RowHeight);

            RoundedBox(row, RowBg, Radius);
            FadeBox(new Rect(row.x + AccentWidth, row.y, FadeWidth, row.height), new Color(c.r, c.g, c.b, 0.30f));
            RoundedBox(new Rect(row.x + 1f, row.y + 3f, AccentWidth, row.height - 6f), c, AccentWidth * 0.5f);

            GUI.Label(new Rect(row.x + PadX + AccentWidth, row.y, row.width - PadX, row.height), Labels[i], RowStyle);
        }

        GUI.color = prev;
    }
}