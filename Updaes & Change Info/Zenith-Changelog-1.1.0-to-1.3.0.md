# Changes from 1.1.0 to 1.3.0

Public version: **1.3.0**. Internal menu/plugin version: **0.0.3**, up from **0.0.2**. Public version **1.2.0** is skipped.

This changelog compares the supplied previous `Zenith.dll` with the current source and its new build. The public version numbers above are the release labels; the DLL uses the internal version.


# Detected / Buggy

- Added Unlock VIM.

## Jarvis

- Added Jarvis with local voice commands and optional ChudGPT conversations.
- Added Jarvis, Jarvis Controls, Ask Jarvis and Stop Jarvis Response to Main.
- Added native Chat, Input, Voice and Info pages inside the menu.
- Added typed requests through the PC keyboard or the menu keyboard. Enter sends a request.
- Added wake-word activation, F8 listening and configurable controller push-to-talk.
- Added provider and model selection, speech input modes, voice selection and voice volume.
- Added spoken replies, notifications, notification reading and permission to control the menu.
- Added listening duration, silence timeout and recognition settings, including a Headset Mic preset.
- Added microphone/speech settings shortcuts, restart, conversation clearing and diagnostic information.
- Added Headset Mic Setup under Jarvis → Input and Jarvis settings. It selects local commands, the low-confidence Headset Mic profile, a 20-second listening window and a 5-second silence timeout, then saves and restarts recognition once.
- The headset setup keeps using the Windows default input device and does not enable Jarvis or change the system microphone volume.
- Wake-word recognition now follows the selected confidence level, including low-confidence wake words in headset mode.
- Dictation keeps successive final text fragments and waits for the phrase to finish instead of stopping at the first fragment. A mixed-confidence phrase retains its weakest confidence level.
- Jarvis starts disabled. Local commands use Windows speech; ChudGPT conversations require its service. Voice input still needs microphone access and Windows speech setup.

## PullMod (APMV1.1)

- Added the APMV1.1 pull logic directly to Zenith's Movement toggle and Settings → PullMod controls.
- Preserves Classic, Stable, Dynamic, Smooth, Elastic, Directional and Curve calculations, original defaults, hand/input selection, activation timing and clamping settings.
- Preserves APMV1.1's current OG no-op behavior. OG mode does not apply movement.
- Uses Zenith's fixed-update scheduler, input library, native controls and Save Menu State. No standalone plugin, IMGUI, GUI helpers, speed-boost module or separate preset storage was imported.

## Head Pats

- Added Head Pats in Fun for both hands, with the embedded HeadPat.wav played as spatial audio at the patted head.
- Reuses the existing falling-sparks burst above the head.
- Participating Zenith clients share pats through Zenith-owned Photon properties, respecting the existing network budget. Normal clients do not receive these effects.
- Requires a moving hand entering the top of another head. Resting hands and self-pats do not trigger. Uses a 0.25-second cooldown, packet expiry/replay checks, observed-contact validation and bounded effect rates.
- Settings → Head Pats → Receive Head Pats can disable incoming effects; the choice saves locally.
- Cached player/hand references, shared audio clip and particle asset, reusable per-head audio sources, and cleanup on room changes/player departure.

## Menu designs and solid backing

- ChudOS design hides the category/divider strip and shows the search icon beside its search text.
- Frame corner brackets have more space around the panel, with room above the footer.
- Solid backing uses matching control rounding and curve detail, more separation behind the UI, and no duplicate shell surfaces for controls inside the ChudOS panel.
- Lucy mods and their bounce setting are update-locked. Entries remain visible and dimmed; clicking shows a notification. Saved state and direct menu commands cannot enable them.

- Added Menu Backing: Solid / Thin under Themes & Fonts. Thin removes the shell and rear branding; the choice saves across sessions.

