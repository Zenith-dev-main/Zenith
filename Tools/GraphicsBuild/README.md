# Graphics shader build

Use Unity Editor 6000.2.9f1 to match the game's shader serialization format.

Run the editor in batch mode with this directory as `-projectPath` and `BuildShaderBundle.Build` as `-executeMethod`. For example, from PowerShell, replace the editor path below with your installation.

```powershell
& 'D:\UnityEditor\6000.2.9f1\Editor\Unity.exe' -batchmode -nographics -quit -projectPath $PWD.Path -executeMethod BuildShaderBundle.Build -logFile shader-build.log
```

The build copies the shader from `Mods/Visuals/Shaders`, compiles the Windows bundle into `Assets/Graphics`, checks for compiler errors, and verifies that the resulting bundle can load its shader. The project explicitly includes the AssetBundle module and a material asset so the bundle contains asset container metadata. Then build `Zenith.csproj` to embed the bundle in Zenith.dll. Users do not need Unity Editor or a separate shader download to run the mod.

The native pass supports Unity 6 RenderGraph and the desktop URP compatibility path. RenderGraph extracts texture-array eyes into separate 2D color/depth textures, processes them separately, then writes matching output slices. Unsupported XR layouts skip custom effects. Desktop rendering and VR must be verified separately after shader changes.

See [SHADER-PACKS.md](SHADER-PACKS.md) for the Shader Selector, JSON presets, the custom fullscreen shader contract, and the compiled template pack builder.
