// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Mods.Settings;
using static Zenith.Core.Main;
using static Zenith.Core.Managers.TranslationManager;

namespace Zenith.Core;

internal sealed partial class MenuView
{
    private static readonly string[] PositionNames = { "Side", "Height", "Distance", "Tilt", "Turn", "Roll", "Size" };
    private PalmAxis positionAxis;
    private bool finePosition;

    internal void ChangeAxis(int direction)
    {
        int count = PositionNames.Length;
        positionAxis = (PalmAxis)(((int)positionAxis + direction + count) % count);
        RequestRefresh();
    }

    private string PositionValue(float value) => positionAxis switch
    {
        PalmAxis.Size => $"{value * 100:0}%",
        >= PalmAxis.Pitch => $"{value:0}°",
        _ => $"{value * 100:0.##} cm"
    };

    private void PositionControls()
    {
        string axis = T(PositionNames[(int)positionAxis]);
        string value = PositionValue(MenuPreferences.CurrentPalm.Value(positionAxis));
        string step = PositionValue(PalmSettings.Step(positionAxis, finePosition));
        if (!MenuDesigns.Current.Concept)
        {
            Button(MenuLayout.GetSlot(0, 0), axis + ": " + value, () => ChangeAxis(1));
            Button(new Rect(122, 472, 280, 102), "− " + step, () => AdjustPosition(-1));
            Button(new Rect(422, 472, 280, 102), "+ " + step, () => AdjustPosition(1));
            Button(new Rect(122, 594, 280, 102), T("Fine Steps") + " [" + T(finePosition ? "ON" : "OFF") + "]", ToggleFine, active: finePosition);
            Button(new Rect(422, 594, 280, 102), "Swap Hand", SwapHand);
            Button(new Rect(122, 716, 280, 102), "Recenter", OnPC ? null : RecenterPosition);
            Button(new Rect(422, 716, 280, 102), "Reset Hand", ResetPosition);
            Button(new Rect(122, 838, 280, 102), "Save pos", FileManager.SavePosition, controls: "Zenith/position.json");
            Button(new Rect(422, 838, 280, 102), "Back", ClosePosition);
            return;
        }
        Button(MenuDesigns.MapContent(new Rect(122, 350, 580, 84)), axis + ": " + value, () => ChangeAxis(1));
        Button(MenuDesigns.MapContent(new Rect(122, 452, 280, 100)), "− " + step, () => AdjustPosition(-1));
        Button(MenuDesigns.MapContent(new Rect(422, 452, 280, 100)), "+ " + step, () => AdjustPosition(1));
        Button(MenuDesigns.MapContent(new Rect(122, 570, 280, 100)), T("Fine Steps") + " [" + T(finePosition ? "ON" : "OFF") + "]", ToggleFine, active: finePosition);
        Button(MenuDesigns.MapContent(new Rect(422, 570, 280, 100)), "Swap Hand", SwapHand);
        Button(MenuDesigns.MapContent(new Rect(122, 688, 280, 100)), "Recenter", OnPC ? null : RecenterPosition);
        Button(MenuDesigns.MapContent(new Rect(422, 688, 280, 100)), "Reset Hand", ResetPosition);
        Button(MenuDesigns.MapContent(new Rect(122, 806, 280, 100)), "Save pos", FileManager.SavePosition, controls: "Zenith/position.json");
        Button(MenuDesigns.MapContent(new Rect(422, 806, 280, 100)), "Back", ClosePosition);
    }

    private void ToggleFine()
    {
        finePosition = !finePosition;
        RequestRefresh();
    }

    private void AdjustPosition(int direction)
    {
        MenuPreferences.CurrentPalm.Adjust(positionAxis, direction, finePosition);
        UpdatePlacement(false);
        MenuPreferences.Save();
        RequestRefresh();
    }

    private static void SwapHand()
    {
        ButtonManager.SetOption(ButtonManager.GetButton("Menu Hand")!, MenuSettings.RightPalm ? 0 : 1);
        MenuPreferences.Save();
    }

    private static void RecenterPosition()
    {
        UpdatePlacement(true);
        MenuPreferences.Save();
    }

    private static void ResetPosition()
    {
        MenuPreferences.ResetPalm();
        UpdatePlacement(true);
        MenuPreferences.Save();
        RequestRefresh();
    }
}
