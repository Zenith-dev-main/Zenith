# Zenith Design Studio

Version 1.4.0. Initial implementation; game/VR testing is still required.

## In Zenith

1. Open Settings > Themes & Fonts > Design Studio.
2. The fixed editor panel appears to the right of the menu. Its controls work with the existing finger pointer and desktop clicking.
3. In Library, use < Design / Design > to select a built-in or saved design. New / Duplicate creates a new custom draft. Edit / Rename edits a custom selection or copies a built-in.
4. Section buttons select Layout, Buttons, Navigation, Header, Back, Appearance, Placement or Details. Details contains the design name and decoration controls.
5. Use field arrows to choose a value, +/- to adjust it, and Fine Steps for smaller changes. Click the value to type through the existing menu keyboard; Done or Enter applies it, and Escape cancels text entry. For colors, enter eight hexadecimal digits; the leading # is optional. Empty color values inherit the current theme.
6. Valid changes preview immediately. An invalid change reports its field and leaves the last working preview intact.
7. Save Design keeps the custom design and selects it. Cancel restores the previous design. Close Studio discards an unsaved draft. Reset to OG is always available in the fixed Library panel.

Built-ins cannot be overwritten or deleted. Selecting a saved custom design through Menu Design works without opening the editor. Existing theme preferences stay separate; inherit means use the current theme/font/button setting. The existing game shader selection remains inherited.

Physical dimensions are linked to preserve text and pointer alignment. Placement offsets and rotations are relative to the saved alignment by default. Turn off useSavedAlignment for the design's own base placement. Thin backing hides the rear branding; Solid shows its logo, text and version.

## Website

Open https://www.zenith-menu.org/interactive and choose Design Studio. Choose a starting preset or a saved browser design, then edit the section fields. Drag / resize handles enables geometry editing; keyboard arrows nudge by one logical unit and Shift by ten. Disable handles to interact with the menu preview normally. Preview back shows rear branding and Thin/Solid behavior.

Save stores the design in this browser. Duplicate makes a new ID. Delete requires a second click. Undo/Redo keeps a bounded editing history. Valid drafts are also retained locally after a short delay. Close editor returns to the normal preview. Export creates a JSON file; Import JSON reads and validates an existing file.

Website placement values describe game placement; the flat browser preview cannot verify VR hand alignment. The physical-size readout gives the linked real-world dimensions. Shader Selector and SB Control remain browser previews.

## Move a design between website and game

1. On the website, Export JSON.
2. Copy the JSON into Gorilla Tag/Zenith/Designs/Imports.
3. Open the in-game Studio Library, press Rescan, cycle the import filename if needed, then Import JSON.
4. Review the live draft and Save Design.

In-game Export JSON writes to Zenith/Designs/Exports. That file can be imported back into the website. The browser does not automatically write into the game folder.

## Limits and recovery

- Up to 32 saved custom designs, 16 decoration rectangles and 32 KiB per imported/exported file.
- Fixed 824-by-1120 logical canvas, linked physical aspect ratio and bounded size, spacing, text, colors and placement.
- Navigation controls cannot overlap one another or the button content area. All four layouts must retain readable button sizes.
- Imports accept data only. Scripts, unknown fields/versions, asset URLs, paths, external font names and arbitrary shaders are rejected.
- Corrupt saved designs are skipped on startup and their files are retained. A missing or invalid saved selection falls back to OG.
- Saved custom files use generated IDs directly under Zenith/Designs. Their displayed names are not filesystem paths.

Backups for this integration are under Source Backups/Zenith-before-design-studio-2026-12-24_01-44-08. Fun was excluded from the backup and was not inspected or edited.
