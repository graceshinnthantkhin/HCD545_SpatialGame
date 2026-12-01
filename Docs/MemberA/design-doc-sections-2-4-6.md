# Design document — Member A's sections (draft)

Edit freely as you test on the Quest 3 headset.

## 2. Interactions

All interactions in **Lights Out** live in `Assets/_Game/Interactions/` and are designed to work seamlessly with **both Meta Quest 3 Touch Plus controllers and bare hand tracking**, with automatic runtime switching via XRI's `XRInputModalityManager` (`XR Origin Hands (XR Rig)`). No fast throws or complex button chords are required so hands and controllers feel equally reliable.

### Core Interaction Loop
1. **Flashlight (Direct Grab + Shake-to-Recharge)** — `ShakeFlashlight.cs`
   - Located on the front table (`FlashlightSpawn`). Grabbing it notifies `GameUIBridge.NotifyFlashlightGrabbed()`, unlocking Step 1 of Member C's onboarding Start Panel.
   - Carries a Spot Light (`Intensity 12`, `Range 8`, `Spot Angle 48°`, warm white, soft shadows) with Member B's `FlashlightBeam` component so hidden clues and the randomized 4-digit wall door code (`PuzzleSettings.DoorCode`) reveal inside the beam.
   - Respawns safely onto the table if dropped out of room bounds.
2. **3 Fuses (Direct Grab, Ray Grab, Drawer Hide & Respawn)** — `FuseItem.cs`, `SlidingDrawer.cs`
   - **Table fuse** (`Fuse_Table`): direct grab in front of the player.
   - **Drawer fuse** (`Fuse_Drawer`): hidden inside `SlidingDrawer` at `DrawerAnchor`. Pulling the drawer handle along local `+Z` (0 to 0.34 m) slides the tray out toward the player with tactile haptic ticks every 5.5 cm. The hidden fuse stays locked/non-grabbable until the drawer opens past 12 cm so it cannot be ray-grabbed through closed wood.
   - **Shelf fuse** (`Fuse_Shelf`): placed at 1.27 m on the left shelf (`FuseSpawn_Shelf`), designed for **ray / near-far grab** so standing and seated players can spot and retrieve it comfortably.
   - Every fuse emits a 3D positioned electric hum (`SpatialAudioEmitter` with a procedural 60 Hz fallback) and automatically respawns to its origin if dropped out of bounds or left out of reach on the floor for 6 seconds.
3. **Fuse Box (3 Snap Sockets)** — `FuseBoxController.cs`, `FuseSocketInteractor.cs`
   - Mounted at `FuseBoxAnchor`. Uses a custom `FuseSocketInteractor` subclass of `XRSocketInteractor` that filters strictly for `FuseItem`, preventing the flashlight from snapping into a fuse bay.
   - Tracks `0/3` → `3/3` fuses inserted, switches per-slot LEDs from red to green, updates the status readout (`FUSES 3/3 — PULL BREAKER`), plays a snap clunk, calls `GameUIBridge.SetFusesInserted(count)`, and unlocks the breaker lever at 3/3.
4. **Breaker Lever (Two-Handed Pull)** — `BreakerLever.cs`
   - Mounted at `BreakerAnchor` below the fuse box. Features a heavy industrial T-bar with two separate red-insulated grips (`LeftHandle`, `RightHandle`, 19 cm apart).
   - On Quest 3, **both hands/controllers must grip the two handles simultaneously** and pull downward (0.26 m travel, `-42°` to `+42°`).
   - If fewer than 3 fuses are inserted, the lever physically resists past 16% travel, pulses a warning buzz + haptics, and displays `NEED 3 FUSES`.
   - Once pulled past 85% with 3/3 fuses inserted, it latches DOWN, locks the fuses in place, triggers strong dual-hand haptics + breaker clunk, calls Member B's `RoomLightingController.TurnOn()`, powers on the door keypad, and advances `GameUIBridge` to `GameStage.EnterCode`.
5. **Door Keypad & Escape Door (Poke Input + Win Screen)** — `DoorKeypad.cs`, `DoorKeypadButton.cs`, `EscapeDoorController.cs`
   - Mounted at `KeypadAnchor`. Displays `NO POWER` until the breaker latches ON.
   - 12 physical 3D poke buttons (`1–9`, `CLR`, `0`, `OK`), each **25 × 25 mm** with **13 mm clear spacing** (exceeding the ≥ 22 mm / ≥ 12 mm brief guideline), using `XRPokeFilter` (`NegativeZ` poke axis) + `XRSimpleInteractable` so both finger poke and ray click work.
   - Checks input against Member B's shared randomized 4-digit code `PuzzleSettings.DoorCode` (which spawns at a random unobstructed spot on the room walls each run and stays visible once revealed or when the room lights turn on), respects `GameUIBridge.IsPaused`, animates physical 6 mm button depression, and gives red/green LED + audio feedback.
   - On the correct code, `EscapeDoorController` smoothly swings `Room/DoorPivot` outward (`-95°` around Y), plays `Room/Audio/DoorCreak`, calls `GameUIBridge.NotifyGameWon()`, and presents `WinPanel` with the player's escape time and a `PLAY AGAIN` button.

