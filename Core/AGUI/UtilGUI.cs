// De-Crypted by 'indiecorpse' custom De-Crypter!
// All code was written differently, this just looks polished!
// - indiecorpse from Zenith Team

#nullable disable
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using GorillaNetworking;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using static Zenith.Core.AGUI.GUIHelpers.MenuHelper;

namespace Zenith.Mods.Utility;

public class UtilGUI : MonoBehaviour
{
    const string Redirect = "http://127.0.0.1:8888/callback";
    internal static bool showSpotify = false;
    static UtilGUI value1;

    static readonly string[] tabs =
    {
        "Room", "Name", "History", "Music"
    };

    static readonly string[] baseTabs =
    {
        "Room", "Name", "History"
    };

    static readonly string[] musicTabs =
    {
        "Player", "Search", "Local"
    };
    readonly List<string> history = new();
    readonly List<(string label, string uri)> results = new();
    Rect arg1 = new(40, 40, 340, 0);
    bool show, typing, hide, inRoom, spotifyOn;
    int number1, nextTab, music, nextMusic;
    string code = "", nick = "", status = "Made by 'indiecorpse'", last = "";
    float lastHeight;
    string clientId = "";
    string query = "", link = "", importPath = "";
    string song = "Nothing playing", artist = "", value2 = "", state = "";
    Process helper;
    readonly ConcurrentQueue<string> lines = new();
    Texture2D arg2, disk;
    float spin;
    float retryHelper;
    string accessToken = "";
    float tokenExpires, volume = 0.5f;
    Vector2 searchScroll, fileScroll;
    HttpListener listener;
    Coroutine login;
    string folder;
    string[] files = new string[0];
    AudioSource source;
    int loadId;

    public static void On()
    {
        if (value1) return;
        var item1 = new GameObject("UtilGUI");
        DontDestroyOnLoad(item1);
        value1 = item1.AddComponent<UtilGUI>();
    }

    public static void Off()
    {
        if (!value1) return;
        Destroy(value1.gameObject);
        value1 = null;
    }
    void Awake()
    {
        folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Spotify-Player");
        Directory.CreateDirectory(folder);
        clientId = PlayerPrefs.GetString("spotifyClientId", "");
        source = gameObject.AddComponent<AudioSource>();
        source.spatialBlend = 0f;
        RefreshFiles();
    }
    void OnDestroy()
    {
        listener?.Close();
        StopHelper();
        if (arg2) Destroy(arg2);
        if (disk) Destroy(disk);
        if (source && source.clip) Destroy(source.clip);
    }
    void Update()
    {
        var item2 = Keyboard.current;
        if (item2 != null && item2.rKey.wasPressedThisFrame && !typing) show = !show;
        Track();
        if (show && showSpotify && number1 == 3 && music == 0) StartHelper();
        ReadHelper();
        if (disk && state == "playing") spin = (spin + 120f * Time.unscaledDeltaTime) % 360f;
    }
    void OnGUI()
    {
        if (!show)
        {
            typing = false;
            return;
        }
        arg1 = MakeWindow(91731, arg1, Draw, "Zenith Util GUI", GUILayout.Width(340));
        if (Event.current.type == EventType.Repaint && arg1.height > 0) Place();
    }
    void Place()
    {
        if (lastHeight == 0) arg1.position = new Vector2(Screen.width - arg1.width - 20, Screen.height - arg1.height - 20);
        else arg1.y += lastHeight - arg1.height;
        lastHeight = arg1.height;
        arg1.x = Mathf.Clamp(arg1.x, 0, Mathf.Max(0, Screen.width - arg1.width));
        arg1.y = Mathf.Clamp(arg1.y, 0, Mathf.Max(0, Screen.height - arg1.height));
    }
    void Draw(int number2)
    {
        var item3 = NetworkSystem.Instance;
        if (Event.current.type == EventType.Layout)
        {
            inRoom = item3 && item3.InRoom;
            if (spotifyOn != showSpotify)
            {
                spotifyOn = showSpotify;
                arg1.height = 0;
            }
            if (!spotifyOn && nextTab == 3) nextTab = 0;
            if (number1 != nextTab || music != nextMusic)
            {
                number1 = nextTab;
                music = nextMusic;
                arg1.height = 0;
            }
        }
        nextTab = Toolbar(nextTab, spotifyOn ? tabs : baseTabs);
        Space(10);
        if (number1 == 0) RoomTab(item3);
        else if (number1 == 1) NameTab();
        else if (number1 == 2) HistoryTab();
        else SpotifyTab();
        Space(8);
        Label(status);
        if (Event.current.type == EventType.MouseDown) GUI.FocusControl(null);
        typing = GUI.GetNameOfFocusedControl().StartsWith("z_");
        GUI.DragWindow();
    }

