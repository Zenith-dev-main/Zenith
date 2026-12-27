// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Newtonsoft.Json;
using UnityEngine;
using Zenith.Core.Managers;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Visuals;

internal static class ShaderCatalog
{
    internal static readonly List<ShaderPreset> Presets = new(ShaderPreset.BuiltIns());
    internal static readonly int BuiltInCount = Presets.Count;
    internal static readonly List<string> Errors = new();
    private static readonly List<Shader> loaded = new();
    internal static string Folder => Path.Combine(FileManager.RootFolder, "Shaders");
    internal static string[] Names => new[] { "Original Graphics" }.Concat(Presets.Select(p => p.Name)).ToArray();
    internal static void Reload()
    {
        foreach (var shader in loaded) if (shader != null) Object.Destroy(shader);
        loaded.Clear(); Presets.Clear(); Presets.AddRange(ShaderPreset.BuiltIns()); Errors.Clear();
        Directory.CreateDirectory(Folder);
        var names = new HashSet<string>(Presets.Select(p => p.Name), StringComparer.OrdinalIgnoreCase) { "Original Graphics" };
        int count = 0;
        foreach (string path in System.IO.Directory.EnumerateFiles(Folder, "*.zenithshader.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            if (++count > 64) { Errors.Add("Only the first 64 custom shader packs were loaded."); break; }
            try
            {
                if (new FileInfo(path).Length > 65536) throw new InvalidDataException("Manifest exceeds 64 KiB.");
                var preset = JsonConvert.DeserializeObject<ShaderPreset>(File.ReadAllText(path), new JsonSerializerSettings { MaxDepth = 8, TypeNameHandling = TypeNameHandling.None })
                    ?? throw new InvalidDataException("Empty shader pack.");
                preset.Validate();
                if (!names.Add(preset.Name)) throw new InvalidDataException("Duplicate shader name.");
                preset.Directory = Path.GetDirectoryName(path)!;
                Presets.Add(preset);
            }
            catch (Exception ex) { Errors.Add(Path.GetFileName(path) + ": " + ex.Message); }
        }
    }
    internal static void LoadShader(ShaderPreset preset)
    {
        if (preset.Bundle.Length == 0 || preset.CustomShader != null) return;
        if (preset.UnityVersion != Application.unityVersion) throw new InvalidDataException("Shader pack requires Unity " + preset.UnityVersion + "; this game uses " + Application.unityVersion + ".");
        string root = Path.GetFullPath(preset.Directory) + Path.DirectorySeparatorChar;
        string path = Path.GetFullPath(Path.Combine(root, preset.Bundle));
        if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) throw new InvalidDataException("Shader bundle is missing or outside the pack folder.");
        if (new FileInfo(path).Length > 64 * 1024 * 1024) throw new InvalidDataException("Shader bundle exceeds 64 MiB.");
        var bundle = AssetBundle.LoadFromFile(path);
        if (bundle == null) throw new InvalidDataException("Shader bundle could not be loaded.");
        Shader? shader = null;
        try
        {
            shader = bundle.LoadAsset<Shader>(preset.ShaderAsset);
            if (shader == null || !shader.isSupported) throw new InvalidDataException("Shader asset is missing or unsupported.");
            var material = new Material(shader);
            try
            {
                if (material.passCount != 1 || !material.HasProperty("_ZenithPackVersion") || material.GetFloat("_ZenithPackVersion") != 1)
                    throw new InvalidDataException("Custom shader must implement Zenith pack API 1 with one fullscreen pass.");
            }
            finally { Object.Destroy(material); }
            preset.CustomShader = shader; loaded.Add(shader);
        }
        catch { if (shader != null) Object.Destroy(shader); throw; }
        finally { bundle.Unload(false); }
    }
    internal static string Save(ShaderPreset source, string name)
    {
        var preset = source.Copy(); preset.Name = name.Trim(); preset.Author = "Local"; preset.Validate();
        string stem = new string(preset.Name.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-').ToArray()).Trim('-');
        if (stem.Length == 0) stem = "custom";
        Directory.CreateDirectory(Folder);
        if (preset.Bundle.Length > 0)
        {
            string original = Path.GetFullPath(Path.Combine(preset.Directory, preset.Bundle));
            preset.Bundle = "custom-" + Guid.NewGuid().ToString("N") + ".bundle";
            File.Copy(original, Path.Combine(Folder, preset.Bundle));
        }
        string file = Path.Combine(Folder, stem + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".zenithshader.json");
        File.WriteAllText(file, JsonConvert.SerializeObject(preset, Formatting.Indented));
        return file;
    }
}
