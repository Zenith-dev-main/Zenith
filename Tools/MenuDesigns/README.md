# Menu designs

Open **Settings → Themes & Fonts → Menu Design** and choose **OG**, **Frame** or **ChudOS**.

OG keeps the existing navigation and page sizes. Frame uses detached corner pieces, eight standard rows, tall side arrows, a wide Leave button and Discord/Home/Search icons along the bottom. Its category name is centered on the divider. Settings groups have a full-width Back row; the header Settings shortcut remains exclusive to OG.

ChudOS adds a squared panel, Disconnect control, broad search bar with its icon beside the text, and bottom previous/Home/next navigation. It hides the category/divider strip. It keeps Zenith branding and the selected color palette.

Menu Font now applies to menu text and is saved with local settings.

Set **Menu Backing** to **Thin** to remove the solid shell and rear Z/version. Switch back to **Solid** to restore them. This choice is saved alongside the design and works with all three designs.

The selection saves automatically in the game's **Zenith/menu-design.json**. It is independent of color palettes, button styles and **appearance.json**. Reset Appearance keeps the selected design. Choose OG to return to the original design.

All three designs have a closed, opaque backing mesh and backed external controls. The shell is approximately 1 cm thick at the default VR scale, with a separate gap behind the visible UI. Controls inside the panel reuse its shell instead of adding coplanar surfaces. External controls share the visible button corner calculation. The rear has the supplied Z and the internal version at its bottom-left, as viewed from behind. The rear canvas is independent of the front canvas and follows its position, rotation and scale.

## Adding the next five designs

Add a definition to **Core/MenuDesigns.cs → Profiles** for each design. Names for the Menu Design dropdown are populated from this registry at startup; no placeholder designs are shown. The registry supports the planned six designs and can grow beyond that.

Each profile specifies its panel/content bounds, corner radii, external control positions, optional decorative pieces and page sizes for Standard/Compact/Large/Grid. Keep Grid page sizes even. Docked profiles reserve a full-width row for Back inside settings groups. SearchBar profiles use a wide search control and labeled bottom Home navigation.

Use the existing menu coordinate space of **824 × 1120**. Keep interactive controls inside it. The shared menu, keyboard, pointer, soundboard, Jarvis and position controls retain their existing behavior. New profiles reuse the same shell, rear branding and cleanup.

**Mods/Settings/MenuThemes.cs is unchanged.** Add designs through the separate registry and settings class instead of modifying the existing color-theme system.

Check long translated labels, controller hints, option arrows, both hands, PC clicking, keyboard placement and front/back views in-game before publishing a new design.
