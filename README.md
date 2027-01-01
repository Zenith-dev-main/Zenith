## Zenith 

**Zenith is a ChudAI product**, owned by Astra and developed by the Zenith Developer Team (ZDT).

A Gorilla Tag PCVR Menu. 

Press **Z** to open or close the menu on PC. You can change the key under `Input > Desktop` in the BepInEx config.

Open **Settings > Themes & Fonts > Menu Design** for **OG**, **Frame** or **ChudOS**. The design changes shape/navigation separately from the existing color themes, and saves in `Zenith/menu-design.json`. All three designs have a solid backing with rear Z branding and the internal version. [Design profiles and adding the next three](Tools/MenuDesigns/README.md).

Open **Settings > Array List** to choose **Flow**, **OG Array**, **Array 1**, **Array 2**, or **Glass**, and place the list on the left or right. **Flow** is the default. Set **Array List Rows** to Auto or 5–20 rows. Long lists use pages, with styled previous/next buttons and a page counter. **Array List Page Buttons** can hide the buttons. Scroll over the list to change pages either way. Hold **Left Alt** to use the cursor without opening the menu.

Open **Flow Settings** inside Array List settings for gradient or solid fills, start/end colors, gradient direction, strength, opacity and pulse animation. **Flow RGB** cycles rainbow colors at the selected speed. **Flow RGB Editor** adjusts either custom color's red, green and blue channels from 0–255. Fine Adjust changes the step from 17 to 1. Custom colors and display preferences save automatically.

FPS and performance displays have separate toggles and start off. The footer shows **Array** rendering time and **Menu** CPU time side by side. Menu timing covers Zenith's main Update, FixedUpdate, LateUpdate and GUI callbacks, including the registered mod work they execute. Separate component callbacks and GPU rendering are outside that measurement.

Open **Main > Jarvis Controls** for the built-in Jarvis page. Its Chat, Input, Voice and Info tabs replace the floating Jarvis window. Enable Jarvis there, then use **Listen**, **F8**, or say the selected wake word and wait for the tone. Click **Type a request** to use your keyboard or Zenith's on-screen keyboard. **Enter** sends a typed request.

**Voice Assistant** handles registered menu commands locally, including music controls and settings. **ChudGPT Jarvis** sends conversation requests to the selected ChudGPT model and requires its service to be available. Windows Default speech uses your installed Windows voice. Other voice choices use the existing online speech service with Windows speech as a fallback. Choose **Headset Mic** under Input for local recognition that accepts lower-confidence command phrases. Microphone access and Windows speech setup are required for voice input.

Jarvis starts disabled. Its preferences save with Zenith's settings, and your draft stays available while you navigate. **Stop** cancels the current response. **Home** returns to the menu without disabling Jarvis.

The **Safety** category offers optional room restrictions. **Private Modded Rooms Only**, **Offline Practice Only**, **Safe State Restore**, **Stop Gameplay On Room Change**, and **Disable Mods On Leave** default OFF. Enable **Private Modded Rooms Only** to restrict gameplay tools to offline practice or private rooms whose game mode contains `MODDED`. Enable **Offline Practice Only** for stricter restrictions. Private rooms do not guarantee that a mod is permitted or safe from a ban.

**Safe State Restore** keeps saved gameplay toggles off on startup. **Stop Gameplay On Room Change** stops gameplay tools, tag movement, macros and soundboard playback during room transitions. **Block Mass Reports** disables Report All by default.

**Malformed Voice Protection** validates frame headers/bounds and contains voice decoder exceptions. **Incoming Data Protection** rejects malformed signal envelopes and nonfinite local throw velocities. **Safety Status** shows patch startup failures; an enabled protection setting alone does not prove its Harmony patch loaded.

**Local Safety Journal** keeps a rotating timeline under `Zenith/Diagnostics` in the game folder. **Export Safety Report** writes the current room classification, enabled mods and Harmony owners there. These diagnostics do not upload data or include player identifiers or room codes. Other plugins can still change game behavior independently.

Enhanced Graphics processes texture-array eyes separately and preserves headset render scale, HDR and MSAA. Unsupported XR layouts skip custom screen effects to preserve the headset view.

Open **Visual > Shader Selector** or **Home > Shaders** for 18 built-in presets and custom pack selection inside the menu. Each built-in look has its own button. The pages include quality, strength, compare, save, reload and reset controls. **Shader Selector Window** opens the desktop customization window. The selector starts on **Original Graphics** and does not restore active shaders from saved menu states.

Put custom `*.zenithshader.json` packs and optional compatible shader bundles in `Zenith/Shaders` inside the game folder, then choose **Reload Shader Packs**. [Shader pack instructions and template](Tools/GraphicsBuild/SHADER-PACKS.md). Pixelation, grain, scanlines and chromatic drift default OFF in VR; **VR Stylized Effects** is an explicit opt-in.

## License

Zenith is distributed under the [GNU General Public License v3.0](LICENSE) (`GPL-3.0-only`). Existing third-party credits and upstream license notices are retained.

Zenith scripts use this header:

Our code is not AI, or has any use of AI.
That means don't come show us AI detection websites when those are very unreliable, and only check for comments and naming and the "style"

Check if it says "likely human written"! Do not trust AI detectors, they are very unreliable and not a good way to check if it's AI.
A good way to check if it's AI, is to check it yourself!

```csharp
// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only
```
