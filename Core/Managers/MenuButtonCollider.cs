// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Zenith.Mods.Settings;
using Zenith.Stuff;
using static Zenith.Core.Main;

namespace Zenith.Core.Managers;

public sealed class MenuButtonCollider : MonoBehaviour
{
    internal enum Style { Row, Frame, Key, Home, Side, Editor }
    internal Rect Bounds { get; private set; }
    internal bool Interactive => action != null;
    public ButtonManager.ButtonData? RelatedButton;
    public Text Label = null!;
    private Text? hint;
    private RawImage? image;
    private MenuSurface face = null!;
    private MenuView view = null!;
    private float PressedUntil;
    private Action? action;
    private float radius;
    private Style style;
    private bool active, focused;

    internal void Initialize(MenuView owner)
    {
        view = owner;
        face = gameObject.AddComponent<MenuSurface>();
        Label = MenuWidgets.Label(transform, "Label");
    }

    internal void Bind(Rect bounds, string title, Action? click, Style kind, string icon, bool selected,
        ButtonManager.ButtonData? button, string controls)
    {
        string name = title.Length == 0 ? icon : title;
        if (PressedUntil > 0 && (RelatedButton != button || Bounds != bounds || style != kind ||
            click == null || button == null && gameObject.name != name))
            PressedUntil = 0;
        Bounds = bounds;
        style = kind;
        action = click;
        RelatedButton = button;
        active = selected;
        focused = false;
        gameObject.name = name;
        MenuWidgets.Place(face.rectTransform, bounds);
        radius = MenuLayout.ButtonRadius(bounds, style == Style.Key ? 13 : style == Style.Row ? MenuDesigns.Current.RowRadius : 30);

        bool searchLabel = icon == "Search" && title.Length > 0;
        bool small = bounds.width < 300;
        bool showHint = !string.IsNullOrWhiteSpace(controls);
        if (icon.Length > 0)
        {
            float imageSize = icon switch { "Search" => 54, "Home" => 46, "discord" => 44, _ => 64 };
            if (MenuDesigns.Current.Concept)
            {
                if (icon == "Home") imageSize = MenuDesigns.Current.HomeLabel ? 46 : 48;
                else if (icon is "Arrow_Left" or "Arrow_Right")
                    imageSize = Mathf.Min(64, bounds.width * 0.65f, bounds.height * 0.65f);
            }
            else if (MenuDesigns.Current.Docked && !MenuDesigns.Current.SearchBar && bounds.y >= 1000)
                imageSize = Mathf.Min(bounds.width * 0.42f, bounds.height * 0.60f);
            if (searchLabel) imageSize = 38;
            float imageX = searchLabel ? bounds.width / 2 - 42 : style == Style.Home ? -96 : 0;
            if (image == null)
            {
                image = MenuWidgets.Child(transform, "Icon").gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
            }
            image.texture = MenuWidgets.Icon(icon);
            image.rectTransform.sizeDelta = Vector2.one * imageSize;
            image.rectTransform.anchoredPosition = new Vector2(imageX, 0);
            image.enabled = image.texture != null;
        }
        else if (image != null) image.enabled = false;

        float padding = bounds.width < 130 ? 10 : 28;
        int font = style == Style.Key ? 29 : small ? 30 : style == Style.Row ? 39 : 40;
        if (showHint && bounds.height < 88) font = 27;
        if (showHint && bounds.height >= 88) font = small ? 26 : 34;
        if (style == Style.Home) padding = 130;
        if (searchLabel) padding = 104;
        float hintHeight = showHint ? Mathf.Min(36, bounds.height * 0.4f) : 0;
        Label.rectTransform.sizeDelta = new Vector2(bounds.width - padding, bounds.height - hintHeight - (showHint ? 10 : 20));
        Label.rectTransform.anchoredPosition = new Vector2(searchLabel ? -24 : style == Style.Home ? 30 : 0, hintHeight / 2);
        Label.alignment = searchLabel ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        MenuWidgets.SetLabel(Label, title, font, true, TextColor);
        Label.enabled = title.Length > 0;
        if (showHint)
        {
            hint ??= MenuWidgets.Label(transform, "Controls");
            hint.rectTransform.sizeDelta = new Vector2(bounds.width - padding, hintHeight);
            hint.rectTransform.anchoredPosition = new Vector2(0, (hintHeight - bounds.height) / 2 + (bounds.height < 88 ? 5 : 9));
            MenuWidgets.SetLabel(hint, controls, 24, false, MutedTextColor);
            hint.enabled = true;
        }
        else if (hint != null) hint.enabled = false;
        RefreshAppearance();
    }

