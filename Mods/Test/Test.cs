using UnityEngine;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using Zenith.Libraries.Notifications.CanvasNotify;
using Zenith.Stuff;

namespace Zenith.Mods.Test;

public static class Test
{
    private static int Counter;
    private static bool ShowExtra = true;
    private static float TestVolume = 0.5f;
    private static bool LastTrigger, LastGrip;
    private static float UpdateTime;
    private static Vector3 LastLookDirection;
    private static AudioClip? BeepClip;

    internal static bool WindowVisible;
    private static bool WindowRegistered;
    internal static Rect Window = new(200f, 160f, 330f, 250f);

    [MenuButton("Hello World", ButtonType.Press, Category = "Main", Order = 0, Description = "A basic press button", Notify = false)]
    public static void HelloWorld()
    {
        Debug.Log("[Zenith] Hello from a menu button!");
        NotifiLib.SendNotificationALL("Hello from Zenith!", 3000);
    }

    [MenuButton("Add To Counter", ButtonType.Press, Category = "Main", Order = 1, Description = "Counts button presses", Notify = false)]
    public static void AddToCounter()
    {
        Counter++;
        CanvasNotifyLib.SendCanvasNotify($"Counter: {Counter}");
    }

    [MenuButton("Trigger Test", ButtonType.Toggle, Category = "Main", Order = 2, Controls = "(RT)", runOption = RunOption.Update, Description = "Detect right trigger presses", Notify = false)]
    public static void TriggerTest()
    {
        if (ControllerInputPoller.instance == null) return;
        bool trigger = InputLib.RightTrigger;

        if (trigger && !LastTrigger)
            CanvasNotifyLib.SendCanvasNotify("Right Trigger pressed!");

        LastTrigger = trigger;
        UpdateTime += Time.deltaTime;
    }

    [MenuEnable("Trigger Test")]
    public static void EnableTriggerTest()
    {
        LastTrigger = false;
        UpdateTime = 0f;
        NotifiLib.MessageToast("Trigger Test enabled", 2500);
    }

    [MenuDisable("Trigger Test")]
    public static void DisableTriggerTest()
    {
        LastTrigger = false;
        NotifiLib.MessageToast($"Trigger Test ran for {UpdateTime:F1}s", 3000);
        UpdateTime = 0f;
    }

    [MenuButton("Test Mode", ButtonType.Option, Category = "Main", Order = 3, Options = new[] { "Normal", "Fast", "Strong" }, Description = "Cycles through modes", Notify = false)]
    public static void TestMode()
    {
        string mode = ButtonManager.GetButton("Test Mode")?.Option ?? "Unknown";
        NotifiLib.MessageToast($"Mode: {mode}", 2500);
    }

    [MenuButton("Run Once", ButtonType.Toggle, Category = "Main", Order = 4, runOption = RunOption.Once, Description = "Runs on enable only", messageEnable = "Run Once enabled", messageDisable = "Run Once disabled")]
    public static void RunOnce() => Debug.Log("[Zenith] Run Once was enabled.");

    [MenuButton("Grip Test", ButtonType.Toggle, Category = "Main", Order = 5, Controls = "(LG)", runOption = RunOption.FixedUpdate, Description = "Detect left grip presses", Notify = false)]
    public static void GripTest()
    {
        if (ControllerInputPoller.instance == null) return;
        bool grip = InputLib.LeftGrab;
        if (grip && !LastGrip) CanvasNotifyLib.SendCanvasNotify("Left Grip pressed!");
        LastGrip = grip;
    }

    [MenuDisable("Grip Test")]
    public static void DisableGripTest() => LastGrip = false;

    [MenuButton("Camera Direction", ButtonType.Toggle, Category = "Main", Order = 6, runOption = RunOption.LateUpdate, Description = "Reads the camera direction", Notify = false)]
    public static void CameraDirection()
    {
        if (Camera.main != null) LastLookDirection = Camera.main.transform.forward;
    }

    [MenuButton("Show Direction", ButtonType.Press, Category = "Main", Order = 7, Description = "Print saved camera direction", Notify = false)]
    public static void ShowDirection() => NotifiLib.MessageToast($"Direction: {LastLookDirection:F2}", 3000);

    [MenuButton("Show Inputs", ButtonType.Press, Category = "Main", Order = 8, Description = "Shows joystick and trigger input", Notify = false)]
    public static void ShowInputs()
    {
        if (ControllerInputPoller.instance == null) return;
        Vector2 stick = InputLib.LeftJoyStickAxis;
        NotifiLib.MessageToast($"Left stick: {stick.x:F2}, {stick.y:F2} | RT: {InputLib.RightTrigger}", 3500);
    }

    [MenuButton("Count Sounds", ButtonType.Press, Category = "Main", Order = 9, Description = "Checks the configured sound folder", Notify = false)]
    public static void CountSounds() => NotifiLib.MessageToast($"Sounds found: {FileManager.GetSounds().Count}", 3000);

    [MenuButton("Play Test Beep", ButtonType.Press, Category = "Main", Order = 10, Description = "Plays a short locally generated beep")]
    public static void PlayTestBeep()
    {
        if (BeepClip == null)
        {
            const int rate = 22050;
            float[] samples = new float[rate / 5];
            for (int i = 0; i < samples.Length; i++)
            {
                float fade = 1f - (float)i / samples.Length;
                samples[i] = Mathf.Sin(2f * Mathf.PI * 440f * i / rate) * 0.15f * fade;
            }
            BeepClip = AudioClip.Create("Astra Test Beep", samples.Length, 1, rate, false);
            BeepClip.SetData(samples, 0);
        }
        SoundManager.SetVolume(TestVolume);
        SoundManager.Play(BeepClip);
    }

    [MenuButton("Stop Test Sound", ButtonType.Press, Category = "Main", Order = 11, Description = "Stops SoundManager playback")]
    public static void StopTestSound() => SoundManager.Stop();

    [MenuButton("Test GUI", ButtonType.Press, Category = "Main", Order = 12, Description = "Opens an IMGUI example")]
    public static void OpenTestGUI()
    {
        if (!WindowRegistered)
        {
            GUIManager.Register("Test GUI", state => WindowVisible = state, () => WindowVisible);
            WindowRegistered = true;
        }
        GUIManager.Toggle("Test GUI");
    }

    public static void GUIWindow()
    {
        if (!WindowVisible) return;
        GlobalStyles.INIT();
        Window = GUILayout.Window(194826, Window, WindowContent, "Zenith Test GUI", GlobalStyles.WindowStyle);
    }

    private static void WindowContent(int id)
    {
        MenuHelper.Label("This is a custom IMGUI window.");
        MenuHelper.Label($"Counter: {Counter}");
        ShowExtra = MenuHelper.Toggle("Show extra controls", ShowExtra);
        if (ShowExtra)
        {
            MenuHelper.Label($"Test sound volume: {TestVolume:P0}");
            TestVolume = MenuHelper.Slider(TestVolume, 0f, 1f);
            SoundManager.SetVolume(TestVolume);
        }
        MenuHelper.Space();
        if (MenuHelper.Button("Add To Counter")) AddToCounter();
        if (MenuHelper.Button("Close")) WindowVisible = false;
        GUI.DragWindow();
    }
}
