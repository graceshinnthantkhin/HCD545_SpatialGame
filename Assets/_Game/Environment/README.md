# Environment (Member B)

The room, lighting, atmosphere and sound for *Lights Out*. Everything is in the **prefab** `Prefabs/Room_Blockout.prefab`, so Member B never edits `VRMainScene.unity` (Member A owns the scene).

## Build and view the room

- **Lights Out → Build Room Blockout Prefab** rebuilds the prefab from code (`Editor/RoomBuilder.cs`). It **overwrites** the prefab, so make lasting changes in the code, not by hand.
- **Lights Out → Open Environment Test Scene**: press Play, move the mouse to look, **L** = room lights, **F** = flashlight, scroll = flashlight brightness. No headset needed.
- **Lights Out → Open Room Prefab** opens the prefab on its own.

## Layout

- 3 m × 3 m room; the player stands at the origin facing +Z (the door).
- Table in front, nightstand (drawer unit) on the right with the cassette player, tall shelf on the left (fuse on top = ray grab), fuse box and keypad mounted on wooden pillars front-left and front-right, door in the front wall.
- Behind the player: boarded-up window with moonlight and the haunted rocking chair.
- Everything in the core loop is within about 0.85 m of the origin, so it can be played with hands and without travel.
- Models and textures are from Poly Haven (CC0), at 1K for Quest; see the project README for the list.

## Anchors for Member A

Empty objects under `Room/Anchors` mark where interactables go (their blue Z axis is the way the item faces):

| Anchor | For |
|---|---|
| `PlayerStart` | XR Origin position |
| `FlashlightSpawn` | Flashlight on the table |
| `FuseSpawn_Table`, `FuseSpawn_Drawer`, `FuseSpawn_Shelf` | The 3 fuses (shelf one = ray grab) |
| `DrawerAnchor` | Sliding drawer in the nightstand |
| `FuseBoxAnchor` | 3 fuse sockets |
| `BreakerAnchor` | Two-handed breaker lever |
| `KeypadAnchor` | Poke keypad |
| `DoorPivot` | Rotate around Y to open the door |

**Door code:** `PuzzleSettings.DoorCode` (**4071**). It is written in blood above the door; the keypad should check against this constant so the two never disagree.

## Scripts

| Script | What it does | Who uses it |
|---|---|---|
| `RoomLightingController` | On the `Room` root. `TurnOn()` flickers the ceiling light on; afterwards the bulb stutters every few seconds. `onLightsOn` also triggers the door knock. | A's breaker lever calls `TurnOn()` |
| `FlashlightBeam` | Marks a Spot Light as the flashlight beam. | A adds it to the flashlight's light |
| `FlashlightReveal` | Writing visible only inside the flashlight beam (door code, "IT'S BEHIND YOU", hint note). | Already set up |
| `HauntedRockingChair` | Chair rocks and creaks only while the player looks away (after 15 s). | Already set up |
| `SpatialAudioEmitter` | 3D positioned or 2D ambient sound; Loop, RandomInterval or Manual. | B on all sounds; A on each fuse (hum) |
| `DelayedSound` | Knock on the door 4 s after the power returns. | Already set up |
| `RoomAtmosphere` | Dark fog. | Already set up |
| `PuzzleSettings` | Shared door code. | A's keypad |

## Needed in VRMainScene (Member A)

- **Post-processing:** on the XR Origin's camera, tick **Rendering → Post Processing**. The `Room/HorrorPostFX` volume then adds the dark, desaturated look, vignette and film grain.
- **Fog in builds:** Unity strips fog shaders unless the scene uses fog. In VRMainScene, **Window → Rendering → Lighting → Environment**, tick **Fog** (Exponential, density 0.16, colour near black).
- **Flashlight:** Spot Light, Intensity about 12, Range 8, Spot Angle 48, Inner 18, warm white, **Shadows: Soft**, plus the `FlashlightBeam` component.

## Still to do (Member B)

1. **Sounds** (Pixabay; list each in the project README). Drag clips into:
   - `Audio/Ambient` (horror ambience loop), `Furniture/Radio/RadioAudio` (radio static loop), `Audio/Whisper_Behind` (whispers), `Audio/DoorCreak` (door creak; hook `Play()` to A's door-open event), `Audio/Footsteps_Above` (footsteps on wood), `Audio/DoorKnock` (knocking)
   - the `AudioSource` on `Furniture/RockingChair` (chair creak) and `RoomLightingController → Flicker Sound` (light buzz)
   - a hum clip for Member A's fuses
2. **Lighting:** after A places the prefab in VRMainScene, bake there (Window → Rendering → Lighting → Generate Lighting), then set `BoardedWindow/MoonLight` to **Baked**.
3. **Performance:** add `FrameHud.prefab` from the lab, write the 3-minute walkthrough, measure, then compare before/after for 2 optimizations, for example:
   - MoonLight Mixed (realtime shadows) vs Baked;
   - film grain / post-processing off vs on;
   - flashlight shadows Soft vs Hard.
