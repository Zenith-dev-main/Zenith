// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Expansion;
using Zenith.Mods.Settings;
using Zenith.Stuff;
using static Zenith.Mods.Holdables.BuiltinHoldables;
using static Zenith.Core.Managers.TranslationManager;

namespace Zenith.Mods.Holdables;

internal sealed class HoldableDemo : ExpansionWindowFeature
{
    private const string Name = "Holdable Demo";
    private const float Interval = 4f;
    private readonly BuiltinHoldables builtin = new();
    private readonly bool[] missing = new bool[Models.Length];
    private GameObject? item;
    private Texture2D? flag;
    private Renderer[] parts = Array.Empty<Renderer>();
    private Color tint;
    private int selected, appearance = -1, step;
    private float spin, next;
    private bool paused, equip, close, grip, previousTrigger, nextTrigger, button;
    private string caption = "", equipText = "", language = "";

    [MenuButton("Holdable Demo", ButtonType.Toggle, Category = "Holdables", Order = 0, runOption = RunOption.Once, RememberState = false,
        Controls = "LT / RT browse, grip pauses, A equips", Description = "Preview built-in holdables in front of you. Only equipped items can be shared.")]
    public static void StartDemo() => HandTools.Equip<HoldableDemo>(Name);
    [MenuDisable("Holdable Demo")]
    public static void StopDemo() => Disable(Name);

    protected override void Setup()
    {
        int first = Array.FindIndex(Models, model => model.Id == "us-country-flag");
        Show(first < 0 ? 0 : first, 1);
        if (item != null) OpenWindow(870301, Name);
    }

    private void Show(int index, int direction)
    {
        for (int i = 0; i < Models.Length; i++, index += direction)
        {
            index = (index + Models.Length) % Models.Length;
            if (missing[index]) continue;
            var model = Models[index];
            GameObject preview;
            try { preview = builtin.Get(model.Id, transform); }
            catch (Exception ex) when (ex is InvalidOperationException or UnityException or IOException)
            {
                missing[index] = true;
                Debug.LogWarning($"[Zenith] Skipped {model.Name}: {ex.Message}");
                continue;
            }
            if (item != null)
            {
                item.SetActive(false);
                Objects.Remove(item);
                Destroy(item);
            }
            selected = index;
            item = Instantiate(preview, transform);
            Objects.Add(item);
            item.layer = 2;
            flag = builtin.Artwork(model.Id);
            parts = item.GetComponentsInChildren<Renderer>(true);
            item.SetActive(true);
            Bounds bounds = new(item.transform.position, Vector3.zero);
            foreach (var part in parts) if (part.gameObject.activeInHierarchy) bounds.Encapsulate(part.bounds);
            float largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (largest > 0.001f) item.transform.localScale *= 0.2f / largest;
            appearance = -1;
            spin = Time.unscaledTime * Beta4Preferences.PreviewSpin;
            next = Time.unscaledTime + Interval;
            RefreshLabels();
            if (i > 0) CreativeTools.Notice("Skipped unavailable artwork. Showing " + model.Name);
            return;
        }
        Unavailable("No preview models are available.");
    }

    private void RefreshLabels()
    {
        language = Language;
        string name = T(Models[selected].Name);
        caption = name + "   •   " + (selected + 1) + " / " + Models.Length;
        equipText = T("Equip") + " " + name;
    }

    private void Pause()
    {
        paused = !paused;
        next = Time.unscaledTime + Interval;
    }

    protected override void Tick()
    {
        if (close) { ButtonManager.SetEnabled(Name, false); return; }
        if (ControllerInputPoller.instance != null)
        {
            bool back = CreativeTools.Pressed(InputLib.LeftTrigger, ref previousTrigger);
            bool forward = CreativeTools.Pressed(InputLib.RightTrigger, ref nextTrigger);
            bool pause = CreativeTools.Pressed(InputLib.LeftGrab || InputLib.RightGrab, ref grip);
            bool choose = CreativeTools.Pressed(InputLib.RightControllerAButton, ref button);
            if (Application.isFocused && !Core.Main.IsMenuOpen && !SearchManager.Typing)
            {
                if (back || forward) step = back ? -1 : 1;
                if (pause) Pause();
                if (choose) equip = true;
            }
        }
        if (equip)
        {
            equip = false;
            var option = ButtonManager.GetButton("Premade Holdable");
            if (option == null || !ButtonManager.SetOption(option, selected)) { Unavailable("Premade selection is unavailable."); return; }
            ButtonManager.SetEnabled("Equip Premade Holdable", true);
            return;
        }
        if (step != 0 || !paused && Time.unscaledTime >= next)
        {
            int direction = step == 0 ? 1 : step;
            Show(selected + direction, direction);
            step = 0;
        }
        if (item == null) return;
        var head = CreativeTools.Head;
        if (!paused) spin = Time.unscaledTime * Beta4Preferences.PreviewSpin;
        item.transform.SetPositionAndRotation(head.position + head.forward * 0.65f - head.up * 0.2f, Quaternion.Euler(0f, spin, 0f));
        Color color = ExpansionPreferences.HoldableColor;
        if (appearance == ExpansionPreferences.Revision && tint == color) return;
        appearance = ExpansionPreferences.Revision;
        tint = color;
        foreach (var part in parts)
        {
            if (ExpansionPreferences.OriginalHoldableColors) part.SetPropertyBlock(null);
            else CreativeTools.Paint(part, color);
        }
    }

    protected override void Window(int id)
    {
        if (language != Language) RefreshLabels();
        MenuHelper.Label(caption);
        if (flag != null)
        {
            Rect area = GUILayoutUtility.GetRect(1f, 130f, GUILayout.ExpandWidth(true));
            GUI.DrawTexture(area, flag, ScaleMode.ScaleToFit);
        }
        MenuHelper.Label(T("Local preview") + "   •   " + T(ExpansionPreferences.LeftHand ? "Left hand" : "Right hand"));
        GUILayout.BeginHorizontal();
        if (MenuHelper.Button("Previous")) step = -1;
        if (MenuHelper.Button(paused ? "Resume" : "Pause")) Pause();
        if (MenuHelper.Button("Next")) step = 1;
        GUILayout.EndHorizontal();
        if (MenuHelper.Button(equipText)) equip = true;
        if (MenuHelper.Button("Stop Demo")) close = true;
        GUI.DragWindow();
    }

    protected override void Cleanup()
    {
        if (item != null) item.SetActive(false);
        builtin.Dispose();
        base.Cleanup();
    }
}
