# Zenith 1.5 Beta

We skipped **1.4 Final**. This is a 1.5 beta, not a final release.

**Beta.2 hotfix:** BepInEx now receives a numeric plugin version so Zenith loads correctly. The menu and public build still show 1.5.0-beta.2.

- Fun: RGB Monke, RGB Monke Network, Rainbow Model and Galaxy Monke color effects.
- OP: Water Gun with a local splash effect, plus Untag Self for the tag room master.
- Room: Create Public and Create Private. Private creation copies the room code.
- Updated the full mod list; current local totals are listed below.

**All eight new entries are untested in-game.** They compile, but their VR controls, appearance and multiplayer behavior still need testing. Water Gun's splash is local only. The network color mode uses the game's normal color update. Untag Self requires the tag room master.

The existing tag tools remain in their original categories. Anti VC Ban was not added because it overrides the game's moderation state.

## Unreleased local changes

- Soundboard: five ChudAI Demo MP3s are available in the website SB Control preview with download links. Updated builds download missing demos into `Zenith/Sounds`, verify their hashes and preserve existing files. Demo tags replace the original metadata and embedded covers are removed. Automatic installation still needs in-game testing.
- Movement: added **Spider Walk** to follow walls and ceilings with body orientation and gravity. **Untested in-game.**
- Movement: added **WebSlingerV2** with Gun Hand aiming, a traveling web, surface attachment and rope swinging. Hold grip + trigger, or RMB + LMB on PC; release to detach. **Untested in-game.**
- Movement: updated **Air Swim** to use arm strokes without requiring a water-containing scene. **Untested in-game.**
- Rig: added **2D Monke**, flattening the local avatar's body mesh. **Untested in-game.**
- Visual: added **Hand Trails**, with fading trails on both hands using the menu accent color. **Untested in-game.**
- Jarvis: simplified wake recognition, capped local command phrases and improved the handoff from wake listening to command capture. Added bounded startup retries, request timeouts and speech cleanup.
- Settings: added **Jarvis Wake Listener**, off by default. F8 and Ask Jarvis still start listening.

One previously affected tester confirmed the Jarvis test build loads without the reported crash and works on desktop and in VR, including Wake Listener. Other setups still need testing.

The current local mod list has **793 registered menu entries**: **513 outside Settings** and **280 in Settings**. Air Swim replaces its existing implementation and is not counted twice. These changes have not been published as a new release.
