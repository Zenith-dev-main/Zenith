// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Zenith.Core.AGUI;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using Zenith.Libraries.Notifications.CanvasNotify;
using Zenith.Mods.Settings;
using Zenith.Mods.SoundBoard;
using Zenith.Stuff;
using Zenith.Mods.Utility;

namespace Zenith.Core;

public partial class Main : MonoBehaviour
{
    public static bool IsMenuOpen;
    public static GameObject? MenuMain, MenuCanvas, MenuBackground;
    public static Text? FPS;
    public static int PageNumber, ButtonPageLimit = 5;
    public static bool SoundboardControlOpen { get; private set; }
    internal static bool PositionOpen { get; private set; }
    internal static bool OnPC { get; private set; }
    private static Main? Instance;
    private static MenuView? View;
    private static bool NeedsRefresh;
    private static int LastFps, Frames;
    private static float LastFpsTime;

    private void Awake()
    {
        Instance = this;
        FileManager.Initialize(this);
        gameObject.AddComponent<UsageTelemetry>();
        JarvisManager.Initialize(gameObject);
        ButtonManager.Initialize();
        Mods.Movement.PullMod.Initialize();
        TranslationManager.Changed += RefreshLanguage;
        MenuThemes.Initialize();
        MenuDesignSettings.Initialize();
        MenuSettings.Initialize();
        CategoryManager.Initialize();
        ArrayListGUI.Initialize();
        SoundboardManager.Initialize(this);
        Mods.Room.RoomNotebook.Initialize(gameObject);
        MacroManager.Reload();
        GUIManager.Register("Macros", Mods.Movement.MacroMods.SetVisible, () => Mods.Movement.MacroMods.Visible, Mods.Movement.MacroMods.CreateGUI, () => Mods.Movement.MacroMods.Window);
        GUIManager.Register("Soundboard", state => SoundboardGUI.Visible = state, () => SoundboardGUI.Visible, SoundboardGUI.GUIWindow, () => SoundboardGUI.Window);
        ButtonManager.OnNotification += Notify;
        CategoryManager.OnPageChanged += RequestRefresh;
        ButtonManager.OnButtonsChanged += RequestRefresh;
        SoundboardManager.Changed += RequestRefresh;
        if (ButtonManager.GetButton("Head Pats") != null) gameObject.AddComponent<HeadPatRuntime>();
        gameObject.AddComponent<Mods.Fun.FogRuntime>();
        if (ButtonManager.GetButton("Vape") != null) gameObject.AddComponent<Mods.Fun.VapeRuntime>();
        if (ButtonManager.GetButton("Networked Holdables") != null) gameObject.AddComponent<Mods.Holdables.SharedHoldables>();
        InitializeDesktopInput();
        PortBindings.Refresh();
    }

    private System.Collections.IEnumerator Start()
    {
        CanvasNotifyLib.InitCanvas();
        if (!File.Exists(FileManager.MenuStatePath)) yield break;
        while (GorillaTagger.Instance == null || VRRig.LocalRig == null) yield return null;
        yield return null;
        FileManager.LoadMenuState();
    }

    private void OnGUI()
    {
        long started = MenuTiming.Begin();
        try
        {
            NotifiLib.InitToast();
            ArrayListGUI.CreateArray();
            GUIManager.CreateGUIs();
        }
        finally { MenuTiming.End(started); }
    }

    private void Update()
    {
        long started = MenuTiming.Begin();
        try
        {
            CodeRot.Tick();
            ButtonManager.Update();
            ArrayListGUI.Tick();
            SoundboardManager.Tick();
            CanvasNotifyLib.CanvasUpdate();
            Keyboard? keyboard = Keyboard.current;
            if (!TextInputActive && Application.isFocused) GUIManager.Tick();
            CheckOpen(keyboard);
            if (!IsMenuOpen) return;
            if (MenuMain == null || View == null || !MenuMain.activeInHierarchy) { RemoveMenu(); return; }
            UpdateSearchInput(keyboard);
            if (NeedsRefresh) RefreshPage();
            if (OnPC) DesktopInput();
            if (!IsMenuOpen || View == null) return;
            if (NeedsRefresh) RefreshPage();
            View.UpdatePresses(Time.unscaledTime);
            View.UpdatePlayer();
            View.UpdateJarvis();
            Frames++;
            float elapsed = Time.unscaledTime - LastFpsTime;
            if (elapsed < 0.25f) return;
            int current = Mathf.RoundToInt(Frames / elapsed);
            Frames = 0;
            LastFpsTime = Time.unscaledTime;
            if (LastFps == current) return;
            LastFps = current;
            if (MenuSettings.ShowFps && !SearchManager.Active) View.Status(LastFps);
        }
        finally { MenuTiming.End(started); }
    }

