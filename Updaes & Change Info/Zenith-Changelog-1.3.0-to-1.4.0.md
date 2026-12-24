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

## Fixed

- SB Control restores its original element positions when switching from a new design back to OG, Frame or ChudOS.
- Corrected new-design navigation icon sizes while preserving the existing Frame footer sizing.
- Corrected the full divider placement for new designs when no category heading is shown.

## Changed

- Website design previews now identify all eight designs as Zenith designs rather than website concepts.
- Website current source version is 1.4.0. Existing published downloads and historical catalog/release records retain their actual versions.
- Removed explanatory and commented-out C# code comments. Required license, copyright and attribution notices remain.
- The cleanup preserves executable C# tokens; it does not rewrite mod logic.
- The existing mod-list file is the earlier 768-entry draft snapshot. Design Studio adds one settings entry; refresh the full inventory before publication after the remaining update additions are finished.

## Design Studio

- Added Design Studio under Settings > Themes & Fonts, with a fixed native side panel, live draft preview, create/edit/duplicate/rename/delete, section/value/design resets and a persistent OG recovery action.
- Custom designs appear beside the eight built-in designs in Menu Design. Built-ins remain read-only and OG remains the factory default.
- Added panel/content dimensions, shape/spacing/page-size controls, navigation/header positioning, fonts, inherited theme colors or custom colors, Solid/Thin backing, thickness, linked physical dimensions, placement offsets and rear branding controls.
- Added validated JSON import/export through Zenith/Designs/Imports and Exports. Invalid files leave the current design intact; writes use generated IDs and atomic replacement.
- Added the matching website editor inside /interactive, with a browser-local library, undo/redo, drag/resize handles, back preview and the same JSON format.
- Designs inherit the existing shader selection; design imports cannot load shader code, external fonts or remote assets.
- Custom physical width/height remain linked to preserve aspect ratio. VR placement and controller use still need tester verification.
- Updated the original planning document and added a Design Studio usage guide. No Fun source was read or changed for this integration.

## Current validation

- Local Zenith Release build succeeds with 0 warnings and 0 errors and outputs to MO.
- Website type checking, tests and production build pass; the preview-label update is deployed.
- Layout measurements were checked against the website reference. Fog Wand packet checks cover malformed data, bounds, activity consistency, expiry and timestamp wrap.
- VR placement, in-game rendering and multiplayer visuals still need tester verification.
