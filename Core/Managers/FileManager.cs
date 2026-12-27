// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using BepInEx;
using UnityEngine;
using UnityEngine.Networking;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

public static partial class FileManager
{
    public static string RootFolder => Path.Combine(Paths.GameRootPath, $"{Constantss.GameRootPath}");
    public static string SoundFolder => Path.Combine(RootFolder, "Sounds");
    public static string SoundLinks => Path.Combine(RootFolder, "sounds.txt");
    public static string SettingsPath => Path.Combine(RootFolder, "settings.json");

    private static bool Initialized;
    private static bool Downloading;

    public sealed class SoundEntry
    {
        public string Name = "";
        public string Source = "";

        public SoundEntry(string name, string source)
        {
            Name = name;
            Source = source;
        }
    }

    public static void Initialize(MonoBehaviour R)
    {
        if (Initialized) return;

        try
        {
            Directory.CreateDirectory(SoundFolder);

            string readme = Path.Combine(SoundFolder, "README.txt");
            if (!File.Exists(readme))
                File.WriteAllText(readme, $"{Constantss.MenuName} sounds\n\nAdd MP3, WAV or OGG files here and select Reload Sounds.\nName files Artist - Title or use embedded MP3 tags.\nFor direct HTTPS links see sounds.txt in the parent folder. Only add audio you have permission to play.\n");

            if (!File.Exists(SoundLinks))
                File.WriteAllText(SoundLinks, "# Direct HTTPS audio URLs, one per line. Links are loaded on playback.\n# Artist - Title | https://example.com/audio.mp3\n");

            Initialized = true;

            Debug.Log($"[{Constantss.GUID}] Sound folder initialized.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[{Constantss.GUID}] FileManager: {ex}");
        }
    }

    public static List<SoundEntry> GetSounds()
    {
        List<SoundEntry> sounds = new();

        try
        {
            if (Directory.Exists(SoundFolder))
            {
                foreach (string file in Directory.EnumerateFiles(SoundFolder).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();

                    if (ext == ".mp3" || ext == ".wav" || ext == ".ogg")
                        sounds.Add(new SoundEntry(Path.GetFileNameWithoutExtension(file), file));
                }
            }

            if (File.Exists(SoundLinks))
            {
                foreach (string raw in File.ReadLines(SoundLinks))
                {
                    string line = raw.Trim();

                    if (line.Length == 0 || line.StartsWith("#")) continue;

                    int split = line.IndexOf('|');
                    string url = (split >= 0 ? line.Substring(split + 1) : line).Trim();

                    if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0)
                        continue;

                    string ext = Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();

                    if (ext != ".mp3" && ext != ".wav" && ext != ".ogg")
                        continue;

                    string name = split >= 0 ? line.Substring(0, split).Trim() : "";
                    if (name.Length == 0) name = Uri.UnescapeDataString(Path.GetFileNameWithoutExtension(uri.AbsolutePath));
                    sounds.Add(new SoundEntry(name.Length == 0 ? "Remote Sound" : name, uri.AbsoluteUri));
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[{Constantss.GUID}] Sounds: {ex}");
        }

        return sounds;
    }

    public static IEnumerator DownloadSounds(string SavePath)
    {
        if (File.Exists(SavePath) || Downloading)
            yield break;

        string file = Path.GetFileName(SavePath);
        var sound = GetSounds().FirstOrDefault(entry => entry.Source.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(Path.GetFileName(new Uri(entry.Source).AbsolutePath), file, StringComparison.OrdinalIgnoreCase));
        if (sound == null) yield break;
        Downloading = true;
        try
        {
            using UnityWebRequest req = UnityWebRequest.Get(sound.Source);
            req.timeout = 12;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[{Constantss.GUID}] Audio download failed: {req.error}");
                yield break;
            }
            try
            {
                byte[] data = req.downloadHandler.data;
                using var output = File.Open(SavePath, FileMode.CreateNew, FileAccess.Write);
                output.Write(data, 0, data.Length);
            }
            catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Could not save audio: {ex.Message}"); }
        }
        finally { Downloading = false; }
    }
}
