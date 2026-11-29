# Environment (Member B)

The room, lighting and sound for *Lights Out*. Everything here is built as a **prefab**, so Member B never needs to edit `VRMainScene.unity` (Member A owns the scene).

## Build the room

In Unity: **Lights Out → Build Room Blockout Prefab**. This creates `Prefabs/Room_Blockout.prefab` (and the materials in `Materials/` if they don't exist yet).

- The player stands at the origin facing +Z, in a 3 m × 3 m room.
- Table in front, drawer unit on the right, high shelf on the left, fuse box front-left, keypad front-right, door in the front wall.
- Everything in the core loop is within about 0.85 m of the origin, so it can be played with hands and without travel.
- The boxes are placeholders. Replace them with Kenney (CC0) models, keeping the same positions, and list each pack in the project README.

Rebuilding **overwrites** the prefab, so once you start decorating it by hand, stop using the menu item.

## Anchors for Member A

Empty objects under `Room/Anchors` mark where interactables go (their blue Z axis is the way the item faces):

| Anchor | For |
|---|---|
| `PlayerStart` | XR Origin position |
| `FlashlightSpawn` | Flashlight on the table |
| `FuseSpawn_Table`, `FuseSpawn_Drawer`, `FuseSpawn_Shelf` | The 3 fuses (shelf one = ray grab) |
| `DrawerAnchor` | Sliding drawer in the drawer unit |
| `FuseBoxAnchor` | 3 fuse sockets |
| `BreakerAnchor` | Two-handed breaker lever |
| `KeypadAnchor` | Poke keypad |
| `DoorPivot` | Rotate around Y to open the door |

## Scripts

| Script | What it does | Who uses it |
|---|---|---|
| `RoomLightingController` | On the `Room` root. `TurnOn()` flickers the ceiling light on and brightens the ambient light. | A's breaker lever calls `TurnOn()` |
| `FlashlightBeam` | Marks a Spot Light as the flashlight beam. | A adds it to the flashlight's light |
| `FlashlightReveal` | On `DoorCodeReveal`. Writing is visible only inside the flashlight beam (less when the torch is dim). | B adds the text |
| `SpatialAudioEmitter` | Sets up an AudioSource: 3D positioned or 2D ambient; Loop, RandomInterval or Manual. | B on all sounds; A on each fuse (hum) |

## Horror atmosphere (needed in VRMainScene, Member A)

- **Post-processing:** on the XR Origin's camera, tick **Rendering → Post Processing**. The `Room/HorrorPostFX` volume then adds the dark, desaturated look, vignette and film grain.
- **Fog in builds:** `RoomAtmosphere` turns fog on at runtime, but Unity strips fog shaders from builds unless the scene uses fog. In VRMainScene, open **Window → Rendering → Lighting → Environment** and tick **Fog** (Exponential, density 0.16, colour near black).
- **Flashlight:** Spot Light, Intensity about 12, Range 8, Spot Angle 48, Inner 18, warm white, **Shadows: Soft** (the only shadowed light in the game), plus the `FlashlightBeam` component.
- After the power comes on, the ceiling bulb flickers every few seconds (`RoomLightingController → Flicker While Lit`). Drag a buzz/flicker sound into its **Flicker Sound** slot.

## To do in the editor

1. **Door code:** select `DoorCodeReveal`, add *3D Object → Text - TextMeshPro* as a child (import TMP Essentials if asked), type the code agreed with Member A, font size about 1.5–2, colour pale red or white.
2. **Sounds** (Pixabay): drag clips into the `Clips` list of `Audio/Ambient`, `Audio/Whisper_Behind`, `Audio/DoorCreak` and `Furniture/Radio/RadioAudio`. Give Member A a hum clip for the fuses. Hook `DoorCreak → Play()` to the door-open event.
3. **Lighting:** after Member A drops the prefab into `VRMainScene`, bake lighting there (Window → Rendering → Lighting → Generate Lighting). Agree a time with A, since baking changes the scene.
4. **Performance:** add `FrameHud.prefab` from the lab, write the 3-minute walkthrough, measure, then compare before/after for 2 optimizations, for example:
   - ceiling light shadows off vs on;
   - post-processing / HDR off vs on in the URP asset;
   - static batching on vs off.
