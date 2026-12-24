# Changes from 1.3.0 to 1.4.0

Upcoming update draft. More changes will be added before release.

Public and menu/plugin versions are now **1.4.0**. The previous public version was **1.3.0**, with internal version **0.0.3**. This file does not announce or publish a release.

## Added

### Menu designs

- Added Classic, Compact, Dock, Rounded and Flat to Settings > Themes & Fonts > Menu Design.
- Classic has full-width page controls above the list; Compact places them side by side with tighter rows.
- Dock places its utility buttons inside the top of the panel and its paging controls along the bottom.
- Rounded uses softer corners and paired page controls below the list.
- Flat uses a continuous panel and a single navigation row.
- Existing OG, Frame and ChudOS remain available. OG remains the default for a fresh install; existing saved selections stay intact.
- The new designs reuse existing categories, page layouts, button actions, color themes and custom control pages.

### Fog Wand

- Added Fog Wand under Fun, with a model built in code and mist emitted from its nozzle.
- A or Space releases a mist burst while the menu is closed.
- Settings > Fun includes hand, mist duration, cooldown, density and optional sharing.
- Defaults: right hand, 2.4-second burst, 12-second cooldown, normal density and sharing OFF.
- Optional sharing shows the gadget and mist to participating Zenith clients within the existing room restrictions. Received state is bounded and rate-limited.
- Models and particle systems are reused while equipped and cleaned up on disable, room changes and player departure.
- Added licensed Lucide fog artwork as a reference asset, with its license. The model itself is built from code.

### Loud Mic

- Added Loud Mic under Utility with a toggle and selectable 100%–200% outgoing microphone gain.
- Float and 16-bit voice samples are limited below full scale to reduce digital clipping.
- Disabling restores the previous processor state; the recorder is restarted only when already recording so the voice processor can attach or detach.
- Added a separate local microphone preview with the same capped gain and limiter. Preview audio is not sent through voice chat.
- The preview uses the first Unity microphone device and may contend with the active recorder; device behavior remains platform-dependent.

### Vape

- Added a code-built Vape under Fun. Press A or Space to puff; settings control the hand, effect duration, cooldown, smoke intensity and effect strength.
- Defaults are right hand, 10-second effects, 12-second cooldown, normal intensity/strength, experimental effects enabled and sharing off.
- Optional experimental mode selects from nine short local effects, including movement, visual, particle and audio variations. It can be disabled independently.
- Optional Vape Sharing publishes bounded, versioned equipped/puff state through room player properties. Participating clients render the shared model and short puff visuals; state is freshness-checked, rate-limited and cleaned up on room/peer changes.

## Fixed

- SB Control restores its original element positions when switching from a new design back to OG, Frame or ChudOS.
- Corrected new-design navigation icon sizes while preserving the existing Frame footer sizing.
- Corrected the full divider placement for new designs when no category heading is shown.

## Changed

- Website design previews now identify all eight designs as Zenith designs rather than website concepts.
- Website current source version is 1.4.0. Existing published downloads and historical catalog/release records retain their actual versions.
- Removed explanatory and commented-out C# code comments. Required license, copyright and attribution notices remain.
- The cleanup preserves executable C# tokens; it does not rewrite mod logic.
- Refreshed the full mod list against current source registrations: 782 entries total, with 516 outside Settings and 266 in Settings.

## Design Studio

- Added Design Studio under Settings > Themes & Fonts, with a fixed native side panel, live draft preview, create/edit/duplicate/rename/delete, section/value/design resets and a persistent OG recovery action.
- Custom designs appear beside the eight built-in designs in Menu Design. Built-ins remain read-only and OG remains the factory default.
- Added panel/content dimensions, shape/spacing/page-size controls, navigation/header positioning, fonts, inherited theme colors or custom colors, Solid/Thin backing, thickness, linked physical dimensions, placement offsets and rear branding controls.
- Added validated JSON import/export through Zenith/Designs/Imports and Exports. Invalid files leave the current design intact; writes use generated IDs and atomic replacement.
- Added the matching website editor inside /interactive, with a browser-local library, undo/redo, drag/resize handles, back preview and the same JSON format.
- Designs inherit the existing shader selection; design imports cannot load shader code, external fonts or remote assets.
- Custom physical width/height remain linked to preserve aspect ratio. VR placement and controller use still need tester verification.
- Updated the original planning document and added a Design Studio usage guide. No Fun source was read or changed for this integration.

## Optional live statistics

- Added Settings > Network & Privacy > Usage Statistics with a two-page notice and persistent opt-out. New builds start ON only when no saved choice exists; existing opt-outs and unreadable choices remain OFF. Menu-state imports cannot change the preference.
- Reports contain only a temporary session bearer, version/channel, consent revision and sequence; no player, account, room, hardware, microphone or Jarvis data.
- Added one-minute heartbeats, offline backoff, six-hour session expiry and stop/remove controls. The bearer stays in memory; the server stores its hash.
- Added a website dashboard for active consenting sessions, daily starts, sampled peaks, version breakdowns and bounded history. GitHub downloads remain independent; sessions are not unique users.
- Added private database migrations, role-limited API access, shared request budgets, small-sample suppression and scheduled retention setup.
- Connected the dedicated free Supabase stats project to the production website with private tables, limited roles, strict TLS and scheduled jobs. Server collection is live; new builds show a startup notification and first-menu notice, with a ten-second delay before the first report. Older opt-in builds remain supported. Download totals remain independent. No local server or tunnel is needed.

## Current validation

- Local Zenith Release build succeeds with 0 warnings and 0 errors. The review build was written to an isolated temporary output folder rather than the installed game/MO folder.
- Website type checking, tests and production build pass; the preview-label update is deployed.
- Layout measurements were checked against the website reference. Fog Wand packet checks cover malformed data, bounds, activity consistency, expiry and timestamp wrap.
- VR placement, in-game rendering and multiplayer visuals still need tester verification.

## Punch, input and spelling corrections

- Matched Punch to ChudOS's source exactly apart from the Zenith namespace, including cleanup registration, contact radius, hand tracking, velocity threshold and Punch Power behavior.
- Set Extended Reach as the initial Tag Method for fresh settings; an existing saved Tag Method choice is still restored.
- Added Favorite Input under Settings > Input. Trigger is the default; Grip, A, B, X, Y, Joystick Click, Left Joystick Click and Right Joystick Click are available. The choice saves automatically. Desktop Shift-click remains available.
- Favorite guidance now uses the selected input. Renamed Forzone to Frozone and corrected the Overpowered category, preserving old names as aliases for saved favorites, macros, recent entries and menu state. Updated the translation keys and current mod-list spelling.
- Usage reporting now defaults ON when no saved choice exists, with a visible startup notice and first-menu details. Stop / Remove and Keep Off persist an opt-out. Existing opt-outs stay OFF, and invalid saved preferences fail closed.
- Added usage-v2 reporting notices without interrupting older usage-v1 opt-in clients. Local preferences distinguish a default from an explicit choice; the notice identifier is not presented as a legal consent event.
- Updated the statistics page, privacy notice and API contract to match the default-on behavior. GitHub download totals remain separate and unchanged.