### Consistent Feedback & Haptics (`InteractableFeedback.cs`)
Every interactable (flashlight, 3 fuses, drawer handle, both breaker handles, and all 12 keypad keys) carries `InteractableFeedback.cs`:
- **Visuals (URP `MaterialPropertyBlock` emission, zero material allocation):**
  - *Hover:* cool blue-cyan highlight
  - *Select / Grab:* warm amber highlight
  - *Release:* brief green release flash before returning to idle
- **Controller Haptics (`SendHapticImpulse`):**
  - *Hover:* `0.14` amplitude / `35 ms`
  - *Select:* `0.42` amplitude / `70 ms`
  - *Release:* `0.16` amplitude / `45 ms`
  - Plus custom continuous/ratchet haptics on drawer slide ticks, flashlight shakes, and two-handed breaker pull.

---

## 4. Original Interaction: Shake-to-Recharge Flashlight

In a dark horror room, the flashlight is the player's primary sense organ — it both illuminates the room and reveals the hidden blood code (`FlashlightReveal`). Rather than adding an abstract UI reload button or menu toggle, **ShakeFlashlight** turns light management into a physical, diegetic VR gesture:

- **Natural mental model:** Players instinctively shake a dying dynamo/battery torch when the beam starts to stutter.
- **Dual-modality gesture detection:** While the torch is held (controller or bare hand), `ShakeFlashlight` tracks world-space velocity and acceleration each frame. A recharge pulse triggers when acceleration exceeds `13.5 m/s²` at ≥ `1.15 m/s` (or at `70%` of those thresholds when velocity reverses direction — catching brisk wrist shakes while rejecting ordinary walking or turning). A `0.14 s` cooldown prevents single-frame noise spikes.
- **Graduated tension & clear affordances:**
  - Starts at `85%` charge and drains gently (`1.6% / s`), giving players time to explore before needing to recharge.
  - Below `25%`, the beam dims and subtly stutters via Perlin noise to signal low power without ever going pitch-black (clamped at `3%` minimum so the player is never helpless).
  - Four emissive **LED charge bars** along the top of the handle shift from green → amber → red as battery drops and light back up one by one on each shake (`+15%` per shake; 4–5 shakes restore full brightness).
  - Each shake delivers a progressive haptic thump (`0.28` → `0.72` amplitude) and pitch-rising mechanical dynamo rattle (`ProceduralSfx.ShakeClick`), giving immediate physical satisfaction.
- **Accessibility & simulator support:** Because the gesture relies on gentle wrist reversals rather than forceful throwing, it is comfortable seated or standing and safe in a 2 m × 2 m space. In the Unity Editor, pressing **R** triggers a shake impulse for mouse-only simulator testing.

---

## 6. Build Settings & Meta Quest 3 Configuration

All Quest 3 build settings are codified in `Assets/Editor/MetaQuest3Setup.cs` and `Assets/_Game/Interactions/Editor/InteractionsBuilder.cs` (`Lights Out › Build Quest 3 APK`):

| Setting | Value | Reason |
|---|---|---|
| Unity Version | `6000.3.26f1` (Unity 6.3 LTS) | Matches installed lab/team editor |
| Render Pipeline | Universal Render Pipeline (`17.3.0`) | Mobile VR performance with Post Processing (`HorrorPostFX`) |
| Target Platform | Android (`com.HCD545.SpatialGame`) | Meta Quest 3 (Horizon OS) |
| Scripting Backend & ABI | `IL2CPP`, `ARM64` only | Required by Quest 3 & optimal native performance |
| Minimum API Level | Android 12 (`API 32`) | Meta Quest 3 baseline requirement |
| Graphics API | `Vulkan` (Auto Graphics API off), Multithreaded Rendering ON | Best URP stereo throughput on Quest 3 |
| Color Space | `Linear` | Accurate dark horror lighting & post-processing |
| XR Plug-in Management | `OpenXR` (`1.16.1`) + `Unity OpenXR Meta` (`2.3.2`) | Native Quest 3 OpenXR runtime |
| Stereo Rendering Mode | `Single Pass Instanced` | Halves CPU draw-call overhead for 72+ FPS |
| OpenXR Feature Groups | `Meta Quest Support` (Quest 3 / 3S / 2 enabled), `Hand Tracking Subsystem`, `Meta Hand Tracking Aim` | Required for Quest 3 manifest & hand tracking |
| Interaction Profiles | `Meta Quest Touch Plus`, `Meta Quest Touch Pro`, `Oculus Touch`, `Hand Interaction Profile` | Seamless controller + bare hand runtime switching |
| Scene Fog | Exponential Fog enabled (`density 0.16`) on `VRMainScene.unity` | Prevents Unity from stripping fog shader variants in Android builds |
| Editor Simulator Stripping | `XR Interaction Simulator` tagged `EditorOnly` | Excluded automatically from APK builds |
