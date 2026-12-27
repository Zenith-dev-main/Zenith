// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildShaderBundle
{
    public static void BuildTemplate()
    {
        if (Application.unityVersion != "6000.2.9f1") throw new InvalidOperationException("Use Unity 6000.2.9f1.");
        const string shaderPath = "Assets/ZenithPackTemplate.shader", materialPath = "Assets/ZenithPackTemplate.mat";
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
        if (shader == null) throw new InvalidOperationException("Template shader missing.");
        AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CreateAsset(new Material(shader), materialPath);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("TemplatePack");
        var build = new AssetBundleBuild { assetBundleName = "zenith-template.bundle", assetNames = new[] { shaderPath, materialPath } };
        var result = BuildPipeline.BuildAssetBundles("TemplatePack", new[] { build }, BuildAssetBundleOptions.ForceRebuildAssetBundle | BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
        if (result == null) throw new InvalidOperationException("Template bundle build failed.");
        foreach (var message in ShaderUtil.GetShaderMessages(shader))
            if (message.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) throw new InvalidOperationException(message.message);
        File.WriteAllText("TemplatePack/aurora-circuit.zenithshader.json", "{\n  \"FormatVersion\": 1,\n  \"Name\": \"Aurora Circuit\",\n  \"Author\": \"Zenith\",\n  \"Description\": \"Custom compiled shader example with a blue-green aurora grade.\",\n  \"Bundle\": \"zenith-template.bundle\",\n  \"ShaderAsset\": \"Assets/ZenithPackTemplate.shader\",\n  \"UnityVersion\": \"6000.2.9f1\"\n}\n");
        Debug.Log("ZENITH_CUSTOM_TEMPLATE_COMPLETE");
    }

    public static void Build()
    {
        if (Application.unityVersion != "6000.2.9f1") throw new InvalidOperationException("Use Unity 6000.2.9f1 to match the game's shader format.");
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
        string source = Path.Combine(root, "Mods/Visuals/Shaders/ZenithAtmosphere.shader");
        File.Copy(source, Path.Combine(Application.dataPath, "ZenithAtmosphere.shader"), true);
        AssetDatabase.ImportAsset("Assets/ZenithAtmosphere.shader", ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/ZenithAtmosphere.shader");
        if (shader == null) throw new InvalidOperationException("Shader import failed.");
        const string materialPath = "Assets/ZenithAtmosphere.mat";
        AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CreateAsset(new Material(shader), materialPath);
        AssetDatabase.SaveAssets();
        string destination = Path.Combine(root, "Assets/Graphics");
        Directory.CreateDirectory(destination);
        var bundle = new AssetBundleBuild
        {
            assetBundleName = "zenith-atmosphere",
            assetNames = new[] { "Assets/ZenithAtmosphere.shader", materialPath }
        };
        var manifest = BuildPipeline.BuildAssetBundles(destination, new[] { bundle },
            BuildAssetBundleOptions.ForceRebuildAssetBundle | BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
        if (manifest == null) throw new InvalidOperationException("Shader bundle build failed.");
        foreach (var message in ShaderUtil.GetShaderMessages(shader))
            if (message.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                throw new InvalidOperationException(message.message);
        var validation = AssetBundle.LoadFromFile(Path.Combine(destination, "zenith-atmosphere"));
        if (validation == null) throw new InvalidOperationException("The generated shader bundle is not loadable.");
        try
        {
            if (validation.LoadAsset<Shader>("Assets/ZenithAtmosphere.shader") == null)
                throw new InvalidOperationException("The generated bundle does not contain an addressable atmosphere shader.");
        }
        finally { validation.Unload(true); }
        Debug.Log("ZENITH_SHADER_BUNDLE_COMPLETE");
    }
}