    private void FixedUpdate()
    {
        long started = MenuTiming.Begin();
        try
        {
            ButtonManager.FixedUpdate();
        }
        finally { MenuTiming.End(started); }
    }

    private void LateUpdate()
    {
        long started = MenuTiming.Begin();
        try
        {
            ButtonManager.LateUpdate();
            PortTools.LateUpdate();
            if (IsMenuOpen && !OnPC) HandInput();
            MenuFeedback.Flush();
        }
        finally { MenuTiming.End(started); }
    }

    private void OnDestroy()
    {
        CodeRot.Disable();
        ButtonManager.OnNotification -= Notify;
        CategoryManager.OnPageChanged -= RequestRefresh;
        ButtonManager.OnButtonsChanged -= RequestRefresh;
        SoundboardManager.Changed -= RequestRefresh;
        TranslationManager.Changed -= RefreshLanguage;
        RemoveMenu();
        ButtonManager.Shutdown();
        ArrayListGUI.Shutdown();
        JarvisManager.Shutdown();
        PortTools.Release();
        GUIManager.Shutdown();
        ShutdownDesktopInput();
        WandButtons.Remove("Zenith");
        FileManager.ResetMenuState();
        MenuFeedback.Shutdown();
        SoundboardManager.Shutdown();
        CanvasNotifyLib.Shutdown();
        GunLib.Cleanup();
        ExpansionFonts.Cleanup();
        GlobalStyles.Cleanup();
        MenuWidgets.Release();
        if (PointerMaterial != null) Destroy(PointerMaterial);
        Instance = null;
        AntiAFK.ReleaseAntiAFK();
    }

    private static void Notify(string message) => NotifiLib.SendNotificationALL(message, 3000);
    private static void RefreshLanguage()
    {
        SearchManager.RefreshLanguage();
        RequestRefresh();
        MenuPreferences.Save();
    }

    public static void RequestRefresh() => NeedsRefresh = true;

    public static void OpenPC()
    {
        if (IsMenuOpen) RemoveMenu();
        OnPC = true;
        CreateMenu();
    }

    public static void ManageEnableMenu()
    {
        if (IsMenuOpen) RemoveMenu();
        else CreateMenu();
    }

    public static void CreateMenu()
    {
        if (IsMenuOpen && MenuMain == null) RemoveMenu();
        if (IsMenuOpen || MenuMain != null) return;
        Camera? camera = OnPC ? DesktopCamera() : Camera.main;
        if (OnPC ? camera == null : !HandsReady()) return;
        MenuMain = new GameObject(Constantss.MenuName, typeof(RectTransform), typeof(Canvas));
        MenuCanvas = MenuMain;
        var canvas = MenuMain.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        MenuMain.AddComponent<MenuFacing>();
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(MenuLayout.Width, MenuLayout.Height);
        IsMenuOpen = true;
        View = new MenuView(MenuMain.transform);
        MenuBackground = View.Background;
        FPS = View.Stats;
        LastFpsTime = Time.unscaledTime;
        Frames = 0;
        UsageTelemetry.ShowNotice();
        Instance?.BindSearchKeyboard(Keyboard.current);
        if (OnPC) ShowCursor();
        else PositionHand();
        RefreshPage();
        MenuFeedback.PlayOpen();
    }

    public static void RefreshPage()
    {
        if (MenuMain == null || View == null) return;
        NeedsRefresh = false;
        PageNumber = CategoryManager.PageNumber;
        View.Refresh(!OnPC || MenuSettings.DesktopKeyboard, LastFps);
        if (OnPC) FitDesktop();
    }

