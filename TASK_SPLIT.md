# A2: Quest 3 Spatial Game — Task Split

**Game:** *Lights Out*, a VR horror puzzle in one room
**Due:** Tue 1 Dec 2026, 23:59 (ZIP), then book the 15-minute demo

| Role | Member | Area |
|---|---|---|
| A | _name_ | Interactions & core loop |
| B | _name_ | Environment, audio & performance |
| C | _name_ | 3D UI, onboarding, testing & submission |

## Concept

You wake up in a dark, abandoned room holding only a flashlight. To escape, find **3 fuses** by their humming sound and the flashlight beam, plug them into the fuse box, throw the breaker, then type the door code that the flashlight reveals on the wall.

- Everything is within reach in a 2 m × 2 m space, so hands never need teleport.
- No fast throws, so the core loop works with both hands and controllers.

---

## Member A: Interactions & core loop

**Builds**
- [ ] XR Origin (XRI Starter) with controllers **and** hands; switching between them at run time works
- [ ] Flashlight: direct grab, plus **shake-to-recharge** (original interaction, script)
- [ ] 3 fuses: grab; ray grab for the one on the high shelf; respawn if dropped or out of reach
- [ ] Fuse box: snap sockets that track 3/3 fuses inserted
- [ ] Breaker lever: two-handed pull that turns the lights on
- [ ] Door keypad: poke buttons, checks the code, opens the door and shows the win screen
- [ ] Drawer that hides one fuse
- [ ] Hover, select and release visuals plus controller haptics on every interactable
- [ ] Owns the build: Quest 3 build settings, Project Validation (Android), APK builds

**Documents:** design document sections 2 (Interactions), 4 (Original interaction), 6 (Build settings)
**Estimate:** about 12–14 h

## Member B: Environment, audio & performance

**Builds**
- [ ] The room (about 2 m × 2 m playable area) from Kenney CC0 props: walls, shelf, table, drawer unit, door, fuse box
- [ ] Lighting: dark mood, baked lightmaps, the flashlight as the only realtime light, and a "lights on" state
- [ ] Spatial audio: 3 humming fuses, a radio and a door creak (positioned), plus an ambient horror loop (Pixabay)
- [ ] Door code on the wall, visible only in the flashlight beam
- [ ] Performance: add `FrameHud.prefab` from the lab, write the fixed 3-minute walkthrough, measure before/after **2 optimizations** (e.g. baked vs realtime lights, shadows/post-processing off), take the OVR Metrics screenshot and profiler screenshots
- [ ] README asset license list

**Documents:** `performance-report.pdf`, design document section 5 (Environment & presence)
**Estimate:** about 12 h

## Member C: 3D UI, onboarding, testing & submission

**Builds**
- [ ] Wrist menu: Pause/Resume, Hint, Seated/Standing, Restart, Quit; poke targets ≥ 22 mm across and ≥ 12 mm apart; text legible at 0.5 m; works with poke and ray
- [ ] Optional: palm-up gesture opens the menu (XR Hands)
- [ ] Start panel with tutorial ("grab the torch → poke Start"), aiming for onboarding under 60 s
- [ ] Comfort: teleport, snap turn and vignette on; seated/standing height offset
- [ ] Hand-tracking-lost message
- [ ] Usability testing: 3–5 testers (at least 1 new to VR), a task for each, comfort and severity ratings recorded, 2 changes made and retested
- [ ] Optional (top rubric level): poke reliability measured over 20 trials

**Documents:** `test-log.pdf`, design document sections 1 (Concept), 3 (3D UI), 7 (AI use), `contribution-statement.pdf`, 90-second `backup-video.mp4`, assembling and uploading the ZIP
**Estimate:** about 12 h

## Everyone

- [ ] Own individual reflection (200–300 words, PDF)
- [ ] Attend the demo and be able to explain your own scripts and prefabs
- [ ] Log your hours and tasks as you go (for the contribution statement)

---

## Git rules (to avoid Unity merge conflicts)

- **Only Member A edits `Assets/Scenes/VRMainScene.unity`.**
- B and C build their work as **prefabs** in their own folders (`Assets/_Game/Environment/`, `Assets/_Game/UI/`); A drops them into the scene.
- Commit from your own GitHub account; this is the evidence for the contribution statement.
- Pull before you start; push small commits often.

## Timeline

| When | Checkpoint |
|---|---|
| Sun 29 Nov, night | A: rig + flashlight + fuses working · B: room blocked out · C: first wrist menu |
| Mon 30 Nov, midday | All prefabs in the scene; first APK on the headset; core loop playable |
| Mon 30 Nov, afternoon | C runs tests; everyone fixes problems; C retests; B measures FPS |
| Tue 1 Dec | Documents, clean-install APK test, backup video, ZIP submitted by 23:59, demo booked |

## Asset notes

- Do **not** import the 925 MB Poly Universal Pack into the project: it bloats the ZIP, risks the 70 FPS target, and Asset Store content shouldn't be redistributed in the repo.
- Use Kenney CC0 packs (recommended by the brief). Add an itch.io pack only if its license clearly allows use.
- List every asset and sound (including Pixabay) with its license in the README.
