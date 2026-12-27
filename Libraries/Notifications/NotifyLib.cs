// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries.Notifications.CanvasNotify;

namespace Zenith.Libraries.Notifications;

public static class NotifyLib
{
    public class ToastData
    {
        public string toast = "";
        public long toastUntil;
        internal readonly GUIContent Content = new();
        internal float Width, Height;
    }

    private static readonly List<ToastData> Toasts = new();
    public static bool HasToasts => Toasts.Count > 0;

    public static void Tick()
    {
        if (!HasToasts) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        for (int i = Toasts.Count - 1; i >= 0; i--)
            if (now >= Toasts[i].toastUntil) Toasts.RemoveAt(i);
    }

    public static void InitToast()
    {
        if (!HasToasts || Event.current.type != EventType.Repaint) return;
        Tick();
        if (!HasToasts) return;
        GUIStylesEX.Init();
        GUIStylesEX.ToastLabel.wordWrap = true;
        float width = Mathf.Clamp(Screen.width - 44f, 44f, 320f);
        float textWidth = width - 30f;
        float x = Screen.width - width - 22f;
        float bottomY = Screen.height - 22f;

        for (int i = Toasts.Count - 1; i >= 0; i--)
        {
            ToastData toast = Toasts[i];
            if (toast.Width != textWidth || toast.Content.text != toast.toast)
            {
                toast.Width = textWidth;
                toast.Content.text = toast.toast;
                toast.Height = Mathf.Max(54f, Mathf.Ceil(GUIStylesEX.ToastLabel.CalcHeight(toast.Content, textWidth)) + 20f);
            }
            float height = Mathf.Min(Screen.height - 44f, toast.Height);
            float y = bottomY - height;
            if (y < 22f || height <= 20f) break;
            Rect backgroundRect = new(x, y, width, height);
            Rect accentRect = new(x, y, 6f, height);
            Rect textRect = new(x + 20f, y + 10f, textWidth, height - 20f);
            GUI.Box(backgroundRect, GUIContent.none, GUIStylesEX.ToastBackground);
            GUI.Box(accentRect, GUIContent.none, GUIStylesEX.AccentBar);
            GUI.Label(textRect, toast.Content, GUIStylesEX.ToastLabel);
            bottomY = y - 8f;
        }
    }

    public static void MessageToast(string message, int durationMilliseconds = 5000)
    {
        MenuFeedback.Notification();
        Toasts.Add(new ToastData
        {
            toast = message,
            toastUntil = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + durationMilliseconds
        });
    }

    public static void SendWarning(string message, int milliseconds = 3000)
    {
        MenuFeedback.Warning();
        SendNotificationALL(message, milliseconds);
    }

    public static void SendNotificationALL(string message, int Mills)
    {
        MessageToast(message, Mills);
        CanvasNotifyLib.SendCanvasNotify(message);
    }
}

public static class NotifiLib
{
    public class ToastData : NotifyLib.ToastData { }
    public static void InitToast() => NotifyLib.InitToast();
    public static void MessageToast(string message, int durationMilliseconds = 5000) => NotifyLib.MessageToast(message, durationMilliseconds);
    public static void SendNotificationALL(string message, int Mills) => NotifyLib.SendNotificationALL(message, Mills);
}
