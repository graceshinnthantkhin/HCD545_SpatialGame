# Lights Out — Usability test log (template → export as `test-log.pdf`)

Fill one block per tester. Get exact times from `LightsOut_TestLog.csv` (see `Docs/UI_Integration.md`).

## Setup

- Build / commit tested: `__________`
- Date, place: `__________`
- Facilitator: `__________`
- Play space: 2 m × 2 m, standing unless noted
- Script read to every tester: *"You're trapped in a dark room. Try to get out. Think aloud. You can stop at any time."* No other help unless the tester is stuck for 60 s.

## Testers (3–5, at least 1 new to VR)

| ID | VR experience (none / some / regular) | Input used (hands / controllers) | Seated / standing |
|---|---|---|---|
| T1 | | | |
| T2 | | | |
| T3 | | | |
| T4 | | | |
| T5 | | | |

## Tasks

| # | Task given to the tester | Success = |
|---|---|---|
| 1 | Get started (no instructions beyond the panel) | Pokes START; onboarding time < 60 s |
| 2 | Open the menu and pause the game, then resume | Paused and resumed without help |
| 3 | Ask the game for a hint | Reads a hint aloud |
| 4 | Switch to seated mode, then back | View height changes |
| 5 | Escape the room | Door opens |

## Results

Severity: 0 = not a problem · 1 = cosmetic · 2 = minor · 3 = major · 4 = blocker.
Comfort: 1 (very uncomfortable) – 5 (completely comfortable), asked right after the session.

| Tester | Task | Done? | Time (s) | Errors / help needed | Problem seen | Severity | Comfort (1–5) |
|---|---|---|---|---|---|---|---|
| T1 | 1 | | | | | | |
| T1 | 2 | | | | | | |
| … | | | | | | | |

## Changes made from the results (at least 2), and retest

| # | Problem (tester, severity) | Change made (commit) | Retest result (tester, time / errors) |
|---|---|---|---|
| 1 | | | |
| 2 | | | |

## Poke reliability (optional, top rubric level)

`PokeReliabilityTest.prefab`, 22 mm target, 20 trials per person, ≈ 0.45 m away.

| Tester | Input | Hits | Misses | Accuracy | Avg time to hit (s) |
|---|---|---|---|---|---|
| | | | | | |

## Summary

- Average onboarding time: ___ s (target < 60 s)
- Average comfort: ___ / 5
- Biggest remaining issue: ___
