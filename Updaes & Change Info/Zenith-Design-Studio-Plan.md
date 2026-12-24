# Zenith Design Studio — development plan

Status: implemented as a working first version in 1.4.0. See Zenith-Design-Studio-Guide.md for usage. VR/controller and multiplayer-game rendering verification remains with testers. The original architecture plan below is retained for reference.

## Outcome and boundaries

Design Studio adds editable copies alongside OG, Frame, ChudOS, Classic, Compact, Dock, Rounded and Flat. OG remains the factory default and Reset to OG is always available. Existing saved selections remain selected. Built-in designs cannot be overwritten, renamed or deleted.

A design controls presentation and placement. It never defines mod names, delegates, activation inputs, network calls or button behavior. Saving or previewing a design cannot enable a mod. Existing themes, shaders, saved menu state, input and soundboard logic continue to work.

## What the current code supports

Reviewed native files: Core/MenuDesigns.cs, Core/MenuLayout.cs, Core/MenuView.cs and its Player/Jarvis/Position/Flow partials, Core/MenuBody.cs, Core/MenuSurface.cs, Core/MenuWidgets.cs, Core/Managers/MenuButtonCollider.cs, Core/Managers/ExpansionFonts.cs, Core/Managers/SettingsGroups.cs, Mods/Settings/MenuDesignSettings.cs, Mods/Settings/MenuThemes.cs and Mods/Settings/MenuSettings.cs.

- MenuDesignProfile already describes panel/content/navigation rectangles, radii, spacing, decoration rectangles, header rectangles and page sizes for Standard, Compact, Large and Grid.
- MenuLayout delegates slots to the current profile. The shared layout canvas is currently fixed at 824 by 1120.
- MenuView pools button objects and binds existing ButtonManager data/actions. Custom pages map their original content coordinates through MenuDesigns.MapContent.
- MenuSurface builds rounded surfaces; MenuBody builds the opaque shell and rear branding. MenuBody currently invalidates by selected index and a few other states, so editing the same selected design will need an explicit geometry revision.
- MenuDesignSettings saves a design name and Solid/Thin choice in menu-design.json. MenuThemes separately saves theme/button style/layout/outlines in appearance.json. MenuSettings and the placement export files already own palm/world alignment.
- MenuWidgets.Typeface and ExpansionFonts cache the existing font choices. Reuse them instead of creating fonts while dragging controls.

Reviewed website files: lib/menu-preview.ts, components/interactive-menu.tsx, components/design-gallery.tsx, app/interactive.css, lib/preview-controls.ts and the existing preview tests. The website uses the same 824-by-1120 coordinates, percentage positioning and design-specific content mapping. Gallery changes already preserve category, enabled-preview state and appearance settings. Shader Selector and SB Control are browser simulations, not game execution.

## Small architecture extension

Keep the existing built-in profile array. Add a bounded collection of custom profiles and a stable ID for each selection: builtin:OG, builtin:Frame, or custom:<generated UUID>. Migrate existing saved names to built-in IDs once; do not reset existing preferences.

Use one validated document type and one resolver to convert it into the existing MenuDesignProfile and appearance overrides. Rendering consumes the resolved result, never raw imported JSON. Cached resolved profiles are replaced only when a document changes. No alternate renderer or duplicate ButtonManager is needed.

Proposed native files:

| File | Responsibility |
| --- | --- |
| Core/DesignDocument.cs | Serializable data, limits, validation and conversion into a profile; no reflection-based type activation. |
| Core/DesignStore.cs | Bounded local list, duplicate/rename/delete, generated IDs, atomic import/export/save and migration of selection. |
| Core/MenuView.Design.cs | Native editor pages using the current Button, option, keyboard and value controls. |
| Mods/Settings/DesignStudio.cs | Entry under Settings > Themes & Fonts, editor actions and temporary draft selection. |

Extend existing MenuDesigns, MenuDesignSettings, MenuLayout, MenuBody and MenuWidgets only at the points that consume presentation values. Reuse the existing position page rather than duplicating palm editing.

Proposed website files:

| File | Responsibility |
| --- | --- |
| lib/design-document.ts | Matching strict Zod schema, defaults, validation, migration and preview-profile conversion. |
| components/design-studio.tsx | Editor controls inside the existing interactive section, including the local design library. |
| tests/design-document.test.mjs | Shared fixture acceptance/rejection and geometry regression checks. |
| shared/designs/schema-v1.json and fixtures/ | Language-neutral contract and valid/invalid fixtures consumed by both projects. |

The contract and fixture files must be versioned together in both repositories. Add a parity check for their hashes to the normal checks. A package registry, remote service or extra runtime dependency is unnecessary. Use the Newtonsoft.Json reference Zenith already has; use the website's existing Zod.

## Shared JSON format

