// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace Zenith.Core.Managers;

internal static class DemoSounds
{
    internal static IEnumerator Download(Action refresh)
    {
        using var stream = typeof(DemoSounds).Assembly.GetManifestResourceStream("Zenith.Sounds.DemoManifest");
        if (stream == null) yield break;
        using var reader = new StreamReader(stream);
        var tracks = JObject.Parse(reader.ReadToEnd())["tracks"] as JArray;
        if (tracks == null) yield break;
        foreach (var track in tracks)
        {
            string file = (string?)track["file"] ?? "";
            string url = (string?)track["url"] ?? "";
            long size = (long?)track["bytes"] ?? 0;
            string hash = (string?)track["sha256"] ?? "";
            if (file != Path.GetFileName(file) || !file.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) || !url.StartsWith("/audio/demos/", StringComparison.Ordinal) || size <= 0 || size > 8388608) continue;
            string path = Path.Combine(FileManager.SoundFolder, file);
            if (File.Exists(path)) continue;
            using var request = UnityWebRequest.Get("https://www.zenith-menu.org" + url);
            request.timeout = 30;
            var operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                if (request.downloadedBytes > (ulong)size) { request.Abort(); break; }
                yield return null;
            }
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[Zenith] Demo sound download unavailable: " + file);
                continue;
            }
            try
            {
                byte[] data = request.downloadHandler.data;
                if (data.LongLength != size) continue;
                using var sha = SHA256.Create();
                string actual = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
                if (!string.Equals(actual, hash, StringComparison.Ordinal)) continue;
                Directory.CreateDirectory(FileManager.SoundFolder);
                if (File.Exists(path)) continue;
                string pending = path + ".download";
                try
                {
                    File.WriteAllBytes(pending, data);
                    File.Move(pending, path);
                }
                finally { if (File.Exists(pending)) File.Delete(pending); }
                refresh();
            }
            catch (Exception ex) { Debug.LogWarning("[Zenith] Could not save demo sound: " + ex.Message); }
        }
    }
}
