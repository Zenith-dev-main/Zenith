# Zenith 1.5

**1.5.0 — Final release. We skipped 1.4 Final.**

New features marked **untested** still need in-game testing. This release may have bugs.

## Jarvis

- Simplified wake recognition and capped local command phrases to reduce speech startup load.
- Improved the handoff from wake listening to command capture, with bounded retries, request timeouts and speech cleanup.
- Added **Jarvis Wake Listener**, off by default. F8 and Ask Jarvis still start listening.
- One previously affected tester confirmed the fix works on desktop and in VR, including Wake Listener. That does not verify every headset or microphone setup.

## Movement, rig and visuals

- **Spider Walk:** body orientation and gravity follow walls and ceilings. **Untested.**
- **WebSlingerV2:** Gun Hand aiming, a traveling web, surface attachment and swinging. Hold grip + trigger, or RMB + LMB on PC; release to detach. **Untested.**
- **Air Swim:** arm-stroke swimming without needing a water-containing map. **Untested.**
- **2D Monke:** flattens the local avatar's body mesh. **Untested.**
- **Hand Trails:** fading trails follow both hands using the menu accent color. **Untested.**

## Developer utility controls

- Included the latest developer utility GUI and Spotify-player controls. These are enabled by default in the imported source, use the PC R control, and are **untested in-game**.
- Technical Anti-Ban is now in the Beta category. The name does not guarantee protection from bans.

## Soundboard

- Added five ChudAI Demo tracks hosted on the website. Missing demos download automatically into `Zenith/Sounds`; existing files are preserved and downloads are checked against pinned hashes.
- The tracks use ChudAI Demo metadata and have no embedded cover art. Automatic installation still needs in-game testing.
- The website's SB Control preview can play the tracks, with download links below the preview.

## Spammers, water and expansion additions

The additions below are included in the current source and are **untested in-game**. Water and projectile visuals may be local-only or limited to participating clients; they are not guaranteed to be visible to every player.

- **Spammers:** Balloon Fountain, Block Shared Effects, Bubble Storm, Firefly Emitter, Flower Emitter, Heart Fountain, Leaf Storm, Meteor Shower FX, Particle Vortex, Pixel Burst, Rainbow Emitter, Shared Aura, Shared Celebration, Shared Drawing, Shared Emotes, Shared Fireflies, Shared Props, Shared Rhythm, Shared Snowfall, Shared Trails, Shared Waypoints, Smoke Emitter, Snow Fountain, Snowball Trail, Snowfall Emitter, Star Emitter, Water Fountain, Water Jet, Water Splash Spam.

- **Fun:** Confetti Trail Painter, Face In Wall Gun, Firefly Catch, Floating Target Toss, Foam Burst, Glider Laser Eyes, Glider Rain, Glider Snake, Glider Tornado, Glider Wings, Hand Tap Sequencer, Lemon Stream, Mirror Pose Challenge, Mud Drop, Orbit Target Course, Silly Controls, Slime Spray, Splash Aura, Splash Hands, Splash Orbit Gun, Splash Rain, Splash Spiral Gun, Splash Trail, Splash Wave, Water Spit.

- **Overpowered:** Guardian Presets, Owned Lucy Escort, Owned Lucy Orbit, Owned Lucy Waypoint, Owned Prop Formation, Owned Prop Orbit, Owned Prop Recall, Prop Path Recorder, Prop Slingshot, Snowball Airburst, Snowball Hail, Snowball Orbit, Team Reset, Team Shuffle, Technical Anti-Ban, Throwable Arc Preview, Throwable Spread, Water Arc Gun, Water Ring.

- **Safety:** Anti Report Disconnect, Report Proximity Alert.

- **Settings:** Jarvis Wake Listener, Splash Hands Mode, Splash Network Mode, Water Gun Mode, Water Patterns Mode.

## Included from 1.5 Beta

- RGB Monke, RGB Monke Network, Rainbow Model and Galaxy Monke color effects.
- Water Gun and Untag Self. Water Gun can use local splashes; Untag Self requires the tag-room master.
- Create Public and Create Private room actions.
- Numeric `1.5.0` BepInEx version so the plugin loads correctly.

## Mod list

The list is now generated from this build: **864 entries**, including **588 outside Settings** and **276 in Settings**. It includes current expansion entries omitted by the older hand-maintained list.

## Install and controls

Replace the previous DLL with `Zenith.dll` in `Gorilla Tag/BepInEx/plugins`. Keep one installed copy and restart the game. Requires the Windows PCVR game and a compatible BepInEx setup.

Open with **Z** on PC. VR uses **Y** by default, or **B** when ChudOS is loaded; saved input bindings can override this.
