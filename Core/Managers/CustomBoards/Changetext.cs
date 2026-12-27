// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using TMPro;
using UnityEngine;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;

namespace Zenith.Core.Managers.CustomBoards;

public sealed class Changetext : MonoBehaviour
{
    private const string BoardRoot = "Environment Objects/LocalObjects_Prefab/TreeRoom/";
    private static Changetext? instance;
    private readonly BoardSlot[] slots =
    {
        new("motdHeadingText"), new("motdBodyText"),
        new("CodeOfConductHeadingText"), new("COCBodyText_TitleData")
    };
    private string[] text = Array.Empty<string>();
    private string[] display = Array.Empty<string>();
    private float nextScan;

    private sealed class BoardSlot
    {
        private readonly string path;
        private TMP_Text? label;
        private PlayFabTitleDataTextDisplay? updater;
        private string originalText = "", lastText = "";
        private Color originalColor, lastColor;
        private bool applied, released;

        internal BoardSlot(string name) => path = BoardRoot + name;

        internal bool InUse
        {
            get
            {
                if (label == null)
                {
                    applied = released = false;
                    var board = GameObject.Find(path);
                    if (board == null) return false;
                    label = board.GetComponent<TMP_Text>();
                    updater = board.GetComponent<PlayFabTitleDataTextDisplay>();
                }
                return updater != null && !updater.enabled;
            }
        }

        internal void Apply(string value, int color)
        {
            if (label == null || released) return;
            if (applied && (label.text != lastText || label.color != lastColor))
            {
                Restore();
                released = true;
                return;
            }
            if (!applied)
            {
                originalText = label.text;
                originalColor = label.color;
                applied = true;
            }
            lastText = value;
            lastColor = color switch
            {
                1 => new Color32(155, 18, 254, 255),
                2 => Color.cyan,
                3 => Color.green,
                4 => Color.white,
                _ => originalColor
            };
            if (label.text != lastText) label.text = lastText;
            if (label.color != lastColor) label.color = lastColor;
        }

        internal void Restore()
        {
            if (applied && label != null)
            {
                if (label.text == lastText) label.text = originalText;
                if (label.color == lastColor) label.color = originalColor;
            }
            applied = released = false;
        }
    }

    private static bool Active(string name) => ButtonManager.GetButton(name)?.Enabled == true;

    private void Awake()
    {
        if (instance != null && instance != this) { enabled = false; Destroy(this); return; }
        instance = this;
        TranslationManager.Changed += RefreshText;
        enabled = Active("Custom Boards");
        if (!enabled)
        {
            try { BoardTextStore.EnsureFile(); }
            catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Board text: {ex.Message}"); }
        }
    }

    private void OnEnable() => Reload();

    private void LateUpdate()
    {
        if (Time.unscaledTime >= nextScan) ApplyBoards();
    }

    private void ApplyBoards()
    {
        nextScan = Time.unscaledTime + 1f;
        if (display.Length == 0 || !isActiveAndEnabled) return;
        int color = ButtonManager.GetButton("Board Color")?.OptionIndex ?? 0;
        for (int i = 0; i < slots.Length; i += 2)
        {
            var heading = slots[i];
            var body = slots[i + 1];
            if (!Active(i == 0 ? "Custom MOTD Board" : "Custom COC Board") || heading.InUse || body.InUse)
            {
                heading.Restore();
                body.Restore();
                continue;
            }
            heading.Apply(display[i], color);
            body.Apply(display[i + 1], color);
        }
    }

    private void RefreshText()
    {
        bool upper = Active("Board Uppercase");
        display = Array.ConvertAll(text, value => upper ? TranslationManager.Board(value).ToUpperInvariant() : TranslationManager.Board(value));
        ApplyBoards();
    }

    private bool Reload()
    {
        try { text = BoardTextStore.Load(); }
        catch (Exception ex)
        {
            Debug.LogWarning($"[{Constantss.GUID}] Board text: {ex.Message}");
            NotifyLib.SendWarning("Check Zenith/boards.json and reload.", 3000);
            return false;
        }
        RefreshText();
        return true;
    }

    private void OnDisable()
    {
        foreach (var slot in slots) slot.Restore();
    }

    private void OnDestroy()
    {
        TranslationManager.Changed -= RefreshText;
        if (instance == this) instance = null;
    }

    [MenuButton("Custom Boards", ButtonType.Toggle, Category = "Settings", Order = 30, runOption = RunOption.Once,
        Description = "Use your own local board text from Zenith/boards.json")]
    [MenuDisable("Custom Boards")]
    public static void EnableBoards()
    {
        if (instance != null) instance.enabled = Active("Custom Boards");
    }

    [MenuButton("Custom MOTD Board", ButtonType.Toggle, Category = "Settings", Order = 31, DefaultEnabled = true, runOption = RunOption.Once)]
    [MenuDisable("Custom MOTD Board")]
    public static void EnableMotd() { if (instance != null) instance.ApplyBoards(); }

    [MenuButton("Custom COC Board", ButtonType.Toggle, Category = "Settings", Order = 32, DefaultEnabled = true, runOption = RunOption.Once)]
    [MenuDisable("Custom COC Board")]
    public static void EnableCoc() { if (instance != null) instance.ApplyBoards(); }

    [MenuButton("Board Uppercase", ButtonType.Toggle, Category = "Settings", Order = 33, runOption = RunOption.Once)]
    [MenuDisable("Board Uppercase")]
    public static void EnableUppercase() { if (instance != null) instance.RefreshText(); }

    [MenuButton("Board Color", ButtonType.Option, Category = "Settings", Order = 34,
        Options = new[] { "Original", "Purple", "Cyan", "Green", "White" })]
    public static void ChangeBoardColor() { if (instance != null) instance.ApplyBoards(); }

    [MenuButton("Open Board Text", ButtonType.Press, Category = "Settings", Order = 35, Notify = false)]
    public static void OpenBoardText()
    {
        BoardTextStore.EnsureFile();
        Application.OpenURL(new Uri(BoardTextStore.TextPath).AbsoluteUri);
    }

    [MenuButton("Reload Board Text", ButtonType.Press, Category = "Settings", Order = 36, Notify = false)]
    public static void ReloadBoardText()
    {
        if (instance != null && instance.Reload()) NotifiLib.SendNotificationALL("Board text reloaded.", 2500);
    }
}