- Added Menu Design under Settings → Themes & Fonts, separate from the existing color-theme system.
- OG keeps the original layout. Frame adds detached corner pieces, a wide Leave button, tall side arrows, eight standard rows and Discord/Home/Search icons along the bottom.
- Existing Standard, Compact, Large and Grid layouts remain usable. Frame centers the category on the divider and uses a full-width Back row inside settings groups. The header Settings shortcut is exclusive to OG.
- Added ChudOS as a separate design with a broad search bar, Disconnect control and bottom navigation.
- Refined Frame proportions, detached corners and footer icons. Restored the centered category divider.
- Fixed Menu Font so the selected font applies to actual menu labels and persists across sessions.
- Design selection saves separately in Zenith/menu-design.json. Existing color themes and appearance.json are unchanged.
- All three designs now have a closed, opaque 3D backing, including external controls and the keyboard while open. No game colliders are added.
- Added the supplied Z artwork to the rear, with v0.0.3 in the bottom-left when viewed from behind.
- Rear branding uses an independent canvas, follows the menu pose and scale, and updates before each camera render. Front and rear UI use opposite facing checks.
- Reuses mesh/material resources while the menu is open; design changes rebuild the shell only when geometry changes. Closing the menu cleans up its rear object and owned resources.
- Added a profile registry ready for the next five designs. Only OG, Frame and ChudOS are selectable now; no unfinished placeholders are added.

## Array list

- Added five styles: Flow, OG Array, Array 1, Array 2 and Glass. Flow is the default.
- Added left/right placement and separate FPS and performance toggles.
- Added automatic row fitting and fixed 5, 10, 15 or 20-row pages.
- Added styled page buttons and a page counter. The buttons can be hidden; mouse-wheel paging remains available. Hold Left Alt to use the desktop cursor.
- Added a dedicated Flow settings page with solid or gradient fills, gradient direction, start/end colors, color strength and opacity.
- Added static or pulsing animation, cycling RGB colors and RGB speed.
- Added a native RGB editor for custom start/end colors, with channel values from 0–255 and coarse/fine adjustment.
- Array preferences and custom RGB values save automatically.
- Cached array labels and reusable rendering resources reduce repeated sorting, text measurement and texture work.
- FPS and timing text refresh at controlled intervals instead of being reformatted on every GUI event.
- Added Array and Menu CPU timing side by side in a separate, high-contrast bubble below the list, including Array 2.
- FPS and performance readouts start off. Menu timing covers the main menu callbacks and the registered work they run; it does not measure GPU time or every separate component.

## Navigation and saved preferences

- Added Recently Used for the last 20 mods, saved between sessions.
- Successful user actions update the recent list; restoring saved settings does not fill it with startup actions.
- Added dedicated Array List, Flow and Jarvis settings groups.
- Extended preference saving for the new array, Jarvis and controller options.
- Newer saved HTC Wand preferences take priority over an older saved menu state.

## HTC Vive wands, Ghost and Invis

- Added HTC Wand Mode under Settings → Input. It saves automatically and starts off on new installations.
- Wand mode accepts either primary/secondary face input reported by a Vive wand when opening the menu on the selected hand.
- With wand mode on, Ghost Monke and Invis Monke use the same right-hand face button. Enabling either mod disables the other.
- With wand mode off, Ghost uses A and Invis uses B. Both menu toggles can remain enabled.
- Ghost and Invis keep independent activation states. Invis takes priority while hidden; turning it off returns to the frozen Ghost position if Ghost is active.
- Disabling one visibility mod keeps the other available. Disabling both restores the avatar.
- Tracking loss and conflicting pose tools clean up both visibility modes together.
- Face inputs must be released before a newly enabled binding or changed mode can activate, preventing held buttons from causing an immediate toggle.

## Controller and PC inputs

