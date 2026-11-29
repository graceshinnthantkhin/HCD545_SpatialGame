# Member C: 3D UI, onboarding and comfort — how to use it

Everything lives in `Assets/_Game/UI/`. Nothing here edits `VRMainScene.unity`.

## For Member A: adding it to the main scene

1. Menu **Lights Out › Build UI Prefabs** (only needed if the prefab is missing or you changed the builder).
2. Drag `Assets/_Game/UI/Prefabs/GameUI.prefab` into `VRMainScene` (anywhere; it positions itself).
3. The scene needs, as it already does: an **XR Origin** (XRI Starter rig or a hands rig) and an **EventSystem with XR UI Input Module**.
4. Name the flashlight's GameObject so it contains `Flashlight` or `Torch` **or** drag its `XRGrabInteractable` into *GameUI › StartPanel › Start Panel › Flashlight*.
5. Make sure the poke interactors and near-far/ray interactors have **UI Interaction** enabled (on by default in the Starter rig).

### Calls from gameplay code (all optional)

```csharp
using LightsOut.UI;

GameUIBridge.NotifyFlashlightGrabbed();      // first torch grab (also detected automatically)
GameUIBridge.SetFusesInserted(socketCount);  // 0..3 from the fuse box
GameUIBridge.SetStage(GameStage.EnterCode);  // after the breaker is pulled
GameUIBridge.NotifyGameWon();                // door opens

if (GameUIBridge.IsPaused) return;           // e.g. ignore keypad input while paused
GameUIBridge.GameStarted += OnStart;         // fires when the player pokes START
```

These drive the menu status line ("Fuses 2/3") and which hint the Hint button gives.

## What is in GameUI.prefab

| Part | What it does | Script |
|---|---|---|
| Wrist menu | Pause/Resume, Hint, Seated/Standing, Restart, Quit above the left wrist. Opens on palm-toward-face (hands), left menu button (controllers) or **M** (editor). Restart/Quit need a second tap within 3 s. | `WristMenu`, `WristAnchorFollower`, `PalmUpDetector` |
| Start panel | 1. grab the flashlight → 2. poke START. START unlocks on grab (or after 25 s as a fallback). Seated toggle. Logs onboarding time. | `StartPanel`, `LazyHeadFollow` |
| Notice | Head-following message: menu tip after START, "Can't see your hands" when hand tracking is lost. | `NoticePanel`, `HandTrackingLostNotice` |
| Comfort | Teleport only, 45° snap turn, vignette while the rig moves or turns, seated +0.45 m height offset (remembered). | `ComfortSettings`, `ComfortVignette` |
| Flow | Pause freezes time, audio and locomotion (UI still works). Restart reloads the scene. Quit exits. | `GameFlowController` |
| Hints | Two hints per stage; the second is more direct. Text editable in the Inspector. | `HintSystem` |

## Sizes (brief: poke targets ≥ 22 mm, ≥ 12 mm apart, legible at 0.5 m)

Canvas units are millimetres (scale 0.001).

| Element | Size | Spacing |
|---|---|---|
| Wrist menu buttons | 56 × 30 mm (Seated: 126 × 30 mm) | 14 mm clear gap horizontally and vertically |
| Wrist menu button text | 10 mm font (auto-shrinks to 7 mm min for "Tap again") | ≈ 0.8° cap height at 0.5 m |
| Wrist menu hint text | 8 mm font (6.5 mm min) | |
| Start button | 160 × 60 mm, read at ≈ 0.85 m | |
| Poke test target | 22 × 22 mm | random position on a 270 × 190 mm board |

## Testing

- **UI test scene:** **Lights Out › Open UI Test Scene** (`Assets/_Game/UI/Scenes/UITest.unity`). XRI Starter rig, a placeholder flashlight, GameUI and the poke test board. In the editor the XR Interaction Simulator runs it without a headset.
- **Test log CSV:** every session writes `LightsOut_TestLog.csv` (onboarding time, hints, pauses, menu opens, hand-tracking loss, poke trials). On the Quest:

  ```bash
  adb pull /sdcard/Android/data/com.HCD545.SpatialGame/files/LightsOut_TestLog.csv
  ```

- **Poke reliability (20 trials):** drop `PokeReliabilityTest.prefab` into a test scene about 0.45 m in front of the player and tap Begin. Hits, misses and time-to-hit are shown and logged.