Use UTF-8 JSON with a fixed schema version, not serialized Unity objects or arbitrary CSS. Numbers are finite logical canvas units, metres for physical dimensions, and degrees for rotation. Rectangles are [x,y,width,height] with a top-left origin. Color strings use #RRGGBBAA in sRGB. A design export includes its complete resolved geometry so future changes to its starting preset cannot silently change an imported design.

Illustrative document, not implemented configuration:

```json
{
  "schemaVersion": 1,
  "id": "custom:6e901ec8-6537-4e57-82bc-a083d19bcc08",
  "name": "My Zenith",
  "baseDesign": "OG",
  "canvas": { "width": 824, "height": 1120 },
  "physicalSize": { "widthMetres": 0.28, "heightMetres": 0.38 },
  "panel": { "rect": [86,116,652,874], "radius": 52 },
  "rows": {
    "rect": [122,350,580,590], "shape": "rounded",
    "radius": 23, "gap": 20, "pages": [5,7,3,8],
    "outlines": "inherit", "outlineWidth": 3
  },
  "navigation": {
    "discord": [86,0,94,86], "leave": [214,0,396,86],
    "search": [644,0,94,86], "previous": [0,366,72,374],
    "next": [752,366,72,374], "home": [202,1028,420,92],
    "homeLabel": true, "searchBar": false
  },
  "header": {
    "title": { "rect": [116,140,592,106], "size": 76, "visible": true },
    "status": { "rect": [116,236,592,57], "size": 30 },
    "categoryRect": [122,291,580,44], "showCategory": true,
    "showFps": "inherit", "showPage": true
  },
  "placement": {
    "useSavedAlignment": true,
    "offsetMetres": [0,0,0], "rotationDegrees": [0,0,0]
  },
  "backing": { "mode": "solid", "thicknessMetres": 0.008 },
  "appearance": {
    "theme": "inherit", "font": "inherit", "buttonStyle": "inherit",
    "colors": { "panel": null, "button": null, "accent": null,
      "pressed": null, "text": null, "muted": null },
    "shader": "inherit"
  },
  "back": {
    "logo": "ZenithBack", "logoRect": [212,370,400,400],
    "text": "Zenith", "textRect": [122,920,580,44],
    "showVersion": true, "versionRect": [122,972,580,44]
  },
  "decorations": []
}
```

Null colors and inherit values use the user's current settings. Explicit colors override presentation only while the design is selected. Switching away restores the underlying theme without rewriting appearance.json. The existing shader selection is inherited; Design Studio does not install or activate shader bundles from a JSON document.

Title text stays Zenith in the first version. Back text, back logo visibility/position and version placement are customizable. Only embedded logo/icon IDs and cached built-in font names are accepted initially. External images, font files and arbitrary material/shader source are outside version 1.

## Geometry and compatibility rules

Keep 824 by 1120 as the reference canvas for all current designs. Version 1 permits panel/content dimensions and physical width/height to change within that coordinate space. Physical size changes use the menu's existing placement root; pointer, touch and desktop hit conversion must consume the same transform, including non-uniform scale. Font and icon aspect ratios must be verified before exposing independent physical width/height. Until verified, link those two controls to preserve aspect ratio.

Do not casually replace the existing canvas constants. If a later phase allows a different logical canvas size, audit MenuWidgets.Place, desktop bounds, keyboard placement, menu backing, custom pages and pointer conversion together. That is a separate compatibility change, not required for the first editor.

Rows use the existing four layouts and computed slots. Every page count must be positive, Grid must have an even count, and the calculated button heights must meet a minimum readable/clickable size. Per-design button radius, spacing, outlines and color overrides feed existing surfaces. Navigation rectangles can move independently, with snapping and bounds checks. Home and an editor escape/back action remain accessible.

Standard custom pages continue to map from the original content area through MapContent. Test Jarvis, SB Control, Position, Flow, confirmation pages, grouped settings and an open keyboard on every edited layout. Geometry revisions invalidate the shell and cached controls even when the selected ID/index has not changed.

## Editing interface

In-game: Settings > Themes & Fonts > Design Studio opens Library, followed by Layout, Buttons, Navigation, Header, Back, Appearance and Placement editor pages. Use native menu controls throughout; no IMGUI or separate plugin/window. Library provides New from Current, Duplicate, Rename, Delete, Import, Export and Reset to OG. Built-ins offer Duplicate only.

Use the existing menu keyboard for names and text. Numeric controls offer small/large steps and a reset button. Each section has Reset Section; each field has Reset Value. Reset Entire Design returns the editable copy to its recorded starting preset, while Reset to OG switches to the immutable factory design. Delete requires confirmation and moves an active design to OG first.

The working draft appears immediately without saving. Save validates and commits it; Cancel restores the exact prior design and appearance. Keep a persistent editor escape control outside the editable content, plus a recovery entry using the existing open binding, so moving Home cannot trap the user. Do not invent a desktop-only key as the sole recovery path.

