// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.UI;
using Zenith.Stuff;

namespace Zenith.Libraries.Notifications.CanvasNotify;

public static class CanvasNotifyLib
{
    public static int NotifyThreshold = 30;
    public static string PreviousNotification = "";
    public static readonly int notificationDecayTime = 144;
    private static readonly List<string> Messages = new();
    private static float LastDecay;

    private static GameObject? HUDObject;
    private static GameObject? HUDObject2;
    private static Camera? MainCam;
    private static Text? NotificationText;
    public static bool Enabled = true;

    public static void InitCanvas() { if (Enabled) Create(); }
    public static void Create()
    {
        if (HUDObject != null) return;
        MainCam = Camera.main;
        if (MainCam == null) return;
        HUDObject2 = new GameObject("Zenith_HUDObject_Other");
        HUDObject2.transform.SetParent(MainCam.transform, false);
        HUDObject2.transform.localPosition = new Vector3(0f, 0f, 1.5f);
        HUDObject = new GameObject("Zenith_HUDObject_Main");
        HUDObject.transform.SetParent(HUDObject2.transform, false);
        Canvas canvas = HUDObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = MainCam;
        RectTransform rect = canvas.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(800f, 350f);
        rect.localScale = Vector3.one * 0.0014f;
        GameObject obj = new GameObject("Zenith_Notifications");
        obj.transform.SetParent(HUDObject.transform, false);
        NotificationText = obj.AddComponent<Text>();
        NotificationText.font = Core.MenuWidgets.Typeface(false);
        NotificationText.supportRichText = false;
        NotificationText.raycastTarget = false;
        NotificationText.fontSize = 25;
        NotificationText.color = Color.white;
        NotificationText.alignment = TextAnchor.LowerLeft;
        NotificationText.horizontalOverflow = HorizontalWrapMode.Wrap;
        NotificationText.verticalOverflow = VerticalWrapMode.Overflow;
        NotificationText.rectTransform.sizeDelta = new Vector2(690f, 270f);
        NotificationText.rectTransform.anchoredPosition = new Vector2(-45f, -35f);
        Refresh();
        Debug.Log($"[{Constantss.GUID}] Canvas notifications initialized.");
    }

    public static void CanvasUpdate()
    {
        if (!Enabled) return;
        if (HUDObject == null) Create();
        if (Messages.Count > 0 && Time.unscaledTime - LastDecay > notificationDecayTime / 60f)
        {
            Messages.RemoveAt(0);
            LastDecay = Time.unscaledTime;
            Refresh();
        }
    }

    public static void SendCanvasNotify(string Message)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(Message)) return;
        if (Message == PreviousNotification && Time.unscaledTime - LastDecay < 0.25f) return;
        PreviousNotification = Message;
        Messages.Add(Message);
        while (Messages.Count > Mathf.Max(1, NotifyThreshold)) Messages.RemoveAt(0);
        LastDecay = Time.unscaledTime;
        Refresh();
    }

    private static void Refresh() { if (NotificationText != null) NotificationText.text = string.Join("\n", Messages); }
    public static void Clear() { Messages.Clear(); PreviousNotification = ""; Refresh(); }
    public static void ClearOld(int amount) { Messages.RemoveRange(0, Mathf.Min(Mathf.Max(0, amount), Messages.Count)); Refresh(); }
    public static void Shutdown()
    {
        if (HUDObject2 != null) UnityEngine.Object.Destroy(HUDObject2);
        HUDObject = null; HUDObject2 = null; NotificationText = null; MainCam = null;
        Messages.Clear();
    }
}