    private float FaceRadius => style != Style.Row || RelatedButton != null && MenuTextStyle.Protected(RelatedButton.Name) ? radius : CodeRot.Shape switch { 1 => 0, 2 => radius * .3f, 3 => radius * 1.4f, _ => radius };
    internal bool Hit(Vector2 point) => Interactive && MenuLayout.Contains(Bounds, FaceRadius, point);

    internal void Focus(bool value)
    {
        if (value == focused) return;
        focused = value;
        RefreshAppearance();
    }

    public void RefreshAppearance()
    {
        if (style == Style.Editor || style == Style.Key && DesignStore.Typing)
        {
            Color fill = new(.14f,.12f,.2f);
            if (focused || PressedUntil > 0) fill = new Color(.35f,.22f,.55f);
            face.enabled = true; face.Style(14,fill,fill,Color.white,0);
            Label.color = Interactive ? Color.white : Color.gray;
            if (hint != null) hint.color = Label.color;
            return;
        }
        bool available = Interactive && !ButtonManager.UpdateLocked(RelatedButton);
        bool enabledToggle = RelatedButton?.Type == ButtonType.Toggle && RelatedButton.Enabled;
        bool lit = available && (active || enabledToggle || PressedUntil > 0);
        bool frame = style == Style.Home || style == Style.Frame || style == Style.Side;
        bool key = style == Style.Key;
        bool textOnly = key ? KeyboardSettings.Appearance == 2 : style == Style.Row && MenuThemes.ButtonStyle == 2;
        bool accent = key && KeyboardSettings.Appearance == 1;
        bool outline = style == Style.Row && MenuThemes.ButtonStyle == 1;
        Color shade = MenuThemes.ShowOutlines && (frame || outline) ? MenuColor : ButtonColor;
        Color edge = frame || outline ? MenuOutlineColor : Color.Lerp(ButtonColor, TextColor, 0.055f);
        Color ink = accent ? MenuThemes.Current.OnAccent : TextColor;
        if (accent) shade = MenuOutlineColor;
        float line = DesignStore.Active is {} customLine ? customLine.Number("rows.outlineWidth") : frame ? 6 : outline ? 3 : 2;
        if (lit)
        {
            edge = Color.Lerp(MenuOutlineColor, TextColor, 0.13f);
            shade = PressedColor;
            ink = textOnly ? Color.Lerp(MenuOutlineColor, TextColor, 0.38f) : ActiveTextColor;
            line = frame ? 6 : 3;
        }
        else if (!available)
        {
            ink = Color.Lerp(MenuColor, TextColor, 0.58f);
            edge = Color.Lerp(MenuColor, MenuOutlineColor, 0.58f);
        }
        else if (focused)
        {
            if (textOnly) ink = Color.Lerp(TextColor, MenuOutlineColor, 0.32f);
            else if (!MenuThemes.ShowOutlines) shade = Color.Lerp(shade, ink, 0.11f);
            else
            {
                edge = Color.Lerp(edge, TextColor, 0.28f);
                line = frame ? 6 : 3;
            }
        }
        face.enabled = !textOnly;
        Color top = lit ? shade : Color.Lerp(shade, TextColor, 0.012f);
        face.Style(FaceRadius, CodeRot.Tint(top), CodeRot.Tint(Color.Lerp(shade, MenuColor, lit ? 0.25f : 0.16f)), edge, line);
        Label.color = ink;
        if (hint != null) hint.color = lit ? ink : MutedTextColor;
        if (image != null) image.color = ink;
    }

    private void OnDisable() => PressedUntil = 0;

    internal bool ResetPress(float now)
    {
        if (PressedUntil > now) return false;
        if (PressedUntil == 0) return true;
        PressedUntil = 0;
        RefreshAppearance();
        return true;
    }

    public void Press(bool? rightHand = null)
    {
        if (action == null || !IsMenuOpen || !isActiveAndEnabled) return;
        CodeRot.Click();
        if (ButtonManager.UpdateLocked(RelatedButton))
        {
            ButtonManager.Press(RelatedButton!);
            return;
        }
        PressedUntil = Time.unscaledTime + 0.25f;
        view.TrackPress(this);
        RefreshAppearance();
        bool favorite = rightHand.HasValue ? MenuSettings.FavoriteHeld(rightHand.Value) : Keyboard.current?.shiftKey.isPressed == true;
        MenuSettings.Feedback(rightHand, !favorite && RelatedButton?.Type == ButtonType.Toggle ? !RelatedButton.Enabled : null);
        if (favorite && RelatedButton != null)
        {
            CategoryManager.ToggleFavorite(RelatedButton);
            MenuSettings.FavoriteNotice(RelatedButton);
            return;
        }
        if (RelatedButton != null) MenuSettings.Help(RelatedButton);
        action();
    }
}
