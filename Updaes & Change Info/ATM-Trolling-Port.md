# ATM trolling additions to Zenith

Local build update; Zenith stays on its existing version. No public release was created.

## New trolling mods (33)

### Rig (29)

- Behind Back Hands
- Arms Forward
- Hands Up
- Prayer Hands
- Crossed Arms
- Helicopter Arms
- Swimmer Rig
- Backwards Ghost
- Cover Face
- Crawl Rig
- Creeping Ghost
- Frozen Hands
- Hands Behind Head
- Hands Low
- Hands Together
- Hanging Ghost
- Long Arm Pose
- Mirror Hands
- Neck Snap
- Orbiting Ghost
- Peekaboo Ghost
- Pointing Ghost
- Possessed Ghost
- Sleep Rig
- Slow Reach
- Spazz Head
- Trailing Ghost
- Wave Pose
- Fan

### Fun (2)

- Ghost Color Fade
- Ember Color

### Player (2)

- Name Changer
- Cycle Scary Names

## Settings

- Settings > Input > VR Menu Opening: ON by default. Turn OFF to block controller opening while preserving Z on PC. Saves automatically.
- Settings > Rig & Visuals: Trolling Pose Speed, Trolling Pose Intensity, Pose Arm Length.
- Settings > Player: Name Cycle Interval. Custom saved names are stored in Zenith/scary-names.json.

## Placement and visibility

- Rig Gun in Zenith and Rig Placement Gun in ATM show a private mesh-only preview while aiming. Select with Trigger / LMB to place the real local avatar. Releasing restores tracking.
- The preview contains no VRRig, PhotonView, collider, or gameplay behaviour.
- New poses change the actual local rig through the existing Zenith runtime. Native replication uses root position, head rotation and hand targets; two-client testing is still needed.
- Independent head-translation effects were excluded from the Zenith port because the game does not replicate a separate head position. ATM marks those effects local-only.
- Existing clone/ring effects remain in ATM under Client Effects, labelled for compatible clients; they do not create real networked players.
- Ghost Color Fade and Ember Color use normal game color updates and restore the original color when disabled.

## Validation

- Zenith and both ATM variants build with 0 warnings and 0 errors.
- Existing Zenith registrations are retained with no newly duplicated button names.
- Input gating, defaults, saved-preference format and saved-name validation were checked locally.
- No VR or two-client runtime verification was performed.