- Rig Tweaks and Rig Tweaks V2 now reset with B or R. Stick/arrow rotation remains available.
- Sound Bindings now defaults to right-stick click or F9. Other controller inputs and the optional PC-only setting remain selectable.
- Sound shortcuts do not activate over the menu, text input or GUI windows, and held buttons do not repeatedly toggle playback.
- C4 supports right grip or G for placement, and A or Space for detonation.
- Portal selection accepts A alongside the existing desktop Q input.
- Walksim uses the left stick or WASD, with A or Space to jump. Missing controller input no longer causes its reads to throw.
- Added controller-first combined labels such as RT / LMB and B / R.
- Shared controller reads safely handle a missing input poller.
- Shared PC alternatives respect menu/text/window input capture.
- Holdable controller input in VR is no longer blocked by the parked desktop cursor.
- Intentionally desktop controls such as WASD Fly remain available.

## Projectiles and emitters

- Projectile labels show controller and mouse alternatives together.
- Snowball and water-balloon shortcuts display the selected controller input alongside LMB.
- A desktop cursor parked over a GUI no longer blocks the projectile gun in VR.
- Projectile mouse input respects application focus and GUI capture, and throwable input is blocked while using menu text fields.
- Existing native projectile release behavior and availability requirements remain in place.

## Soundboard

- Switching to another track while paused keeps the new track paused.
- Pause is preserved for Next, Previous, direct track selection and repeated skips while a track is loading.
- A track loaded while paused does not briefly start audio or microphone playback.
- Resume starts a newly loaded paused track normally.
- Stop and failed loads clear pending playback state; switching tracks during normal playback still plays normally.

## Languages

- Added Polski to Menu Language and Polish to Keyboard Language.
- Added translations for all 988 keys covered by the existing language dictionaries, plus newer Jarvis, array and controller controls.
- Added the Polish characters Ą Ć Ę Ł Ń Ó Ś Ź Ż to the on-screen keyboard.
- Existing language ordering is preserved, along with saved language choices, English fallback and version placeholders.

## Grappling and Spider Monke

- Grappling Hooks now use the same hand transforms, 16-unit anchor, initial push and continued grip pull as ChudOS.
- Removed the extra controller/head-readiness and menu-open restrictions that differed from ChudOS. Invalid tracking still cleans up the hook lines.
- Added Spider Monke as a separate grip-based rope-swinging mod in Movement. Existing Spider Man remains available on the triggers.
- Aim at a map surface and hold either grip to attach a rope. Each hand has its own rope; release either grip to detach without overwriting your momentum.
- Rope anchors follow moving surfaces, ignore trigger volumes and reject player colliders.
- Grappling Hooks, Spider Man and Spider Monke disable one another to prevent their movement forces from fighting.
- Rope joints and visuals are cleaned up when disabled, when tracking is unavailable or when changing sessions. Spider Monke also releases while using the menu.

## Buggy / Detected category

- Detected stays visible even when no mods have been assigned to it.
- Opening it asks for confirmation with Yes and No buttons.
- The warning explains that buggy or detected mods may stop working or cause an account ban, without claiming a ban is guaranteed.
- Assigned entries are listed under Detected in the mod list.

## Other changes

- Renamed Mosa Speed Boost to Ultra Speed Boost. This is an existing mod renamed, not an additional movement mod.
- Plugin, assembly, file and informational versions now consistently report 0.0.3.
- Position exports, diagnostics and companion version information use the new internal version.
- Release builds map compiler source paths to a neutral project path.

## Menu totals

- Previous supplied DLL: **696 registered entries**, including **193 Settings entries**.
- Current build: **741 registered entries**, including **232 Settings entries**.
- Entries outside Settings: **503 → 509**.
- **45 net new registered entries** across mods, controls and settings. The speed-boost rename does not increase the count.
- The older pasted list said 688 entries; the DLL itself contains 696. These totals count registered controls and options, not 741 distinct gameplay mods.

Live VR placement, headset input and audio output still need in-game testing. This changelog does not claim an FPS improvement measured in a live session.
Unlock VIM was added, will not be doing that math, and changing a lot in this release.