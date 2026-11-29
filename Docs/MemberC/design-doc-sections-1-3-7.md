# Design document — Member C's sections (draft)

Edit freely; bracketed items need real data from testing.

## 1. Concept

**Lights Out** is a short VR horror puzzle for Meta Quest 3, played in one dark room. You wake up holding a flashlight. To escape you find **3 fuses** by their humming and the flashlight beam, plug them into the fuse box, pull the breaker to turn the lights on, then type the door code that only shows up in the flashlight beam.

- **Player:** one person, standing or seated, with hands or controllers.
- **Space:** everything is within reach in a 2 m × 2 m area, so no locomotion is required (teleport and snap turn are available for comfort and seated play).
- **Session:** about 5 minutes; onboarding target under 60 seconds.
- **Spatial idea:** the player navigates by sound (positioned humming fuses) and by light (only the flashlight reveals things), so turning the head and aiming the torch *is* the puzzle.

## 3. 3D UI

### Wrist menu
A small panel above the **left wrist** with Pause/Resume, Hint, Seated/Standing, Restart and Quit, plus a status line (e.g. "Fuses 2/3").

- **Opening:** turn the left palm toward your face (hand tracking, XR Hands), or press the left controller's menu button. It stays open while paused. The right hand pokes it, or points the ray at it.
- **Why the wrist:** it is always with the player, never blocks the room, and uses proprioception — you know where your wrist is without looking for a panel.
- **Facing:** the panel turns to face the head so text stays readable at any arm angle; light smoothing removes tracking jitter.
- **Target sizes:** buttons 56 × 30 mm with 14 mm clear gaps (brief: ≥ 22 mm across, ≥ 12 mm apart). Labels are 10 mm text, about 0.8° tall at 0.5 m.
- **Error prevention:** Restart and Quit need a second tap within 3 seconds ("Tap again"), so a stray poke can't end the game. They are on the bottom row, away from Pause and Hint.
- **Feedback:** strong hover (blue tint) and press (bright) states, because the room is dark.

### Start panel (onboarding)
A world-space panel ~0.85 m in front of the player that follows lazily (only re-centres after a 40° head turn).
1. "Grab the flashlight on the table" — turns green when the grab is detected.
2. "Poke START" — the large (160 × 60 mm) START button unlocks only after step 1, so the player learns the core grab before the game begins. A 25 s fallback unlocks it anyway.

A seated/standing toggle is on the panel too, so seated players pick their mode before starting. After START, a 6-second tip explains how to open the wrist menu.

### Notices
A head-following message panel for the menu tip and the **hand-tracking-lost** warning ("Can't see your hands — hold your hands up in front of you, or pick up a controller"). It appears only if the player was using hands, both hands are lost for 0.75 s and no controller is active, and disappears as soon as tracking is back.

### Comfort
Teleport only (no smooth movement), 45° snap turn, a vignette that narrows the view whenever the rig moves or turns (never for head motion), and a seated mode that raises the view by 0.45 m so the high shelf is still reachable.

### Changes from usability testing
[Fill in from the test log: the 2 problems found, what was changed, and the retest result.]

## 7. AI use

[State honestly which tools were used and for what. Example wording:]

- **Claude Code** (Anthropic) helped draft the C# scripts for the wrist menu, start panel, comfort settings, hand-tracking-lost notice and poke test, the editor script that builds the UI prefabs, and the first drafts of these document sections and the test-log template.
- All generated code was read, run in the Unity editor and on the Quest 3, and changed by [name] where needed: [list real changes, e.g. sizes adjusted after testing].
- AI was **not** used to produce test results; all test data comes from real sessions with testers.
