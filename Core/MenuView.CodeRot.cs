// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.UI;
using Zenith.Core.Managers;
using static Zenith.Core.MenuWidgets;

namespace Zenith.Core;

internal sealed partial class MenuView
{
    private Text? rotCaption;
    private readonly Text?[] rotGhosts = new Text?[3];
    private readonly MenuSurface?[] rotMarks = new MenuSurface?[8];

    private void RefreshRot()
    {
        bool active = CodeRot.Visual && CodeRot.Event != CodeRot.Effect.None;
        if (!active && rotCaption == null) return;
        if (rotCaption == null)
        {
            rotCaption = Caption("Code Rot Event", Rect.zero);
            for (int i = 0; i < rotGhosts.Length; i++) rotGhosts[i] = Caption("Recovered Title", Rect.zero);
            for (int i = 0; i < rotMarks.Length; i++) rotMarks[i] = Surface("Cosmetic Rot", Rect.zero);
        }
        Rect bounds = MenuDesigns.Current.Panel;
        rotCaption.enabled = active;
        if (active)
        {
            string message = CodeRot.Event == CodeRot.Effect.Maintenance && (CodeRot.Revision & 1) == 1 ? "this button has been repaired" : CodeRot.Message;
            Place(rotCaption.rectTransform, new Rect(bounds.x + 12, bounds.yMax - 25, bounds.width - 24, 20));
            SetLabel(rotCaption, "CODE ROT: " + message, 16, false, Main.TextColor);
        }
        for (int i = 0; i < rotGhosts.Length; i++)
        {
            Text ghost = rotGhosts[i]!;
            ghost.enabled = active && CodeRot.Event == CodeRot.Effect.Memory;
            if (!ghost.enabled) continue;
            Place(ghost.rectTransform, new Rect(bounds.x + 10, bounds.y + 12 + i * 20, bounds.width - 20, 28));
            SetLabel(ghost, "Zenith (copy " + (i + 1) + ")", 20, false, Color.Lerp(Main.TextColor, Main.MenuColor, .45f + i * .1f));
        }
        for (int i = 0; i < rotMarks.Length; i++)
        {
            MenuSurface mark = rotMarks[i]!;
            mark.enabled = active && CodeRot.Event is CodeRot.Effect.Gravity or CodeRot.Effect.Bloom;
            if (!mark.enabled) continue;
            float slide = CodeRot.Event == CodeRot.Effect.Gravity ? Mathf.Repeat(Time.unscaledTime * 35 + i * 83, bounds.height - 50) : i * (bounds.height - 60) / 8;
            float width = CodeRot.Event == CodeRot.Effect.Bloom ? 8 + i * 2 : 6;
            Place(mark.rectTransform, new Rect(bounds.x + 4 + i % 2 * 8, bounds.y + 25 + slide, width, CodeRot.Event == CodeRot.Effect.Bloom ? 38 : 8));
            Color color = Color.Lerp(Main.MenuOutlineColor, Main.MenuColor, .25f);
            mark.Style(3, color, color, color, 0);
        }
    }
}
