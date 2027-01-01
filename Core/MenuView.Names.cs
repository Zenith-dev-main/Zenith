// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.UI;
using Zenith.Core.Managers;
using Zenith.Mods.Player;
using static Zenith.Core.Main;
using static Zenith.Core.MenuWidgets;

namespace Zenith.Core;

internal sealed partial class MenuView
{
    private Text? nameValue, nameHint;
    private void SetNamesVisible(bool visible)
    {
        if (nameValue != null) nameValue.enabled = visible;
        if (nameHint != null) nameHint.enabled = visible;
    }
    private void NameControls()
    {
        nameValue ??= Caption("Saved Name", Rect.zero);
        nameHint ??= Caption("Name Status", Rect.zero);
        Place(nameValue.rectTransform, MenuDesigns.MapContent(new Rect(122, 350, 580, 68)));
        Place(nameHint.rectTransform, MenuDesigns.MapContent(new Rect(122, 420, 580, 42)));
        SetLabel(nameValue, NameTyping ? NameDraft.Length == 0 ? "Type a name" : NameDraft : NameChanger.Selected, 39, true, TextColor);
        SetLabel(nameHint, NameTyping ? "1-12 letters/digits" : "Saved name: " + (NameChanger.Index + 1) + " / " + NameChanger.Count, 26, false, MutedTextColor);
        Button(MenuDesigns.MapContent(new Rect(122, 478, 280, 62)), "Previous Name", () => NameChanger.Cycle(-1));
        Button(MenuDesigns.MapContent(new Rect(422, 478, 280, 62)), "Next Name", () => NameChanger.Cycle(1));
        Button(MenuDesigns.MapContent(new Rect(122, 558, 580, 62)), "Use Selected Name", () => NameChanger.Apply(NameChanger.Selected));
        Button(MenuDesigns.MapContent(new Rect(122, 638, 280, 62)), "Add to list", () => EditName(true));
        Button(MenuDesigns.MapContent(new Rect(422, 638, 280, 62)), "Type Name", () => EditName(false));
        var cycle = ButtonManager.GetButton("Cycle Scary Names")!;
        Button(MenuDesigns.MapContent(new Rect(122, 718, 580, 62)), cycle.DisplayName, () => ButtonManager.Press(cycle), active: cycle.Enabled, data: cycle);
        Button(MenuDesigns.MapContent(new Rect(122, 798, 280, 62)), NameTyping ? "Paste" : "Remove Selected", NameTyping ? PasteName : NameChanger.Remove);
        Button(MenuDesigns.MapContent(new Rect(422, 798, 280, 62)), "Back to Player", () => { CloseNames(); CategoryManager.Open("Player"); RequestRefresh(); });
        if (NameTyping) Button(MenuDesigns.MapContent(new Rect(122, 878, 580, 58)), AddingName ? "Save to list" : "Apply Name", SubmitName);
    }
}