Website: add a Preview / Design Studio switch within /interactive. Reuse DesignGallery and the current interactive menu as the center preview. Show a compact inspector beside it on desktop and below it on mobile. Direct drag/resize handles, keyboard nudges and numeric fields change the same draft; normal preview mode retains existing menu clicks, page navigation and panels. Edit mode captures handles rather than triggering preview mod buttons.

Provide preset selection, local drafts, duplicate/rename/delete, reset, import, export, undo/redo with a bounded history, and desktop/VR-size guides. Display unsaved changes. Store drafts locally after a short debounce with a clear-storage option. No sign-in or cloud storage is needed initially.

## Import, export and safe recovery

- Maximum 32 KiB per file, depth 12, 32 saved designs, 16 decoration rectangles, 48-character names and 80-character back text. Use bounded history and lists before creating Unity objects.
- Reject malformed JSON, duplicate properties, unknown schema versions, unknown fields, unexpected types, non-finite or overflowing numbers, negative sizes, off-canvas controls, overlapping interactive controls and unreadable computed slots. Report the offending field. Missing optional fields receive documented defaults; invalid supplied values are not silently accepted.
- Enforce size/scale/offset/thickness/radius/font limits in both implementations. Initial physical bounds: width 0.12–0.60 m, height 0.16–0.80 m; thickness 0–0.03 m; placement offsets within 0.5 m per axis. Validate renderer/touch feasibility before finalizing these ranges.
- Newtonsoft type-name handling remains None. Reject $type and similar metadata, expressions, callbacks, script/CSS/HTML, URLs, absolute/relative asset paths and arbitrary font/shader names. Colors and text are data; disable rich text on imported labels.
- Imported IDs are regenerated if they collide. Filenames come from generated IDs, never design names or supplied paths. Resolve every destination inside Zenith/Designs and write through a temporary file plus atomic replacement.
- Validate into a temporary document and resolve it before replacing current state. Invalid files leave the active menu unchanged. A corrupt saved selection falls back to OG and preserves the bad file for inspection; it does not crash or repeatedly reload it every frame.
- Native Import reads a bounded file from Zenith/Designs/Imports through a menu list. Export writes to Zenith/Designs/Exports and reports the filename. Copying the website export there gives the same design without installing anything else.
- Browser Import uses a local file picker and the identical schema. Export downloads JSON. A browser cannot write directly into the game's folder; do not promise automatic installation. A later explicit desktop handoff could be added independently.

## Rendering and performance

Parse files only on import/load/save, never Update. Cache the resolved geometry, colors, fonts and embedded assets. Reuse MenuView's button pool, MenuSurface geometry and MenuBody mesh. Coalesce draft changes to at most one UI refresh per frame; debounce expensive backing rebuilds during dragging and always rebuild on the final change. Update text only when values change.

Use a revision counter instead of whole-document equality each frame. Separate geometry/style/placement invalidation so a color change does not rebuild the shell. Discard draft objects on cancel and dispose only owned resources. Do not let a custom design increase mesh subdivision counts, spawn arbitrary objects or create unbounded materials.

The website uses local React state and existing transforms; drag updates are scheduled through requestAnimationFrame. Keep large imports and history out of high-frequency pointer handlers. Suspend unnecessary preview work in hidden tabs and respect reduced motion. Do not run a server or watcher as part of ordinary use/testing.

## Delivery phases and acceptance gates

1. Contract and parity: finalize schema/defaults/limits, create shared fixtures and record all eight built-in baselines. Verify native/web acceptance and rejection agree.
2. Native loading only: register validated custom documents, stable selection IDs and atomic storage; add immutable built-ins and OG fallback. Confirm existing name-based preferences migrate without changing appearance.
3. Website editor: implement the in-page inspector, live preview, local library and import/export. Export each built-in as a fixture and compare geometry/row counts with source.
4. Native editor: add grouped native controls, reversible draft state, resets and placement reuse. Add independent physical dimensions only after pointer/text-aspect validation passes.
5. Integration and recovery: test all layouts/custom pages, both hands/palm modes, desktop clicks, open keyboard, back branding, Solid/Thin, themes, shaders and language/font fallback. Test cancel, rename, selected-design deletion, corrupt startup files, oversized/deep imports and escaped filenames.
6. Performance and beta: measure refresh/allocation/mesh rebuild costs with the editor closed, open and dragging. Compare OG screenshots and behavior before/after. Ship as an opt-in beta only after actual VR and desktop validation; compile success alone is insufficient.

Completion means the same exported document looks and clicks consistently on the website and in Zenith, the existing action delegates are untouched, corrupt imports cannot replace a working menu, and a fresh install still opens OG. The first implementation is now included. Independent physical aspect-ratio changes and arbitrary external artwork/fonts remain outside this version.