    internal static void OpenPosition()
    {
        CloseNames();
        CloseFlowColors();
        if (SearchManager.Active) { SearchManager.Close(); CategoryManager.SearchChanged(); }
        SoundboardControlOpen = false;
        CloseJarvisControls();
        PositionReturnAlignment = (int)MenuSettings.Mode;
        ButtonManager.SetOption(ButtonManager.GetButton("Menu Alignment")!, (int)MenuSettings.Alignment.Position);
        PositionOpen = true;
        MenuFeedback.OpenUI();
        RequestRefresh();
    }

    internal static void ClosePosition()
    {
        if (PositionOpen)
        {
            PositionOpen = false;
            ButtonManager.SetOption(ButtonManager.GetButton("Menu Alignment")!, PositionReturnAlignment);
            MenuPreferences.Save();
        }
        MenuFeedback.Back();
        RequestRefresh();
    }

    public static void OpenSoundboardControl()
    {
        CloseNames();
        CloseFlowColors();
        CloseJarvisControls();
        if (SearchManager.Active) { SearchManager.Close(); CategoryManager.SearchChanged(); }
        PositionOpen = false;
        if (!SoundboardControlOpen) MenuFeedback.OpenUI();
        SoundboardControlOpen = true;
        RequestRefresh();
    }

    public static void CloseSoundboardControl()
    {
        if (SoundboardControlOpen) MenuFeedback.Back();
        SoundboardControlOpen = false;
        RequestRefresh();
    }

    internal static void GoHome()
    {
        CloseNames();
        UsageTelemetry.Close();
        CloseFlowColors();
        CloseJarvisControls();
        if (!CategoryManager.IsHome || SoundboardControlOpen || PositionOpen || CategoryManager.PageNumber != 0) MenuFeedback.Back();
        PositionOpen = false;
        SoundboardControlOpen = false;
        CategoryManager.Back();
    }

    internal static void BackToSettings()
    {
        CloseNames();
        CloseFlowColors();
        CloseJarvisControls();
        PositionOpen = false;
        SoundboardControlOpen = false;
        MenuFeedback.Back();
        if (CategoryManager.CurrentCategory == SettingsGroups.Flow) CategoryManager.Open(SettingsGroups.ArrayList);
        else CategoryManager.OpenSettings();
    }

    internal static void OpenDiscord() => Application.OpenURL(Constantss.Discord);

    internal static void LeaveRoom()
    {
        Zenith.Mods.Room.RoomSession.Cancel();
        if (PhotonNetwork.InRoom) PhotonNetwork.Disconnect();
        else Notify("You aren't in a room.");
    }

    public static void RemoveMenu()
    {
        CloseNames();
        UsageTelemetry.Close();
        if (PositionOpen) ButtonManager.SetOption(ButtonManager.GetButton("Menu Alignment")!, PositionReturnAlignment);
        if (IsMenuOpen) MenuPreferences.Save();
        DesignStore.Blur();
        CloseJarvisControls();
        CloseFlowColors();
        IsMenuOpen = false;
        Instance?.BindSearchKeyboard(null);
        if (OnPC) RestoreCursor();
        ClearPointer();
        PositionOpen = false;
        SoundboardControlOpen = false;
        if (!MenuSettings.Remember || CategoryManager.ConfirmingDetected || CategoryManager.CurrentCategory == "Detected") CategoryManager.Back();
        else if (SearchManager.Active) { SearchManager.Close(); CategoryManager.SearchChanged(); }
        if (MenuMain != null) { MenuMain.SetActive(false); Destroy(MenuMain); }
        MenuMain = MenuCanvas = MenuBackground = null;
        View = null;
        FPS = null;
        NeedsRefresh = false;
    }
    private static readonly Dictionary<Type, Array> cache = new Dictionary<Type, Array>();
    public static T[] GetAllType<T>(bool l = false) where T : UnityEngine.Object
    {
        if (!l && cache.TryGetValue(typeof(T), out var I)) return (T[])I;
        var lI = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        cache[typeof(T)] = lI;
        return lI;
    }
}
