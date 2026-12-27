// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Settings;
using Zenith.Stuff;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Holdables;

internal sealed class PremadeHoldable : BetaFeature
{
    private static int selection;
    private readonly BuiltinHoldables builtin = new();
    private GameObject? item;
    private Renderer[] renderers = Array.Empty<Renderer>();
    private int model = -1, appearance = -1;
    private Color tint;

    [MenuButton("Equip Premade Holdable", ButtonType.Toggle, Category = "Holdables", Order = 4, runOption = RunOption.Once, Description = "Equip the selected premade model in your chosen hand. No bundle required.")]
    public static void EnablePremade() => HandTools.Equip<PremadeHoldable>("Equip Premade Holdable");
    [MenuDisable("Equip Premade Holdable")]
    public static void DisablePremade() => Disable("Equip Premade Holdable");
    [MenuButton("Premade Holdable", ButtonType.Option, Category = "Holdables", Order = 5, Options = new[] { "Toy Sword", "Toy Hammer", "Round Shield", "Magic Wand", "Banana", "Flower", "Toy Microphone", "Zenith Flag", "Wooden Cross", "Bisexual Flag", "Gay Pride Flag", "Trans Flag", "Lesbian Flag", "Pansexual Flag", "Asexual Flag", "Nonbinary Flag", "United States Flag", "Canada Flag", "Mexico Flag", "Brazil Flag", "United Kingdom Flag", "France Flag", "Germany Flag", "Spain Flag", "Italy Flag", "Netherlands Flag", "Sweden Flag", "Poland Flag", "Ukraine Flag", "Japan Flag", "Australia Flag", "Checkered Flag", "Pirate Flag" }, Notify = false)]
    public static void SelectModel() => selection = Mathf.Clamp(ButtonManager.GetButton("Premade Holdable")?.OptionIndex ?? 0, 0, BuiltinHoldables.Models.Length - 1);

    protected override void Tick()
    {
        int selected = selection;
        if (model != selected)
        {
            if (item != null) { item.SetActive(false); Objects.Remove(item); Object.Destroy(item); }
            model = selected;
            item = Object.Instantiate(builtin.Get(BuiltinHoldables.Models[model].Id, transform), transform);
            item.name = "Zenith Equipped " + BuiltinHoldables.Models[model].Name; item.SetActive(true); Objects.Add(item);
            renderers = item.GetComponentsInChildren<Renderer>(true); appearance = -1;
            HoldableFeedback.Pulse(ExpansionPreferences.LeftHand);
        }
        if (item == null) return;
        Transform hand = ExpansionPreferences.LeftHand ? CreativeTools.Left : CreativeTools.Right;
        item.transform.SetPositionAndRotation(hand.TransformPoint(ExpansionPreferences.HoldableOffset), hand.rotation * Quaternion.Euler(ExpansionPreferences.HoldableRotation) * CodeRot.HoldableRotation);
        item.transform.localScale = Vector3.one * (ExpansionPreferences.HoldableSize * CodeRot.HoldableFactor);
        SharedHoldables.Equip(this, ExpansionPreferences.LeftHand ? 0 : 1, BuiltinHoldables.Models[model].Id, item, Vector3.one);
        Color color = ExpansionPreferences.HoldableColor;
        if (appearance == ExpansionPreferences.Revision && tint == color) return;
        appearance = ExpansionPreferences.Revision; tint = color;
        foreach (var renderer in renderers) { if (ExpansionPreferences.OriginalHoldableColors) renderer.SetPropertyBlock(null); else CreativeTools.Paint(renderer, color); }
    }
    protected override void Cleanup()
    {
        SharedHoldables.RemoveOwner(this);
        if (item != null) item.SetActive(false);
        builtin.Dispose();
    }
}