    static string Clean(string text1, int number3)
    {
        var item4 = new string((text1 ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        return item4.Length > number3 ? item4.Substring(0, number3) : item4;
    }

    static string Field(string text2, string text1, int number3)
    {
        GUI.SetNextControlName(text2);
        return GUILayout.TextField(text1, number3, GUILayout.Height(28));
    }
    void Track()
    {
        var item3 = NetworkSystem.Instance;
        var room = item3 && item3.InRoom ? item3.RoomName : "";
        if (room == last) return;
        last = room;
        if (room == "") return;
        history.Remove(room);
        history.Insert(0, room);
        if (history.Count > 10) history.RemoveAt(10);
        arg1.height = 0;
    }
    void RoomTab(NetworkSystem item3)
    {
        Label(inRoom ? "Room: " + (hide ? "******" : item3.RoomName) : "Not in a room");
        Label(inRoom ? $"Players: {item3.RoomPlayerCount}   Ping: {PhotonNetwork.GetPing()} ms" : "Players: -   Ping: -");
        hide = Toggle("Hide room code", hide);
        Space();
        code = Clean(Field("z_cd", code, 10), 10);
        GUILayout.BeginHorizontal();
        if (Button("Paste code"))
        {
            code = Clean(GUIUtility.systemCopyBuffer, 10);
            GUI.FocusControl(null);
        }
        if (Button("Random code"))
        {
            code = UnityEngine.Random.Range(1000, 10000).ToString();
            GUI.FocusControl(null);
        }
        if (Button("Copy current") && inRoom)
        {
            GUIUtility.systemCopyBuffer = item3.RoomName;
            status = "Copied";
        }
        GUILayout.EndHorizontal();
        if (Button("Join room", GUILayout.Height(36))) Join(code);
        if (Button("Leave room") && inRoom)
        {
            item3.ReturnToSinglePlayer();
            status = "Disconnecting...";
        }
    }
    void NameTab()//
    {
        Label("Current name: " + PhotonNetwork.NickName);
        nick = Clean(Field("z_nm", nick, 12), 12);
        if (Button("Set name", GUILayout.Height(36))) SetName();
    }
    void HistoryTab()
    {
        if (history.Count == 0) Label("No rooms yet");
        foreach (var room in history) if (Button(hide ? "******" : room)) Join(room);
    }
    void Join(string room)
    {
        GUI.FocusControl(null);
        var item5 = PhotonNetworkController.Instance;
        var item3 = NetworkSystem.Instance;
        if (room == "")
        {
            status = "Type a code first </3";
            return;
        }
        if (!item5)
        {
            status = "Sry the games still loading";
            return;
        }
        if (item3 && item3.InRoom && item3.RoomName == room)
        {
            status = "You're already in that room!";
            return;
        }
        item5.AttemptToJoinSpecificRoom(room, JoinType.Solo);
        status = "Joining code...";
    }
    void SetName()
    {
        GUI.FocusControl(null);
        var item6 = GorillaComputer.instance;
        var item3 = NetworkSystem.Instance;
        if (nick == "" || !item6 || !item3)
        {
            status = "Cant set name yet";
            return;
        }
        if (!item6.CheckAutoBanListForName(nick))
        {
            status = "Name is not allowed";
            return;
        }
        item3.SetMyNickName(nick);
        item6.currentName = item6.savedName = nick;
        PlayerPrefs.SetString("playerName", nick);
        PlayerPrefs.Save();
        status = "Name set!";
    }
    void SpotifyTab()
    {
        nextMusic = Toolbar(nextMusic, musicTabs);
        Space();
        if (music == 0) PlayerPage();
        else if (music == 1) SearchPage();
        else LocalPage();
    }
    void PlayerPage()
    {
        var item7 = GUILayoutUtility.GetRect(300, 240);
        if (disk) DrawDisk(item7);
        else if (arg2) GUI.DrawTexture(item7, arg2, ScaleMode.ScaleToFit);
        Label(Short(song));
        Label(Short(artist));
        Label(value2 == "" ? "Play something on your PC" : Short(Cap(value2) + "  |  " + Cap(state)));
        GUILayout.BeginHorizontal();
        if (Button("<<<")) Send("prev");
        if (Button("Play / pause")) Send("toggle");
        if (Button(">>>")) Send("next");
        GUILayout.EndHorizontal();
        if (Button("Switch source")) Send("source");
        Space();
        Label("Spotify song link");
        link = Field("z_link", link, 200);
        GUILayout.BeginHorizontal();
        if (Button("Paste link"))
        {
            link = GUIUtility.systemCopyBuffer ?? "";
            GUI.FocusControl(null);
        }
        if (Button("Play link")) PlayLink();
        GUILayout.EndHorizontal();
    }

    static string Cap(string text1) => text1.Length == 0 ? text1 : char.ToUpperInvariant(text1[0]) + text1.Substring(1);
    void DrawDisk(Rect item7)
    {
        if (Event.current.type != EventType.Repaint) return;
        float size = Mathf.Min(item7.width, item7.height);
        var area = new Rect(item7.center.x - size / 2f, item7.center.y - size / 2f, size, size);
        var item8 = GUI.matrix;
        GUIUtility.RotateAroundPivot(spin, area.center);
        GUI.DrawTexture(area, disk);
        GUI.matrix = item8;
    }

    static Texture2D MakeDisk(Texture2D cover)
    {
        const int size = 384;
        const float hole = 0.42f;
        float[] rings =
        {
            0.07f, 0.14f, 0.23f, 0.34f
        };
        float[] widths =
        {
            0.008f, 0.012f, 0.018f, 0.024f
        };
        Color fill = new Color32(72, 74, 82, 255);
        Color line = new Color32(180, 183, 192, 255);
        float half = size / 2f;
        float pixel = 1f / half;
        float side = Mathf.Min(cover.width, cover.height);
        float cropX = side / cover.width;
        float cropY = side / cover.height;
        var colors = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float number4 = (x + 0.5f - half) / half;
                float number5 = (y + 0.5f - half) / half;
                float number6 = Mathf.Sqrt(number4 * number4 + number5 * number5);
                float number7 = 0.5f + ((x + 0.5f) / size - 0.5f) * cropX;
                float text1 = 0.5f + ((y + 0.5f) / size - 0.5f) * cropY;
                var item9 = cover.GetPixelBilinear(number7, text1);
                var center = fill;
                for (int number8 = 0; number8 < rings.Length; number8++) center = Color.Lerp(center, line, Mathf.Clamp01((widths[number8] / 2f - Mathf.Abs(number6 - rings[number8])) / pixel + 0.5f));
                item9 = Color.Lerp(item9, center, Mathf.Clamp01((hole - number6) / pixel + 0.5f));
                item9.a = Mathf.Clamp01((1f - number6) / pixel);
                colors[y * size + x] = item9;
            }
        }
        var result = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp
        };
        result.SetPixels(colors);
        result.Apply();
        return result;
    }

    static string Short(string text1) => text1.Length > 40 ? text1.Substring(0, 37) + "..." : text1;
    void SearchPage()
    {
        bool connected = PlayerPrefs.GetString("spotifyRefresh", "") != "";
        Label("Your Spotify Client ID");
        clientId = Field("z_id", clientId, 64).Trim();
        GUILayout.BeginHorizontal();
        if (Button("Paste ID"))
        {
            clientId = (GUIUtility.systemCopyBuffer ?? "").Trim();
            GUI.FocusControl(null);
        }
        if (Button("Get an ID")) Application.OpenURL("https://developer.spotify.com/dashboard");
        if (Button("Copy redirect"))
        {
            GUIUtility.systemCopyBuffer = Redirect;
            status = "Redirect copied";
        }
        GUILayout.EndHorizontal();
        if (Button(connected ? "Reconnect Spotify" : "Connect Spotify")) Connect();
        query = Field("z_q", query, 80);
        if (Button("Search"))
        {
            GUI.FocusControl(null);
            StartCoroutine(Search());
        }
        searchScroll = GUILayout.BeginScrollView(searchScroll, GUILayout.Height(220));
        foreach (var item10 in results) if (Button(item10.label)) StartCoroutine(Play(item10.uri));
        GUILayout.EndScrollView();
    }
    void LocalPage()
    {
        fileScroll = GUILayout.BeginScrollView(fileScroll, GUILayout.Height(180));
        foreach (var Property1 in files) if (Button(Path.GetFileNameWithoutExtension(Property1))) StartCoroutine(PlayFile(Property1));
        GUILayout.EndScrollView();
        GUILayout.BeginHorizontal();
        if (Button("Pause / resume") && source.clip)
        {
            if (source.isPlaying) source.Pause();
            else source.UnPause();
        }
        if (Button("Stop"))
        {
            loadId++;
            source.Stop();
        }
        GUILayout.EndHorizontal();
        Label("Volume");
        volume = Slider(volume, 0f, 1f);
        source.volume = volume;
        Label("Add a file by its full path");
        importPath = Field("z_path", importPath, 260);
        GUILayout.BeginHorizontal();
        if (Button("Add file")) Import();
        if (Button("Open folder")) Process.Start("explorer.exe", "\"" + folder + "\"");
        if (Button("Refresh")) RefreshFiles();
        GUILayout.EndHorizontal();
    }

    static bool IsAudio(string path)
    {
        var item11 = Path.GetExtension(path).ToLowerInvariant();
        return item11 == ".mp3" || item11 == ".wav" || item11 == ".ogg";
    }
    void RefreshFiles()
    {
        files = Directory.GetFiles(folder).Where(IsAudio).OrderBy(Property1 => Property1).ToArray();
    }
    void Import()
    {
        GUI.FocusControl(null);
        var path = importPath.Trim().Trim('"');
        if (!File.Exists(path) || !IsAudio(path))
        {
            status = "Need a real MP3, WAV or OGG file";
            return;
        }
        var target = Path.Combine(folder, Path.GetFileName(path));
        if (File.Exists(target))
        {
            status = "That song is already added";
            return;
        }
        try
        {
            File.Copy(path, target);
        }
        catch (Exception error1)
        {
            status = "Couldn't add: " + error1.Message;
            return;
        }
        importPath = "";
        RefreshFiles();
        status = "Song added!";
    }
    IEnumerator PlayFile(string path)
    {
        int mine = ++loadId;
        var item11 = Path.GetExtension(path).ToLowerInvariant();
        var type = item11 == ".mp3" ? AudioType.MPEG : item11 == ".wav" ? AudioType.WAV : AudioType.OGGVORBIS;
        using var item12 = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type);

        status = "Loading...";
        yield return item12.SendWebRequest();
        if (mine != loadId) yield break;
        if (item12.result != UnityWebRequest.Result.Success)
        {
            status = "Couldn't load that file";
            yield break;
        }
        source.Stop();
        if (source.clip) Destroy(source.clip);
        source.clip = DownloadHandlerAudioClip.GetContent(item12);
        source.Play();
        status = "Playing " + Path.GetFileNameWithoutExtension(path);
    }
    void StartHelper()
    {
        if (helper != null && !helper.HasExited) return;
        if (Time.unscaledTime < retryHelper) return;
        retryHelper = Time.unscaledTime + 10f;
        StopHelper();
        try
        {
            var script = Path.Combine(folder, "media-helper.ps1");
            File.WriteAllText(script, HelperScript);
            helper = new Process();
            helper.StartInfo = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            helper.OutputDataReceived += (value3, error1) =>
            {
                if (error1.Data != null) lines.Enqueue(error1.Data);
            };
            helper.ErrorDataReceived += (value3, error1) =>
            {
                if (!string.IsNullOrEmpty(error1.Data)) UnityEngine.Debug.LogWarning("media helper: " + error1.Data);
            };
            helper.Start();
            helper.BeginOutputReadLine();
            helper.BeginErrorReadLine();
        }
        catch (Exception error1)
        {
            helper = null;
            status = "Media helper failed: " + error1.Message;
        }
    }
    void StopHelper()
    {
        if (helper == null) return;
        try
        {
            helper.StandardInput.Close();
            if (!helper.WaitForExit(500)) helper.Kill();
        }
        catch (Exception)
        {
        }
        helper.Dispose();
        helper = null;
    }
    void Send(string command)
    {
        if (helper == null || helper.HasExited)
        {
            status = "Media helper isn't running";
            return;
        }
        helper.StandardInput.WriteLine(command);
        helper.StandardInput.Flush();
    }

    static string Decode(string text1) => Encoding.UTF8.GetString(Convert.FromBase64String(text1));
    void ReadHelper()
    {
        while (lines.TryDequeue(out var line))
        {
            var item13 = line.Split('|');
            if (item13.Length != 5) continue;
            state = item13[0].ToLowerInvariant();
            value2 = Decode(item13[1]).Replace(".exe", "");
            song = value2 == "" ? "Nothing playing" : Decode(item13[2]);
            artist = Decode(item13[3]);
            if (item13[4] != "=")
            {
                if (arg2) Destroy(arg2);
                if (disk) Destroy(disk);
                arg2 = null;
                disk = null;
                if (item13[4] != "")
                {
                    arg2 = new Texture2D(2, 2);
                    arg2.LoadImage(Convert.FromBase64String(item13[4]));
                }
            }
            bool spotify = value2.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0;
            if (spotify && arg2 && !disk) disk = MakeDisk(arg2);
            else if (!spotify && disk)
            {
                Destroy(disk);
                disk = null;
            }
        }
    }

    const string HelperScript = @"
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
[void][Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager,Windows.Media.Control,ContentType=WindowsRuntime]
[void][Windows.Storage.Streams.IRandomAccessStreamWithContentType,Windows.Storage.Streams,ContentType=WindowsRuntime]
[void][Windows.Storage.Streams.IInputStream,Windows.Storage.Streams,ContentType=WindowsRuntime]

