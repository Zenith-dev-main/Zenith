# Menu designs

Open **Settings → Themes & Fonts → Menu Design** and choose **OG** or **Frame**.

OG keeps the existing navigation and page sizes. Frame uses detached corner pieces, eight standard rows, tall side arrows, a wide Leave button and Discord/Home/Search icons along the bottom. Its Settings and Back shortcut sits inside the header.

The selection saves automatically in the game's **Zenith/menu-design.json**. It is independent of color palettes, button styles and **appearance.json**. Reset Appearance keeps the selected design. Choose OG to return to the original design.

Both designs have a closed, opaque backing mesh and backed external controls. The shell is approximately 1 cm thick at the default VR scale. The rear has the supplied Z and the internal version at its bottom-left, as viewed from behind. The rear canvas is independent of the front canvas and follows its position, rotation and scale.

## Adding the next four designs

Add a definition to **Core/MenuDesigns.cs → Profiles** for each design. Names for the Menu Design dropdown are populated from this registry at startup; no placeholder designs are shown. The registry supports the planned six designs and can grow beyond that.

Each profile specifies its panel/content bounds, corner radii, external control positions, optional decorative pieces and page sizes for Standard/Compact/Large/Grid. Keep Grid page sizes even. Docked profiles use icon-only Home navigation and an inline Settings/Back shortcut.

Use the existing menu coordinate space of **824 × 1120**. Keep interactive controls inside it. The shared menu, keyboard, pointer, soundboard, Jarvis and position controls retain their existing behavior. New profiles reuse the same shell, rear branding and cleanup.

**Mods/Settings/MenuThemes.cs is unchanged.** Add designs through the separate registry and settings class instead of modifying the existing color-theme system.

Check long translated labels, controller hints, option arrows, both hands, PC clicking, keyboard placement and front/back views in-game before publishing a new design.