$asTask = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
function Await($op, $type) {
    $task = $asTask.MakeGenericMethod($type).Invoke($null, @($op))
    if (-not $task.Wait(3000)) { throw 'Windows media request timed out' }
    $task.Result
}
function B64($text) { [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes([string]$text)) }

$toStream = [System.IO.WindowsRuntimeStreamExtensions].GetMethod('AsStreamForRead', [type[]]@([Windows.Storage.Streams.IInputStream]))
$manager = Await ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager]::RequestAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager])

$chosen = ''
function Get-Session {
    foreach ($s in @($manager.GetSessions())) { if ($s.SourceAppUserModelId -eq $script:chosen) { return $s } }
    $manager.GetCurrentSession()
}

$reader = New-Object System.IO.StreamReader([Console]::OpenStandardInput())
$read = $reader.ReadLineAsync()
$lastArt = ''
$next = [DateTime]::MinValue

while ($true) {
    try {
        if ($read.IsCompleted) {
            $command = $read.Result
            if ($null -eq $command) { break }
            $read = $reader.ReadLineAsync()
            $session = Get-Session
            if ($command -eq 'source') {
                $all = @($manager.GetSessions())
                if ($all.Count -gt 0) {
                    $at = 0
                    for ($i = 0; $i -lt $all.Count; $i++) { if ($session -and $all[$i].SourceAppUserModelId -eq $session.SourceAppUserModelId) { $at = $i } }
                    $chosen = $all[($at + 1) % $all.Count].SourceAppUserModelId
                }
            }
            elseif ($session) {
                if ($command -eq 'toggle') { [void](Await ($session.TryTogglePlayPauseAsync()) ([bool])) }
                if ($command -eq 'next') { [void](Await ($session.TrySkipNextAsync()) ([bool])) }
                if ($command -eq 'prev') { [void](Await ($session.TrySkipPreviousAsync()) ([bool])) }
            }
            $next = [DateTime]::Now.AddMilliseconds(300)
        }

        if ([DateTime]::Now -ge $next) {
            $next = [DateTime]::Now.AddSeconds(1)
            $session = Get-Session
            if ($session) {
                $info = Await ($session.TryGetMediaPropertiesAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties])
                $art = ''
                try {
                    if ($info.Thumbnail) {
                        $stream = Await ($info.Thumbnail.OpenReadAsync()) ([Windows.Storage.Streams.IRandomAccessStreamWithContentType])
                        $inputStream = $toStream.Invoke($null, @($stream))
                        $memory = New-Object System.IO.MemoryStream
                        $inputStream.CopyTo($memory)
                        $inputStream.Dispose()
                        $art = [Convert]::ToBase64String($memory.ToArray())
                    }
                } catch { }
                $send = $art
                if ($art -ne '' -and $art -ceq $lastArt) { $send = '=' }
                $lastArt = $art
                $state = $session.GetPlaybackInfo().PlaybackStatus
                [Console]::Out.WriteLine(('{0}|{1}|{2}|{3}|{4}' -f $state, (B64 $session.SourceAppUserModelId), (B64 $info.Title), (B64 $info.Artist), $send))
            }
            else {
                $lastArt = ''
                [Console]::Out.WriteLine('||||')
            }
            [Console]::Out.Flush()
        }
    }
    catch {
        [Console]::Error.WriteLine($_.Exception.Message)
        $next = [DateTime]::Now.AddSeconds(2)
    }
    Start-Sleep -Milliseconds 100
}
";
    void PlayLink()
    {
        GUI.FocusControl(null);
        var item14 = Regex.Match(link, @"(?:open\.spotify\.com/(?:intl-[a-z-]+/)?|spotify:)(track|album|playlist)[/:]([A-Za-z0-9]+)");
        if (!item14.Success)
        {
            status = "That's not a Spotify link";
            return;
        }
        var uri = $"spotify:{item14.Groups[1].Value}:{item14.Groups[2].Value}";
        if (PlayerPrefs.GetString("spotifyRefresh", "") != "") StartCoroutine(Play(uri));
        else
        {
            Application.OpenURL(uri);
            status = "Opened in Spotify";
        }
    }

    static string Base64Url(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    static string RandomText()
    {
        var bytes = new byte[48];
        using var item15 = RandomNumberGenerator.Create();

        item15.GetBytes(bytes);
        return Base64Url(bytes);
    }
    void Connect()
    {
        GUI.FocusControl(null);
        if (clientId == "")
        {
            status = "Paste your Client ID first";
            return;
        }
        if (clientId != PlayerPrefs.GetString("spotifyClientId", ""))
        {
            PlayerPrefs.DeleteKey("spotifyRefresh");
            PlayerPrefs.SetString("spotifyClientId", clientId);
            PlayerPrefs.Save();
            accessToken = "";
        }
        if (login != null) StopCoroutine(login);
        listener?.Close();
        login = StartCoroutine(Login());
    }
    IEnumerator Login()
    {
        var verifier = RandomText();
        var state = RandomText();
        string challenge;
        using (var item16 = SHA256.Create()) challenge = Base64Url(item16.ComputeHash(Encoding.ASCII.GetBytes(verifier)));

        try
        {
            listener = new HttpListener();
            listener.Prefixes.Add(Redirect + "/");
            listener.Start();
        }
        catch (Exception error1)
        {
            status = "Login failed: " + error1.Message;
            yield break;
        }
        Application.OpenURL("https://accounts.spotify.com/authorize?response_type=code&client_id=" + Uri.EscapeDataString(clientId) + "&scope=" + Uri.EscapeDataString("user-modify-playback-state") + "&redirect_uri=" + Uri.EscapeDataString(Redirect) + "&code_challenge_method=S256&code_challenge=" + challenge + "&state=" + state);
        status = "Finish logging in in your browser";
        var wait = listener.GetContextAsync();
        float number9 = Time.unscaledTime + 120f;
        while (!wait.IsCompleted && Time.unscaledTime < number9) yield return null;
        if (!wait.IsCompleted || wait.IsFaulted)
        {
            listener.Close();
            status = "Login timed out";
            yield break;
        }
        var context = wait.Result;
        var authCode = context.Request.QueryString["code"];
        bool valid = authCode != null && context.Request.QueryString["state"] == state;
        var page = Encoding.UTF8.GetBytes(valid ? "Done! You can close this tab." : "Login failed.");
        context.Response.OutputStream.Write(page, 0, page.Length);
        context.Response.Close();
        listener.Close();
        if (!valid)
        {
            status = "Login failed";
            yield break;
        }
        var form = new WWWForm();
        form.AddField("grant_type", "authorization_code");
        form.AddField("code", authCode);
        form.AddField("redirect_uri", Redirect);
        form.AddField("client_id", PlayerPrefs.GetString("spotifyClientId", ""));
        form.AddField("code_verifier", verifier);
        yield return Token(form);
    }
    IEnumerator Token(WWWForm form)
    {
        using var item12 = UnityWebRequest.Post("https://accounts.spotify.com/api/token", form);

        yield return item12.SendWebRequest();
        if (item12.result != UnityWebRequest.Result.Success)
        {
            accessToken = "";
            status = "Spotify login failed, reconnect";
            yield break;
        }
        var json = JObject.Parse(item12.downloadHandler.text);
        accessToken = (string)json["access_token"];
        tokenExpires = Time.unscaledTime + (int)json["expires_in"] - 60;
        var refresh = (string)json["refresh_token"];
        if (!string.IsNullOrEmpty(refresh)) PlayerPrefs.SetString("spotifyRefresh", refresh);
        PlayerPrefs.Save();
        status = "Spotify connected!";
    }
    IEnumerator EnsureToken()
    {
        if (accessToken != "" && Time.unscaledTime < tokenExpires) yield break;
        accessToken = "";
        var refresh = PlayerPrefs.GetString("spotifyRefresh", "");
        if (refresh == "")
        {
            status = "Connect Spotify first";
            yield break;
        }
        var form = new WWWForm();
        form.AddField("grant_type", "refresh_token");
        form.AddField("refresh_token", refresh);
        form.AddField("client_id", PlayerPrefs.GetString("spotifyClientId", ""));
        yield return Token(form);
    }
    IEnumerator Search()
    {
        if (query.Trim() == "") yield break;
        yield return EnsureToken();
        if (accessToken == "") yield break;
        using var item12 = UnityWebRequest.Get("https://api.spotify.com/v1/search?type=track&limit=10&q=" + Uri.EscapeDataString(query));

        item12.SetRequestHeader("Authorization", "Bearer " + accessToken);
        status = "Searching...";
        yield return item12.SendWebRequest();
        if (item12.result != UnityWebRequest.Result.Success)
        {
            status = "Search failed (" + item12.responseCode + ")";
            yield break;
        }
        results.Clear();
        foreach (var item4 in JObject.Parse(item12.downloadHandler.text)["tracks"]["items"]) results.Add(((string)item4["name"] + " - " + (string)item4["artists"][0]["name"], (string)item4["uri"]));
        status = results.Count == 0 ? "Nothing found" : "Pick a song";
    }
    IEnumerator Play(string uri)
    {
        yield return EnsureToken();
        if (accessToken == "") yield break;
        var body = new JObject();
        if (uri.StartsWith("spotify:track:")) body["uris"] = new JArray(uri);
        else body["context_uri"] = uri;
        using var item12 = new UnityWebRequest("https://api.spotify.com/v1/me/player/play", "PUT");

        item12.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString()));
        item12.downloadHandler = new DownloadHandlerBuffer();
        item12.SetRequestHeader("Authorization", "Bearer " + accessToken);
        item12.SetRequestHeader("Content-Type", "application/json");
        yield return item12.SendWebRequest();
        if (item12.result == UnityWebRequest.Result.Success) status = "Playing!";
        else
        {
            Application.OpenURL(uri);
            status = "Opened in Spotify, press play there";
        }
    }
}